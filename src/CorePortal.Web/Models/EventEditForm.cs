using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Yönetici MVC panelinde yerel tarih/saat girişiyle etkinlik oluşturma ve düzenleme formu modeli.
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
