namespace CorePortal.Web.Models;

// Ana sayfadaki istatistikleri, son duyuruları ve yaklaşan etkinlikleri görünüme taşır.
public record HomeViewModel(
    int Teams,
    int Projects,
    int UpcomingEvents,
    IReadOnlyList<Announcement> Announcements,
    IReadOnlyList<Event> Events);
