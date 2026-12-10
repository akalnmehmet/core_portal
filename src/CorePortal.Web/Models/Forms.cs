using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

public class TeamApplicationForm
{
    [Display(Name = "Motivasyon")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string Motivation { get; set; } = "";

    [Display(Name = "Yetkinlikler")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Skills { get; set; } = "";
}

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

public class EventForm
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
}
