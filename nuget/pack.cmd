@echo off
rem Ejecutar desde "Developer Command Prompt for VS" (necesita msbuild y nuget.exe 5.10 o posterior en el PATH)
cd /d "%~dp0"

if not exist LICENSE.txt (
  echo Falta LICENSE.txt: copia el archivo de licencia de https://github.com/judero01col/GMap.NET
  exit /b 1
)

msbuild ..\GMap.NET.Core\GMap.NET.Core.csproj /restore /p:Configuration=Release /p:Platform=AnyCPU || exit /b 1
nuget pack GMap.NET.UWP.nuspec -OutputDirectory out || exit /b 1

echo.
echo Paquete generado en %~dp0out
echo Para probarlo localmente: agrega esta carpeta "out" como origen de paquetes en VS.
echo Para publicarlo: nuget push out\GMap.NET.UWP.^<version^>.nupkg -Source https://api.nuget.org/v3/index.json -ApiKey ^<tu_clave^>
