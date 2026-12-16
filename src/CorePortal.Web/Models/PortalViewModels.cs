using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

public record HomeViewModel(int Teams, int Projects, int UpcomingEvents,
    IReadOnlyList<Announcement> Announcements, IReadOnlyList<Event> Events);

public class ProfileForm
{
    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Bölüm")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Department { get; set; }
}

public record ProfileViewModel(ProfileForm Form, string Email,
    IReadOnlyList<EventRegistration> EventRegistrations,
    IReadOnlyList<TeamApplication> TeamApplications);

public class AnnouncementForm
{
    [Display(Name = "Duyuru başlığı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(160, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Title { get; set; } = "";

    [Display(Name = "Duyuru metni")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(4000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Content { get; set; } = "";
}

public class EventEditForm
{
    [Display(Name = "Etkinlik adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(160, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Title { get; set; } = "";

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(4000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Description { get; set; } = "";

    [Display(Name = "Başlangıç tarihi ve saati")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateTime? StartsAtLocal { get; set; }

    [Display(Name = "Konum")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Location { get; set; } = "";

    [Display(Name = "Kontenjan")]
    [Range(1, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public int Capacity { get; set; } = 30;

    [Display(Name = "Afiş adresi")]
    [Url(ErrorMessage = "Geçerli bir web adresi giriniz.")]
    public string? PosterUrl { get; set; }
}

public record ApplicationsViewModel(IReadOnlyList<EventRegistration> Events,
    IReadOnlyList<TeamApplication> Teams, ApplicationStatus? Status);

public record EventDetailsViewModel(Event Event, int Occupied, ApplicationStatus? Status);
public record TeamDetailsViewModel(Team Team, ApplicationStatus? Status);
public record AdminUserRow(string FullName, string Email, string Department, bool EmailConfirmed);

public static class PortalText
{
    public static string Label(this ApplicationStatus status) => status switch
    {
        ApplicationStatus.Pending => "Beklemede",
        ApplicationStatus.Approved => "Onaylandı",
        ApplicationStatus.Rejected => "Reddedildi",
        _ => "Bilinmiyor"
    };

    public static string? Search(string? value) => string.IsNullOrWhiteSpace(value)
        ? null : value.Trim()[..Math.Min(value.Trim().Length, 200)];

    public static string Pattern(string value) => "%" + value.Replace("\\", "\\\\")
        .Replace("%", "\\%").Replace("_", "\\_") + "%";
}
