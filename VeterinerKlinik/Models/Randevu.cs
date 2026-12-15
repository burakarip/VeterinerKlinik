using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi,
    Tamamlandi
}

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [ValidateNever]
    [Display(Name = "Evcil Hayvan")]
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [ValidateNever]
    [Display(Name = "Hizmet")]
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [ValidateNever]
    [Display(Name = "Veteriner")]
    public Veteriner? Veteriner { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Randevu Zamanı")]
    public DateTime Baslangic { get; set; }

    // Randevu anındaki hizmet süresi ve ücreti saklanır
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(1000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [NotMapped]
    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}
