# Wasteland Dominion - empacotamento para distribuicao (Windows x64)
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File Tools\package.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\package.ps1 -Version 0.2.0
#
# Pega Builds\Win64 (saida do build.ps1), remove o que nao deve ser
# distribuido, injeta a versao no LEIA-ME e gera:
#   Builds\WastelandDominion-Prototype-<versao>-win64.zip
#   Builds\WastelandDominion-Prototype-<versao>-win64.zip.sha256
#
# A versao padrao vem de ProjectSettings\ProjectVersion.txt? Nao: o numero do
# PROTOTIPO e independente da versao do editor. Ele e lido de
# Assets\_Project\Editor\ProjectSetup.cs (bundleVersion), que e a fonte unica.
param(
    [string]$Version = '',
    [string]$Project = ''
)

$ErrorActionPreference = 'Stop'

if (-not $Project) { $Project = Split-Path -Parent $PSScriptRoot }

$buildDir = Join-Path $Project 'Builds\Win64'
$exe = Join-Path $buildDir 'WastelandDominion.exe'

if (-not (Test-Path $exe)) {
    throw "Build ausente: $exe. Rode Tools\build.ps1 antes de empacotar."
}

# Versao: argumento > bundleVersion do ProjectSetup.cs
if (-not $Version) {
    $setup = Join-Path $Project 'Assets\_Project\Editor\ProjectSetup.cs'
    if (-not (Test-Path $setup)) { throw "ProjectSetup.cs nao encontrado em $setup" }

    $match = Select-String -Path $setup -Pattern 'bundleVersion\s*=\s*"([^"]+)"' | Select-Object -First 1
    if (-not $match) { throw "Nao consegui ler bundleVersion de $setup" }

    $Version = $match.Matches[0].Groups[1].Value
}

$label = "Prototype-$Version"
$zip = Join-Path $Project "Builds\WastelandDominion-$label-win64.zip"
$staging = Join-Path $Project "Builds\_package\$label"

Write-Host ""
Write-Host "=== empacotando $Version ===" -ForegroundColor Cyan

# ---------------------------------------------------------------- staging
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Force -Path $staging | Out-Null

# Copia o build inteiro, menos o que a Unity marca como "nao distribuir"
# (debug da Burst) e o que so serve para depurar.
$exclude = @('Wasteland Dominion_BurstDebugInformation_DoNotShip')
Get-ChildItem $buildDir -Force | Where-Object { $exclude -notcontains $_.Name } | ForEach-Object {
    Copy-Item $_.FullName -Destination $staging -Recurse -Force
}

# Arquivos que acompanham o build (o build.ps1 tambem os copia, mas o pacote
# e a fonte da verdade do que o jogador recebe).
$readmeTemplate = Join-Path $Project 'Docs\release\LEIA-ME.txt'
if (-not (Test-Path $readmeTemplate)) { throw "Template do LEIA-ME ausente: $readmeTemplate" }

$readme = Get-Content $readmeTemplate -Raw -Encoding UTF8
$readme = $readme -replace '\{VERSION\}', $Version
[System.IO.File]::WriteAllText((Join-Path $staging 'LEIA-ME.txt'), $readme, (New-Object System.Text.UTF8Encoding($false)))

Copy-Item (Join-Path $Project 'LICENSE.md') (Join-Path $staging 'LICENCA.txt') -Force
Copy-Item (Join-Path $Project 'CREDITS.md') (Join-Path $staging 'CREDITOS.md') -Force

$notes = Join-Path $Project 'BUILD_NOTES.md'
if (Test-Path $notes) { Copy-Item $notes (Join-Path $staging 'BUILD_NOTES.md') -Force }

$shotDir = Join-Path $Project 'Docs\screenshots'
if (Test-Path $shotDir) {
    Get-ChildItem $shotDir -Filter *.png | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $staging $_.Name) -Force
    }
}

# ------------------------------------------------------------------- zip
if (Test-Path $zip) { Remove-Item $zip -Force }

# Compress-Archive so aceita .zip; o conteudo da pasta vira a raiz do arquivo.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$zipItem = Get-Item $zip
$sizeMb = [math]::Round($zipItem.Length / 1MB, 1)

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
$shaFile = "$zip.sha256"
[System.IO.File]::WriteAllText($shaFile, "$hash  $($zipItem.Name)`n", (New-Object System.Text.UTF8Encoding($false)))

Remove-Item $staging -Recurse -Force
Remove-Item (Join-Path $Project 'Builds\_package') -Recurse -Force -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "PACOTE OK -> $zip ($sizeMb MB)" -ForegroundColor Green
Write-Host "sha256     -> $hash" -ForegroundColor Gray
Write-Host ""
Write-Host "Para validar: extraia em uma pasta limpa e rode" -ForegroundColor Gray
Write-Host "  WastelandDominion.exe -smoke" -ForegroundColor Gray
