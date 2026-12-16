param(
    [string]$BaseUrl = 'http://localhost:5201',
    [Parameter(Mandatory)] [string]$AdminEmail,
    [Parameter(Mandatory)] [string]$AdminPassword,
    [string]$ContentPath = (Join-Path $PSScriptRoot 'core-real-content.template.json'),
    [switch]$ConfirmRealContent
)
$ErrorActionPreference = 'Stop'
if (!$ConfirmRealContent) {
    throw 'Gerçek içerik yüklemeden önce scripts/core-real-content.template.json dosyasındaki bilgileri doğrulayın ve komutu -ConfirmRealContent anahtarıyla çalıştırın.'
}
$BaseUrl = $BaseUrl.TrimEnd('/')
$data = Get-Content -LiteralPath $ContentPath -Raw -Encoding UTF8 | ConvertFrom-Json

function Get-PortalPage($path, $session) {
    return Invoke-WebRequest "$BaseUrl$path" -WebSession $session -UseBasicParsing
}
function Post-PortalForm($path, $body, $session, $tokenPath = $path) {
    $page = Get-PortalPage $tokenPath $session
    $token = [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
    if (!$token) { throw "Antiforgery token bulunamadı: $tokenPath" }
    $body['__RequestVerificationToken'] = $token
    return Invoke-WebRequest "$BaseUrl$path" -WebSession $session -Method Post -ContentType 'application/x-www-form-urlencoded' -Body $body -UseBasicParsing
}

$admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$null = Post-PortalForm '/Identity/Account/Login' @{
    'Input.Email' = $AdminEmail
    'Input.Password' = $AdminPassword
} $admin

$teamMap = @{}
foreach ($team in $data.teams) {
    $page = Post-PortalForm '/admin/teams/create' @{
        Name = $team.name
        Field = $team.field
        FoundedYear = [string]$team.foundedYear
        Description = $team.description
    } $admin
    $row = [regex]::Matches($page.Content, '(?s)<tr>.*?</tr>') | Where-Object { [System.Net.WebUtility]::HtmlDecode($_.Value).Contains($team.name) } | Select-Object -First 1
    $id = [regex]::Match($row.Value, '/admin/teams/(\d+)/edit').Groups[1].Value
    if (!$id) { throw "Takım oluşturulamadı: $($team.name)" }
    $teamMap[$team.name] = [int]$id
}

foreach ($project in $data.projects) {
    $teamId = $teamMap[$project.teamName]
    if (!$teamId) { throw "Proje için eşleşen takım bulunamadı: $($project.teamName)" }
    $payload = @{
        name = $project.name
        summary = $project.summary
        status = $project.status
        teamId = $teamId
        imageUrl = $project.imageUrl
        gitHubUrl = $project.gitHubUrl
    } | ConvertTo-Json
    $null = Invoke-RestMethod "$BaseUrl/api/projects" -Method Post -WebSession $admin -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($payload))
}

foreach ($evt in $data.events) {
    $payload = @{
        title = $evt.title
        description = $evt.description
        startsAt = $evt.startsAtUtc
        location = $evt.location
        capacity = [int]$evt.capacity
        posterUrl = $evt.posterUrl
    } | ConvertTo-Json
    $null = Invoke-RestMethod "$BaseUrl/api/events" -Method Post -WebSession $admin -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($payload))
}

foreach ($ann in $data.announcements) {
    $null = Post-PortalForm '/admin/announcements/create' @{
        Title = $ann.title
        Content = $ann.content
    } $admin
}

Write-Output "CORE içerikleri yüklendi: $($data.teams.Count) takım, $($data.projects.Count) proje, $($data.events.Count) etkinlik, $($data.announcements.Count) duyuru."
