# CORE Portal Faz 2 Teknik Dokümanı

## MVC Modülleri Başvurular ve Yönetim Paneli

**Kapsam:** Plan belgesinin 3–6. ve 8. haftalarında yer alan kurumsal vitrin, duyurular, takım/proje/etkinlik filtreleme ve detay sayfaları, görsel/afiş gösterimi, etkinlik ve takım başvuruları, kullanıcı profili (`/profile`) ve Admin panelindeki tüm CRUD, başvuru onay/ret ve kullanıcı listesi ekranları. Bu doküman **16 Aralık 2026** tarihindeki güncel son kod sürümünü açıklar.

## 1. Fazın çıktısı

Ziyaretçilere açık ana sayfa, hakkımızda, duyuru, takım, proje ve etkinlik modülleri; oturum açmış üyelere özel profil ve başvuru akışları; `Admin` rolüne özel içerik yönetimi, başvuru karar merkezi ve kullanıcı dizini tamamlandı. Tüm MVC denetleyicileri ders örneklerindeki gibi açık constructor injection (`private readonly ApplicationDbContext _context;`) kullanır; entity, form ve ViewModel sınıfları `Models/` altında ayrı dosyalarda tutulur.

Mimari akış: Ziyaretçi/Üye → Arama ve Liste/Detay View'ları → Form Modeli ve Türkçe Doğrulama → Controller (`ModelState.IsValid` + İş Kuralları) → PostgreSQL; Admin → `/admin` Paneli → İçerik CRUD, Başvuru Kararları ve Kullanıcı Listesi.

## 2. Herkese açık okuma, arama ve görsel sayfaları

| Modül | Yollar | Denetleyici, ViewModel ve Özellikler |
| --- | --- | --- |
| Ana Sayfa ve Hakkımızda | `/`, `/Home/About` | `HomeController`, `HomeViewModel.cs`; dinamik takım/proje/yaklaşan etkinlik sayaçları, son 3 duyuru ve yaklaşan 3 etkinlik |
| Duyurular | `/Announcements`, `/Announcements/Details/{id}` | `AnnouncementsController`; başlık ve içerikte `ILike` araması, HTML kodlamalı düz metin gösterimi |
| Takımlar | `/Teams`, `/Teams/Details/{id}` | `TeamsController`, `TeamDetailsViewModel.cs`; metin ve çalışma alanı (`field`) filtresi, detayda bağlı projeler ve kişisel başvuru durumu |
| Projeler | `/Projects`, `/Projects/Details/{id}` | `ProjectsController`; metin, takım (`teamId`) ve durum (`status`) birleşik filtresi, `ImageUrl` görsel gösterimi ve açık kaynak GitHub depoları |
| Etkinlikler | `/Events`, `/Events/Details/{id}` | `EventsController`, `EventDetailsViewModel.cs`; metin ve yaklaşan/geçmiş (`period`) filtresi, `PosterUrl` afiş gösterimi ve kontenjan çubuğu |

Tüm okuma sorguları `AsNoTracking()` ile çalışır; bulunmayan kayıtlar `404 NotFound` döndürür. Proje görselleri ve etkinlik afişleri `data-portal-media` özniteliğiyle işaretlenmiştir; `wwwroot/js/site.js` yüklenemeyen veya bozuk bir görsel adresinde ilgili görsel kutusunu otomatik gizleyerek (`d-none`) sayfanın kullanımını korur.

## 3. Kullanıcı profili ve takım başvurusu

- **Profil ve başvuru takibi (`/profile`):** `ProfileController` (`[Authorize]`), oturumdaki kullanıcının yalnızca kendi `EventRegistration` ve `TeamApplication` kayıtlarını `ProfileViewModel.cs` ile yükler. `ProfileForm.cs` yalnızca `FullName` ve `Department` alanlarını kabul eder; istemciden sahte `Role` veya `UserId` gönderilse bile model bağlama bunu yok sayar.
- **Takım başvurusu (`/Teams/Apply/{id}`):** Yalnızca giriş yapmış kullanıcılara açıktır. Kullanıcı daha önce başvurmuşsa `GET` isteği boş form açmak yerine durum mesajıyla detay sayfasına yönlendirir; detay sayfasında tekrar başvuru düğmesi yerine mevcut durum (`Beklemede`, `Onaylandı`, `Reddedildi`) ve profil bağlantısı gösterilir. Ziyaretçiler detay sayfasındaki giriş bağlantısıyla `/Identity/Account/Login?returnUrl=...` üzerinden giriş yaptıktan sonra doğrudan başvuru akışına döner.

| Form modeli ve alan | Türkçe etiket ve doğrulama kuralı |
| --- | --- |
| `TeamApplicationForm.Motivation` | `Motivasyon` — Zorunlu, en az 20, en fazla 2000 karakter |
| `TeamApplicationForm.Skills` | `Yetkinlikler` — Zorunlu, en fazla 1000 karakter |

