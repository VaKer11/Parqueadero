@echo off
cd /d "%~dp0"
echo Iniciando Parqueadero...
dotnet run --project "src\Parqueadero.Api\Parqueadero.Api.csproj"
pause
