param(
    [string]$BaseUrl = 'http://127.0.0.1:5088',
    [Parameter(Mandatory)] [string]$AdminEmail,
    [Parameter(Mandatory)] [string]$AdminPassword
)

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')

function Invoke-Http($uri, $session = $null, $method = 'Get', $body = $null, $contentType = $null, [switch]$AllowError) {
    $params = @{ Uri = $uri; Method = $method }
    if ($PSVersionTable.PSVersion.Major -lt 6) { $params['UseBasicParsing'] = $true }
    if ($null -ne $session) { $params['WebSession'] = $session }
    if ($null -ne $body) { $params['Body'] = $body }
    if ($null -ne $contentType) { $params['ContentType'] = $contentType }
    if ($AllowError -and $PSVersionTable.PSVersion.Major -ge 7) {
        $params['SkipHttpErrorCheck'] = $true
        return Invoke-WebRequest @params
    }
    try {
        return Invoke-WebRequest @params
    } catch {
        if ($AllowError -and $_.Exception.Response) {
            $resp = $_.Exception.Response
            $stream = $resp.GetResponseStream()
            $content = ''
            if ($stream) {
                $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::UTF8)
                $content = $reader.ReadToEnd()
                $reader.Close()
            }
            return [PSCustomObject]@{
                StatusCode = [int]$resp.StatusCode
                Content = $content
                RawContent = $content
            }
        }
        throw
    }
}

function Get-Token($page) {
    $match = [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (!$match.Success) { throw 'Antiforgery token bulunamadı.' }
    return $match.Groups[1].Value
}

function Post-Form($session, $path, $body, $tokenPath = $path) {
    $page = Invoke-Http "$BaseUrl$tokenPath" $session
    $body['__RequestVerificationToken'] = Get-Token $page
    return Invoke-Http "$BaseUrl$path" $session 'Post' $body 'application/x-www-form-urlencoded'
}

$admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$login = Post-Form $admin '/Identity/Account/Login' @{
    'Input.Email' = $AdminEmail; 'Input.Password' = $AdminPassword; 'Input.RememberMe' = 'false'
}
if ($login.StatusCode -ne 200) { throw 'Admin girişi başarısız.' }
$dashboard = Invoke-Http "$BaseUrl/admin" $admin
if (!([System.Net.WebUtility]::HtmlDecode($dashboard.Content).Contains('Yönetim'))) { throw 'Admin paneli açılmadı.' }

$suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)
$teamName = "Smoke Team $suffix"
$teamResult = Post-Form $admin '/admin/teams/create' @{
    Name = $teamName; Field = 'Robotics'; FoundedYear = '2026'; Description = 'Smoke test team.'
}
if (!$teamResult.Content.Contains($teamName)) { throw 'Takım oluşturulamadı.' }
$teamId = [regex]::Match($teamResult.Content, '/admin/teams/(\d+)/edit').Groups[1].Value
if (!$teamId) { throw 'Takım ID bulunamadı.' }

$projectName = "Smoke Project $suffix"
$projectResult = Post-Form $admin '/admin/projects/create' @{
    Name = $projectName; TeamId = $teamId; Summary = 'Smoke test project.'; Status = 'Active'
}
if (!$projectResult.Content.Contains($projectName)) { throw 'Proje oluşturulamadı.' }

$member = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$email = "smoke-$suffix@example.test"
$register = Post-Form $member '/Identity/Account/Register' @{
    'Input.Email' = $email; 'Input.Password' = 'SmokeTest!234'; 'Input.ConfirmPassword' = 'SmokeTest!234'; 'Input.FullName' = 'Smoke User'; 'Input.Department' = 'Engineering'
}
$registeredProfile = Invoke-Http "$BaseUrl/profile" $member
if (!$registeredProfile.Content.Contains($email)) { throw 'Üye kaydı veya profil oturumu başarısız.' }
$application = Post-Form $member "/teams/apply/$teamId" @{
    Motivation = 'I would like to help this team with its research projects.'; Skills = 'C sharp and PostgreSQL'
}
if (!([System.Net.WebUtility]::HtmlDecode($application.Content).Contains('başvurunuz alındı'))) {
    throw 'Takım başvurusu alınmadı.'
}

