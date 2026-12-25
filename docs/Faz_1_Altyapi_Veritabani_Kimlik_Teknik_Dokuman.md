# CORE Portal Faz 1 Teknik Dokümanı

## Altyapı Veritabanı ve Kimlik Yönetimi

**Kapsam:** Plan belgesinin 1 ve 2. haftasında ele alınan proje mimarisi, PostgreSQL bağlantısı, Entity Framework Core modeli, ASP.NET Core Identity (`Areas/Identity`), Türkçe hata mesajları, rol yönetimi ve yönetici kullanıcı listesi. Bu doküman **16 Aralık 2026** tarihindeki güncel son kod sürümünü açıklar.

## 1. Fazın çıktısı

CORE Portal için .NET 10 tabanlı bir ASP.NET Core MVC uygulaması oluşturuldu. Uygulama PostgreSQL'e Entity Framework Core ve Npgsql üzerinden bağlanır. İlk şema `InitialPostgres` migration dosyasında tutulur ve uygulama açılırken otomatik uygulanır. Identity kullanıcıları ile `Admin` ve `Member` rolleri aynı veritabanındadır. Kimlik ekranları dersin 5. hafta yaklaşımına uygun olarak `Areas/Identity/Pages/Account` altında Razor Pages yapısıyla çalışır ve ortak `_Layout.cshtml` şablonunu kullanır.

Mimari akış: Tarayıcı → ASP.NET Core MVC ve Identity Razor Pages → EF Core `ApplicationDbContext` → PostgreSQL.

### Teknoloji bileşenleri

| Bileşen | Kullanım | Kaynak |
| --- | --- | --- |
| .NET 10 ve ASP.NET Core MVC | Controller, Razor View, Razor Pages ve HTTP hattı | `src/CorePortal.Web/CorePortal.Web.csproj`, `src/CorePortal.Web/Program.cs` |
| Entity Framework Core | ORM, ilişkiler, benzersiz indeksler ve migration | `src/CorePortal.Web/Data/ApplicationDbContext.cs` |
| Npgsql | PostgreSQL veritabanı sağlayıcısı | `CorePortal.Web.csproj`, `Program.cs` |
| ASP.NET Core Identity | Kullanıcı, parola özeti, oturum çerezi, roller ve `Areas/Identity` sayfaları | `src/CorePortal.Web/Models/ApplicationUser.cs`, `src/CorePortal.Web/Areas/Identity/Pages/Account/`, `src/CorePortal.Web/Data/TurkceIdentityHatalari.cs` |
| Bootstrap 5 ve Özel CSS | Duyarlı koyu mühendislik teması ve ortak yerleşim | `src/CorePortal.Web/Views/Shared/_Layout.cshtml`, `src/CorePortal.Web/wwwroot/css/site.css` |

## 2. Uygulama başlatma sırası

`Program.cs` önce `DefaultConnection` bağlantı dizesiyle `ApplicationDbContext` servisini kaydeder. Ardından `AddDefaultIdentity<ApplicationUser>`, `AddRoles<IdentityRole>()`, `AddEntityFrameworkStores<ApplicationDbContext>()` ve Türkçe kullanıcı hataları için `AddErrorDescriber<TurkceIdentityHatalari>()` zinciri eklenir. Hazır/uyarlanmış Identity sayfaları için `AddRazorPages()`, MVC ekranları ve Türkçe model bağlama mesajları (`ModelBindingMessageProvider`) için `AddControllersWithViews(...)`, ayrıca Swagger ve `GitHubRepositoryService` HTTP istemcisi kaydedilir.

`DbSeed.SeedAsync` uygulama istek kabul etmeye başlamadan önce çalışır:

