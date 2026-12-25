# CORE Portal Faz 3 Teknik Dokümanı

## REST API GitHub Bağlantısı ve Sistem Doğrulaması

**Kapsam:** Plan belgesinin 7–9. haftalarında yer alan Events ve Projects RESTful CRUD Web API uç noktaları, Swagger UI entegrasyonu, GitHub REST API bağlantısı, yalıtılmış PostgreSQL kabul testleri, yerel gösterim ortamı ve mobil/masaüstü arayüz doğrulaması. Bu doküman **16 Aralık 2026** tarihindeki güncel son kod sürümünü açıklar.

## 1. Fazın çıktısı

Etkinlikler ve projeler için JSON tabanlı tam CRUD uç noktaları, geliştirme ortamında Swagger UI (`/swagger`), yapılandırılabilir açık kaynak GitHub depo listeleme servisi ve gerçek veritabanına dokunmadan kendi geçici PostgreSQL 18 kümesini kurup temizleyen uçtan uca kabul test altyapısı tamamlandı.

## 2. REST API sözleşmesi

| Kaynak | Yöntem ve yol | Yetki | Başarılı yanıt |
| --- | --- | --- | --- |
| Etkinlik listesi | `GET /api/events` | Herkes | `200 OK` ve JSON dizi |
| Etkinlik detayı | `GET /api/events/{id}` | Herkes | `200 OK` veya `404 Not Found` |
| Etkinlik oluşturma | `POST /api/events` | Admin | `201 Created` |
| Etkinlik güncelleme | `PUT /api/events/{id}` | Admin | `204 No Content` (kontenjan aşımında `409 Conflict`) |
| Etkinlik silme | `DELETE /api/events/{id}` | Admin | `204 No Content` |
| Proje listesi | `GET /api/projects` | Herkes | `200 OK` ve JSON dizi |
| Proje detayı | `GET /api/projects/{id}` | Herkes | `200 OK` veya `404 Not Found` |
| Proje oluşturma | `POST /api/projects` | Admin | `201 Created` |
| Proje güncelleme | `PUT /api/projects/{id}` | Admin | `204 No Content` |
| Proje silme | `DELETE /api/projects/{id}` | Admin | `204 No Content` |

Uç noktalar `src/CorePortal.Web/Controllers/Api/EventsApiController.cs` ve `ProjectsApiController.cs` dosyalarındadır. Her iki sınıf `ControllerBase` sınıfından türer, açık constructor ile `ApplicationDbContext` alır ve `[ApiController]` özniteliği sayesinde `EventForm.cs` ile `ProjectForm.cs` üzerindeki Türkçe Data Annotations kurallarını otomatik olarak `400 Bad Request` (`ValidationProblemDetails`) yanıtına dönüştürür.

Kimlik doğrulaması olmayan API yazma istekleri `401 Unauthorized`, oturum açmış fakat `Admin` rolünde olmayan (`Member`) kullanıcıların yazma istekleri `403 Forbidden` alır. Bu davranış `Program.cs` içindeki `ConfigureApplicationCookie` olaylarında `/api` yolu kontrol edilerek sağlanır.

### Etkinlik ve proje JSON girdileri

`EventForm.cs` başlık, açıklama, UTC (`Z`) zorunluluğu denetlenen `startsAt`, konum, kontenjan (`1–100000`) ve isteğe bağlı `posterUrl` alanlarını içerir. Güncelleme sırasında `IsolationLevel.Serializable` transaction açılarak yeni kontenjanın reddedilmemiş mevcut başvuru sayısından küçük olması `409 Conflict` ile engellenir.

```json
{
  "title": "Teknik Atölye",
  "description": "Uygulamalı ASP.NET Core MVC çalışması",
  "startsAt": "2026-12-28T15:00:00Z",
  "location": "Bilgisayar Mühendisliği Laboratuvarı",
  "capacity": 40,
  "posterUrl": null
}
```

`ProjectForm.cs` ad, özet, durum, veritabanında varlığı denetlenen `teamId` ve isteğe bağlı `imageUrl` / `gitHubUrl` alanlarını içerir. Okuma sorgularında `Select(...)` projeksiyonu kullanılarak EF Core gezinme nesnelerinin döngüsel serileştirilmesi önlenir.

## 3. Harici API: GitHub REST API bağlantısı

