using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly RandevuServisi _servis;
    private readonly ApplicationDbContext _context;

    public RandevularController(RandevuServisi servis, ApplicationDbContext context)
    {
        _servis = servis;
        _context = context;
    }

    private Kullanici Ben => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier)!,
        User.Identity?.Name ?? string.Empty,
        User.IsInRole("Admin"),
        User.IsInRole("Veteriner"));

    private void Bildir(RandevuSonucu sonuc)
    {
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
    }

    private async Task ListeleriHazirla(Randevu? secili = null)
    {
        var hayvanlar = await _servis.GorunurHayvanlar(Ben).OrderBy(h => h.Ad).ToListAsync();
        ViewData["EvcilHayvanId"] = new SelectList(hayvanlar, "Id", "Ad", secili?.EvcilHayvanId);

        var hizmetler = (await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)" });
        ViewData["HizmetId"] = new SelectList(hizmetler, "Id", "Metin", secili?.HizmetId);

        var veterinerler = (await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync())
            .Select(v => new
            {
                v.Id,
                Metin = $"{v.AdSoyad} - {v.UzmanlikAlani} ({v.MesaiBaslangic.ToString("HH:mm")}-{v.MesaiBitis.ToString("HH:mm")})"
            });
        ViewData["VeterinerId"] = new SelectList(veterinerler, "Id", "Metin", secili?.VeterinerId);
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _servis.GorunurRandevular(Ben).OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var randevu = await _servis.GetirAsync(id.Value, Ben);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    public async Task<IActionResult> Create()
    {
        await ListeleriHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,HizmetId,VeterinerId,Baslangic")] Randevu randevu)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _servis.OlusturAsync(Ben, randevu.EvcilHayvanId, randevu.HizmetId, randevu.VeterinerId, randevu.Baslangic);
            if (sonuc.Basarili)
            {
                Bildir(sonuc);
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await ListeleriHazirla(randevu);
        return View(randevu);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var randevu = await _servis.GetirAsync(id.Value, Ben);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DateTime baslangic)
    {
        var sonuc = await _servis.SaatDegistirAsync(Ben, id, baslangic);
        if (sonuc.Basarili)
        {
            Bildir(sonuc);
            return RedirectToAction(nameof(Index));
        }

        var randevu = await _servis.GetirAsync(id, Ben);
        if (randevu == null) return NotFound();
        ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Karar(int id, bool onayla)
    {
        Bildir(await _servis.KararVerAsync(Ben, id, onayla));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, string muayeneNotu)
    {
        Bildir(await _servis.TamamlaAsync(Ben, id, muayeneNotu));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await _servis.SilAsync(Ben, id));
        return RedirectToAction(nameof(Index));
    }
}
