# CORE Portal yerel gösterim akışı

Bu akış, projenin çalışan özelliklerini ve hocanın ders mimarisiyle eşleşmesini yaklaşık 6–8 dakikada göstermek için hazırlanmıştır. Örnek içerikler gerçek topluluk bilgisi veya yapılmış etkinlik iddiası taşımaz. Haftalık veya final gösterimi yaparken işi yapan kişileri ve kod karşılıklarını kendi cümlelerinizle açıklayın.

## Gösterimden önce

Proje kökünde PowerShell ile `./scripts/Start-LocalDemo.ps1` çalıştırın. Ekranda yazan yerel adresi (`http://127.0.0.1:...`) tarayıcıda açın. `.localdemo/current.json` dosyasındaki `AdminEmail`/`AdminPassword` yönetici, `MemberEmail`/`MemberPassword` öğrenci hesabıdır. Bu dosyayı ekran kaydında açmayın; giriş yaparken parola alanı gizli kalsın. Kayıt öncesinde `./tests/Test-LocalDemo.ps1` ile tüm içerik ve statik dosyaların hazır olduğunu doğrulayabilirsiniz.

Gerçek CORE topluluk içeriklerini kalıcı PostgreSQL veritabanına yüklemek istediğinizde ise örnek demoyu değil, `scripts/core-real-content.template.json` dosyasını kendi doğruladığınız bilgilerle düzenleyip `scripts/Import-CoreContent.ps1 -ConfirmRealContent` betiğini veya doğrudan Admin panelini kullanın.

## 1 Ana sayfa, görseller ve içerik filtreleme

Yaklaşık 1 dakika. CORE Portal'ın öğrenci topluluğu için etkinlik, takım, proje ve başvuru süreçlerini bir araya getirdiğini anlatın. Ana sayfadaki 2 takım, 3 proje ve 2 yaklaşan etkinlik sayısını gösterin. Duyuru detayını açın; duyuru metninin HTML olarak çalıştırılmadığını ve veritabanından yüklendiğini belirtin.

Takımlar sayfasında `Robotik` alanını seçin. Projeler sayfasında `Kampüs Robotu` kartındaki proje görselini gösterin ve `Otonom Sistemler + Geliştiriliyor` birleşik filtresini uygulayın. Etkinlikler sayfasında `ASP.NET Core Uygulama Atölyesi` detayına girip afiş görselini ve kontenjan ilerleme çubuğunu (`1 / 30`) gösterin; ardından geçmiş etkinlik filtresini deneyin.

## 2 Identity giriş ekranı, öğrenci profili ve başvuru durumu

Yaklaşık 1 dakika. Menüdeki `Giriş` bağlantısına tıklayarak adresin dersin 5. haftasındaki `/Identity/Account/Login` (`Areas/Identity`) yapısında açıldığını ve ortak `_Layout.cshtml` temasını kullandığını gösterin. Öğrenci hesabıyla giriş yapıp `Profilim` (`/profile`) ekranını açın. Onaylı `Otonom Sistemler` başvurusu ile bekleyen `ASP.NET Core Uygulama Atölyesi` başvurusunu gösterin. Profilde bölüm bilgisini güncelleyip kaydedin; kullanıcının yalnızca kendi kayıtlarını görebildiğini ve formdan rol değiştiremediğini açıklayın.

## 3 Türkçe doğrulama ve yeni takım başvurusu

Yaklaşık 1 dakika. Öğrenci hesabıyla `Yazılım ve Araştırma` takımına başvuru ekranını açın. Önce çok kısa motivasyon girerek Türkçe Data Annotations doğrulama mesajını (`Motivasyon en az 20, en fazla 2000 karakter olmalıdır.`) gösterin; ardından geçerli açıklama ve yetkinliklerle başvuruyu gönderin. `TeamApplicationForm` sınıfının istemciden gelen alanları sınırlandırdığını, `UserId` ve `Pending` durumunun sunucuda atandığını vurgulayın.

## 4 Yönetici paneli, kullanıcı listesi ve başvuru kararı

Yaklaşık 1,5 dakika. Öğrenci hesabından çıkış yapıp Admin hesabıyla giriş yapın. `Yönetim` (`/admin`) panelinden:
1. **Kullanıcıları görüntüle (`/admin/users`):** Hocanın 5. hafta örneğindeki gibi `_userManager.Users` üzerinden kullanıcıların ad soyad, e-posta, bölüm ve e-posta onay durumuyla (`Evet` / `Hayır`) listelendiğini, parola özeti (`PasswordHash`) gibi hassas alanların modele dahi alınmadığını gösterin.
2. **Başvuruları yönet (`/admin/applications`):** `Beklemede` filtresini seçip az önce yapılan takım başvurusunu onaylayın; karar sonrasında seçili filtrenin korunduğunu gösterin.
3. **İçerik ve kontenjan koruması:** Etkinlik düzenleme ekranında kontenjanın mevcut aktif başvuru sayısının altına düşürülemediğini açıklayın.

## 5 Kendi REST API sistemi ve Swagger

Yaklaşık 1 dakika. Admin oturumu açıkken aynı tarayıcıda `/swagger` adresini açın. `GET /api/events` ve `GET /api/projects` uç noktalarını çalıştırın. Yazma uç noktalarının `[Authorize(Roles = "Admin")]` ile korunduğunu; anonim isteklerin `401`, Member isteklerinin `403`, kontenjan ihlallerinin `409` döndürdüğünü belirtin.

## 6 Kod mimarisi ve slayt eşleştirmesiyle kapanış

Yaklaşık 1,5 dakika. Editörde şu dosyaları kısaca göstererek ders slaytlarıyla eşleştirin:
- **Hafta 2 (Doğrulama & Model):** `Models/TeamApplicationForm.cs` (Türkçe `[Display]`, `[Required]`, `[StringLength]`) ve `TeamsController.Apply` (`ModelState.IsValid`).
- **Hafta 3 (EF Core & DI):** `Data/ApplicationDbContext.cs`, `InitialPostgres` migration'ı ve controller'lardaki açık constructor injection (`private readonly ApplicationDbContext _context;`).
- **Hafta 4 (ASP.NET Core MVC):** `Models/` altındaki ayrı entity, form ve ViewModel dosyaları, `Controllers/TeamsController.cs` ve `Views/Teams/Details.cshtml`.
- **Hafta 5 (Identity & Yetkilendirme):** `Areas/Identity/Pages/Account/Login.cshtml.cs`, `Data/TurkceIdentityHatalari.cs` (`IdentityErrorDescriber`), `[Authorize(Roles = "Admin")]` ve `AdminController.Users`.

Gösterimden sonra `./scripts/Stop-LocalDemo.ps1` komutuyla örnek sunucuyu ve geçici veritabanını kapatıp temizleyin.

## Ders teslim kontrol listesi

- **GitHub Görünürlüğü:** Depo (`https://github.com/akalnmehmet/core_portal`) ders teslim kuralları gereği **Public** olmalı (veya hocanın belirttiği erişim izni verilmiş olmalı) ve her grup üyesinin kendi GitHub hesabından anlamlı katkıları görünmelidir.
- **Google Drive Bağlantısı:** `README.md` içindeki Drive klasör bağlantısının (`https://drive.google.com/drive/u/0/folders/1KkMXdNWe5kfElBuY7TF9GPU_Kwzv0tej`) gizli sekmede "**Bağlantıya sahip olan herkes görüntüleyebilir**" izniyle açıldığını ve haftalık/final videoları ile güncel belgeleri içerdiğini teslim öncesinde gizli pencereden doğrulayın.
