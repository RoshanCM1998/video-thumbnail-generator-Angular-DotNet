# Video Thumbnail Generator

A full-stack application that generates sprite-sheet thumbnails and WebVTT files from video files or URLs. Built with Angular 21 and .NET 9, powered by FFmpeg.

## Prerequisites

### For Local Development
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 18+](https://nodejs.org/) (with npm)
- [FFmpeg](https://ffmpeg.org/download.html) (must be available in system PATH)

### For Docker (Recommended)
- [Docker](https://www.docker.com/get-started/) — that's it, no other dependencies needed.

---

## Quick Start with Docker

Build and run the entire application with two commands:

```bash
docker build -t video-thumbnail-generator .
docker run -p 5577:5577 video-thumbnail-generator
```

Open **http://localhost:5577** in your browser.

The Docker image includes everything: .NET runtime, Angular frontend, and FFmpeg. No additional setup required.

---

## Local Development Setup

### 1. Install FFmpeg

FFmpeg and FFprobe must be installed and available in your system PATH.

- **Windows**: Download from [ffmpeg.org](https://ffmpeg.org/download.html), extract, and add the `bin` folder to your PATH.
- **macOS**: `brew install ffmpeg`
- **Linux**: `sudo apt-get install ffmpeg`

Verify installation:
```bash
ffmpeg -version
ffprobe -version
```

### 2. Start Backend

```bash
cd backend/VideoThumbnailGenerator.Api
dotnet run
```

Backend starts at **http://localhost:5000**.

### 3. Start Frontend

```bash
cd frontend
npm install
npm start
```

Frontend starts at **http://localhost:4200** and proxies API calls to the backend.

### Windows Shortcut

Double-click `start.cmd` to launch both backend and frontend in separate terminal windows.

---

## How It Works

1. Upload a video file (mp4, webm, mov, mkv, avi) or provide a video URL
2. The backend extracts video duration using **FFprobe**
3. **FFmpeg** generates a 10x10 sprite sheet of thumbnails
4. A **WebVTT** file is created for thumbnail navigation
5. The video player displays thumbnails on the seek bar using the sprite sheet

---

## Project Structure

```
VideoThumbnailGenerator-Angular-Dotnet/
├── backend/                          # .NET 9 Web API
│   └── VideoThumbnailGenerator.Api/
│       ├── Controllers/              # API endpoints
│       ├── Services/                 # Video processing, job queue
│       └── Models/                   # Data models
├── frontend/                         # Angular 21 SPA
│   └── src/app/
│       ├── components/               # UI components
│       ├── services/                 # API communication
│       └── models/                   # TypeScript models
├── Dockerfile                        # Multi-stage build (Angular + .NET + FFmpeg)
├── .dockerignore
└── start.cmd                         # Windows dev launcher
```

---

## Docker Build Details

The Dockerfile uses a 3-stage multi-stage build:

| Stage | Base Image | Purpose |
|-------|-----------|---------|
| 1. Frontend Build | `node:22-alpine` | Installs npm dependencies and builds Angular for production |
| 2. Backend Build | `dotnet/sdk:9.0` | Restores NuGet packages and publishes .NET app |
| 3. Runtime | `dotnet/aspnet:9.0` | Final image with FFmpeg, .NET app, and Angular static files |

The Angular build output is copied into the .NET app's `wwwroot/` directory, so the .NET server serves both the API and the frontend from a single container.

### Rebuild After Code Changes

```bash
docker build -t video-thumbnail-generator .
docker run -p 5577:5577 video-thumbnail-generator
```

Every `docker build` picks up the latest changes from both frontend and backend automatically.

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/generate` | Upload video file or provide URL to generate thumbnails |
| GET | `/api/status/{jobId}` | Check processing job status |
| GET | `/api/thumbnails/{jobId}` | Get generated sprite sheet |
| GET | `/api/vtt/{jobId}` | Get WebVTT file for thumbnail navigation |
