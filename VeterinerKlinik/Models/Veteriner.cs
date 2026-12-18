using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public class Veteriner : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta (giriş hesabı)")]
    public string Eposta { get; set; } = string.Empty;

    [DataType(DataType.Time)]
    [Display(Name = "Mesai Başlangıcı")]
    public TimeOnly MesaiBaslangic { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Mesai Bitişi")]
    public TimeOnly MesaiBitis { get; set; }

    // Hekimin verebildiği hizmetler (çoka çok ilişki)
    [ValidateNever]
    [Display(Name = "Verdiği Hizmetler")]
    public List<Hizmet> Hizmetler { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MesaiBitis <= MesaiBaslangic)
        {
            yield return new ValidationResult(
                "Mesai bitişi, başlangıçtan sonra olmalıdır.",
                new[] { nameof(MesaiBitis) });
        }
    }
}
