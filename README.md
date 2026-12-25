# CORE Portal

ASP.NET Core MVC tabanlı topluluk, etkinlik ve Ar-Ge proje yönetimi uygulaması. .NET 10, EF Core, PostgreSQL, Identity ve Bootstrap 5 kullanır.

## Proje Ekibi ve Sunum Videoları

- **Ders:** BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları (2026–2027 Güz)
- **Grup:** CORE Dev — Mehmet AKALIN (`22290882`) & Mehmet Tarık ÖZCAN (`22290436`)
- **Gösterim Videoları ve Proje Belgeleri (Google Drive):** [Drive Klasörünü Aç](https://drive.google.com/drive/u/0/folders/1KkMXdNWe5kfElBuY7TF9GPU_Kwzv0tej)

## Özellikler

- Ana sayfada topluluk özeti, son duyurular ve yaklaşan etkinlikler; Hakkımızda sayfası.
- Takım, proje, etkinlik ve duyurular için liste/detay sayfaları ve arama. Takımlarda alan, projelerde takım/durum, etkinliklerde geçmiş/yaklaşan filtresi.
- Proje kartları ve detaylarında proje görseli (`ImageUrl`), etkinlik liste ve detaylarında afiş (`PosterUrl`) gösterimi; eksik veya yüklenemeyen görsellerde sayfa düzenini bozmayan otomatik gizleme koruması.
- Dersin 5. hafta `Areas/Identity` yaklaşımına uygun Türkçe `Login`, `Register`, `Logout` ve `AccessDenied` Razor Pages ekranları; `Admin` ve `Member` rolleri; eski `/account/...` adreslerinden uyumluluk yönlendirmesi.
- Takım ve etkinlik başvuruları; kullanıcıya ait başvuru durumlarını gösteren, ad/bölüm bilgilerinin düzenlenebildiği `/profile` ekranı.
- Takım/etkinlik detaylarında kişisel başvuru durumu; mevcut başvuru varsa tekrar başvuru çağrısı yerine profil bağlantısı. Ziyaretçiler girişten sonra uygun detay veya form sayfasına döner.
- Admin panelinde (`/admin`) takım, proje, etkinlik ve duyuru CRUD; takım/etkinlik başvurularını onaylama, reddetme veya beklemeye alma; `UserManager.Users` üzerinden parola özeti ve güvenlik alanlarını göstermeyen `/admin/users` kullanıcı listesi.
- Events ve Projects için JSON CRUD API; Development ortamında Swagger UI.
- Ayarlanabilir GitHub REST API bağlantısı ile herkese açık depoların listelenmesi.

## Gerekenler

- .NET 10 SDK ve çalışan PostgreSQL (yerel doğrulamada PostgreSQL 18 kullanıldı).
- İlk paket indirme için NuGet erişimi.
- Test ve yerel gösterim betikleri Windows PowerShell 5.1 ve PowerShell 7 ile uyumludur.

## Veritabanı ve yapılandırma

PostgreSQL yönetim aracında, yeterli yetkisi bulunan bir hesapla uygulamaya özel kullanıcı ve boş veritabanı oluşturun. Örnek parolayı değiştirin:

```sql
CREATE ROLE core_portal WITH LOGIN PASSWORD 'YOUR_LOCAL_PASSWORD';
CREATE DATABASE core_portal OWNER core_portal;
```

Proje kökünde PowerShell açın. Gerçek bağlantı bilgilerini veya parolaları kaynak dosyalara yazmayın:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=core_portal;Username=core_portal;Password=YOUR_LOCAL_PASSWORD'
$env:BootstrapAdmin__Email = 'admin@example.test'
$env:BootstrapAdmin__Password = 'CHOOSE_A_LONG_RANDOM_PASSWORD'
dotnet restore src/CorePortal.Web/CorePortal.Web.csproj
dotnet build src/CorePortal.Web/CorePortal.Web.csproj
dotnet run --project src/CorePortal.Web/CorePortal.Web.csproj --launch-profile http
```

Yerel `http` profili `http://localhost:5201` adresini kullanır. Terminaldeki dinleme adresini esas alın. `/Identity/Account/Login` üzerinden başlangıç Admin hesabıyla giriş yapıp `/admin` ekranını açın (eski `/account/login` bağlantıları da otomatik yönlendirilir). Normal kayıtlar `Member` olur. Yeni veritabanı başlangıçta boş iş tabloları içerir; içerikleri Admin panelinden ekleyebilir veya doğrulanmış gerçek topluluk içerikleri için `scripts/core-real-content.template.json` şablonunu düzenleyip `scripts/Import-CoreContent.ps1 -ConfirmRealContent` betiğini kullanabilirsiniz.

Uygulama açılırken `DbSeed`, bekleyen EF migration'larını uygular ve rolleri yoksa oluşturur. Dolayısıyla veritabanı erişimi ve migration uygulama yetkisi açılışta gereklidir. BootstrapAdmin ayarları yoksa yönetici oluşturulmaz. Verilen e-posta sıradan bir kullanıcı hesabına aitse o hesap otomatik yükseltilmez; başka başlangıç e-postası seçin. Mevcut Admin'in parolası her açılışta yeniden atanmaz.

Migration'ı elle uygulamak veya yeni migration üretmek için kökteki araç manifestini kullanabilirsiniz:

```powershell
dotnet tool restore --tool-manifest dotnet-tools.json
dotnet tool run dotnet-ef database update --project src/CorePortal.Web --startup-project src/CorePortal.Web
# Bir entity şeması değiştirildiyse:
dotnet tool run dotnet-ef migrations add ChangeName --project src/CorePortal.Web --startup-project src/CorePortal.Web
```

Bu geliştirme mevcut tablolardan yararlanır; yeni migration gerektirmez. Üretimde migration yetkilerini ve dağıtım sırasını ayrıca planlayın. HTTPS kullanın ve gerçek sırları ortam/secret yönetimiyle sağlayın.

## Ders yaklaşımına uyum — Kod düzeni, Identity ve Türkçe doğrulama

- **Ayrı model dosyaları ve standart DI:** `Models` klasöründe her entity (`Team.cs`, `Project.cs`, `Event.cs`, `EventRegistration.cs`, `TeamApplication.cs`, `Announcement.cs`, `ApplicationUser.cs`), her form modeli (`TeamForm.cs`, `ProjectForm.cs`, `EventForm.cs`, `EventEditForm.cs`, `AnnouncementForm.cs`, `TeamApplicationForm.cs`, `ProfileForm.cs`) ve her ViewModel (`HomeViewModel.cs`, `ProfileViewModel.cs`, `ApplicationsViewModel.cs`, `EventDetailsViewModel.cs`, `TeamDetailsViewModel.cs`, `AdminDashboardViewModel.cs`, `AdminUserRow.cs`) kendi dosyasındadır. Tüm controller'lar ve servisler ders örneklerindeki gibi açık constructor ve `private readonly` alanlarla (`_context`, `_userManager`, `_signInManager`) bağımlılık alır.
- **Areas/Identity ve kullanıcı listesi:** 5. hafta slaytlarındaki gibi `Areas/Identity/Pages/Account` altında `Login`, `Register`, `Logout` ve `AccessDenied` Razor Pages bulunur; `Program.cs` içinde `AddRazorPages()` ve `MapRazorPages()` ile eşlenir ve ortak `_Layout.cshtml` koyu temasını kullanır. `AdminController.Users` (`/admin/users`), `_userManager.Users` üzerinden ad soyad, e-posta, bölüm ve e-posta onay durumunu listeler.
- **Türkçe doğrulama ve IdentityErrorDescriber:** Form alanları `[Display(Name = "...")]` ile adlandırılır. `Required`, `StringLength`, `Range`, `EmailAddress`, `Url`, `MinLength` ve `Compare` mesajları model üzerinde Türkçe tanımlıdır. Razor formları etiketleri bu metadatadan alır ve alan hatalarını `asp-validation-for` ile gösterir; `_ValidationScriptsPartial` tarayıcı doğrulamasını etkinleştirir. Sunucuda `ModelState.IsValid` kontrolü devam eder. Sayı ve tarih dönüşümü hataları `ModelBindingMessageProvider` ile, `UserManager` hataları ise `Data/TurkceIdentityHatalari.cs` (`IdentityErrorDescriber`) ile Türkçeleştirilir.

## GitHub bağlantısı

```powershell
$env:GitHub__Owner = 'YOUR_PUBLIC_GITHUB_OWNER'
$env:GitHub__OwnerType = 'user' # veya organization
```

Ayar boşsa dış çağrı yapılmaz. Yalnızca kimlik doğrulamasız erişilebilen açık depolar, en fazla 30 kayıt olarak istenir. Ağ hataları/hız sınırı listeyi etkileyebilir. Yerel proje kayıtlarıyla GitHub depoları otomatik senkronize edilmez.

## İş kuralları

- Aynı kullanıcı aynı takım veya etkinliğe yalnızca bir kez başvurabilir; reddedilmiş başvuru da bu kurala dahildir.
- Etkinlikte bekleyen ve onaylı başvurular kontenjana sayılır. Ret kontenjanı boşaltır. Reddedilen başvurunun yeniden etkinleştirilmesi kapasite uygunsa mümkündür.
- Başvuru, başvuru kararı ve etkinlik kapasitesi güncellemeleri kontenjanı korumak için Serializable transaction kullanır. Çakışmada yeniden deneme mesajı/HTTP 409 dönebilir.
- Profil ekranı sadece oturum açan kişinin kayıtlarını yükler. Kullanıcı profil formundan rol veya başvuru durumu değiştiremez.
- Duyurular kaydedildiğinde yayımlanır; yazar ve ilk yayın tarihi sunucuda atanır. Duyuru içeriği HTML olarak çalıştırılmaz, düz metindir.
- Admin etkinlik formundaki tarih sunucunun yerel saatine göre yorumlanır ve UTC saklanır. Sunucu saat dilimini yerel dağıtımda `Türkiye Standard Time`/`Europe/Istanbul` olarak uygun platform üzerinden ayarlayın. API tarihleri UTC `Z` ister.
- Takım silmek bağlı proje ve başvuruları; etkinlik silmek bağlı etkinlik başvurularını siler. Ekranlardaki onay mesajlarını dikkate alın.

## API

| Kaynak | Okuma | Admin yazma |
| --- | --- | --- |
| Events | `GET /api/events`, `GET /api/events/{id}` | `POST /api/events`, `PUT /api/events/{id}`, `DELETE /api/events/{id}` |
| Projects | `GET /api/projects`, `GET /api/projects/{id}` | `POST /api/projects`, `PUT /api/projects/{id}`, `DELETE /api/projects/{id}` |

Development ortamında `/swagger` açılır. Aynı tarayıcı ve aynı sunucu adresinde Admin girişi yaparak yazma işlemlerini deneyin; bağımsız terminal isteği tarayıcı cookie'sini kullanmaz. Ayrı JWT sistemi yoktur. Anonim yazma 401, Member yazma 403 alır. Model doğrulama 400, bulunamayan kayıt 404, kontenjan/işlem çakışması 409 üretebilir.

## Doğrulama

Uygulamayı ayrı bir **deneme veritabanıyla** çalıştırın; betikler veri oluşturur, bütün kayıtları kendileri temizlemez.

```powershell
./tests/Smoke.ps1 -BaseUrl 'http://localhost:5201' -AdminEmail 'admin@example.test' -AdminPassword $env:BootstrapAdmin__Password
./tests/PortalFlows.ps1 -BaseUrl 'http://localhost:5201' -AdminEmail 'admin@example.test' -AdminPassword $env:BootstrapAdmin__Password
./tests/TurkishValidation.ps1 -BaseUrl 'http://localhost:5201' -AdminEmail 'admin@example.test' -AdminPassword $env:BootstrapAdmin__Password
```

### Otomatik geçici test ortamı

Windows'ta .NET SDK ve PostgreSQL kuruluysa aşağıdaki komut tüm yerel kabul akışını çalıştırır:

```powershell
./tests/Invoke-LocalAcceptance.ps1
# Araçlar standart konumda değilse yollarını belirtin:
./tests/Invoke-LocalAcceptance.ps1 -DotnetPath 'C:\path\to\dotnet.exe' -PostgresBin 'C:\Program Files\PostgreSQL\18\bin'
```

Bu yardımcı projeyi derler, ayrı geçici PostgreSQL kümesi oluşturur, yalnızca `127.0.0.1` üzerinde kullanılabilir portlarla uygulamayı açar, rastgele parolalı geçici Admin oluşturur ve üç betiği (`Smoke.ps1`, `PortalFlows.ps1`, `TurkishValidation.ps1`) çalıştırır. Bitince uygulamayı ve test kümesini kapatır; yalnızca kendisinin oluşturduğu test klasörünü siler ve mevcut veritabanına bağlanmaz.

## Örnek verilerle yerel gösterim

Windows üzerinde PostgreSQL kuruluysa:

```powershell
./scripts/Start-LocalDemo.ps1
# Gerekirse araç yollarını açıkça verin:
# ./scripts/Start-LocalDemo.ps1 -DotnetPath 'C:\path\to\dotnet.exe' -PostgresBin 'C:\Program Files\PostgreSQL\18\bin'
```

Komut uygulamayı ayrı bir yayın klasörüne hazırlar ve bağımsız PostgreSQL kümesiyle yalnızca `127.0.0.1` üzerinde açar. Adres ve rastgele üretilen Admin/öğrenci giriş bilgileri `.localdemo/current.json` içindedir. Sayfada örnek verilerle çalışıldığını belirten bir etiket gösterilir. Demoda 2 takım, 3 proje (örnek SVG görselli), 2 yaklaşan/1 geçmiş etkinlik (örnek SVG afişli) ve 2 duyuru bulunur. Öğrenci hesabının bir takım başvurusu onaylı, bir etkinlik başvurusu beklemededir.

```powershell
./tests/Test-LocalDemo.ps1 # Açık demonun içerik ve hesaplarını doğrular
./scripts/Stop-LocalDemo.ps1 # Demo süreçlerini kapatır ve örnek verileri temizler
```

Kısa bir sunum yolu için `docs/Gosterim_Akisi.md` belgesine bakın.

## Kaynak haritası

`Program.cs`: servisler, kimlik, yönlendirme ve Razor Pages eşlemesi. `Areas/Identity/Pages/Account`: giriş, kayıt, çıkış ve erişim engeli sayfaları. `Models`: ayrı dosyalarda entity, form ve ViewModel sınıfları. `Data`: DbContext, migration, seed, Türkçe Identity hataları ve çakışma tanıma. `Controllers`: MVC ve REST API denetleyicileri. `Views`: Razor HTML şablonları. `Services`: GitHub istemcisi. `wwwroot`: CSS, JavaScript ve örnek SVG görselleri. `docs`: teknik faz belgeleri, öğrenme rehberi ve gösterim notları.
