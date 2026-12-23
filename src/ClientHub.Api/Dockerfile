# Build from the repository root: docker build -f src/ClientHub.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ClientHub.Domain/*.csproj src/ClientHub.Domain/
COPY src/ClientHub.Contracts/*.csproj src/ClientHub.Contracts/
COPY src/ClientHub.Api/*.csproj src/ClientHub.Api/
RUN dotnet restore src/ClientHub.Api
COPY src/ src/
RUN dotnet publish src/ClientHub.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ClientHub.Api.dll"]
