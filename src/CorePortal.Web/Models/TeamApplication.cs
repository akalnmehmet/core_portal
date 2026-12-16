using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Öğrencinin bir Ar-Ge takımına yaptığı üyelik başvurusunu temsil eder (TeamApplications tablosu).
public class TeamApplication
{
    public int Id { get; set; }
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    [Display(Name = "Motivasyon")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string Motivation { get; set; } = "";

    [Display(Name = "Yetkinlikler")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Skills { get; set; } = "";

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
}
