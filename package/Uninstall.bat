@echo off
setlocal
rem Removes HOTD2 Access and BepInEx from THE HOUSE OF THE DEAD 2 Remake folder.
set "GAME="
for %%G in ("THE HOUSE OF THE DEAD 2 Remake" "THE HOUSE OF THE DEAD 2 Remake Demo") do (
  if exist "C:\Program Files (x86)\Steam\steamapps\common\%%~G\winhttp.dll" if not defined GAME set "GAME=C:\Program Files (x86)\Steam\steamapps\common\%%~G"
)
if not defined GAME set /p "GAME=Game folder: "
if not exist "%GAME%\The House of The Dead 2 Remake.exe" (
  echo That folder doesn't have the game in it. Nothing was removed.
  pause
  exit /b 1
)
del /Q "%GAME%\winhttp.dll" "%GAME%\doorstop_config.ini" "%GAME%\.doorstop_version" 2>nul
rmdir /S /Q "%GAME%\BepInEx" 2>nul
echo HOTD2 Access is removed. The game is back to normal.
pause
