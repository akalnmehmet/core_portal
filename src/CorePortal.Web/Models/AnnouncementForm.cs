using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Yönetici panelinde duyuru ekleme ve düzenleme formu modeli.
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
