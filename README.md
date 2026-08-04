# TP Conteneurisation & CI — squelette **C# / ASP.NET Core**

Point de départ du TP. Consultez `SUJET.md` et `ANNEXE-DOTNET.md` pour les consignes et le barème.

> Cible : **`net9.0`**. Si vous disposez du SDK .NET 10, vous pouvez passer les deux `.csproj`
> en `net10.0` — rien d'autre ne change.

## Ce qui vous est fourni

```
├── api/                          application ASP.NET Core complète (ne pas modifier)
│   ├── TpApi.sln
│   ├── src/TpApi/                l'API (Minimal API + Npgsql)
│   └── tests/TpApi.Tests/        le test unitaire utilisé par la CI
├── db/init.sql                   schéma + jeu de données initial
├── web/                          front statique servi par nginx
├── .env.example
└── .gitignore
```

## Ce que vous devez écrire

| Fichier | Partie du sujet |
|---|---|
| `api/Dockerfile` | Partie 1 |
| `api/.dockerignore` | Partie 1 |
| `compose.yml` | Partie 2 |
| `nginx-proxy.conf` | Partie 3 |
| `.github/workflows/ci.yml` | Partie 4 |
| `RAPPORT.md` | livrables |

Plus un `.env` local (copié depuis `.env.example`), **jamais commité**.

## Démarrage

```bash
cp .env.example .env

# 1) Vérifiez d'abord que les tests passent, hors Docker :
cd api && dotnet test

# 2) Puis écrivez le Dockerfile, le compose, etc.
docker compose up -d --build
```

L'application est ensuite accessible sur <http://localhost:8080>.

## Contrat d'API

| Méthode | Route | Rôle |
|---|---|---|
| `GET` | `/api/taches` | liste les tâches |
| `POST` | `/api/taches` | crée une tâche — `{"titre":"…","faite":false}` |
| `GET` | `/api/qui` | hostname du conteneur (sert à vérifier le load-balancing) |

## Variables d'environnement attendues par l'API

L'application ne contient **aucune** valeur de connexion en dur. Votre `compose.yml` doit lui
fournir :

- `ConnectionStrings__Default` — **double underscore**, ce n'est pas une faute de frappe :
  c'est la convention .NET pour représenter `ConnectionStrings:Default` dans une variable
  d'environnement.
  Valeur : `Host=db;Port=5432;Database=tp;Username=tp_user;Password=…`

Sonde de santé exposée par l'application : `GET /health` (port `8080`).
