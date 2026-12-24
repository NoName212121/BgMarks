param(
    [string]$HsDir = "F:\Game\Hearthstone",
    [string]$Out = ""
)

$ErrorActionPreference = "Stop"

$managed = Join-Path $HsDir "Hearthstone_Data\Managed"
$dll = Join-Path $managed "Assembly-CSharp.dll"

if (-not (Test-Path $dll)) {
    throw "Не найден $dll. Укажи папку игры: .\decompile.ps1 -HsDir 'F:\Game\Hearthstone'"
}

if (-not (Get-Command ilspycmd -ErrorAction SilentlyContinue)) {
    throw "ilspycmd не установлен. Выполни: dotnet tool install -g ilspycmd"
}

if (-not $Out) {
    $Out = Join-Path $PSScriptRoot "..\..\research\Assembly-CSharp"
}

New-Item -ItemType Directory -Force -Path $Out | Out-Null

ilspycmd -p -lv CSharp5 -r $managed -o $Out $dll

Write-Host "Готово: $Out"
