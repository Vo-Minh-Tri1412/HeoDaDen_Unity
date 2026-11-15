@echo off
setlocal
cd /d "%~dp0"
echo Installing pinned third-party Codex skills for this Unity project...
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALL_SKILLS.ps1"
set "EXITCODE=%ERRORLEVEL%"
if not "%EXITCODE%"=="0" (
  echo.
  echo Installer failed with code %EXITCODE%. See the error above.
) else (
  echo.
  echo Installation finished. Open or restart Codex at this project root.
)
pause
exit /b %EXITCODE%
