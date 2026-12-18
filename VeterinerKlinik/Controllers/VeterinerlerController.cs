using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinerlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    private async Task HizmetleriHazirla(IEnumerable<int>? secili = null)
    {
        ViewBag.TumHizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetler = new HashSet<int>(secili ?? Enumerable.Empty<int>());
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.Veterinerler.Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var veteriner = await _context.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    public async Task<IActionResult> Create()
    {
        await HizmetleriHazirla();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AdSoyad,UzmanlikAlani,Eposta,MesaiBaslangic,MesaiBitis")] Veteriner veteriner, int[] hizmetIdleri)
    {
        hizmetIdleri ??= Array.Empty<int>();

        if (ModelState.IsValid)
        {
            veteriner.Hizmetler = await _context.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();
            _context.Add(veteriner);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HizmetleriHazirla(hizmetIdleri);
        return View(veteriner);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var veteriner = await _context.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        await HizmetleriHazirla(veteriner.Hizmetler.Select(h => h.Id));
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,UzmanlikAlani,Eposta,MesaiBaslangic,MesaiBitis")] Veteriner form, int[] hizmetIdleri)
    {
        if (id != form.Id) return NotFound();
        hizmetIdleri ??= Array.Empty<int>();

        var mevcut = await _context.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (mevcut == null) return NotFound();

        if (ModelState.IsValid)
        {
            mevcut.AdSoyad = form.AdSoyad;
            mevcut.UzmanlikAlani = form.UzmanlikAlani;
            mevcut.Eposta = form.Eposta;
            mevcut.MesaiBaslangic = form.MesaiBaslangic;
            mevcut.MesaiBitis = form.MesaiBitis;

            mevcut.Hizmetler.Clear();
            var secilenler = await _context.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();
            foreach (var hizmet in secilenler)
            {
                mevcut.Hizmetler.Add(hizmet);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await HizmetleriHazirla(hizmetIdleri);
        return View(form);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _context.Veterinerler.FindAsync(id);
        if (veteriner != null)
        {
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
