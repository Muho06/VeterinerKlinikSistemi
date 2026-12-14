using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private bool YetkiliMi(string sahipId, string? mevcutUserId)
        {
            return sahipId == mevcutUserId || User.IsInRole("Admin") || User.IsInRole("Veteriner");
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                query = query.Where(e => e.SahipId == userId);
            }

            var liste = await query.OrderBy(e => e.Ad).ToListAsync();
            return View(liste);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .Include(e => e.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(hayvan.SahipId, userId)) return Forbid();

            return View(hayvan);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan evcilHayvan, IFormFile? fotograf)
        {
            var userId = _userManager.GetUserId(User);
            evcilHayvan.SahipId = userId!;
            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                if (fotograf != null && fotograf.Length > 0)
                {
                    evcilHayvan.FotografUrl = await FotografKaydetAsync(fotograf);
                }

                _context.Add(evcilHayvan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(evcilHayvan);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(hayvan.SahipId, userId)) return Forbid();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan formModel, IFormFile? fotograf)
        {
            if (id != formModel.Id) return NotFound();

            var mevcut = await _context.EvcilHayvanlar.FindAsync(id);
            if (mevcut == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(mevcut.SahipId, userId)) return Forbid();

            ModelState.Remove("SahipId");

            if (ModelState.IsValid)
            {
                mevcut.Ad = formModel.Ad;
                mevcut.Tur = formModel.Tur;
                mevcut.Irk = formModel.Irk;
                mevcut.DogumTarihi = formModel.DogumTarihi;
                mevcut.Kilo = formModel.Kilo;

                if (fotograf != null && fotograf.Length > 0)
                {
                    mevcut.FotografUrl = await FotografKaydetAsync(fotograf);
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(formModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (!YetkiliMi(hayvan.SahipId, userId)) return Forbid();

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(klasor)) Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName)}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            return $"/uploads/{dosyaAdi}";
        }
    }
}