param(
    [string]$Log = "D:\Game\Hearthstone\BepInEx\LogOutput.log",
    [string]$Filter = "BG Marks"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $Log)) {
    throw "Нет лога: $Log. Запусти игру с модом хотя бы один раз."
}

Write-Host "Читаю $Log (фильтр: '$Filter'). Ctrl+C — выход." -ForegroundColor Cyan
Get-Content -Wait $Log | Select-String $Filter
