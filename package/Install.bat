@echo off
setlocal
rem HOTD2 Access installer. Copies the mod into THE HOUSE OF THE DEAD 2 Remake folder.
set "SRC=%~dp0files"
set "GAME="
for %%G in ("THE HOUSE OF THE DEAD 2 Remake" "THE HOUSE OF THE DEAD 2 Remake Demo") do (
  if exist "C:\Program Files (x86)\Steam\steamapps\common\%%~G\The House of The Dead 2 Remake.exe" if not defined GAME set "GAME=C:\Program Files (x86)\Steam\steamapps\common\%%~G"
)
if not defined GAME (
  echo Couldn't find the game in the usual Steam folder.
  echo Type the full path of the game folder, the one with "The House of The Dead 2 Remake.exe" in it, then press Enter.
  set /p "GAME=Game folder: "
)
if not exist "%GAME%\The House of The Dead 2 Remake.exe" (
  echo That folder doesn't have the game in it. Nothing was installed.
  pause
  exit /b 1
)
xcopy /E /I /Y /Q "%SRC%\*" "%GAME%\" >nul
if errorlevel 1 (
  echo Copying failed. Close the game and try again.
  pause
  exit /b 1
)
echo HOTD2 Access is installed in:
echo %GAME%
echo Start NVDA, then start the game from Steam. You'll hear "House of the Dead 2 Access loaded."
pause
