param([switch]$KeepFiles)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Bu yardımcı Windows gerektirir.' }
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path.TrimEnd('\')
$demoRoot = Join-Path $repo '.localdemo'
$tempDemoRoot = Join-Path $env:TEMP 'core-portal-localdemo'
$settingsPath = Join-Path $demoRoot 'current.json'
if (!(Test-Path $settingsPath)) { Write-Output 'Açık demo oturumu bulunamadı.'; return }
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$app = Get-Process -Id ([int]$settings.AppPid) -ErrorAction SilentlyContinue
if ($app) {
    $processInfo = Get-CimInstance Win32_Process -Filter "ProcessId=$($app.Id)"
    if ($app.Path -ne $settings.DotnetPath -or $app.StartTime.ToUniversalTime().Ticks -ne [long]$settings.AppStartedTicks -or !$processInfo.CommandLine.Contains($settings.AppDll)) {
        throw 'Süreç kimliği demo uygulamasıyla eşleşmiyor; işlem durdurulmadı.'
    }
    Stop-Process -Id $app.Id -Force
    $app.WaitForExit()
}
if ($settings.PgData -and (Test-Path $settings.PgData)) {
    $pgData = (Resolve-Path $settings.PgData).Path
    $pgCtl = Join-Path $settings.PostgresBin 'pg_ctl.exe'
    & $pgCtl -D $pgData status 2>$null | Out-Null
    if ($LASTEXITCODE -eq 0) {
        & $pgCtl -D $pgData -m fast -w stop 2>$null | Out-Null
    }
}
if ($settings.PgPid) {
    $pgProc = Get-Process -Id ([int]$settings.PgPid) -ErrorAction SilentlyContinue
    if ($pgProc -and $pgProc.ProcessName -eq 'postgres') {
        Stop-Process -Id $pgProc.Id -Force -ErrorAction SilentlyContinue
    }
}
Start-Sleep -Milliseconds 300
if ($settings.RunPath -and (Test-Path $settings.RunPath)) {
    $runPath = (Resolve-Path $settings.RunPath).Path
    $allowed1 = $demoRoot + '\run-'
    $allowed2 = $tempDemoRoot + '\run-'
    if (!$runPath.StartsWith($allowed1, [StringComparison]::OrdinalIgnoreCase) -and !$runPath.StartsWith($allowed2, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Demo çalışma klasörü beklenen konumda değil.'
    }
    if ($KeepFiles) {
        Copy-Item -LiteralPath $settingsPath -Destination (Join-Path $runPath 'demo-settings.json')
        Write-Output "Demo kapatıldı; dosyalar korundu: $runPath"
    } else {
        Remove-Item -LiteralPath $runPath -Recurse -Force -ErrorAction SilentlyContinue
        Write-Output 'Demo kapatıldı; örnek veritabanı, giriş bilgileri ve dosyaları temizlendi.'
    }
} else {
    Write-Output 'Demo kayıtları temizlendi (eski çalışma klasörü mevcut değildi).'
}
Remove-Item -LiteralPath $settingsPath -Force
