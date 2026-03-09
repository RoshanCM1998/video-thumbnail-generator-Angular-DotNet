@echo off
REM Start both backend and frontend in separate windows
start "Backend - .NET" cmd /c "cd /d %~dp0backend\VideoThumbnailGenerator.Api && dotnet run"
start "Frontend - Angular" cmd /c "cd /d %~dp0frontend && npx ng serve"
echo Both servers starting...
echo Backend: http://localhost:5000
echo Frontend: http://localhost:4200
