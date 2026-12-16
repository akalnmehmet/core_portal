param(
    [string]$BaseUrl = 'http://localhost:5201',
    [Parameter(Mandatory)] [string]$AdminEmail,
    [Parameter(Mandatory)] [string]$AdminPassword
)
$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')
function Assert-Turkish($condition, $message) { if (!$condition) { throw $message } }
function Post-TurkishForm($path, $body, $session) {
    $page = Invoke-WebRequest "$BaseUrl$path" -WebSession $session
    $token = [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
    Assert-Turkish (![string]::IsNullOrEmpty($token)) "Token bulunamadı: $path"
    $body['__RequestVerificationToken'] = $token
    return Invoke-WebRequest "$BaseUrl$path" -WebSession $session -Method Post -ContentType 'application/x-www-form-urlencoded' -Body $body -SkipHttpErrorCheck
}
function Summary-Text($page) {
    $html = [System.Net.WebUtility]::HtmlDecode($page.Content)
    return [regex]::Match($html, '(?s)<div[^>]*class="[^"]*validation-summary-errors[^"]*"[^>]*>.*?</div>').Value
}
function Expect-Error($page, $message) {
    Assert-Turkish ($page.StatusCode -eq 200) "Form yanıtı beklenenden farklı: $($page.StatusCode)"
    Assert-Turkish ((Summary-Text $page).Contains($message)) "Türkçe hata bulunamadı: $message"
}
$visitor = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$registerPage = Invoke-WebRequest "$BaseUrl/Identity/Account/Register" -WebSession $visitor
$decoded = [System.Net.WebUtility]::HtmlDecode($registerPage.Content)
Assert-Turkish ($decoded.Contains('data-val-required="E-posta zorunludur."')) 'İstemci Required mesajı Türkçe değil.'
Assert-Turkish ($decoded.Contains('data-val-minlength="Şifre en az 8 karakter olmalıdır."')) 'İstemci şifre uzunluk mesajı Türkçe değil.'
Assert-Turkish ($decoded.Contains('data-val-equalto="Şifreler eşleşmiyor."')) 'İstemci Compare mesajı Türkçe değil.'
Assert-Turkish ($decoded.Contains('data-valmsg-for="Input.Email"')) 'Alan yanında e-posta hatası için hedef yok.'
$empty = Post-TurkishForm '/Identity/Account/Register' @{} $visitor
foreach ($message in @('E-posta zorunludur.', 'Şifre zorunludur.', 'Şifre tekrarı zorunludur.', 'Ad soyad zorunludur.')) { Expect-Error $empty $message }
$email = 'validation-' + [guid]::NewGuid().ToString('N').Substring(0, 8) + '@example.test'
function Registration-Body($password, $confirm = $password) {
    return @{ 'Input.Email' = $email; 'Input.Password' = $password; 'Input.ConfirmPassword' = $confirm; 'Input.FullName' = 'Validation User'; 'Input.Department' = 'Engineering' }
}
$badEmail = Registration-Body 'ValidPass!234'
$badEmail['Input.Email'] = 'eposta-degil'
Expect-Error (Post-TurkishForm '/Identity/Account/Register' $badEmail $visitor) 'Geçerli bir e-posta adresi giriniz.'
Expect-Error (Post-TurkishForm '/Identity/Account/Register' (Registration-Body 'abc') $visitor) 'Şifre en az 8 karakter olmalıdır.'
Expect-Error (Post-TurkishForm '/Identity/Account/Register' (Registration-Body 'ValidPass!234' 'Different!234') $visitor) 'Şifreler eşleşmiyor.'
$tooLong = Registration-Body 'ValidPass!234'
$tooLong['Input.FullName'] = 'A' * 101
Expect-Error (Post-TurkishForm '/Identity/Account/Register' $tooLong $visitor) 'Ad soyad en fazla 100 karakter olabilir.'
foreach ($case in @(
    @{ Password = 'Abcdefg!'; Message = 'Şifre en az bir rakam (0-9) içermelidir.' },
    @{ Password = 'ABCDEFG1!'; Message = 'Şifre en az bir küçük harf (a-z) içermelidir.' },
    @{ Password = 'abcdefg1!'; Message = 'Şifre en az bir büyük harf (A-Z) içermelidir.' },
    @{ Password = 'Abcdefg1'; Message = 'Şifre en az bir özel karakter (! @ # vb.) içermelidir.' }
)) { Expect-Error (Post-TurkishForm '/Identity/Account/Register' (Registration-Body $case.Password) $visitor) $case.Message }
$registered = Post-TurkishForm '/Identity/Account/Register' (Registration-Body 'ValidPass!234') $visitor
Assert-Turkish ($registered.BaseResponse.RequestMessage.RequestUri.AbsolutePath -eq '/') 'Geçerli şifreyle kayıt başarısız.'
$second = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Expect-Error (Post-TurkishForm '/Identity/Account/Register' (Registration-Body 'ValidPass!234') $second) "$email adresiyle kayıtlı bir kullanıcı zaten var."
Expect-Error (Post-TurkishForm '/Identity/Account/Login' @{ 'Input.Email' = $email; 'Input.Password' = 'WrongPass!123' } $second) 'E-posta adresi ya da şifre hatalı.'
$admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$null = Post-TurkishForm '/Identity/Account/Login' @{ 'Input.Email' = $AdminEmail; 'Input.Password' = $AdminPassword } $admin
$team = Post-TurkishForm '/admin/teams/create' @{ Name = ''; Field = ''; FoundedYear = 'yil-degil'; Description = '' } $admin
Expect-Error $team 'Takım adı zorunludur.'
Expect-Error $team 'Kuruluş yılı alanı için geçerli bir değer giriniz.'
$range = Post-TurkishForm '/admin/teams/create' @{ Name = 'Test'; Field = 'Test'; FoundedYear = '1899'; Description = 'Test' } $admin
Expect-Error $range 'Kuruluş yılı 1900 ile 2200 arasında olmalıdır.'
$numericPage = Invoke-WebRequest "$BaseUrl/admin/teams/create" -WebSession $admin
$numericMarkup = [regex]::Match([System.Net.WebUtility]::HtmlDecode($numericPage.Content), '<input[^>]*id="FoundedYear"[^>]*>').Value
Assert-Turkish ($numericMarkup.Contains('data-val-required="Kuruluş yılı zorunludur."')) 'İstemci sayısal alanın zorunluluk mesajı Türkçe değil.'
Assert-Turkish ($numericMarkup.Contains('data-val-range="Kuruluş yılı 1900 ile 2200 arasında olmalıdır."')) 'İstemci aralık mesajı Türkçe değil.'
$eventForm = Post-TurkishForm '/admin/events/create' @{ Title = 'Test'; Description = 'Test'; StartsAtLocal = 'tarih-degil'; Location = 'Test'; Capacity = 'sayi-degil' } $admin
Expect-Error $eventForm 'Başlangıç tarihi ve saati alanı için geçerli bir değer giriniz.'
Expect-Error $eventForm 'Kontenjan alanı için geçerli bir değer giriniz.'
$invalidProject = Invoke-WebRequest "$BaseUrl/api/projects" -WebSession $admin -Method Post -ContentType 'application/json' -Body '{"name":"","summary":"","status":"","teamId":0,"imageUrl":"adres-degil"}' -SkipHttpErrorCheck
Assert-Turkish ($invalidProject.StatusCode -eq 400) 'Geçersiz API formu kabul edildi.'
$problemJson = if ($invalidProject.Content -is [byte[]]) { [System.Text.Encoding]::UTF8.GetString($invalidProject.Content) } else { [string]$invalidProject.Content }
$problem = $problemJson | ConvertFrom-Json
$errors = ($problem.errors.PSObject.Properties | ForEach-Object { $_.Value }) -join ' '
foreach ($message in @('Proje adı zorunludur.', 'Geçerli bir takım seçiniz.', 'Geçerli bir web adresi giriniz.')) {
    Assert-Turkish ($errors.Contains($message)) "API doğrulamasında Türkçe mesaj bulunamadı: $message"
}
Write-Output 'PASS Turkish client/server validation, display names, Identity password rules, duplicate account, login error, model binding and API annotations'
