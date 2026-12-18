using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class McpAnahtariController : Controller
{
    private readonly ApplicationDbContext _context;

    public McpAnahtariController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var id = KullaniciId;
        var kayit = await _context.McpAnahtarlari.FirstOrDefaultAsync(a => a.KullaniciId == id);
        ViewBag.Olusturma = kayit?.Olusturma;
        ViewBag.Adres = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var id = KullaniciId;
        var eskiler = await _context.McpAnahtarlari.Where(a => a.KullaniciId == id).ToListAsync();
        _context.McpAnahtarlari.RemoveRange(eskiler);

        var anahtar = AnahtarUretici.Uret();
        _context.McpAnahtarlari.Add(new McpAnahtari
        {
            KullaniciId = id,
            AnahtarHash = AnahtarUretici.Hashle(anahtar),
            Olusturma = DateTime.Now
        });
        await _context.SaveChangesAsync();

        // Anahtar yalnızca bu bir kez gösterilir
        TempData["YeniAnahtar"] = anahtar;
        return RedirectToAction(nameof(Index));
    }
}
