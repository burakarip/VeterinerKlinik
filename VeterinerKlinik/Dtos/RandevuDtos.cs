using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos;

// API'nin döndürdüğü randevu bilgisi (entity yerine)
public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvan { get; set; } = string.Empty;
    public string Hizmet { get; set; } = string.Empty;
    public string Veteriner { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }

    public static RandevuDto Olustur(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvan = r.EvcilHayvan?.Ad ?? string.Empty,
        Hizmet = r.Hizmet?.Ad ?? string.Empty,
        Veteriner = r.Veteriner?.AdSoyad ?? string.Empty,
        Baslangic = r.Baslangic,
        Bitis = r.Bitis,
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum.ToString(),
        MuayeneNotu = r.MuayeneNotu
    };
}

// Randevu oluşturmak için istemcinin göndereceği bilgi
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçilmelidir.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçilmelidir.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner seçilmelidir.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }
}

public record HizmetRaporuDto(string Hizmet, int RandevuSayisi, decimal Ciro);
