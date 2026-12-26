# Copies the content of the private MonolithSecrets repo into the main repo for local runs,
# the same way the "Setup secrets" step of .github/workflows/publish.yml does it.
#
#   syncSecrets.bat            copy (re-run after changing the secrets)
#   syncSecrets.bat -Pull      git pull the secrets repo first
#   syncSecrets.bat -Remove    delete the copies and restore the public files
#   syncSecrets.bat -Force     overwrite files that were edited in the copies
param(
    [switch]$Pull,
    [switch]$Remove,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$secrets = Join-Path $root 'MonolithSecrets'

# Keep in sync with publish.yml and .gitignore.
$folders = [ordered]@{
    'Prototypes' = 'Resources\Prototypes\_Forge\MonolithSecrets'
    'Locale'     = 'Resources\Locale\ru-RU\monolith-secrets'
    'Textures'   = 'Resources\Textures\_Forge\MonolithSecrets'
    'Audio'      = 'Resources\Audio\_Forge\MonolithSecrets'
    'Maps'       = 'Resources\Maps\_Forge\MonolithSecrets'
}

# The secret prototype also declares Icarus, so the public one is removed to avoid a duplicate ID.
$publicDuplicate = 'Resources/Prototypes/_Forge/Outpost/CentralOutpost.yml'

# Copy-Item keeps the write time, so a newer or unknown file in a copy was made by hand (e.g. a saved map).
function Get-EditedCopies {
    foreach ($name in $folders.Keys) {
        $source = Join-Path $secrets "Resources\$name"
        $target = Join-Path $root $folders[$name]
        if (-not (Test-Path $target)) { continue }

        foreach ($file in Get-ChildItem $target -Recurse -File) {
            $original = Join-Path $source $file.FullName.Substring($target.Length + 1)
            if (-not (Test-Path $original)) {
                $file.FullName
            }
            elseif ($file.LastWriteTimeUtc -gt (Get-Item $original).LastWriteTimeUtc -and
                    (Get-FileHash $file.FullName).Hash -ne (Get-FileHash $original).Hash) {
                $file.FullName
            }
        }
    }
}

if (-not (Test-Path $secrets)) {
    if ($Remove) {
        Write-Host 'MonolithSecrets is missing, edited copies cannot be detected.'
    }
    else {
        git clone https://github.com/Forge-Station/MonolithSecrets.git $secrets
        if ($LASTEXITCODE -ne 0) { throw 'git clone of MonolithSecrets failed.' }
    }
}
elseif ($Pull) {
    git -C $secrets pull --ff-only
    if ($LASTEXITCODE -ne 0) { throw 'git pull in MonolithSecrets failed.' }
}

if (-not $Force) {
    $edited = @(Get-EditedCopies)
    if ($edited.Count -gt 0) {
        Write-Host 'These files were changed inside the copies and would be lost:'
        $edited | ForEach-Object { Write-Host "  $_" }
        Write-Host 'Move them into MonolithSecrets\Resources, or run again with -Force to discard them.'
        exit 1
    }
}

foreach ($name in $folders.Keys) {
    $source = Join-Path $secrets "Resources\$name"
    $target = Join-Path $root $folders[$name]

    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    if ($Remove -or -not (Test-Path $source)) { continue }

    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    Copy-Item $source $target -Recurse
    Write-Host "$name -> $($folders[$name])"
}

$duplicatePath = Join-Path $root $publicDuplicate
if ($Remove) {
    if (-not (Test-Path $duplicatePath)) {
        git -C $root checkout -- $publicDuplicate
        if ($LASTEXITCODE -ne 0) { throw "Could not restore $publicDuplicate." }
    }
    Write-Host 'Secrets removed, public files restored.'
}
else {
    if (Test-Path $duplicatePath) {
        if (-not $Force -and (git -C $root status --porcelain -- $publicDuplicate)) {
            throw "$publicDuplicate has local changes. Commit them or run with -Force."
        }
        Remove-Item $duplicatePath
    }
    Write-Host ''
    Write-Host "Done. $publicDuplicate is now deleted locally: do NOT commit that."
    Write-Host 'Run "syncSecrets.bat -Remove" before committing.'
}
