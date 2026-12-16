using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin,Veteriner")]
public class RaporlarApiController : ControllerBase
{
    private readonly RandevuServisi _servis;

    public RaporlarApiController(RandevuServisi servis)
    {
        _servis = servis;
    }

    private Kullanici Ben => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        User.Identity?.Name ?? string.Empty,
        User.IsInRole("Admin"),
        User.IsInRole("Veteriner"));

    // Hizmet türüne göre randevu sayısı ve ciro (yalnızca onaylı ve tamamlanmış randevular).
    // Admin tüm randevuları, veteriner yalnızca kendi randevularını görür.
    // Örnek: GET /api/raporlar/hizmet-ozeti?baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet("hizmet-ozeti")]
    public async Task<ActionResult<IEnumerable<HizmetRaporuDto>>> HizmetOzeti(
        [FromQuery] DateTime? baslangic,
        [FromQuery] DateTime? bitis)
    {
        var sorgu = _servis.GorunurRandevular(Ben)
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic.HasValue)
        {
            var ilk = baslangic.Value.Date;
            sorgu = sorgu.Where(r => r.Baslangic >= ilk);
        }
        if (bitis.HasValue)
        {
            var son = bitis.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        // SQLite ondalık sayılarda SQL toplamı desteklemediği için gruplama bellekte yapılır
        var randevular = await sorgu.ToListAsync();
        var rapor = randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporuDto(g.Key, g.Count(), g.Sum(r => r.Ucret)))
            .OrderByDescending(x => x.Ciro)
            .ToList();

        return Ok(rapor);
    }
}
