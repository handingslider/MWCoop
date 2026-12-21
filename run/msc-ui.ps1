param([Parameter(Mandatory)][ValidateSet('Install','Restore')][string]$Action)
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'MWCoop'
$build = Join-Path $PSScriptRoot '..\build'
$mod = Join-Path $root 'MSC\MWCoop'
$backup = Join-Path $root 'msc-ui-backups'
$targets = @((Join-Path $root 'MWCoop.exe'), (Join-Path $mod 'MWCoop.dll'))
if (Get-Process -Name 'mysummercar','mywintercar' -ErrorAction SilentlyContinue) {
    throw 'Close the game first.'
}
if (Select-String -LiteralPath (Join-Path $root 'mwcoop-lanceur.ini') -Pattern '^\s*DansLeJeu\s*=\s*1' -Quiet) {
    throw 'This installer supports the separate AppData installation only.'
}
function Get-ModVersion([string]$Path) {
    $asm = [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($Path))
    $asm.GetType('MWCoop.Version').GetField('Text').GetRawConstantValue()
}
$version = (Get-Content -Raw -LiteralPath (Join-Path $mod 'version.txt')).Trim()
$source = $build
if ($Action -eq 'Restore') {
    $last = Get-ChildItem -LiteralPath $backup -Directory | Where-Object {
        Test-Path -LiteralPath (Join-Path $_.FullName 'installed.json')
    } | Sort-Object Name -Descending | Select-Object -First 1
    if (!$last) { throw 'No active backup found.' }
    $source = $last.FullName
    $manifest = Join-Path $source 'installed.json'
    $expected = Get-Content -Raw -LiteralPath $manifest | ConvertFrom-Json
    foreach ($target in $targets) {
        if ((Get-FileHash -LiteralPath $target).Hash -ne $expected.(Split-Path $target -Leaf)) {
            throw "File changed after installation. Check your backup in $source"
        }
    }
}
$dll = Join-Path $source 'MWCoop.dll'
$exe = Join-Path $source 'MWCoop.exe'
if ((Get-ModVersion $dll) -ne $version) {
    throw "Mod versions differ. Installed MSC version is $version."
}
if ((Get-Item -LiteralPath $exe).VersionInfo.FileVersion -ne (Get-Item -LiteralPath $targets[0]).VersionInfo.FileVersion) {
    throw 'Launcher versions differ. No files changed.'
}
$snapshot = Join-Path $backup (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$sameLauncher = (Get-FileHash $targets[0]).Hash -eq (Get-FileHash $exe).Hash
if (!$sameLauncher -and (Get-Process -Name 'MWCoop' -ErrorAction SilentlyContinue)) {
    throw 'Close MWCoop before updating the launcher.'
}
if ($Action -eq 'Install' -and $sameLauncher -and
    (Get-FileHash $targets[1]).Hash -eq (Get-FileHash $dll).Hash) {
    Write-Host 'MSC menu already installed.'
    exit 0
}
New-Item -ItemType Directory -Path $snapshot -Force | Out-Null
foreach ($target in $targets) { Copy-Item -LiteralPath $target -Destination $snapshot }
$changed = @()
try {
    $hashes = @{}
    foreach ($target in $targets) {
        $name = Split-Path $target -Leaf
        $file = Join-Path $source $name
        $hashes[$name] = (Get-FileHash -LiteralPath $file).Hash
        if ($target -eq $targets[0] -and $sameLauncher) { continue }
        $changed += $target
        Copy-Item -LiteralPath $file -Destination $target -Force
        if ((Get-FileHash -LiteralPath $target).Hash -ne $hashes[$name]) { throw "Copy failed for $name" }
    }
    if ($Action -eq 'Install') {
        $hashes | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $snapshot 'installed.json')
    } else {
        Rename-Item -LiteralPath $manifest -NewName 'restored.json'
    }
} catch {
    foreach ($target in $changed) {
        Copy-Item -LiteralPath (Join-Path $snapshot (Split-Path $target -Leaf)) -Destination $target -Force
    }
    throw
}
Write-Host "$Action OK. Backup saved in $snapshot"
Write-Host 'Start MWCoop and select MSC.'
