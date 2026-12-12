param([switch]$NonInteractive)
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $url = 'https://github.com/miclipinski-lgtm/speedway-manager-3.git'
    if ((git remote get-url origin) -ne $url -or (git branch --show-current) -ne 'main') { throw 'Unexpected repo or branch' }
    if (git status --porcelain) { throw 'Commit or review outstanding changes first.' }
    $account = gh api user --hostname github.com --jq .login
    if ($LASTEXITCODE -ne 0 -and !$NonInteractive) {
        gh auth login --hostname github.com --git-protocol https --web --clipboard
        if ($LASTEXITCODE) { throw 'GitHub login failed' }
        $account = gh api user --hostname github.com --jq .login
    }
    if ($account -ne 'miclipinski-lgtm') { throw 'Log in to GitHub as miclipinski-lgtm.' }
    $token = gh auth token --hostname github.com
    if ($LASTEXITCODE -ne 0 -or !$token) { throw 'GitHub login required.' }
    $env:ZUZ_GIT_AUTH = 'Authorization: Basic ' + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes('x-access-token:'+$token.Trim()))
    git --config-env=http.https://github.com/.extraheader=ZUZ_GIT_AUTH push origin refs/heads/main:refs/heads/main
    if ($LASTEXITCODE) { throw 'Push failed' }
    $remote = git ls-remote origin refs/heads/main
    if (!$remote -or ($remote -split '\s+')[0] -ne (git rev-parse main)) { throw 'Remote verification failed' }
    Write-Output "OK https://github.com/miclipinski-lgtm/speedway-manager-3/commit/$(git rev-parse main)"
} finally {
    $token=$null
    Remove-Item Env:ZUZ_GIT_AUTH -ErrorAction SilentlyContinue
    Pop-Location
}
