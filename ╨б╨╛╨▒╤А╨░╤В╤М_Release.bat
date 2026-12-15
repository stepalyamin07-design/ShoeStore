@echo off
setlocal
msbuild ShoeStore.sln /t:Rebuild /p:Configuration=Release /p:Platform="Any CPU"
if errorlevel 1 (
  echo Build failed. Check Visual Studio Build Tools and SQL connection settings.
  pause
  exit /b 1
)
echo Build completed. EXE: bin\Release\ShoeStore.exe
pause
