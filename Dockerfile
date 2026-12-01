FROM node:22-alpine AS frontend
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY index.html tsconfig.json tsconfig.app.json tsconfig.node.json vite.config.ts ./
COPY public ./public
COPY shared ./shared
COPY src ./src
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY server-dotnet/Kage95.Api/Kage95.Api.csproj server-dotnet/Kage95.Api/
RUN dotnet restore server-dotnet/Kage95.Api/Kage95.Api.csproj
COPY server-dotnet/Kage95.Api server-dotnet/Kage95.Api
RUN dotnet publish server-dotnet/Kage95.Api/Kage95.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=backend /app/publish ./
COPY --from=frontend /src/dist ./dist
COPY shared/mangas.json ./shared/mangas.json
RUN mkdir -p /data/uploads

ENV ASPNETCORE_ENVIRONMENT=Production
ENV HOST=0.0.0.0
ENV PORT=8080
ENV UPLOADS_DIR=/data/uploads
ENV DIST_DIR=/app/dist
ENV SEED_MANGAS_PATH=/app/shared/mangas.json

EXPOSE 8080
ENTRYPOINT ["dotnet", "Kage95.Api.dll"]
