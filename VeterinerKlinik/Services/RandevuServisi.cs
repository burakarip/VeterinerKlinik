using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// İşlemi yapan kullanıcının bilgileri. MVC, API ve MCP aynı yapıyı kullanır.
public record Kullanici(string Id, string Eposta, bool AdminMi, bool VeterinerMi);

public enum SonucTuru
{
    Basarili,
    GecersizIstek,
    Bulunamadi,
    Yasak,
    Cakisma
}

public record RandevuSonucu(SonucTuru Tur, string Mesaj, Randevu? Randevu = null)
{
    public bool Basarili => Tur == SonucTuru.Basarili;
}

public class RandevuServisi
{
    private readonly ApplicationDbContext _context;

    public RandevuServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // Admin hepsini, veteriner yalnızca kendi randevularını, üye yalnızca kendi hayvanlarının randevularını görür
    public IQueryable<Randevu> GorunurRandevular(Kullanici kullanici)
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (kullanici.AdminMi)
        {
            return sorgu;
        }

        if (kullanici.VeterinerMi)
        {
            var eposta = kullanici.Eposta.ToLower();
            return sorgu.Where(r => r.Veteriner!.Eposta.ToLower() == eposta);
        }

        var id = kullanici.Id;
        return sorgu.Where(r => r.EvcilHayvan!.SahipId == id);
    }

    public async Task<Randevu?> GetirAsync(int id, Kullanici kullanici)
    {
        return await GorunurRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<RandevuSonucu> OlusturAsync(Kullanici kullanici, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        // Üye yalnızca kendi hayvanına randevu alabilir
        var hayvanSorgu = _context.EvcilHayvanlar.Where(h => h.Id == evcilHayvanId);
        if (!kullanici.AdminMi)
        {
            var id = kullanici.Id;
            hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == id);
        }
        var hayvan = await hayvanSorgu.FirstOrDefaultAsync();
        if (hayvan == null)
        {
            return new RandevuSonucu(SonucTuru.Bulunamadi, "Evcil hayvan bulunamadı.");
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return new RandevuSonucu(SonucTuru.Bulunamadi, "Hizmet bulunamadı.");
        }

        var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
        if (veteriner == null)
        {
            return new RandevuSonucu(SonucTuru.Bulunamadi, "Veteriner bulunamadı.");
        }

        if (baslangic <= DateTime.Now)
        {
            return new RandevuSonucu(SonucTuru.GecersizIstek, "Randevu zamanı gelecekte olmalıdır.");
        }

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // Müsaitlik: randevu aynı gün ve hekimin mesai saatleri içinde bitmelidir
        var baslangicSaati = TimeOnly.FromDateTime(baslangic);
        var bitisSaati = TimeOnly.FromDateTime(bitis);
        if (bitis.Date != baslangic.Date || baslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
        {
            return new RandevuSonucu(SonucTuru.GecersizIstek,
                $"{veteriner.AdSoyad} yalnızca {veteriner.MesaiBaslangic.ToString("HH:mm")} - {veteriner.MesaiBitis.ToString("HH:mm")} saatleri arasında müsaittir. " +
                $"Seçtiğiniz hizmet {hizmet.SureDakika} dakika sürmektedir.");
        }

        // Çakışma: aynı günkü bekleyen ve onaylı randevularla süre dahil kesişim kontrolü
        var gunBasi = baslangic.Date;
        var gunSonu = gunBasi.AddDays(1);
        var ayniGunRandevular = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu)
            .ToListAsync();

        var cakisan = ayniGunRandevular.FirstOrDefault(r => baslangic < r.Bitis && r.Baslangic < bitis);
        if (cakisan != null)
        {
            return new RandevuSonucu(SonucTuru.Cakisma,
                $"Bu saat dolu: {veteriner.AdSoyad}, {cakisan.Baslangic.ToString("HH:mm")} - {cakisan.Bitis.ToString("HH:mm")} arasında başka bir randevuya sahip.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = veteriner.Id,
            Baslangic = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return new RandevuSonucu(SonucTuru.Basarili, "Randevu oluşturuldu, onay bekliyor.", randevu);
    }

    // Admin veya ilgili veteriner bekleyen randevuyu onaylar ya da reddeder
    public async Task<RandevuSonucu> KararVerAsync(Kullanici kullanici, int id, bool onayla)
    {
        if (!kullanici.AdminMi && !kullanici.VeterinerMi)
        {
            return new RandevuSonucu(SonucTuru.Yasak, "Bu işlem için yetkiniz yok.");
        }

        var randevu = await GetirAsync(id, kullanici);
        if (randevu == null)
        {
            return new RandevuSonucu(SonucTuru.Bulunamadi, "Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return new RandevuSonucu(SonucTuru.GecersizIstek, "Yalnızca bekleyen randevular onaylanabilir veya reddedilebilir.");
        }

        randevu.Durum = onayla ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi;
        await _context.SaveChangesAsync();

        return new RandevuSonucu(SonucTuru.Basarili, onayla ? "Randevu onaylandı." : "Randevu reddedildi.", randevu);
    }

    // Hekim onaylı randevuyu tamamlar ve muayene notu girer
    public async Task<RandevuSonucu> TamamlaAsync(Kullanici kullanici, int id, string muayeneNotu)
    {
        if (!kullanici.AdminMi && !kullanici.VeterinerMi)
        {
            return new RandevuSonucu(SonucTuru.Yasak, "Bu işlem için yetkiniz yok.");
        }

        var randevu = await GetirAsync(id, kullanici);
        if (randevu == null)
        {
            return new RandevuSonucu(SonucTuru.Bulunamadi, "Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return new RandevuSonucu(SonucTuru.GecersizIstek, "Yalnızca onaylı randevular tamamlanabilir.");
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            return new RandevuSonucu(SonucTuru.GecersizIstek, "Muayene notu boş olamaz.");
        }

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = muayeneNotu.Trim();
        await _context.SaveChangesAsync();

        return new RandevuSonucu(SonucTuru.Basarili, "Randevu tamamlandı.", randevu);
    }
}
