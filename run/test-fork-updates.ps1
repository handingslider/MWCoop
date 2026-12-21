# Exercise the launcher's release selector without installing or downloading anything.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$exe = Join-Path $root 'build\MWCoop.exe'
$dir = Join-Path $root 'build\test-fork'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
function Test-Feed([string]$name, [string]$json, [string[]]$expected) {
    $feed = Join-Path $dir "$name.json"
    $log = Join-Path $dir "$name.log"
    Set-Content -LiteralPath $feed -Value $json -Encoding Ascii
    $p = Start-Process -FilePath $exe -ArgumentList "/testmaj `"$feed`" `"$log`" 1.15.129 /msc" -WindowStyle Hidden -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "Release selector failed ($name)" }
    $result = Get-Content -LiteralPath $log -Raw
    if ($result -match 'upstream-owner|MWCoop-other') { throw "Foreign asset selected ($name)" }
    foreach ($line in $expected) {
        if (!$result.Contains($line)) { throw "Missing '$line' in $name`n$result" }
    }
}
$fork = 'https://github.com/handingslider/MWCoop/releases/download'
$other = 'https://github.com/upstream-owner/MWCoop/releases/download'
$foreign = @(
    [ordered]@{tag_name='msc-9.0.0'; assets=@(@{browser_download_url="$other/msc-9.0.0/mod.msc"})}
    [ordered]@{tag_name='lanceur-9.0.0'; assets=@(@{browser_download_url="$other/lanceur-9.0.0/app.lanceur"})}
    [ordered]@{tag_name='msc-8.0.0'; assets=@(@{browser_download_url="https://github.com/handingslider/MWCoop-other/releases/download/msc-8.0.0/mod.msc"})}
)
$local = @(
    [ordered]@{tag_name='msc-1.15.130'; assets=@(@{browser_download_url="$fork/msc-1.15.130/mod.msc"})}
    [ordered]@{tag_name='lanceur-1.16.39'; assets=@(@{browser_download_url="$fork/lanceur-1.16.39/app.lanceur"})}
)
$none = @('choisie :  rien','lanceur : aucun')
Test-Feed empty '[]' $none
Test-Feed foreign ($foreign | ConvertTo-Json -Depth 5 -Compress) $none
Test-Feed mixed (($foreign + $local) | ConvertTo-Json -Depth 5 -Compress) @(
    'choisie : 1.15.130 a installer', "lanceur : 1.16.39 $fork/lanceur-1.16.39/app.lanceur"
)
Write-Host 'Fork release selection OK'
