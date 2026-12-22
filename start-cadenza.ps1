# Starts both Cadenza RX Server (http://localhost:5158) and Vite Web Dev Server (http://localhost:5173)
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Write-Host "Starting Cadenza Backend (RX Server on http://localhost:5158)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$root'; dotnet run --project 'RX Server/RX_Server.csproj' --launch-profile http"

Write-Host "Starting Cadenza Web Client (Vite on http://localhost:5173)..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$root\RX_Client_Web'; npm run dev"

Write-Host "Done! Open http://localhost:5173 (or http://localhost:5158 directly)." -ForegroundColor Green
