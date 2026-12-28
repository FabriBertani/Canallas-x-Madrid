# Build from the repository root:
# docker build -f backend/Dockerfile -t canallasxmadrid-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY backend/Directory.Build.props backend/
COPY backend/Canallas.sln backend/
COPY backend/src/Canallas.Api/Canallas.Api.csproj backend/src/Canallas.Api/
COPY backend/tests/Canallas.Api.Tests/Canallas.Api.Tests.csproj backend/tests/Canallas.Api.Tests/
COPY backend/tools/Canallas.AdminBootstrap/Canallas.AdminBootstrap.csproj backend/tools/Canallas.AdminBootstrap/

WORKDIR /src/backend
RUN dotnet restore Canallas.sln

COPY backend/ .
RUN dotnet publish src/Canallas.Api/Canallas.Api.csproj -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV ASPNETCORE_URLS=http://0.0.0.0:8080

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .

USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["/bin/sh", "-c", "export ASPNETCORE_URLS=\"http://0.0.0.0:${PORT:-8080}\"; exec dotnet Canallas.Api.dll"]