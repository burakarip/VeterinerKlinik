using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _context;

    public AsiKayitlariController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Admin tüm hayvanları, diğer kullanıcılar yalnızca kendi hayvanlarını görür
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        var sorgu = _context.EvcilHayvanlar.AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            var id = KullaniciId;
            sorgu = sorgu.Where(h => h.SahipId == id);
        }
        return sorgu;
    }

    // Aşı kayıtları da hayvanın sahibine göre filtrelenir
    private IQueryable<AsiKaydi> ErisilebilirAsilar()
    {
        var sorgu = _context.AsiKayitlari.Include(a => a.EvcilHayvan).AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            var id = KullaniciId;
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == id);
        }
        return sorgu;
    }

    private async Task HayvanListesiniHazirla(int? secili = null)
    {
        var hayvanlar = await ErisilebilirHayvanlar().ToListAsync();
        ViewData["EvcilHayvanId"] = new SelectList(hayvanlar, "Id", "Ad", secili);
    }

    private void TarihKontrol(AsiKaydi asi)
    {
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi < asi.YapildigiTarih)
        {
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi),
                "Sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }
    }

    public async Task<IActionResult> Index()
    {
        return View(await ErisilebilirAsilar().ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var asi = await ErisilebilirAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    public async Task<IActionResult> Create()
    {
        await HayvanListesiniHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi,EvcilHayvanId")] AsiKaydi asiKaydi)
    {
        // Başkasının hayvanına kayıt eklenemez
        if (!await ErisilebilirHayvanlar().AnyAsync(h => h.Id == asiKaydi.EvcilHayvanId))
        {
            return NotFound();
        }

        TarihKontrol(asiKaydi);

        if (ModelState.IsValid)
        {
            _context.Add(asiKaydi);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HayvanListesiniHazirla(asiKaydi.EvcilHayvanId);
        return View(asiKaydi);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var asi = await ErisilebilirAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();
        await HayvanListesiniHazirla(asi.EvcilHayvanId);
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi,EvcilHayvanId")] AsiKaydi form)
    {
        if (id != form.Id) return NotFound();

        var mevcut = await ErisilebilirAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (mevcut == null) return NotFound();

        // Yeni seçilen hayvan da kullanıcıya ait olmalı
        if (!await ErisilebilirHayvanlar().AnyAsync(h => h.Id == form.EvcilHayvanId))
        {
            return NotFound();
        }

        TarihKontrol(form);

        if (ModelState.IsValid)
        {
            mevcut.AsiAdi = form.AsiAdi;
            mevcut.YapildigiTarih = form.YapildigiTarih;
            mevcut.SonrakiDozTarihi = form.SonrakiDozTarihi;
            mevcut.EvcilHayvanId = form.EvcilHayvanId;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HayvanListesiniHazirla(form.EvcilHayvanId);
        return View(form);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var asi = await ErisilebilirAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();
        return View(asi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await ErisilebilirAsilar().FirstOrDefaultAsync(a => a.Id == id);
        if (asi != null)
        {
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}