using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CorePortal.Web.Models;

// IdentityUser sınıfına öğrencinin ad soyad ve bölüm alanlarını ekleyen kullanıcı varlığı.
public class ApplicationUser : IdentityUser
{
    [Display(Name = "Ad soyad")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? FullName { get; set; }

    [Display(Name = "Bölüm")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Department { get; set; }
}
