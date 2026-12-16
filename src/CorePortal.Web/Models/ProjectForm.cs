using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Yönetici paneli ve REST API üzerinden proje ekleme/güncelleme formu modeli.
public class ProjectForm
{
    [Display(Name = "Proje adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(160, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = "";

    [Display(Name = "Proje özeti")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Summary { get; set; } = "";

    [Display(Name = "Proje durumu")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Status { get; set; } = "Planlandı";

    [Display(Name = "Görsel adresi")]
    [Url(ErrorMessage = "Geçerli bir web adresi giriniz.")]
    public string? ImageUrl { get; set; }

    [Display(Name = "GitHub adresi")]
    [Url(ErrorMessage = "Geçerli bir web adresi giriniz.")]
    public string? GitHubUrl { get; set; }

    [Display(Name = "Takım")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir takım seçiniz.")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public int TeamId { get; set; }
}
