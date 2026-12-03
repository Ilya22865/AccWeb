# Контекст сборки — каталог Backend (нужен проект Shared):
#   docker build -f Backend/DriverService/Dockerfile Backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала только csproj — слой restore кэшируется, пока не меняются зависимости.
COPY Shared/Shared.csproj Shared/
COPY DriverService/DriverService.csproj DriverService/
RUN dotnet restore DriverService/DriverService.csproj

COPY Shared/ Shared/
COPY DriverService/ DriverService/
RUN dotnet publish DriverService/DriverService.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "DriverService.dll"]
