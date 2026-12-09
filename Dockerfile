FROM node:22-bookworm-slim AS frontend
WORKDIR /source
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /source
COPY backend/ ./
RUN dotnet publish Api/Api.csproj -c Release -o /out -warnaserror:NU1901,NU1902,NU1903,NU1904

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
# Ubuntu noble fix for CVE-2026-136270.
RUN apt-get update \
    && apt-get install -y --no-install-recommends --only-upgrade libc6 libc-bin \
    && dpkg --compare-versions "$(dpkg-query -W -f='${Version}' libc6)" ge 2.39-0ubuntu8.13 \
    && dpkg --compare-versions "$(dpkg-query -W -f='${Version}' libc-bin)" ge 2.39-0ubuntu8.13 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=backend /out/ ./
COPY --from=frontend /source/dist/inventory/browser/ ./wwwroot/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
