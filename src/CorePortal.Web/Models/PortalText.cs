namespace CorePortal.Web.Models;

// Başvuru durumu etiketleri ve güvenli arama metni biçimlendirme yardımcıları.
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
        ? null
        : value.Trim()[..Math.Min(value.Trim().Length, 200)];

    public static string Pattern(string value) => "%" + value
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_") + "%";
}
