namespace CorePortal.Web.Models;

// Profil ekranında kullanıcı formunu, e-posta adresini ve kişisel başvuruları bir arada taşır.
public record ProfileViewModel(
    ProfileForm Form,
    string Email,
    IReadOnlyList<EventRegistration> EventRegistrations,
    IReadOnlyList<TeamApplication> TeamApplications);
