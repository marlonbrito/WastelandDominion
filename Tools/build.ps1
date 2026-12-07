# Wasteland Dominion - verificacao e build do projeto local
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Smoke -Shot Builds\smoke.png
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -SkipBuild -SkipSetup
#
# Etapas (pulaveis):
#   1. ProjectSetup.Configure   - ambiente URP, player settings, shaders
#   2. SelfTest.Run             - dados, mapa e economia (editor, batchmode)
#   3. BuildWin64.Build         - executavel em Builds\Win64
#   4. -Smoke                   - autoteste dentro do executavel (exit 0 = ok)
param(
    [string]$Unity = 'D:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe',
    [string]$Project = '',
    [string]$LogDir = '',
    [string]$Shot = '',
    [switch]$SkipSetup,
    [switch]$SkipTest,
    [switch]$SkipBuild,
    [switch]$Smoke
)

$ErrorActionPreference = 'Stop'

if (-not $Project) { $Project = Split-Path -Parent $PSScriptRoot }
if (-not $LogDir) { $LogDir = Join-Path $Project 'Logs' }

if (-not (Test-Path $Unity)) { throw "Unity nao encontrado em $Unity" }
if (-not (Test-Path (Join-Path $Project 'ProjectSettings\ProjectVersion.txt'))) {
    throw "Projeto Unity nao encontrado em $Project"
}

New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

function Invoke-Unity {
    param([string]$Name, [string[]]$UnityArgs)

    $log = Join-Path $LogDir "$Name.log"
    $stdout = Join-Path $LogDir "$Name.out.txt"
    $stderr = Join-Path $LogDir "$Name.err.txt"

    Write-Host ""
    Write-Host "=== $Name ===" -ForegroundColor Cyan

    # Start-Process -Wait e obrigatorio: chamar Unity.exe direto retorna antes do fim.
    $process = Start-Process -FilePath $Unity -ArgumentList ($UnityArgs + @('-logFile', $log)) `
        -Wait -PassThru -NoNewWindow `
        -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    $code = $process.ExitCode

    Write-Host "exit=$code" -ForegroundColor Gray

    if ($code -ne 0) {
        Write-Host "--- ultimas linhas do log ---" -ForegroundColor Yellow
        if (Test-Path $log) { Get-Content $log -Tail 45 | ForEach-Object { Write-Host $_ } }
        throw "Etapa '$Name' falhou (exit $code). Log: $log"
    }
}

if (-not $SkipSetup) {
    Invoke-Unity '02_setup' @(
        '-batchmode', '-quit', '-nographics', '-projectPath', $Project,
        '-executeMethod', 'WastelandDominion.EditorTools.ProjectSetup.Configure'
    )
}

if (-not $SkipTest) {
    Invoke-Unity '03_test' @(
        '-batchmode', '-nographics', '-projectPath', $Project,
        '-executeMethod', 'WastelandDominion.EditorTools.SelfTest.Run'
    )
}

if (-not $SkipBuild) {
    Invoke-Unity '04_build' @(
        '-batchmode', '-nographics', '-projectPath', $Project, '-buildTarget', 'Win64',
        '-executeMethod', 'WastelandDominion.EditorTools.BuildWin64.Build'
    )

    $exe = Join-Path $Project 'Builds\Win64\WastelandDominion.exe'
    if (-not (Test-Path $exe)) { throw "Build terminou sem gerar $exe" }
    $size = [math]::Round((Get-Item $exe).Length / 1MB, 1)
    Write-Host ""
    Write-Host "BUILD OK -> $exe ($size MB)" -ForegroundColor Green
}

if ($Smoke) {
    $exe = Join-Path $Project 'Builds\Win64\WastelandDominion.exe'
    if (-not (Test-Path $exe)) { throw "Executavel ausente para o smoke test: $exe" }

    $shotPath = ''
    if ($Shot) {
        $shotPath = [System.IO.Path]::GetFullPath((Join-Path $Project $Shot))
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $shotPath) | Out-Null
        if (Test-Path $shotPath) { Remove-Item $shotPath -Force }
    }

    $smokeLog = Join-Path $LogDir '05_smoke_player.log'
    if (Test-Path $smokeLog) { Remove-Item $smokeLog -Force }

    $playerArgs = @('-smoke')
    if ($shotPath) { $playerArgs += @('-shot', $shotPath) }
    $playerArgs += @('-screen-fullscreen', '0', '-screen-width', '1280',
        '-screen-height', '720', '-logFile', $smokeLog)

    Write-Host ""
    Write-Host "=== 05_smoke_player ===" -ForegroundColor Cyan
    $player = Start-Process -FilePath $exe -ArgumentList $playerArgs -Wait -PassThru
    Write-Host "exit=$($player.ExitCode)" -ForegroundColor Gray

    if (Test-Path $smokeLog) {
        Select-String -Path $smokeLog -Pattern 'PASS|FAIL|RESULTADO' | ForEach-Object { Write-Host $_.Line }
    }
    if ($player.ExitCode -ne 0) { throw "Smoke test falhou (exit $($player.ExitCode)). Log: $smokeLog" }
}

Write-Host ""
Write-Host "Concluido." -ForegroundColor Green
