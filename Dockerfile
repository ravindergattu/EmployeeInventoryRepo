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
COPY --from=backend /out/ ./
COPY --from=frontend /source/dist/inventory/browser/ ./wwwroot/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
