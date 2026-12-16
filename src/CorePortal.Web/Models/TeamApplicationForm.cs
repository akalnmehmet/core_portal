using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Öğrencinin takım başvurusunda gönderebildiği alanları sınırlandıran form modeli.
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
