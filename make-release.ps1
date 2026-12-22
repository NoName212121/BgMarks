# Релизный архив для лаунчера (и для ручной установки).
#
# Внутри только мод, без каркаса BepInEx:
#   BepInEx/plugins/BgMarks/BgMarks.dll
# Лаунчер сам найдёт BepInEx/plugins в zip и возьмёт содержимое.
#
# Имя файла содержит win64 — по контракту лаунчера такие ассеты приоритетнее.

param(
    [string]$HsDir,
    [string]$Version = '0.4.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

& (Join-Path $PSScriptRoot 'build.ps1') -HsDir $HsDir
if ($LASTEXITCODE -ne 0) { throw "Сборка не удалась" }

$dll = Join-Path $root 'build\BgMarks.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw "Нет $dll" }

$stage = Join-Path $root 'build\release'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
$pluginDir = Join-Path $stage 'BepInEx\plugins\BgMarks'
New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null

Copy-Item -LiteralPath $dll -Destination (Join-Path $pluginDir 'BgMarks.dll')

$readme = Join-Path $root 'README.md'
if (Test-Path -LiteralPath $readme) {
    Copy-Item -LiteralPath $readme -Destination (Join-Path $pluginDir 'README.md')
}

$dist = Join-Path $root 'dist'
if (-not (Test-Path -LiteralPath $dist)) { New-Item -ItemType Directory -Path $dist | Out-Null }

$zip = Join-Path $dist ("BgMarks-{0}-win64.zip" -f $Version)
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)

Write-Host ""
Write-Host "  Архив: $zip"
Write-Host "  Кинь его в mods_inbox лаунчера и нажми «Импорт из inbox»."
Write-Host ""
