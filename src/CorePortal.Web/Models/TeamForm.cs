using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Yönetici panelinde takım ekleme ve düzenleme formu modeli.
public class TeamForm
{
    [Display(Name = "Takım adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(120, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = "";

    [Display(Name = "Çalışma alanı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(120, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Field { get; set; } = "";

    [Display(Name = "Kuruluş yılı")]
    [Range(1900, 2200, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public int FoundedYear { get; set; }

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(4000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Description { get; set; } = "";
}
