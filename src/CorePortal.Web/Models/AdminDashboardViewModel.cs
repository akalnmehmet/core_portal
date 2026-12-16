namespace CorePortal.Web.Models;

// Yönetim paneli özet ekranındaki sayaçları taşır.
public record AdminDashboardViewModel(
    int Teams,
    int Projects,
    int PendingEventRegistrations,
    int PendingTeamApplications);