`Services/GitHubRepositoryService.cs` ve `Services/GitHubRepository.cs`, `Program.cs` içinde `AddHttpClient` ile yapılandırılan (`https://api.github.com/`, 10 saniye zaman aşımı, `CORE-Portal/1.0` `User-Agent`) istemciyi kullanır. `GitHub:Owner` boşsa dış ağ çağrısı yapılmaz. Hesap adı geçerliyse `users/{owner}/repos` veya `orgs/{owner}/repos` adresinden son güncellenen 30 açık depo okunur. Ağ hatası veya zaman aşımında uyarı loglanır ve boş liste döndürülerek `/Projects` sayfasının çalışması korunur.

## 4. Otomatik kabul testleri, yerel demo ve arayüz doğrulaması

Test verilerini gerçek veritabanından tamamen ayrı tutmak için iki bağımsız yardımcı ve dört doğrulama betiği bulunur:

| Betik | Görevi ve doğruladığı kapsam |
| --- | --- |
| `tests/Invoke-LocalAcceptance.ps1` | Projeyi derler, geçici PostgreSQL kümesi kurar, rastgele port ve geçici Admin ile uygulamayı başlatır; `Smoke`, `PortalFlows` ve `TurkishValidation` testlerini çalıştırıp sonunda tüm geçici verileri siler |
| `tests/Smoke.ps1` | `/Identity/Account/Login` Admin girişi, takım/proje oluşturma, `/Identity/Account/Register` üye kaydı, takım ve etkinlik başvurusu, API `401`/`403` yetki sınırları ve Events/Projects API tam CRUD yaşam döngüsü |
| `tests/PortalFlows.ps1` | `/admin/users` kullanıcı listesi ve hassas alan gizliliği, duyuru HTML kodlaması, yerel→UTC tarih dönüşümü, görsel/afiş render kontrolü, giriş `returnUrl` dönüşü, eski `/account/login` yönlendirmesi, çıkış, birleşik filtreler, profil sahipliği, onay/ret, kontenjan azaltma engeli (`409`), antiforgery ve 2 eşzamanlı son kontenjan yarış testi |
| `tests/TurkishValidation.ps1` | İstemci `data-val-*` Türkçe mesajları, sunucu boş/geçersiz form gönderimleri, `TurkceIdentityHatalari` şifre ve yinelenen e-posta mesajları, sayı/tarih model bağlama mesajları ve API Türkçe doğrulama hataları |
| `scripts/Start-LocalDemo.ps1` ve `tests/Test-LocalDemo.ps1` | Ayrı Release yayın çıktısı ve geçici PostgreSQL üzerinde örnek içerikli (SVG görselli/afişli) sunum ortamı açar; içerikleri, rolleri ve çift başlatma korumasını doğrular |
| `scripts/Import-CoreContent.ps1` | Örnek verilerden ayrı tutulan `scripts/core-real-content.template.json` şablonundaki doğrulanmış gerçek topluluk içeriklerini `-ConfirmRealContent` onayıyla yükler |

**16 Aralık 2026 doğrulama özeti:** .NET SDK üzerinde `dotnet build` ve `dotnet-ef migrations has-pending-model-changes` 0 hata ile tamamlandı. Yalıtılmış PostgreSQL 18 kümesinde `Invoke-LocalAcceptance.ps1` ve `Test-LocalDemo.ps1` tüm kontrollerden **PASS** aldı. Yerleşik Chromium tarayıcıda `1280×800` masaüstü ve `390×844` mobil görünümler incelendi; `/`, `/Projects`, `/Identity/Account/Register`, `/admin/users` ve `/admin/applications` ekranlarında yatay taşma olmadığı (`scrollWidth <= innerWidth`), mobil menünün ve bozuk görsel gizleme korumasının düzgün çalıştığı doğrulandı.

## 5. Teslim ve final gösterimi kontrolü

- **Gösterim senaryosu:** 6–8 dakikalık adım adım canlı sunum ve kod anlatım planı `docs/Gosterim_Akisi.md` belgesindedir.
- **Kişisel belgeler:** Öğrenci numarası ve kişisel çalışma notları içeren yerel DOCX belgeleri açıkça istenmedikçe uzak Git deposuna eklenmez; depoya yalnızca uygulama kodu, otomatik testler ve kurulum/gösterim kılavuzları gönderilir.
- **Dış teslim kontrolleri:** GitHub deposunun (`https://github.com/akalnmehmet/core_portal`) anonim olarak **Public** (`HTTP 200`) olduğu ve `README.md` içindeki Google Drive klasörünün (`https://drive.google.com/drive/folders/1KkMXdNWe5kfElBuY7TF9GPU_Kwzv0tej`) oturum açmadan erişilebilir (`HTTP 200`, `accounts.google.com` yönlendirmesi yok) olduğu doğrulandı.
