using System.ComponentModel.DataAnnotations;

namespace CorePortal.Web.Models;

// Kullanıcının profil sayfasından yalnızca ad soyad ve bölüm bilgilerini güncellemesini sağlayan form modeli.
public class ProfileForm
{
    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Bölüm")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Department { get; set; }
}
