param([Parameter(Mandatory)][ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Tag, [switch]$UseExistingPackage)
$ErrorActionPreference = 'Stop'
function Checked($program, [string[]]$arguments) {
    & $program @arguments
    if ($LASTEXITCODE -ne 0) { throw "$program $($arguments[0]) failed ($LASTEXITCODE)" }
}
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $account = Checked gh @('api','--hostname','github.com','user','--jq','.login')
    $slug = "$account/speedway-manager-3"
    $url = "https://github.com/$slug"
    if ((Checked git @('branch','--show-current')) -ne 'main' -or (Checked git @('status','--porcelain'))) {
        throw 'Commit your changes on main before publishing.'
    }
    $commit = Checked git @('rev-parse','HEAD')
    $origin = if (@(Checked git @('remote')) -contains 'origin') { Checked git @('remote','get-url','origin') }
    if ($origin -and ($origin -notin @($url,"$url.git","git@github.com:$slug.git"))) {
        throw "Unexpected origin: $origin"
    }
    $priorTag = git tag --list $Tag
    if ($priorTag -and (Checked git @('rev-list','-n','1',$Tag)) -ne $commit) {
        throw 'This tag already identifies a different commit.'
    }
    if (!$UseExistingPackage) { & "$PSScriptRoot/Build-Windows.ps1" }
    if (!(Test-Path "outputs/Speedway-Manager-3-Windows-x64.zip" -PathType Leaf)) { throw "Windows ZIP missing" }
    Checked gh @('auth','setup-git','--hostname','github.com')
    if (!$origin) {
        Checked gh @('repo','create',$slug,'--public','--description','Speedway Manager 3 - polski symulator klubu zuzlowego')
        Checked git @('remote','add','origin',"$url.git")
    }
    Checked git @('push','-u','origin','main')
    if (!$priorTag) { Checked git @('tag',$Tag,$commit) }
    Checked git @('push','origin',"refs/tags/$Tag")
    Checked gh @('release','create',$Tag,'outputs/Speedway-Manager-3-Windows-x64.zip','--verify-tag','--repo',$slug,'--title',"Speedway Manager 3 $Tag",'--notes','Windows x64: pobierz ZIP, rozpakuj calosc i uruchom Graj.cmd.')
    Write-Output "$url/releases/latest"
} finally {
    Pop-Location
}
