using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerlerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Veterinerler
        public async Task<IActionResult> Index()
        {
            return View(await _context.Veterinerler.ToListAsync());
        }

        // GET: Veterinerler/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }

        // GET: Veterinerler/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Veterinerler/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,AdSoyad,UzmanlikAlani,Eposta,MesaiBaslangic,MesaiBitis")] Veteriner veteriner)
        {
            if (ModelState.IsValid)
            {
                _context.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(veteriner);
        }

        // GET: Veterinerler/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        // POST: Veterinerler/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,UzmanlikAlani,Eposta,MesaiBaslangic,MesaiBitis")] Veteriner veteriner)
        {
            if (id != veteriner.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(veteriner);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VeterinerExists(veteriner.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(veteriner);
        }

        // GET: Veterinerler/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }

        // POST: Veterinerler/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool VeterinerExists(int id)
        {
            return _context.Veterinerler.Any(e => e.Id == id);
        }
    }
}
