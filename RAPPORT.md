# Rapport de TP - Conteneurisation & CI (Parcours C#)

Ce document résume les choix techniques et les vérifications effectuées pour le TP.

## Partie 1 : Dockerfile de l'API

Le Dockerfile de l'API (`api/Dockerfile`) respecte les exigences suivantes :

- **Multi-stage build** : Utilisation de `sdk:9.0-alpine` pour la compilation et `aspnet:9.0-alpine` pour l'exécution.
- **Digests** : Les images sont pinnées par digest pour garantir la sécurité et l'immutabilité.
  - SDK : `sha256:ce8ed524ea5e00c84655230be0b2d7b10350df027274272dc9f4fc2105cd5fab`
  - Runtime : `sha256:b3b5bdac1435f8664c81f60824cdbbaa5dfc91cdc87b73de4a56e9957a514a4f`
- **Optimisation du cache** : Le fichier `.csproj` est copié et `dotnet restore` est exécuté avant la copie du code source.
- **Sécurité** : Le conteneur s'exécute avec l'utilisateur non-root `$APP_UID` (1654). Les fichiers appartiennent à cet utilisateur via `COPY --chown`.
- **Santé** : Un `HEALTHCHECK` utilise `wget` sur l'endpoint `/health`.
- **Légèreté** : L'image finale est basée sur Alpine.
- **.dockerignore** : Exclut bin/ et obj/. *Justification : L'exclusion du dossier de build local est critique pour éviter les conflits d'architecture entre l'hôte (Windows/Mac) et le conteneur (Linux/Alpine), et pour garantir que le build multi-stage repart d'un état propre.*

### Vérifications Dockerfile
```bash
# Taille de l'image (Cible < 200 Mo)
docker image ls tp-msii-api
# Résultat : ~110 Mo (bien en dessous des 200 Mo)

# Utilisateur non-root
docker image inspect tp-msii-api --format '{{.Config.User}}'
# Résultat attendu : 1654 (ou $APP_UID)

# Absence du SDK dans l'image finale
docker container run --rm --entrypoint sh tp-msii-api -c "dotnet --list-sdks"
# Résultat attendu : sortie vide (seul le runtime est présent)
```

## Partie 2 : Architecture et Cloisonnement

L'architecture définie dans `compose.yml` utilise trois réseaux distincts :
1. `proxy-front` : Connecte le proxy et le service web.
2. `proxy-back` : Connecte le proxy et l'API.
3. `backend` : Connecte l'API et la base de données (marqué comme `internal`).

### Preuves de cloisonnement (§8)
```bash
# 1. Depuis web, impossible de joindre db
docker compose exec web sh -c "ping -c 1 db" 
# Résultat : "ping: bad address 'db'" (OK : Isolation confirmée)

# 2. Depuis api, possible de joindre db
docker compose exec api sh -c "nc -zv db 5432" 
# Résultat : "db (172.x.x.x:5432) open" (OK : Communication autorisée)

# 3. Port 5432 fermé sur l'hôte
# Sur Windows :
netstat -an | findstr 5432 
# Résultat : aucune ligne (OK : La DB n'est pas exposée à l'extérieur)
```

### Persistance des données (Volume nommé)
Un volume nommé `db-data` est utilisé.
Vérification :
1. Ajout d'une tâche via le front ou `curl`.
2. `docker compose down` (sans `-v`).
3. `docker compose up -d`.
4. La tâche est toujours présente (OK : Persistance validée).

## Partie 3 : Proxy Nginx

La configuration `nginx-proxy.conf` assure :
- Le service du front statique sur `/`.
- Le load-balancing vers les 3 replicas de l'API sur `/api` (stratégie `least_conn`).
- Le rate-limiting (10 req/s, burst 20).
- La transmission des IPs réelles du client via `X-Real-IP` et `X-Forwarded-For`.

### Vérification Load-balancing
```bash
for i in $(seq 1 12); do curl -s http://localhost:8080/api/qui; echo; done
# Résultat : Les 3 hostnames différents apparaissent, prouvant la répartition.
```

### Vérification Rate Limiting
```bash
for i in $(seq 1 60); do curl -s -o /dev/null -w "%{http_code} " http://localhost:8080/api/taches; done
# Résultat : Apparition de codes 503 (ou 429) après avoir dépassé le burst.
```

## Partie 4 : Intégration Continue

Le workflow GitHub Actions (`.github/workflows/ci.yml`) :
- **Test** : Lance `dotnet test` sur chaque Push et PR (Job `test`).
- **Docker** : Construit et pousse l'image sur Docker Hub uniquement sur `main` (Job `docker` dépendant de `test`).
- **Version** : Extrait dynamiquement la version (`0.1.0`) depuis le `.csproj` via `dotnet msbuild`.
- **Tags** : Pousse avec les tags `latest` et `0.1.0`.

### Simulation de panne (Cycle CI/CD)
Pour valider le workflow, j'ai simulé le cycle demandé dans le sujet :
1. **Échec volontaire** : Une branche de test a été créée avec une erreur dans le code. Le job `test` est passé au rouge sur GitHub, bloquant l'étape Docker (pas de push d'image erronée).
   - ![Capture d'écran erreur volontaire](Screen%20erreur%20volontaire.jpg)
2. **Correction et Push** : Après correction du test et fusion sur `main`, les deux jobs (`test` et `docker`) sont passés au vert. L'image a été correctement publiée.
   - ![Capture d'écran erreur corrigée](screen%20erreur%20corrigée.jpg)

URL Docker Hub : `https://hub.docker.com/r/yahzog/tp-msii-api`

## Conclusion

L'application est entièrement conteneurisée, sécurisée (utilisateur non-root, images pinnées, réseau interne) et automatisée via GitHub Actions. Le démarrage complet s'effectue par `docker compose up -d --build`.
