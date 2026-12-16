@echo off
setlocal
cd /d "%~dp0Pliki" 2>nul
if not exist "%~dp0Pliki\game3\project.godot" (
 echo Najpierw kliknij prawym przyciskiem plik ZIP i wybierz Wyodrebnij wszystkie.
 pause
 exit /b 1
)
set "DOTNET_ROOT=%~dp0Pliki\dotnet"
set "DOTNET_ROOT_X64=%DOTNET_ROOT%"
set "PATH=%DOTNET_ROOT%;%PATH%"
start "" "%~dp0Pliki\Godot\Godot_v4.7.2-stable_mono_win64.exe" --path "%~dp0Pliki\game3" --rendering-method gl_compatibility --maximized -- --laptop --career
