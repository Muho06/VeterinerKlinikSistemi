using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HizmetController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var liste = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            return View(liste);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null) return NotFound();

            return View(hizmet);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
        {
            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet eklendi.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
        {
            if (id != hizmet.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null) return NotFound();

            return View(hizmet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet != null)
            {
                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
