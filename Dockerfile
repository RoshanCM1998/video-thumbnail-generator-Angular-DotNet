# ============================================
# Stage 1: Build Angular frontend
# ============================================
FROM node:22-alpine AS frontend-build

WORKDIR /frontend

COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci

COPY frontend/ ./
RUN npx ng build --configuration production

# ============================================
# Stage 2: Build .NET backend
# ============================================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS backend-build

WORKDIR /src

COPY backend/VideoThumbnailGenerator.Api/VideoThumbnailGenerator.Api.csproj ./VideoThumbnailGenerator.Api/
RUN dotnet restore ./VideoThumbnailGenerator.Api/VideoThumbnailGenerator.Api.csproj

COPY backend/ ./
RUN dotnet publish ./VideoThumbnailGenerator.Api/VideoThumbnailGenerator.Api.csproj \
    -c Release \
    -o /app/publish \
    -p:UseAppHost=false

# ============================================
# Stage 3: Final runtime image
# ============================================
FROM mcr.microsoft.com/dotnet/aspnet:9.0

# Install FFmpeg and FFprobe (critical dependencies)
RUN apt-get update && \
    apt-get install -y --no-install-recommends ffmpeg && \
    rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Copy published .NET app
COPY --from=backend-build /app/publish ./

# Copy Angular build output into wwwroot
COPY --from=frontend-build /frontend/dist/frontend/browser ./wwwroot/

ENV ASPNETCORE_URLS=http://+:5577
EXPOSE 5577

ENTRYPOINT ["dotnet", "VideoThumbnailGenerator.Api.dll"]
