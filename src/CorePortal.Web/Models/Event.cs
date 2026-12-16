using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Topluluk etkinliklerini temsil eden veritabanı varlığı (Events tablosu).
public class Event
{
    public int Id { get; set; }

    [Display(Name = "Etkinlik adı")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(160, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Title { get; set; } = "";

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(4000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Description { get; set; } = "";

    [Display(Name = "Başlangıç tarihi ve saati")]
    [DataType(DataType.DateTime)]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateTime StartsAt { get; set; }

    [Display(Name = "Konum")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Location { get; set; } = "";

    [Display(Name = "Kontenjan")]
    [Range(1, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public int Capacity { get; set; }

    [Display(Name = "Afiş adresi")]
    [Url(ErrorMessage = "Geçerli bir web adresi giriniz.")]
    public string? PosterUrl { get; set; }

    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();
}
