using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret geçersiz.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Bu hizmeti verebilen veteriner hekimler (çoka çok ilişki)
    [ValidateNever]
    public List<Veteriner> Veterinerler { get; set; } = new();
}
