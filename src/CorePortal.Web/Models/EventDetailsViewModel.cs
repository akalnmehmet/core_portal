namespace CorePortal.Web.Models;

// Etkinlik detay sayfasına etkinlik bilgisini, dolu kontenjanı ve oturumdaki kullanıcının başvuru durumunu taşır.
public record EventDetailsViewModel(
    Event Event,
    int Occupied,
    ApplicationStatus? Status);
