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

        public EvcilHayvanController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);
            var sorgu = _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            return View(await sorgu.OrderBy(e => e.Ad).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null) return NotFound();
            if (!ErisimIzniVarMi(hayvan.SahipId)) return Forbid();

            return View(hayvan);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            hayvan.SahipId = _userManager.GetUserId(User)!;
            ModelState.Remove("SahipId");

            if (!ModelState.IsValid)
                return View(hayvan);

            if (fotograf != null && fotograf.Length > 0)
            {
                hayvan.FotografUrl = await ResimKaydet(fotograf);
            }

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!ErisimIzniVarMi(hayvan.SahipId)) return Forbid();

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id) return NotFound();

            var kayit = await _context.EvcilHayvanlar.FindAsync(id);
            if (kayit == null) return NotFound();
            if (!ErisimIzniVarMi(kayit.SahipId)) return Forbid();

            ModelState.Remove("SahipId");
            if (!ModelState.IsValid)
                return View(hayvan);

            kayit.Ad = hayvan.Ad;
            kayit.Tur = hayvan.Tur;
            kayit.Irk = hayvan.Irk;
            kayit.DogumTarihi = hayvan.DogumTarihi;
            kayit.Kilo = hayvan.Kilo;

            if (fotograf != null && fotograf.Length > 0)
            {
                kayit.FotografUrl = await ResimKaydet(fotograf);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!ErisimIzniVarMi(hayvan.SahipId)) return Forbid();

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ErisimIzniVarMi(string sahipId)
        {
            if (User.IsInRole("Admin") || User.IsInRole("Veteriner"))
                return true;

            return sahipId == _userManager.GetUserId(User);
        }

        private async Task<string> ResimKaydet(IFormFile dosya)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(klasor))
                Directory.CreateDirectory(klasor);

            var ad = Guid.NewGuid().ToString() + Path.GetExtension(dosya.FileName);
            var yol = Path.Combine(klasor, ad);

            using var stream = new FileStream(yol, FileMode.Create);
            await dosya.CopyToAsync(stream);

            return "/uploads/" + ad;
        }
    }
}
