using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// Bu araçlar MVC sayfaları ve REST API ile aynı servisleri (RandevuServisi, AsiServisi) kullanır.
// Araçlar, MCP anahtarının sahibi olan kullanıcının yetkisiyle çalışır.
[McpServerToolType]
public static class VeterinerMcpAraclari
{
    private static Kullanici Kim(ClaimsPrincipal user) => new(
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
        user.Identity?.Name ?? string.Empty,
        user.IsInRole("Admin"),
        user.IsInRole("Veteriner"));

    private static async Task<(EvcilHayvan? Hayvan, string? Hata)> HayvanBul(RandevuServisi servis, Kullanici kim, string hayvanAdi)
    {
        var ad = (hayvanAdi ?? string.Empty).Trim();
        var eslesen = (await servis.GorunurHayvanlar(kim).ToListAsync())
            .Where(h => string.Equals(h.Ad, ad, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (eslesen.Count == 0)
        {
            return (null, $"'{ad}' adında size ait bir evcil hayvan bulunamadı.");
        }
        if (eslesen.Count > 1)
        {
            return (null, $"'{ad}' adında birden fazla evcil hayvan var, lütfen netleştirin.");
        }
        return (eslesen[0], null);
    }

    [McpServerTool(Name = "hizmet_ve_veteriner_listesi"),
     Description("Kliniğin sunduğu hizmetleri (numara, süre, ücret) ve veteriner hekimleri (numara, uzmanlık, mesai saatleri) listeler. Diğer araçlarda kullanılacak numaraları öğrenmek için ilk bu araç çağrılır.")]
    public static async Task<string> HizmetVeVeterinerListesi(ApplicationDbContext db)
    {
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Id).ToListAsync();
        var veterinerler = await db.Veterinerler.OrderBy(v => v.Id).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Hizmetler:");
        foreach (var h in hizmetler)
        {
            sb.AppendLine($"- Numara {h.Id}: {h.Ad}, {h.SureDakika} dakika, {h.Ucret:N2} TL");
        }
        sb.AppendLine("Veteriner hekimler:");
        foreach (var v in veterinerler)
        {
            sb.AppendLine($"- Numara {v.Id}: {v.AdSoyad}, {v.UzmanlikAlani}, mesai {v.MesaiBaslangic:HH:mm}-{v.MesaiBitis:HH:mm}");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler"),
     Description("Seçilen hizmet için verilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler.")]
    public static async Task<string> UygunSaatlerAraci(
        RandevuServisi servis,
        [Description("Hizmet numarası (hizmet_ve_veteriner_listesi aracından alınır)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde. Örnek: 2026-12-22")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-22";
        }

        var liste = await servis.UygunSaatlerAsync(hizmetId, gun);
        if (liste == null)
        {
            return "Hizmet bulunamadı.";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"{gun:dd.MM.yyyy} günü için boş saatler:");
        foreach (var v in liste)
        {
            sb.AppendLine(v.Saatler.Count == 0
                ? $"- {v.Veteriner} (numara {v.VeterinerId}): müsait saat yok"
                : $"- {v.Veteriner} (numara {v.VeterinerId}): {string.Join(", ", v.Saatler)}");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi"),
     Description("Evcil hayvanın geçmiş aşılarını ve yaklaşan (sonraki doz) aşılarını döner. Örnek soru: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public static async Task<string> AsiTakvimiAraci(
        ClaimsPrincipal user,
        AsiServisi asiServisi,
        [Description("Evcil hayvanın adı")] string hayvanAdi)
    {
        var sonuc = await asiServisi.AsiTakvimiAsync(Kim(user), hayvanAdi);
        if (!sonuc.Tur.Equals(SonucTuru.Basarili))
        {
            return sonuc.Mesaj;
        }

        var sb = new StringBuilder();
        sb.AppendLine(sonuc.Mesaj);
        sb.AppendLine("Geçmiş aşılar:");
        if (sonuc.Gecmis.Count == 0) sb.AppendLine("- kayıt yok");
        foreach (var a in sonuc.Gecmis)
        {
            sb.AppendLine($"- {a.AsiAdi}: {a.YapildigiTarih:dd.MM.yyyy}");
        }
        sb.AppendLine("Yaklaşan aşılar:");
        if (sonuc.Yaklasan.Count == 0) sb.AppendLine("- planlanmış sonraki doz yok");
        foreach (var a in sonuc.Yaklasan)
        {
            sb.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi:dd.MM.yyyy} (sonraki doz)");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur"),
     Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Veteriner mesaisi dışındaki ya da başka bir randevuyla çakışan saatlerde nedenini açıklar.")]
    public static async Task<string> RandevuOlusturAraci(
        ClaimsPrincipal user,
        RandevuServisi servis,
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner numarası")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde. Örnek: 2026-12-22T11:00")] string baslangic)
    {
        var kim = Kim(user);

        if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
        {
            return "Başlangıç zamanı yyyy-MM-ddTHH:mm biçiminde olmalıdır. Örnek: 2026-12-22T11:00";
        }

        var (hayvan, hata) = await HayvanBul(servis, kim, hayvanAdi);
        if (hayvan == null)
        {
            return hata!;
        }

        var sonuc = await servis.OlusturAsync(kim, hayvan.Id, hizmetId, veterinerId, zaman);
        if (!sonuc.Basarili)
        {
            return $"Randevu oluşturulamadı: {sonuc.Mesaj}";
        }

        var r = sonuc.Randevu!;
        return $"{sonuc.Mesaj} Randevu no: {r.Id}, {hayvan.Ad}, {r.Baslangic:dd.MM.yyyy HH:mm}-{r.Bitis:HH:mm}, ücret {r.Ucret:N2} TL, durum: {r.Durum}.";
    }

    [McpServerTool(Name = "randevularim"),
     Description("Kullanıcının görebildiği randevuları (hayvan, hizmet, veteriner, zaman, durum) listeler.")]
    public static async Task<string> RandevularimAraci(ClaimsPrincipal user, RandevuServisi servis)
    {
        var liste = await servis.GorunurRandevular(Kim(user)).OrderByDescending(r => r.Baslangic).Take(20).ToListAsync();
        if (liste.Count == 0)
        {
            return "Kayıtlı randevunuz yok.";
        }

        var sb = new StringBuilder();
        foreach (var r in liste)
        {
            sb.AppendLine($"- No {r.Id}: {r.EvcilHayvan?.Ad}, {r.Hizmet?.Ad}, {r.Veteriner?.AdSoyad}, {r.Baslangic:dd.MM.yyyy HH:mm}-{r.Bitis:HH:mm}, durum: {r.Durum}");
        }
        return sb.ToString();
    }
}
