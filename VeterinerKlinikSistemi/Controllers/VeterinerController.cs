using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .ToListAsync();

            return View(veterinerler);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            ViewBag.TumHizmetler = await _context.Hizmetler
                .Where(h => h.KlinikId == veteriner.KlinikId)
                .ToListAsync();

            return View(veteriner);
        }

        public IActionResult Create()
        {
            ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AdSoyad,UzmanlikAlani,Biyografi,KlinikId")] Veteriner veteriner)
        {
            if (ModelState.IsValid)
            {
                _context.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null) return NotFound();

            ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,UzmanlikAlani,Biyografi,KlinikId,UserId")] Veteriner veteriner)
        {
            if (id != veteriner.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["KlinikId"] = new SelectList(_context.Klinikler, "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(int veterinerId, int hizmetId)
        {
            var mevcut = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!mevcut)
            {
                _context.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veterinerId,
                    HizmetId = hizmetId
                });
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetKaldir(int veterinerId, int hizmetId)
        {
            var kayit = await _context.VeterinerHizmetler
                .FirstOrDefaultAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (kayit != null)
            {
                _context.VeterinerHizmetler.Remove(kayit);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
        {
            if (baslangicSaati < bitisSaati)
            {
                _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = veterinerId,
                    Gun = gun,
                    BaslangicSaati = baslangicSaati,
                    BitisSaati = bitisSaati
                });
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
        {
            var musaitlik = await _context.VeterinerMusaitlikler.FindAsync(id);
            if (musaitlik != null)
            {
                _context.VeterinerMusaitlikler.Remove(musaitlik);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id = veterinerId });
        }
    }
}