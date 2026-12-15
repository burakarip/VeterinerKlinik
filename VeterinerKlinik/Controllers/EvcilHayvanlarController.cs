using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private readonly ApplicationDbContext _context;

    public EvcilHayvanlarController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Admin tüm hayvanları görür, diğer kullanıcılar yalnızca kendi hayvanlarını
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        var sorgu = _context.EvcilHayvanlar.AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            sorgu = sorgu.Where(h => h.SahipId == KullaniciId);
        }
        return sorgu;
    }

    public async Task<IActionResult> Index()
    {
        return View(await ErisilebilirHayvanlar().ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan evcilHayvan)
    {
        if (ModelState.IsValid)
        {
            evcilHayvan.SahipId = KullaniciId;
            _context.Add(evcilHayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(evcilHayvan);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
    {
        if (id != form.Id) return NotFound();

        var mevcut = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (mevcut == null) return NotFound();

        if (ModelState.IsValid)
        {
            mevcut.Ad = form.Ad;
            mevcut.Tur = form.Tur;
            mevcut.Irk = form.Irk;
            mevcut.DogumTarihi = form.DogumTarihi;
            mevcut.Kilo = form.Kilo;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(form);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan != null)
        {
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}