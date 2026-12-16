namespace CorePortal.Web.Models;

// Yönetici başvuru ekranındaki etkinlik/takım başvurularını ve seçili durum filtresini taşır.
public record ApplicationsViewModel(
    IReadOnlyList<EventRegistration> Events,
    IReadOnlyList<TeamApplication> Teams,
    ApplicationStatus? Status);
