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

# .txt vai com BOM: o Notepad do Windows so reconhece UTF-8 com seguranca assim.
# .md fica sem BOM (o git e o GitHub preferem assim).
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
[System.IO.File]::WriteAllText((Join-Path $staging 'LEIA-ME.txt'), $readme, $utf8Bom)

# Documentos legais: precisam estar ao lado do executavel, com nome em ASCII
# para nao depender da pagina de codigo do Windows no Explorer.
$legal = @(
    @{ Source = 'LICENSE.md'; Target = 'LICENCA.txt'; Bom = $true },
    @{ Source = 'EULA.md'; Target = 'EULA.txt'; Bom = $true },
    @{ Source = 'Docs\THIRD-PARTY-NOTICES.md'; Target = 'AVISOS-TERCEIROS.md'; Bom = $false },
    @{ Source = 'CREDITS.md'; Target = 'CREDITOS.md'; Bom = $false }
)

foreach ($item in $legal) {
    $source = Join-Path $Project $item.Source
    if (-not (Test-Path $source)) { throw "Documento legal ausente: $source" }

    $target = Join-Path $staging $item.Target

    if ($item.Bom) {
        $text = Get-Content $source -Raw -Encoding UTF8
        [System.IO.File]::WriteAllText($target, $text, $utf8Bom)
    }
    else {
        Copy-Item $source $target -Force
    }

    Write-Host "  $($item.Target)" -ForegroundColor DarkGray
}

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

# ZipFile.CreateFromDirectory do .NET Framework grava '\' nos nomes das
# entradas, o que viola a especificacao (exige '/'). O Explorer do Windows
# tolera, mas unzip no Linux/macOS cria um arquivo unico com barras no nome.
# Aqui as entradas sao criadas uma a uma com caminho normalizado.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-DistributionZip {
    param(
        [string]$SourceDir,
        [string]$Destination,
        [string]$RootName
    )

    $sourceRoot = (Resolve-Path $SourceDir).Path.TrimEnd('\')
    $files = Get-ChildItem $sourceRoot -Recurse -File -Force

    $stream = [System.IO.File]::Open($Destination, [System.IO.FileMode]::Create)
    try {
        $archive = New-Object System.IO.Compression.ZipArchive(
            $stream, [System.IO.Compression.ZipArchiveMode]::Create, $true)

        try {
            foreach ($file in $files) {
                $relative = $file.FullName.Substring($sourceRoot.Length).TrimStart('\')
                $entryName = $relative -replace '\\', '/'
                if ($RootName) { $entryName = "$RootName/$entryName" }

                $entry = $archive.CreateEntry(
                    $entryName, [System.IO.Compression.CompressionLevel]::Optimal)

                # Timestamp fixo: o mesmo conteudo gera o mesmo zip (build reproduzivel).
                $entry.LastWriteTime = [DateTimeOffset]::new(2026, 1, 1, 0, 0, 0, [TimeSpan]::Zero)

                $entryStream = $entry.Open()
                try {
                    $source = [System.IO.File]::OpenRead($file.FullName)
                    try { $source.CopyTo($entryStream) }
                    finally { $source.Dispose() }
                }
                finally { $entryStream.Dispose() }
            }
        }
        finally { $archive.Dispose() }
    }
    finally { $stream.Dispose() }
}

New-DistributionZip -SourceDir $staging -Destination $zip -RootName ''

$zipItem = Get-Item $zip
$sizeMb = [math]::Round($zipItem.Length / 1MB, 1)

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
$shaFile = "$zip.sha256"
[System.IO.File]::WriteAllText($shaFile, "$hash  $($zipItem.Name)`n", (New-Object System.Text.UTF8Encoding($false)))

# ------------------------------------------------------- verificacao final
# Falha o empacotamento se algo obrigatorio ficou de fora ou sobrou lixo.
# Assim o Docs\RELEASE-CHECKLIST.md nao depende de inspecao manual do zip.
$required = @(
    'WastelandDominion.exe',
    'UnityPlayer.dll',
    'WastelandDominion_Data/globalgamemanagers',
    'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll',
    'LEIA-ME.txt',
    'LICENCA.txt',
    'EULA.txt',
    'AVISOS-TERCEIROS.md',
    'CREDITOS.md'
)

$forbidden = @('*_DoNotShip*', '*.pdb', 'Library/*', 'Logs/*', 'obj/*', '*.cs')

$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
try {
    $names = $archive.Entries | ForEach-Object { $_.FullName }

    foreach ($entry in $required) {
        if ($names -notcontains $entry) {
            throw "Pacote incompleto: falta '$entry'"
        }
    }

    foreach ($pattern in $forbidden) {
        $found = $names | Where-Object { $_ -like $pattern }
        if ($found) { throw "Pacote contem '$($found[0])' (padrao proibido: $pattern)" }
    }

    $count = $archive.Entries.Count
}
finally {
    $archive.Dispose()
}

Remove-Item $staging -Recurse -Force
Remove-Item (Join-Path $Project 'Builds\_package') -Recurse -Force -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "PACOTE OK -> $zip ($sizeMb MB, $count arquivos)" -ForegroundColor Green
Write-Host "sha256     -> $hash" -ForegroundColor Gray
Write-Host "conteudo   -> $($required.Count) obrigatorios presentes, 0 proibidos" -ForegroundColor Gray
Write-Host ""
Write-Host "Para validar: extraia em uma pasta limpa e rode" -ForegroundColor Gray
Write-Host "  WastelandDominion.exe -smoke" -ForegroundColor Gray