1. `Database.MigrateAsync()` bekleyen EF Core migration dosyalarını uygular.
2. `Admin` ve `Member` rollerini mevcut değillerse oluşturur.
3. `BootstrapAdmin:Email` ve `BootstrapAdmin:Password` ortam ayarları sağlanmışsa ilk Admin hesabını `EmailConfirmed = true` olarak oluşturur.
4. Aynı e-postaya sahip sıradan bir hesap varsa bu hesabı otomatik yükseltmek yerine başlangıcı güvenli şekilde hata ile durdurur.

Ara katman (middleware) hattında `UseRouting()`, ardından önce `UseAuthentication()` (çerezden `User` kimliğini okuma) ve hemen sonrasında `UseAuthorization()` (yetki denetimi) çalışır. Bitişte `MapControllerRoute(...)` ile MVC denetleyicileri, `MapRazorPages()` ile `/Identity/Account/...` sayfaları eşlenir.

## 3. Veri modeli ve ilişkiler

Her veritabanı varlığı `src/CorePortal.Web/Models/` klasöründe kendi adını taşıyan ayrı bir C# dosyasında tanımlıdır. `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` sınıfından türer ve `OnModelCreating` metodunun ilk satırında `base.OnModelCreating(builder)` çağrısıyla Identity anahtarlarını korur:

| Varlık dosyası | Ana alanlar | İlişki |
| --- | --- | --- |
| `ApplicationUser.cs` | `FullName`, `Department`, Identity iletişim ve parola özeti alanları | Etkinlik başvurusu, takım başvurusu ve duyuru yazarı (1-Çok) |
| `Event.cs` | Başlık, açıklama, UTC başlangıç, konum, kontenjan, `PosterUrl` | Birden çok `EventRegistration` (1-Çok) |
| `EventRegistration.cs` | `UserId`, `EventId`, başvuru tarihi, `ApplicationStatus` | `Event` ve `ApplicationUser` (Çok-1) |
| `Team.cs` | Ad, çalışma alanı, kuruluş yılı, açıklama | Birden çok `Project` ve `TeamApplication` (1-Çok) |
| `Project.cs` | Ad, özet, durum, `ImageUrl`, `GitHubUrl`, `TeamId` | Bir `Team` kaydına bağlı (Çok-1) |
| `TeamApplication.cs` | `UserId`, `TeamId`, motivasyon, yetkinlikler, `ApplicationStatus` | `Team` ve `ApplicationUser` (Çok-1) |
| `Announcement.cs` | Başlık, düz metin içerik, yayın tarihi, `AuthorId` | `ApplicationUser` yazarına bağlı (Çok-1) |

`EventRegistration` için `(EventId, UserId)` ve `TeamApplication` için `(TeamId, UserId)` birleşik benzersiz indeksleri tanımlıdır. Başvuru durumları `ApplicationStatus.cs` dosyasında `Pending`, `Approved` ve `Rejected` olarak tutulur. Şema kaynağı `src/CorePortal.Web/Data/Migrations/20261103092045_InitialPostgres.cs` dosyasıdır.

## 4. Kimlik, Türkçe hatalar ve yetkilendirme akışı

Dersin 5. hafta slaytlarındaki scaffolding ve Türkçeleştirme yaklaşımına uygun olarak kimlik ekranları `Areas/Identity/Pages/Account` altında yapılandırılmıştır:

| İşlem | HTTP | Yol | Davranış |
| --- | --- | --- | --- |
| Kayıt sayfası | GET/POST | `/Identity/Account/Register` | Ad soyad, bölüm, e-posta ve şifre alır; kullanıcıyı oluşturup `Member` rolüne ekler ve oturum açar |
| Giriş sayfası | GET/POST | `/Identity/Account/Login` | Şifre doğrulaması (`lockoutOnFailure: true`), kalıcı çerez tercihi ve yerel `returnUrl` dönüşü sağlar |
| Çıkış işlemi | POST | `/Identity/Account/Logout` | Oturum çerezini siler ve güvenli yerel adrese yönlendirir |
| Erişim engeli | GET | `/Identity/Account/AccessDenied` | Yetkisiz rol erişimlerinde `403 Forbidden` durum koduyla Türkçe uyarı gösterir |
| Eski adres uyumluluğu | GET/POST | `/account/login`, `/account/register`, `/account/denied`, `/account/logout` | `AccountController` üzerinden yeni `/Identity/Account/...` sayfalarına yönlendirme sağlar |
| Admin kullanıcı listesi | GET | `/admin/users` | `AdminController.Users` içinde `_userManager.Users` üzerinden `AdminUserRow` ile ad, e-posta, bölüm ve e-posta onay durumunu listeler |

