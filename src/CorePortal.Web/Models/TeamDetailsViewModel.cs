namespace CorePortal.Web.Models;

// Takım detay sayfasına takım/proje bilgilerini ve oturumdaki kullanıcının başvuru durumunu taşır.
public record TeamDetailsViewModel(
    Team Team,
    ApplicationStatus? Status);
