using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IRandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                query = query.Where(r => r.EvcilHayvan!.SahipId == userId);
            }

            var randevular = await query.OrderByDescending(r => r.RandevuTarihi).ToListAsync();
            return View(randevular);
        }

        public async Task<IActionResult> Create()
        {
            await FormListeleriniDoldurAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi)
        {
            var userId = _userManager.GetUserId(User)!;
            bool yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sonuc = await _randevuService.RandevuOlusturAsync(
                evcilHayvanId, veterinerId, hizmetId, randevuTarihi, userId, yetkiliMi);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await FormListeleriniDoldurAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Onaylandi);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Reddedildi);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();
            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
        {
            await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && randevu.EvcilHayvan!.SahipId != userId)
                return Forbid();

            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.IptalEdildi);
            return RedirectToAction(nameof(Index));
        }

        private async Task FormListeleriniDoldurAsync()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanQuery = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                hayvanQuery = hayvanQuery.Where(e => e.SahipId == userId);
            }

            ViewData["EvcilHayvanId"] = new SelectList(await hayvanQuery.ToListAsync(), "Id", "Ad");
            ViewData["HizmetId"] = new SelectList(await _context.Hizmetler.ToListAsync(), "Id", "Ad");
            ViewData["VeterinerId"] = new SelectList(await _context.Veterinerler.ToListAsync(), "Id", "AdSoyad");
        }
    }
}