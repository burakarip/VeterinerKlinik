using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public record AsiTakvimiSonucu(SonucTuru Tur, string Mesaj, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan);

public class AsiServisi
{
    private readonly ApplicationDbContext _context;

    public AsiServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // Admin tüm hayvanları, diğer kullanıcılar yalnızca kendi hayvanlarının aşılarını görür
    public async Task<AsiTakvimiSonucu> AsiTakvimiAsync(Kullanici kullanici, string hayvanAdi)
    {
        var ad = (hayvanAdi ?? string.Empty).Trim();

        var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
        if (!kullanici.AdminMi)
        {
            var id = kullanici.Id;
            hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == id);
        }

        var hayvanlar = (await hayvanSorgu.ToListAsync())
            .Where(h => string.Equals(h.Ad, ad, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (hayvanlar.Count == 0)
        {
            return new AsiTakvimiSonucu(SonucTuru.Bulunamadi,
                $"'{ad}' adında size ait bir evcil hayvan bulunamadı.", new List<AsiKaydi>(), new List<AsiKaydi>());
        }
        if (hayvanlar.Count > 1)
        {
            return new AsiTakvimiSonucu(SonucTuru.GecersizIstek,
                $"'{ad}' adında birden fazla evcil hayvan var, lütfen netleştirin.", new List<AsiKaydi>(), new List<AsiKaydi>());
        }

        var hayvan = hayvanlar[0];
        var kayitlar = await _context.AsiKayitlari.Where(a => a.EvcilHayvanId == hayvan.Id).ToListAsync();
        var bugun = DateTime.Today;

        var gecmis = kayitlar
            .Where(a => a.YapildigiTarih.Date <= bugun)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToList();
        var yaklasan = kayitlar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimiSonucu(SonucTuru.Basarili, $"{hayvan.Ad} için aşı takvimi", gecmis, yaklasan);
    }
}
