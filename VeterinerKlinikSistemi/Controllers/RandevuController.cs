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

        public RandevuController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (User.IsInRole("Veteriner"))
            {
                sorgu = sorgu.Where(r => r.Veteriner != null && r.Veteriner.UserId == kullaniciId);
            }
            else if (!User.IsInRole("Admin"))
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId);
            }

            var liste = await sorgu.OrderByDescending(r => r.RandevuTarihi).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Create()
        {
            await ListeleriDoldur();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi)
        {
            var kullaniciId = _userManager.GetUserId(User)!;
            bool yoneticiVeyaVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sonuc = await _randevuService.RandevuOlusturAsync(
                evcilHayvanId, veterinerId, hizmetId, randevuTarihi, kullaniciId, yoneticiVeyaVet);

            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", sonuc.Mesaj);
            await ListeleriDoldur();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();
            if (!IslemYetkisiVarMi(randevu)) return Forbid();

            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Onaylandi);
            TempData["Mesaj"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();
            if (!IslemYetkisiVarMi(randevu)) return Forbid();

            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Reddedildi);
            TempData["Mesaj"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();
            if (!IslemYetkisiVarMi(randevu)) return Forbid();

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
        {
            var randevu = await _context.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();
            if (!IslemYetkisiVarMi(randevu)) return Forbid();

            await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu);
            TempData["Mesaj"] = "Muayene notu kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            bool yetkili = User.IsInRole("Admin")
                || (User.IsInRole("Veteriner") && randevu.Veteriner?.UserId == kullaniciId)
                || randevu.EvcilHayvan?.SahipId == kullaniciId;

            if (!yetkili) return Forbid();

            await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.IptalEdildi);
            TempData["Mesaj"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        private bool IslemYetkisiVarMi(Randevu randevu)
        {
            if (User.IsInRole("Admin")) return true;
            return User.IsInRole("Veteriner") && randevu.Veteriner?.UserId == _userManager.GetUserId(User);
        }

        private async Task ListeleriDoldur()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanlar = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                hayvanlar = hayvanlar.Where(e => e.SahipId == kullaniciId);
            }

            ViewData["EvcilHayvanId"] = new SelectList(await hayvanlar.ToListAsync(), "Id", "Ad");
            ViewData["HizmetId"] = new SelectList(await _context.Hizmetler.ToListAsync(), "Id", "Ad");
            ViewData["VeterinerId"] = new SelectList(await _context.Veterinerler.ToListAsync(), "Id", "AdSoyad");
        }
    }
}
