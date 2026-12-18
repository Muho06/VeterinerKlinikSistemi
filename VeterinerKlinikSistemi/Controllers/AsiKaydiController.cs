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

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);
            bool yoneticiVeyaVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            var sorgu = _context.AsiKayitlari.Include(a => a.EvcilHayvan).AsQueryable();

            if (!yoneticiVeyaVet)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
            }

            var liste = await sorgu.OrderByDescending(a => a.YapildigiTarih).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            if (kayit.EvcilHayvan!.SahipId != kullaniciId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
                return Forbid();

            return View(kayit);
        }

        public async Task<IActionResult> Create(int? evcilHayvanId)
        {
            await HayvanlariYukle(evcilHayvanId);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar,EvcilHayvanId")] AsiKaydi model)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            var kullaniciId = _userManager.GetUserId(User);

            if (hayvan == null || (hayvan.SahipId != kullaniciId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner")))
                return Forbid();

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(model);
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Aşı kaydı eklendi.";
                return RedirectToAction(nameof(Index));
            }

            await HayvanlariYukle(model.EvcilHayvanId);
            return View(model);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            if (kayit.EvcilHayvan!.SahipId != kullaniciId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
                return Forbid();

            await HayvanlariYukle(kayit.EvcilHayvanId);
            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi,Notlar,EvcilHayvanId")] AsiKaydi model)
        {
            if (id != model.Id) return NotFound();

            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            bool yoneticiVeyaVet = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            if (!yoneticiVeyaVet && kayit.EvcilHayvan!.SahipId != kullaniciId)
                return Forbid();

            var secilenHayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (secilenHayvan == null || (!yoneticiVeyaVet && secilenHayvan.SahipId != kullaniciId))
                return Forbid();

            if (ModelState.IsValid)
            {
                kayit.AsiAdi = model.AsiAdi;
                kayit.YapildigiTarih = model.YapildigiTarih;
                kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
                kayit.Notlar = model.Notlar;
                kayit.EvcilHayvanId = model.EvcilHayvanId;

                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            await HayvanlariYukle(model.EvcilHayvanId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null) return NotFound();

            var kullaniciId = _userManager.GetUserId(User);
            if (kayit.EvcilHayvan!.SahipId != kullaniciId && !User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
                return Forbid();

            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task HayvanlariYukle(int? secili = null)
        {
            var kullaniciId = _userManager.GetUserId(User);
            var hayvanlar = _context.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                hayvanlar = hayvanlar.Where(e => e.SahipId == kullaniciId);
            }

            ViewData["EvcilHayvanId"] = new SelectList(await hayvanlar.ToListAsync(), "Id", "Ad", secili);
        }
    }
}
