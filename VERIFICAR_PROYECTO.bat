@echo off
cd /d "%~dp0"
echo ==========================================
echo Verificacion del proyecto Parqueadero
echo ==========================================
echo.
echo SDK instalados:
dotnet --list-sdks
if errorlevel 1 goto error
echo.
echo Restaurando solucion...
dotnet restore "Parqueadero.sln"
if errorlevel 1 goto error
echo.
echo Compilando solucion...
dotnet build "Parqueadero.sln"
if errorlevel 1 goto error
echo.
echo Ejecutando pruebas...
dotnet run --project "tests\Parqueadero.Pruebas\Parqueadero.Pruebas.csproj"
if errorlevel 1 goto error
echo.
echo Verificacion terminada. Revise el resultado de las pruebas.
pause
exit /b 0
:error
echo.
echo Hubo un error. Lea el mensaje anterior y comparta la salida completa.
pause
exit /b 1