$projectsApi = Invoke-RestMethod "$BaseUrl/api/projects"
if (!($projectsApi | Where-Object { $_.name -eq $projectName })) { throw 'Proje API kaydı göstermedi.' }

$eventObj = @{
    title = "Smoke Event $suffix"
    description = 'Test event for registration capacity.'
    startsAt = [DateTime]::UtcNow.AddDays(2).ToString('o')
    location = 'Campus'
    capacity = 1
}
$eventJson = $eventObj | ConvertTo-Json
$anonymousWrite = Invoke-Http "$BaseUrl/api/events" $null 'Post' $eventJson 'application/json' -AllowError
if ($anonymousWrite.StatusCode -ne 401) { throw "Anonim API yazma koruması başarısız: $($anonymousWrite.StatusCode)" }
$memberWrite = Invoke-Http "$BaseUrl/api/events" $member 'Post' $eventJson 'application/json' -AllowError
if ($memberWrite.StatusCode -ne 403) { throw "Üye API yazma koruması başarısız: $($memberWrite.StatusCode)" }
$createdEvent = Invoke-RestMethod "$BaseUrl/api/events" -WebSession $admin -Method Post -ContentType 'application/json' -Body $eventJson
$eventId = $createdEvent.id
if (!$eventId) { throw 'Admin etkinlik API kaydı oluşturamadı.' }
$eventPage = Invoke-Http "$BaseUrl/events/details/$eventId" $member
$eventTokens = [regex]::Matches($eventPage.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
if ($eventTokens.Count -eq 0) { throw 'Etkinlik formunda antiforgery token yok.' }
$eventApplication = Invoke-Http "$BaseUrl/events/register/$eventId" $member 'Post' @{ __RequestVerificationToken = $eventTokens[$eventTokens.Count - 1].Groups[1].Value } 'application/x-www-form-urlencoded' -AllowError
if ($eventApplication.StatusCode -ne 200) { throw "Etkinlik başvurusu HTTP $($eventApplication.StatusCode): $($eventApplication.RawContent)" }
if (!$eventApplication.Content.Contains('1 / 1')) { throw 'Etkinlik başvurusu veya kontenjan sayımı başarısız.' }

$eventObj.capacity = 2
Invoke-Http "$BaseUrl/api/events/$eventId" $admin 'Put' ($eventObj | ConvertTo-Json) 'application/json' | Out-Null
if ((Invoke-RestMethod "$BaseUrl/api/events/$eventId").capacity -ne 2) { throw 'Event API PUT başarısız.' }
Invoke-Http "$BaseUrl/api/events/$eventId" $admin 'Delete' | Out-Null
if ((Invoke-Http "$BaseUrl/api/events/$eventId" $null 'Get' $null $null -AllowError).StatusCode -ne 404) { throw 'Event API DELETE başarısız.' }

$apiProjectObj = @{
    name = "API Project $suffix"; summary = 'API lifecycle test project.'; status = 'Active'; teamId = [int]$teamId
}
$createdProject = Invoke-RestMethod "$BaseUrl/api/projects" -WebSession $admin -Method Post -ContentType 'application/json' -Body ($apiProjectObj | ConvertTo-Json)
if (!$createdProject.id) { throw 'Project API POST başarısız.' }
$apiProjectObj.status = 'Complete'
Invoke-Http "$BaseUrl/api/projects/$($createdProject.id)" $admin 'Put' ($apiProjectObj | ConvertTo-Json) 'application/json' | Out-Null
if ((Invoke-RestMethod "$BaseUrl/api/projects/$($createdProject.id)").status -ne 'Complete') { throw 'Project API PUT başarısız.' }
Invoke-Http "$BaseUrl/api/projects/$($createdProject.id)" $admin 'Delete' | Out-Null
if ((Invoke-Http "$BaseUrl/api/projects/$($createdProject.id)" $null 'Get' $null $null -AllowError).StatusCode -ne 404) { throw 'Project API DELETE başarısız.' }

Write-Output "PASS admin login, team and project create, member registration, team and event applications, capacity, API authorization and CRUD ($suffix)"
