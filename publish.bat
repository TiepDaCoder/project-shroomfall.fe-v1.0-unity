@echo off
rem Double-click to build Shroomfall and push it to itch.io (close Unity first).
set /p VERSION=Version to publish (e.g. 1.0.1):
if "%VERSION%"=="" (
    echo No version given, nothing published.
    pause
    exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish.ps1" -Version %VERSION%
if errorlevel 1 (
    echo.
    echo FAILED - see the message above, or Shroomfall\Builds\build.log for build errors.
) else (
    echo.
    echo Published %VERSION%.
)
pause
