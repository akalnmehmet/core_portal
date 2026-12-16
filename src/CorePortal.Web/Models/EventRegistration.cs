namespace CorePortal.Web.Models;

// Kullanıcının bir etkinliğe yaptığı başvuruyu temsil eder (EventRegistrations tablosu).
public class EventRegistration
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
}
