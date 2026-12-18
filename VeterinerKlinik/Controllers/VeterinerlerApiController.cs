using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[ApiController]
[Route("api/veterinerler")]
[Authorize]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuServisi _servis;

    public VeterinerlerApiController(ApplicationDbContext context, RandevuServisi servis)
    {
        _context = context;
        _servis = servis;
    }

    // Tüm veteriner hekimler, isteğe bağlı olarak yalnızca belirli bir hizmeti verenler
    // Örnek: GET /api/veterinerler?hizmetId=2
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VeterinerDto>>> Listele([FromQuery] int? hizmetId)
    {
        var sorgu = _context.Veterinerler.Include(v => v.Hizmetler).AsQueryable();

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        }

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
        return Ok(liste.Select(v => new VeterinerDto(
            v.Id,
            v.AdSoyad,
            v.UzmanlikAlani,
            v.MesaiBaslangic.ToString("HH:mm"),
            v.MesaiBitis.ToString("HH:mm"),
            v.Hizmetler.Select(h => h.Ad).ToList())));
    }

    // Belirli bir günde, seçilen hizmet için uygun hekimler ve boş saatleri
    // Örnek: GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-12-29
    [HttpGet("uygun")]
    public async Task<IActionResult> Uygun([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
    {
        if (!tarih.HasValue)
        {
            return BadRequest(new { mesaj = "tarih zorunludur (yyyy-MM-dd)." });
        }

        var liste = await _servis.UygunSaatlerAsync(hizmetId, tarih.Value);
        if (liste == null)
        {
            return NotFound(new { mesaj = "Hizmet bulunamadı." });
        }

        return Ok(liste);
    }
}
