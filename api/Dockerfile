# --- Étape de Build ---
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine@sha256:ce8ed524ea5e00c84655230be0b2d7b10350df027274272dc9f4fc2105cd5fab AS build
WORKDIR /app

# Optimisation du cache : on restaure les dépendances avant de copier le code source
COPY src/TpApi/TpApi.csproj ./src/TpApi/
RUN dotnet restore ./src/TpApi/TpApi.csproj

# Copie du reste du code et publication
COPY src/TpApi/ ./src/TpApi/
RUN dotnet publish src/TpApi/TpApi.csproj -c Release -o /app/publish

# --- Étape Finale ---
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine@sha256:b3b5bdac1435f8664c81f60824cdbbaa5dfc91cdc87b73de4a56e9957a514a4f AS final
WORKDIR /app

# Installation de wget pour le healthcheck (alpine)
# Note : busybox wget est déjà présent, mais on s'assure de sa présence si besoin.
# Sur alpine, wget est inclus dans busybox.

# Copie de l'artefact depuis l'étape de build en changeant le propriétaire vers l'utilisateur non-root
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .

# Configuration de l'environnement
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

# Santé du conteneur
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

# Sécurité : utilisation d'un utilisateur non-root
USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["dotnet", "TpApi.dll"]
