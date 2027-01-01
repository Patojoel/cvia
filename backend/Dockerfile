# Images de production de l'API : `api` (l'application) et `migrate` (le schéma de la base).
# Construites sur le serveur par deploy/compose.yml, voir docs/installation-serveur.md.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY .editorconfig global.json Directory.Build.props Directory.Packages.props dotnet-tools.json ./
COPY src/CvIa.Domain/CvIa.Domain.csproj src/CvIa.Domain/
COPY src/CvIa.Application/CvIa.Application.csproj src/CvIa.Application/
COPY src/CvIa.Infrastructure/CvIa.Infrastructure.csproj src/CvIa.Infrastructure/
COPY src/CvIa.Api/CvIa.Api.csproj src/CvIa.Api/
RUN dotnet restore src/CvIa.Api/CvIa.Api.csproj && dotnet tool restore
COPY src/ src/
RUN dotnet publish src/CvIa.Api/CvIa.Api.csproj -c Release -o /app --no-restore

FROM build AS schema
# Le script s'écrit sans base : l'adresse n'est là que pour créer le contexte.
RUN ConnectionStrings__CvIa="Host=aucune-base" dotnet ef migrations script --idempotent --configuration Release --no-build \
      -p src/CvIa.Infrastructure -s src/CvIa.Api -o /schema.sql

# Passe le schéma, puis donne ses droits au compte de l'API. Peut être relancé sans risque.
FROM postgres:17 AS migrate
COPY --from=schema /schema.sql /sql/schema.sql
USER postgres
CMD ["bash", "-c", "psql -v ON_ERROR_STOP=1 -q -f /sql/schema.sql && psql -v ON_ERROR_STOP=1 -q -f /sql/roles.sql"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app .
# Les clés du retour de Google (Data Protection) vivent ici, dans un volume : un redémarrage ne les perd pas.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R app:app /home/app/.aspnet
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "CvIa.Api.dll"]
