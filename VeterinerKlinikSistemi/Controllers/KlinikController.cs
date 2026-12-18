using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KlinikController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var liste = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            if (klinik.AcilisSaati >= klinik.KapanisSaati)
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (ModelState.IsValid)
            {
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Klinik eklendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(klinik);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            if (id != klinik.Id) return NotFound();

            if (klinik.AcilisSaati >= klinik.KapanisSaati)
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (ModelState.IsValid)
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Klinik güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(klinik);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Klinik silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
