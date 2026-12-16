using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuServisi _servis;

    public RandevularApiController(RandevuServisi servis)
    {
        _servis = servis;
    }

    private Kullanici Ben => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        User.Identity?.Name ?? string.Empty,
        User.IsInRole("Admin"),
        User.IsInRole("Veteriner"));

    // Servisin sonucunu uygun HTTP durum koduna çevirir
    private IActionResult Hata(RandevuSonucu sonuc) => sonuc.Tur switch
    {
        SonucTuru.Bulunamadi => NotFound(new { mesaj = sonuc.Mesaj }),
        SonucTuru.Yasak => StatusCode(StatusCodes.Status403Forbidden, new { mesaj = sonuc.Mesaj }),
        SonucTuru.Cakisma => Conflict(new { mesaj = sonuc.Mesaj }),
        _ => BadRequest(new { mesaj = sonuc.Mesaj })
    };

    // Örnek: GET /api/randevular?durum=Bekliyor&veterinerId=1&baslangic=2026-12-17&bitis=2026-12-31
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RandevuDto>>> Listele(
        [FromQuery] RandevuDurumu? durum,
        [FromQuery] int? veterinerId,
        [FromQuery] DateTime? baslangic,
        [FromQuery] DateTime? bitis)
    {
        var sorgu = _servis.GorunurRandevular(Ben);

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }
        if (veterinerId.HasValue)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        }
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

        var liste = await sorgu.OrderBy(r => r.Baslangic).ToListAsync();
        return Ok(liste.Select(RandevuDto.Olustur));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _servis.GetirAsync(id, Ben);
        if (randevu == null)
        {
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        }
        return Ok(RandevuDto.Olustur(randevu));
    }

    [HttpPost]
    public async Task<IActionResult> Olustur([FromBody] RandevuOlusturDto dto)
    {
        var sonuc = await _servis.OlusturAsync(Ben, dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value);
        if (!sonuc.Basarili)
        {
            return Hata(sonuc);
        }

        var yeni = await _servis.GetirAsync(sonuc.Randevu!.Id, Ben);
        return CreatedAtAction(nameof(Getir), new { id = yeni!.Id }, RandevuDto.Olustur(yeni));
    }

    [HttpPost("{id:int}/onayla")]
    public Task<IActionResult> Onayla(int id) => Karar(id, true);

    [HttpPost("{id:int}/reddet")]
    public Task<IActionResult> Reddet(int id) => Karar(id, false);

    private async Task<IActionResult> Karar(int id, bool onayla)
    {
        var sonuc = await _servis.KararVerAsync(Ben, id, onayla);
        if (!sonuc.Basarili)
        {
            return Hata(sonuc);
        }
        return Ok(RandevuDto.Olustur(sonuc.Randevu!));
    }
}
