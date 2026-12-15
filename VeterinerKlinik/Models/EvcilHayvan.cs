using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // Hayvanın sahibi (giriş yapmış kullanıcının Id'si). Formdan gelmez, sunucuda atanır.
    [ValidateNever]
    public string SahipId { get; set; } = string.Empty;
}