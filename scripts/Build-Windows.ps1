param([switch]$Preview,[switch]$Laptop)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$engine = Join-Path $root 'work/Godot'
$exe = 'Godot_v4.7.2-stable_mono_win64.exe'
if (!(Test-Path "$engine/$exe") -or !(Test-Path "$engine/GodotSharp/Tools/nupkgs")) {
    throw 'Put the Windows x64 Godot 4.7.2 .NET editor and its GodotSharp folder in work/Godot.'
}
$dotnet = (Get-Command dotnet.exe -ErrorAction Stop).Source
$installation = Split-Path $dotnet -Parent
$runtime = Get-ChildItem "$installation/shared/Microsoft.NETCore.App" -Directory |
    Where-Object Name -Match '^10\.0\.\d+$' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (!$runtime -or !(Test-Path "$installation/host/fxr/$($runtime.Name)/hostfxr.dll")) {
    throw 'Install .NET SDK 10 for Windows x64, including its matching runtime.'
}
$out = New-Item -ItemType Directory -Force "$root/outputs"
$stage = New-Item -ItemType Directory "$root/work/package-$([guid]::NewGuid())"
$game = New-Item -ItemType Directory "$stage/game3"
$profile = New-Item -ItemType Directory "$stage/test-profile"
$archive = "$out/Speedway-Manager-3-Windows-x64.zip"
if ($Preview) { $archive = "$out/Zuzelek-3.4-Windows-x64.zip" }
if ($Laptop) { $archive = "$out/Zuzelek-3.4.1-Laptop.zip" }
function Run-Godot([string[]]$Arguments) {
    # The console executable waits for the engine and forwards its exit code.
    & "$stage/Godot/Godot_v4.7.2-stable_mono_win64_console.exe" @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Godot exited with code $LASTEXITCODE" }
}
$oldAppData = $env:APPDATA
$oldRoot = $env:DOTNET_ROOT
$oldX64 = $env:DOTNET_ROOT_X64
$oldPath = $env:PATH
try {
    & $dotnet build "$root/game3/Speedway.Game3.csproj" -c Debug
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    Copy-Item $engine "$stage/Godot" -Recurse
    $fxr = New-Item -ItemType Directory -Force "$stage/dotnet/host/fxr"
    $shared = New-Item -ItemType Directory -Force "$stage/dotnet/shared/Microsoft.NETCore.App"
    Copy-Item "$installation/host/fxr/$($runtime.Name)" $fxr -Recurse
    Copy-Item $runtime.FullName $shared -Recurse
    Copy-Item "$installation/dotnet.exe","$installation/LICENSE.txt","$installation/ThirdPartyNotices.txt" "$stage/dotnet"
    Copy-Item "$root/game3/Assets","$root/game3/Data","$root/game3/Shaders" $game -Recurse
    Copy-Item "$root/game3/*.cs","$root/game3/*.uid","$root/game3/Main.tscn","$root/game3/project.godot" $game
    $bin = New-Item -ItemType Directory -Force "$game/.godot/mono/temp/bin/Debug"
    $built = "$root/game3/.godot/mono/temp/bin/Debug"
    Copy-Item "$built/*.dll","$built/*.json" $bin
    Copy-Item "$PSScriptRoot/Graj.cmd","$PSScriptRoot/Jazda-3D.cmd" $stage
    $env:APPDATA = $profile.FullName
    $env:DOTNET_ROOT = "$stage/dotnet"
    $env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
    $env:PATH = "$env:DOTNET_ROOT;$oldPath"
    Run-Godot @('--headless','--path',$game.FullName,'--script',"$PSScriptRoot/credits.gd",'--',"$stage/Godot-LICENSE.txt")
    Run-Godot @('--headless','--path',$game.FullName,'--quit-after','6','--','--career')
    Run-Godot @('--headless','--path',$game.FullName,'--','--manager-smoke')
    # Only game assets and redistributables are added to the archive.
    $tempZip = "$stage/windows.zip"
    if ($Laptop) {
        $files=New-Item -ItemType Directory "$stage/Pliki"
        foreach ($part in 'game3','Godot','dotnet','Godot-LICENSE.txt','Graj.cmd'){
            Move-Item -LiteralPath (Join-Path $stage.FullName $part) -Destination $files.FullName
        }
        Copy-Item "$PSScriptRoot/START.cmd" $stage
        & tar.exe -a -cf $tempZip -C $stage.FullName START.cmd Pliki
    } else {
        & tar.exe -a -cf $tempZip -C $stage.FullName Graj.cmd Jazda-3D.cmd game3 Godot dotnet Godot-LICENSE.txt
    }
    if ($LASTEXITCODE -ne 0) { throw 'ZIP creation failed' }
    Move-Item -Force -LiteralPath $tempZip -Destination $archive
    Write-Output $archive
} finally {
    $env:APPDATA = $oldAppData
    $env:DOTNET_ROOT = $oldRoot
    $env:DOTNET_ROOT_X64 = $oldX64
    $env:PATH = $oldPath
    $resolved = (Resolve-Path -LiteralPath $stage.FullName).Path
    if ((Split-Path $resolved -Parent) -eq (Resolve-Path "$root/work").Path -and (Split-Path $resolved -Leaf) -match '^package-[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
