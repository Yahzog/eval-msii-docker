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

### Vérifications Dockerfile
```bash
# Taille de l'image (Cible < 200 Mo)
docker image ls tp-msii-api

# Utilisateur non-root
docker image inspect tp-msii-api --format '{{.Config.User}}'
# Résultat attendu : 1654 (ou $APP_UID)

# Absence du SDK dans l'image finale
docker container run --rm --entrypoint sh tp-msii-api -c "dotnet --list-sdks"
# Résultat attendu : sortie vide
```

## Partie 2 : Architecture et Cloisonnement

L'architecture définie dans `compose.yml` utilise trois réseaux distincts :
1. `proxy-front` : Connecte le proxy et le service web.
2. `proxy-back` : Connecte le proxy et l'API.
3. `backend` : Connecte l'API et la base de données (marqué comme `internal`).

### Preuves de cloisonnement
```bash
# 1. Depuis web, impossible de joindre db
docker compose exec web sh -c "ping -c 1 db" # Doit échouer

# 2. Depuis api, possible de joindre db
docker compose exec api sh -c "nc -zv db 5432" # Doit réussir

# 3. Port 5432 fermé sur l'hôte
netstat -an | findstr 5432 # Sur Windows (ou lsof sur Linux)
# Résultat attendu : aucune ligne si la DB n'est pas exposée
```

## Partie 3 : Proxy Nginx

La configuration `nginx-proxy.conf` assure :
- Le service du front statique sur `/`.
- Le load-balancing vers les 3 replicas de l'API sur `/api` (stratégie `least_conn`).
- Le rate-limiting (10 req/s, burst 20).
- La transmission des IPs réelles du client.

## Partie 4 : Intégration Continue

Le workflow GitHub Actions (`.github/workflows/ci.yml`) :
- Lance `dotnet test` sur chaque Push et Pull Request.
- Construit et pousse l'image sur Docker Hub uniquement lors d'un push sur `main`.
- Extrait dynamiquement la version depuis le `.csproj` via `dotnet msbuild`.

## Conclusion

L'application est entièrement conteneurisée, sécurisée et prête pour une intégration continue. Le démarrage se fait via une simple commande `docker compose up -d --build`.