Parola kuralları en az 8 karakter, rakam, küçük harf, büyük harf ve özel karakter gerektirir. `Data/TurkceIdentityHatalari.cs` sınıfı `IdentityErrorDescriber` metotlarını ezerek (`override`) şifre kuralı ve yinelenen e-posta hatalarını Türkçe üretir. API uç noktalarında (`/api/...`) yetkisiz erişimler HTML giriş sayfasına yönlendirilmek yerine cookie olaylarıyla `401 Unauthorized` ve `403 Forbidden` döndürür.

## 5. Ders slaytlarıyla kod eşleştirmesi (Hafta 1–3 ve Hafta 5)

| Ders haftası ve konusu | Slayttaki kavram / örnek | CORE Portal kod karşılığı |
| --- | --- | --- |
| Hafta 1 — ASP.NET Core ve Razor Pages | `Program.cs`, `.csproj`, Razor `@page` ve `PageModel` (`OnGet`, `OnPostAsync`) | `CorePortal.Web.csproj`, `Program.cs`, `Areas/Identity/Pages/Account/Login.cshtml` + `Login.cshtml.cs` |
| Hafta 2 — Doğrulama ve Model | `[Required]`, `[StringLength]`, `[Display]`, `ErrorMessage`, `ModelState.IsValid`, `asp-validation-for` | `Models/*Form.cs`, `Register.cshtml.cs` (`InputModel`), `_ValidationScriptsPartial.cshtml`, `ModelBindingMessageProvider` |
| Hafta 3 — EF Core ve Veritabanı | `DbContext`, `DbSet<T>`, constructor Dependency Injection, `async/await`, `ToListAsync`, Migration | `Data/ApplicationDbContext.cs`, `Data/Migrations/20261103092045_InitialPostgres.cs`, tüm controller'larda `private readonly ApplicationDbContext _context` |
| Hafta 5 — Identity ve Yetkilendirme | `IdentityDbContext`, `AddDefaultIdentity`, `AddRoles`, `Areas/Identity`, `_LoginPartial`, `TurkceIdentityHatalari`, `[Authorize(Roles = "Admin")]`, `_userManager.Users` | `Program.cs`, `Views/Shared/_LoginPartial.cshtml`, `Data/TurkceIdentityHatalari.cs`, `Data/DbSeed.cs`, `AdminController.Users` (`Views/Admin/Users.cshtml`) |

## 6. Yerel kurulum

Ön koşullar: .NET 10 SDK ve çalışan PostgreSQL. Gerçek parolalar `appsettings.json` içine yazılmamalıdır:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=core_portal;Username=core_portal;Password=YOUR_LOCAL_PASSWORD'
$env:BootstrapAdmin__Email = 'admin@example.test'
$env:BootstrapAdmin__Password = 'CHOOSE_A_LONG_RANDOM_PASSWORD'
dotnet restore src/CorePortal.Web/CorePortal.Web.csproj
dotnet build src/CorePortal.Web/CorePortal.Web.csproj
dotnet run --project src/CorePortal.Web/CorePortal.Web.csproj --launch-profile http
```

Bu faz veri modelini, PostgreSQL şemasını ve `Areas/Identity` tabanlı kimlik/rol altyapısını sağlar. MVC iş modülleri, başvurular ve yönetim paneli Faz 2'de; REST API, GitHub entegrasyonu ve otomatik doğrulama Faz 3'te açıklanır.
