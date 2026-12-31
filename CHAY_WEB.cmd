@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [LOI] Khong tim thay .NET SDK. Vui long cai dat .NET 10 SDK.
    pause
    exit /b 1
)

echo ========================================================
echo   VDK - Che do DEMO (SQLite, khong can ESP32)
echo   Dia chi mo tren trinh duyet: http://127.0.0.1:5081
echo   Nhan Ctrl+C de dung may chu.
echo ========================================================

set ASPNETCORE_ENVIRONMENT=Development
set DatabaseProvider=Sqlite
set SmartDoor__DemoMode=true
set SmartDoor__SeedDemoData=true

dotnet run --project SmartDoor.Web\SmartDoor.Web.csproj --launch-profile Demo
pause