## 4. Etkinlik başvurusu ve kontenjan bütünlüğü

`POST /Events/Register/{id}` oturum ve antiforgery token zorunluluğu taşır. Eşzamanlı son kontenjan yarışlarını önlemek için PostgreSQL üzerinde `IsolationLevel.Serializable` transaction başlatır ve şu kuralları uygular:

1. Etkinlik mevcut olmalı ve `StartsAt` zamanı geçmemiş olmalıdır.
2. Kullanıcı aynı etkinliğe daha önce başvurmamış olmalıdır (`(EventId, UserId)` benzersiz indeksi ikinci korumadır).
3. `Status != ApplicationStatus.Rejected` olan (bekleyen + onaylı) başvuruların sayısı `Capacity` değerinden küçük olmalıdır.

Ziyaretçilere etkinlik detayında `POST` formu gösterilmez; `/Identity/Account/Login` dönüş bağlantısı `GET /Events/Details/{id}` adresini hedeflediği için giriş sonrasında HTTP 405 hatası oluşmaz.

## 5. Admin paneli, içerik CRUD, başvuru kararları ve kullanıcı listesi

Yönetim denetleyicilerinin tamamı sınıf düzeyinde `[Authorize(Roles = "Admin")]` ile korunur; `Member` rolündeki kullanıcılar `/Identity/Account/AccessDenied` üzerinden `403` alır.

| Yönetim modülü | Yollar | Denetleyici ve Form / ViewModel |
| --- | --- | --- |
| Yönetim özeti | `GET /admin` | `AdminController.Index`, `AdminDashboardViewModel.cs` |
| Kullanıcı listesi | `GET /admin/users` | `AdminController.Users`, `AdminUserRow.cs` (`_userManager.Users` sorgusu; parola özeti/güvenlik damgası içermez) |
| Takım CRUD | `/admin/teams`, `create`, `{id}/edit`, `{id}/delete` | `AdminController`, `TeamForm.cs` |
| Proje CRUD | `/admin/projects`, `create`, `{id}/edit`, `{id}/delete` | `AdminController`, `ProjectForm.cs`, `SelectList` (`ViewBag.Teams`) |
| Etkinlik CRUD | `/admin/events`, `create`, `{id}/edit`, `{id}/delete` | `ContentAdminController`, `EventEditForm.cs` (yerel saat girişi → UTC kayıt; aktif başvuruların altına kontenjan düşürme engeli) |
| Duyuru CRUD | `/admin/announcements`, `create`, `{id}/edit`, `{id}/delete` | `ContentAdminController`, `AnnouncementForm.cs` (yazar ve yayın tarihi sunucuda atanır) |
| Başvuru kararları | `/admin/applications`, `events/{id}/status`, `teams/{id}/status` | `ApplicationsAdminController`, `ApplicationsViewModel.cs` (durum filtresi korunarak onay/ret/beklemeye alma; reddedilen etkinlik başvurusunu yeniden onaylarken `Serializable` kontenjan kontrolü) |

## 6. Ders slaytlarıyla kod eşleştirmesi (Hafta 2–5)

| Ders haftası ve konusu | Slayttaki kavram / örnek | CORE Portal kod karşılığı |
| --- | --- | --- |
| Hafta 2 — Form Doğrulama ve `SelectList` | Data Annotations, `ModelState.IsValid`, `AddModelError`, `SelectList` + `asp-items`, `TempData` | `Models/ProjectForm.cs`, `AdminController.PopulateTeamsAsync`, `Views/Admin/ProjectForm.cshtml`, `_Layout.cshtml` (`TempData["Message"]`) |
| Hafta 3 — İlişkili Veri ve Sorgular | Foreign key (`TeamId`), Navigation property (`Team`), `Include`, `OrderBy`, `FirstOrDefaultAsync`, `FindAsync` | `Models/Project.cs`, `ProjectsController.Index`, `TeamsController.Details`, `AdminController.EditProject` |
| Hafta 4 — ASP.NET Core MVC CRUD | Controller/View adlandırma kuralları, `GET`/`POST` action çiftleri, `[ValidateAntiForgeryToken]`, Tag Helpers (`asp-controller`, `asp-action`, `asp-for`) | `Controllers/AdminController.cs`, `Controllers/ContentAdminController.cs`, `Views/Teams/Apply.cshtml` |
| Hafta 5 — Rol Bazlı Yetkilendirme | `[Authorize]`, `[Authorize(Roles = "Admin")]`, `User.IsInRole("Admin")`, `_userManager.GetUserId(User)`, `_userManager.Users` | `TeamsController.Apply`, `AdminController`, `ApplicationsAdminController`, `Views/Shared/_Layout.cshtml`, `Views/Admin/Users.cshtml` |
