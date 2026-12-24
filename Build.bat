@echo off
rem Build BG Marks. Nothing to install: uses the .NET Framework compiler
rem that ships with Windows and the game's own BepInEx/UnityEngine DLLs.
rem
rem   Build.bat                 - build for the game found automatically
rem   Build.bat -HsDir "D:\Game\Hearthstone"
rem   Build.bat -Install        - build and copy into BepInEx\plugins\BgMarks

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\build.ps1" %*
if errorlevel 1 (
    echo.
    echo Build failed. Read the message above.
    pause
    exit /b 1
)
pause
