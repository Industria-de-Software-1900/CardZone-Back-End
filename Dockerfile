# syntax=docker/dockerfile:1
# CardZone API: imagen para Azure Container Apps.
#   docker build -t cardzone-api .
#   docker run -p 8080:8080 --env-file .env.docker cardzone-api
# La configuración sensible (ConnectionStrings__DefaultConnection, Jwt__SecretKey, R2__*, Correo__*)
# se pasa como variables de entorno / secretos de Container Apps; nunca se copia a la imagen.

ARG DOTNET_VERSION=8.0

# ---------- build ----------
# El SDK corre en la plataforma del runner y compila para la de destino (amd64 en Container Apps).
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
WORKDIR /src

# 1) Solo los .csproj para cachear el restore mientras no cambien las dependencias.
COPY Directory.Build.props ./
COPY Core/Core.csproj Core/
COPY Contracts/Contracts.csproj Contracts/
COPY Application/Application.csproj Application/
COPY Infrastructure/Infrastructure.csproj Infrastructure/
COPY API/API.csproj API/
# Con RID fijo el publish solo incluye los nativos de Linux de esa arquitectura (SkiaSharp, etc.):
# sin él se copian los de Windows/macOS/ARM y la imagen pasa de ~1 GB.
RUN case "$TARGETARCH" in arm64) RID=linux-arm64 ;; *) RID=linux-x64 ;; esac \
    && echo "$RID" > /tmp/rid \
    && dotnet restore API/API.csproj --runtime "$RID"

# 2) Código fuente y publicación (sin el proyecto de tests).
COPY Core/ Core/
COPY Contracts/ Contracts/
COPY Application/ Application/
COPY Infrastructure/ Infrastructure/
COPY API/ API/
RUN dotnet publish API/API.csproj \
        --configuration Release \
        --runtime "$(cat /tmp/rid)" \
        --self-contained false \
        --no-restore \
        --output /app/publish \
        /p:UseAppHost=false

# ---------- runtime ----------
# Debian (glibc): SkiaSharp.NativeAssets.Linux.NoDependencies no funciona en Alpine (musl).
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=0

COPY --from=build --chown=$APP_UID /app/publish .

# Usuario sin privilegios que trae la imagen oficial de .NET 8 (uid 1654).
USER $APP_UID

# Container Apps: ingress con target port 8080 (TLS lo termina Azure).
EXPOSE 8080

ENTRYPOINT ["dotnet", "API.dll"]
