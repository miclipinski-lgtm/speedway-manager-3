@echo off
setlocal
set "DOTNET_ROOT=%~dp0dotnet"
set "DOTNET_ROOT_X64=%~dp0dotnet"
set "PATH=%DOTNET_ROOT%;%PATH%"
start "" "%~dp0Godot\Godot_v4.7.2-stable_mono_win64.exe" --path "%~dp0game3" -- --career
