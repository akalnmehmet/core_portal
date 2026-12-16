using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Topluluk genel duyurularını temsil eden veritabanı varlığı (Announcements tablosu).
public class Announcement
{
    public int Id { get; set; }

    [Display(Name = "Duyuru başlığı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(160, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Title { get; set; } = "";

    [Display(Name = "Duyuru metni")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(4000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Content { get; set; } = "";

    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
    public string AuthorId { get; set; } = "";
    public ApplicationUser Author { get; set; } = null!;
}
