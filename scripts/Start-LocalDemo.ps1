param(
    [string]$DotnetPath = '',
    [string]$PostgresBin = ''
)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Bu yardımcı Windows gerektirir.' }
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path.TrimEnd('\')
$demoRoot = Join-Path $repo '.localdemo'
$settingsPath = Join-Path $demoRoot 'current.json'
if (Test-Path $settingsPath) {
    $existing = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    $existingProc = Get-Process -Id ([int]$existing.AppPid) -ErrorAction SilentlyContinue
    $existingPgRunning = $false
    if ($existing.PgData -and (Test-Path $existing.PgData) -and $existing.PostgresBin) {
        & (Join-Path $existing.PostgresBin 'pg_ctl.exe') -D $existing.PgData status 2>$null | Out-Null
        $existingPgRunning = ($LASTEXITCODE -eq 0)
    }
    if ($existingProc -or $existingPgRunning) {
        throw 'Önce scripts/Stop-LocalDemo.ps1 ile önceki demo oturumunu kapatın.'
    }
    if ($existing.RunPath -and (Test-Path $existing.RunPath)) {
        Remove-Item -LiteralPath $existing.RunPath -Recurse -Force -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $settingsPath -Force
}
if (!$DotnetPath) {
    $sdk = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($sdk) { $DotnetPath = $sdk.Source }
    else { $DotnetPath = Join-Path $env:LOCALAPPDATA 'core-portal-dotnet\dotnet.exe' }
}
$dotnetExe = (Get-Command $DotnetPath -ErrorAction Stop).Source
if (!$PostgresBin) {
    $initCmd = Get-Command initdb.exe -ErrorAction SilentlyContinue
    if ($initCmd) {
        $PostgresBin = Split-Path $initCmd.Source
    } else {
        $foundInit = Get-ChildItem 'C:\Program Files\PostgreSQL\*\bin\initdb.exe' -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
        if ($foundInit) { $PostgresBin = $foundInit.DirectoryName }
        else { throw 'PostgreSQL bin klasörü bulunamadı; -PostgresBin parametresini verin.' }
    }
}
$pgBin = (Resolve-Path $PostgresBin).Path
foreach ($name in @('initdb.exe', 'postgres.exe', 'pg_isready.exe', 'pg_ctl.exe', 'createdb.exe')) {
    if (!(Test-Path (Join-Path $pgBin $name))) { throw "$name bulunamadı." }
}
function Demo-FreePort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    try { $listener.Start(); return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}
$pgPort = Demo-FreePort
$webPort = Demo-FreePort
while ($pgPort -eq $webPort) { $webPort = Demo-FreePort }
$url = "http://127.0.0.1:$webPort"
$tempBase = if ($repo -match '[^\x00-\x7F]') { Join-Path $env:TEMP 'core-portal-localdemo' } else { $demoRoot }
$runPath = Join-Path $tempBase ('run-' + [guid]::NewGuid().ToString('N'))
$pgData = Join-Path $runPath 'pgdata'
$appRoot = Join-Path $runPath 'app'
$appDll = Join-Path $appRoot 'CorePortal.Web.dll'
$adminPassword = 'Demo!' + [guid]::NewGuid().ToString('N')
$memberPassword = 'Student!' + [guid]::NewGuid().ToString('N')
$names = @('ConnectionStrings__DefaultConnection', 'BootstrapAdmin__Email', 'BootstrapAdmin__Password', 'ASPNETCORE_ENVIRONMENT', 'DOTNET_ENVIRONMENT', 'GitHub__Owner', 'Demo__Enabled')
$saved = @{}
foreach ($name in $names) { $saved[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
$app = $null
$pgProc = $null
$completed = $false
New-Item -ItemType Directory -Path $demoRoot -Force | Out-Null
New-Item -ItemType Directory -Path $runPath -Force | Out-Null
try {
    & $dotnetExe publish (Join-Path $repo 'src\CorePortal.Web\CorePortal.Web.csproj') --no-restore -c Release -o $appRoot -p:UseAppHost=false
    if ($LASTEXITCODE -ne 0) { throw 'Yayın çıktısı hazırlanamadı. Önce dotnet restore çalıştırın.' }
    & (Join-Path $pgBin 'initdb.exe') -D $pgData -U core_demo -A trust --encoding UTF8 --locale=C --no-sync | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Demo veritabanı kümesi oluşturulamadı.' }
    $pgProc = Start-Process -FilePath (Join-Path $pgBin 'postgres.exe') -ArgumentList @('-D', ('"' + $pgData + '"'), '-h', '127.0.0.1', '-p', "$pgPort") -WindowStyle Hidden -RedirectStandardOutput (Join-Path $runPath 'postgres.log') -RedirectStandardError (Join-Path $runPath 'postgres-error.log') -PassThru
    $pgReady = $false
    for ($i = 0; $i -lt 60; $i++) {
        if ($pgProc.HasExited) { throw 'Demo PostgreSQL başlatılamadı.' }
        & (Join-Path $pgBin 'pg_isready.exe') -h 127.0.0.1 -p $pgPort -U core_demo | Out-Null
        if ($LASTEXITCODE -eq 0) { $pgReady = $true; break }
        Start-Sleep -Milliseconds 150
    }
    if (!$pgReady) { throw 'Demo PostgreSQL hazır olmadı.' }
    & (Join-Path $pgBin 'createdb.exe') -h 127.0.0.1 -p $pgPort -U core_demo core_portal_demo
    if ($LASTEXITCODE -ne 0) { throw 'Demo veritabanı oluşturulamadı.' }
    $env:ConnectionStrings__DefaultConnection = "Host=127.0.0.1;Port=$pgPort;Database=core_portal_demo;Username=core_demo"
    $env:BootstrapAdmin__Email = 'demo-admin@example.test'
    $env:BootstrapAdmin__Password = $adminPassword
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:GitHub__Owner = ''
    $env:Demo__Enabled = 'true'
    $app = Start-Process -FilePath $dotnetExe -ArgumentList @(('"' + $appDll + '"'), '--urls', $url) -WorkingDirectory $appRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $runPath 'app.log') -RedirectStandardError (Join-Path $runPath 'app-error.log') -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(30)
    $ready = $false
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($app.HasExited) { throw 'Demo uygulaması başlangıçta kapandı.' }
        try {
            $reqParams = @{ Uri = $url; TimeoutSec = 2 }
            if ($PSVersionTable.PSVersion.Major -lt 6) { $reqParams['UseBasicParsing'] = $true } else { $reqParams['SkipHttpErrorCheck'] = $true }
            $response = Invoke-WebRequest @reqParams
            $ready = $response.StatusCode -eq 200
        } catch { }
        if ($ready) { break }
        Start-Sleep -Milliseconds 200
    }
    if (!$ready) { throw 'Demo uygulaması hazır olmadı.' }
    & (Join-Path $PSScriptRoot 'Initialize-DemoContent.ps1') -BaseUrl $url -AdminEmail 'demo-admin@example.test' -AdminPassword $adminPassword -MemberEmail 'demo-student@example.test' -MemberPassword $memberPassword
    @{
        Url = $url; RunPath = $runPath; PgData = $pgData; PostgresBin = $pgBin; PgPid = $pgProc.Id
        AppPid = $app.Id; AppStartedTicks = $app.StartTime.ToUniversalTime().Ticks; AppDll = $appDll; DotnetPath = $dotnetExe
        AdminEmail = 'demo-admin@example.test'; AdminPassword = $adminPassword
        MemberEmail = 'demo-student@example.test'; MemberPassword = $memberPassword
    } | ConvertTo-Json | Set-Content -LiteralPath $settingsPath -Encoding utf8
    $completed = $true
    Write-Output "Demo hazır: $url"
    Write-Output "Giriş bilgileri: $settingsPath"
    Write-Output 'Kapatma: ./scripts/Stop-LocalDemo.ps1'
}
catch {
    foreach ($name in @('app-error.log', 'app.log', 'postgres-error.log')) {
        $log = Join-Path $runPath $name
        if (Test-Path $log) { Get-Content -LiteralPath $log -Tail 10 | Write-Output }
    }
    throw
}
finally {
    foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $saved[$name], 'Process') }
    if (!$completed) {
        if ($app -and !$app.HasExited) { Stop-Process -Id $app.Id -Force; $app.WaitForExit() }
        if ($pgProc -and !$pgProc.HasExited) {
            & (Join-Path $pgBin 'pg_ctl.exe') -D $pgData -m fast -w stop 2>$null | Out-Null
            if (!$pgProc.HasExited) { Stop-Process -Id $pgProc.Id -Force; $pgProc.WaitForExit() }
        }
        Start-Sleep -Milliseconds 300
        if (Test-Path $runPath) {
            Remove-Item -LiteralPath $runPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
