# Сборка BG Marks.
#
# Ссылки на клиент берутся из установленной игры, поэтому в репозитории их нет и
# Assembly-CSharp не нужен вовсе: мод общается с игрой через отражение и компилируется
# только против BepInEx и UnityEngine.
#
# Запуск:  powershell -ExecutionPolicy Bypass -File tools\build.ps1
#          powershell ... -File tools\build.ps1 -HsDir "F:\Game\Hearthstone" -Install

param(
    [string]$HsDir,
    [switch]$Install
)

$ErrorActionPreference = 'Stop'

function Write-Step($text) { Write-Host "  $text" }

function Find-Hearthstone {
    $keys = @(
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone',
        'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Hearthstone'
    )
    foreach ($key in $keys) {
        try {
            $value = (Get-ItemProperty -LiteralPath $key -ErrorAction Stop).InstallLocation
            if ($value -and (Test-Path -LiteralPath (Join-Path $value 'Hearthstone.exe'))) { return $value }
        } catch { }
    }

    $drives = [System.IO.DriveInfo]::GetDrives() | Where-Object { $_.DriveType -eq 'Fixed' }
    $suffixes = @(
        'Game\Hearthstone', 'Games\Hearthstone', 'Hearthstone',
        'Battle.net\Hearthstone', 'Blizzard\Hearthstone',
        'Program Files (x86)\Hearthstone', 'Program Files\Hearthstone'
    )
    foreach ($drive in $drives) {
        foreach ($suffix in $suffixes) {
            $path = [System.IO.Path]::Combine($drive.Name, $suffix)
            if (Test-Path -LiteralPath (Join-Path $path 'Hearthstone.exe')) { return $path }
        }
    }
    return $null
}

$root = Split-Path -Parent $PSScriptRoot
if (-not $HsDir) { $HsDir = Find-Hearthstone }
if (-not $HsDir) {
    throw "Не нашёл Hearthstone. Запусти так: Build.bat -HsDir `"D:\путь\до\Hearthstone`""
}
if (-not (Test-Path -LiteralPath (Join-Path $HsDir 'Hearthstone.exe'))) {
    throw "В папке '$HsDir' нет Hearthstone.exe"
}

Write-Host ""
Write-Host "  BG Marks — сборка"
Write-Host "  Игра: $HsDir"
Write-Host ""

$managed = Join-Path $HsDir 'Hearthstone_Data\Managed'
$core = Join-Path $HsDir 'BepInEx\core'

if (-not (Test-Path -LiteralPath (Join-Path $core 'BepInEx.dll'))) {
    throw "В игре нет BepInEx ($core\BepInEx.dll). Поставь BepInEx 5 x64 (или мод HsTweaks, он его приносит)."
}

$lib = Join-Path $root 'lib'
if (Test-Path -LiteralPath $lib) { Remove-Item -LiteralPath $lib -Recurse -Force }
New-Item -ItemType Directory -Path $lib | Out-Null

Write-Step "Ссылки: BepInEx"
Copy-Item -LiteralPath (Join-Path $core 'BepInEx.dll') -Destination $lib

$modules = @(
    'UnityEngine.dll',
    'UnityEngine.CoreModule.dll',
    'UnityEngine.IMGUIModule.dll',
    'UnityEngine.PhysicsModule.dll',
    'UnityEngine.InputLegacyModule.dll'
)
foreach ($module in $modules) {
    $source = Join-Path $managed $module
    if (Test-Path -LiteralPath $source) {
        Copy-Item -LiteralPath $source -Destination $lib
        Write-Step "Ссылки: $module"
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $lib 'UnityEngine.CoreModule.dll')) -and
    -not (Test-Path -LiteralPath (Join-Path $lib 'UnityEngine.dll'))) {
    throw "Не нашёл UnityEngine в $managed — проверь папку игры."
}

# Компилятор, который есть на любой Windows с .NET Framework: ничего ставить не нужно.
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Не нашёл csc.exe из .NET Framework 4. Поставь .NET Framework 4.8 (он есть в любой Windows 10/11)."
}

$outDir = Join-Path $root 'build'
if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$outDll = Join-Path $outDir 'BgMarks.dll'

$references = @()
Get-ChildItem -LiteralPath $lib -Filter *.dll | ForEach-Object {
    $references += ('/reference:"' + $_.FullName + '"')
}
$references += '/reference:System.dll'
$references += '/reference:System.Core.dll'

$sources = Get-ChildItem -LiteralPath $root -Filter *.cs | ForEach-Object { '"' + $_.FullName + '"' }

Write-Step "Компиляция"
$arguments = @(
    '/nologo', '/target:library', '/platform:anycpu', '/optimize+',
    '/langversion:5', '/codepage:65001', '/debug-',
    ('/out:"' + $outDll + '"')
) + $references + $sources

& $csc $arguments
if ($LASTEXITCODE -ne 0) { throw "Компилятор вернул ошибку $LASTEXITCODE — текст выше." }

Write-Host ""
Write-Host "  Готово: $outDll"

if ($Install) {
    $target = Join-Path $HsDir 'BepInEx\plugins\BgMarks'
    if (-not (Test-Path -LiteralPath $target)) { New-Item -ItemType Directory -Path $target | Out-Null }
    Copy-Item -LiteralPath $outDll -Destination (Join-Path $target 'BgMarks.dll') -Force
    Write-Host "  Установлено: $target\BgMarks.dll"
    Write-Host "  Запускай игру. Настройки — в лаунчере (⚙) или в BepInEx\config\com.egor.bgmarks.cfg"
} else {
    Write-Host "  Скопируй его в <Игра>\BepInEx\plugins\BgMarks\BgMarks.dll"
    Write-Host "  Или запусти сборку с -Install, и она положит сама."
}
Write-Host ""
