using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public record UygunSaatler(int VeterinerId, string Veteriner, List<string> Saatler);

public partial class RandevuServisi
{
    // Belirli bir gün için hizmeti verebilecek her veterinerin boş saatlerini döner (15 dakikalık adımlarla).
    // Her aday saat, randevu alırken kullanılan aynı mesai ve çakışma kuralıyla denetlenir.
    public async Task<List<UygunSaatler>?> UygunSaatlerAsync(int hizmetId, DateTime gun)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return null;
        }

        var sonuc = new List<UygunSaatler>();
        var veterinerler = await _context.Veterinerler.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId)).OrderBy(v => v.AdSoyad).ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            var saatler = new List<string>();
            var an = gun.Date.Add(veteriner.MesaiBaslangic.ToTimeSpan());
            var mesaiSonu = gun.Date.Add(veteriner.MesaiBitis.ToTimeSpan());

            while (an.AddMinutes(hizmet.SureDakika) <= mesaiSonu)
            {
                if (await UygunlukKontrolAsync(veteriner, hizmet.SureDakika, an, 0) == null)
                {
                    saatler.Add(an.ToString("HH:mm"));
                }
                an = an.AddMinutes(15);
            }

            sonuc.Add(new UygunSaatler(veteriner.Id, veteriner.AdSoyad, saatler));
        }

        return sonuc;
    }
}
