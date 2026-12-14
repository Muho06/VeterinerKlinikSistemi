using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class AsiKaydiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AsiKaydiController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private bool YetkiliMi(string sahipId, string? mevcutUserId)
        {
            return sahipId == mevcutUserId || User.IsInRole("Admin") || User.IsInRole("Veteriner");
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                query = query.Where(a => a.EvcilHayvan!.SahipId == userId);
            }

            var kayitlar = await query.OrderByDescending(a => a.YapildigiTarih).ToListAsync();
            return View(kayitlar);
        }

        public async Task<IActionResult> Create(int? evcilHayvanId)
        {
            await HayvanListesiDoldurAsync(evcilHayvanId);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar,EvcilHayvanId")] AsiKaydi asiKaydi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asiKaydi.EvcilHayvanId);
            var userId = _userManager.GetUserId(User);

            if (hayvan == null || !YetkiliMi(hayvan.SahipId, userId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                _context.Add(asiKaydi);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await HayvanListesiDoldurAsync(asiKaydi.EvcilHayvanId);
            return View(asiKaydi);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(asi.EvcilHayvan!.SahipId, userId)) return Forbid();

            await HayvanListesiDoldurAsync(asi.EvcilHayvanId);
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar,EvcilHayvanId")] AsiKaydi asiKaydi)
        {
            if (id != asiKaydi.Id) return NotFound();

            var mevcut = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (mevcut == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(mevcut.EvcilHayvan!.SahipId, userId)) return Forbid();

            if (ModelState.IsValid)
            {
                mevcut.AsiAdi = asiKaydi.AsiAdi;
                mevcut.YapildigiTarih = asiKaydi.YapildigiTarih;
                mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;
                mevcut.Notlar = asiKaydi.Notlar;
                mevcut.EvcilHayvanId = asiKaydi.EvcilHayvanId;

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await HayvanListesiDoldurAsync(asiKaydi.EvcilHayvanId);
            return View(asiKaydi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(asi.EvcilHayvan!.SahipId, userId)) return Forbid();

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task HayvanListesiDoldurAsync(int? seciliId = null)
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                query = query.Where(e => e.SahipId == userId);
            }

            ViewData["EvcilHayvanId"] = new SelectList(await query.ToListAsync(), "Id", "Ad", seciliId);
        }
    }
}