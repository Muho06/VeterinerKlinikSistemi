using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    [Route("api/rapor")]
    [ApiController]
    public class RaporApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IRandevuService _randevuService;
        private readonly UserManager<ApplicationUser> _userManager;

        public RaporApiController(ApplicationDbContext context, IRandevuService randevuService, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _randevuService = randevuService;
            _userManager = userManager;
        }

        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik)
        {
            var sorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));
            }

            var sonuc = await sorgu.Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                KlinikAdi = v.Klinik != null ? v.Klinik.Ad : "",
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            }).ToListAsync();

            return Ok(sonuc);
        }

        [HttpGet("uygun-saatler")]
        public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0 || tarih == null)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih giriniz." });

            var varMi = await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId);
            if (!varMi)
                return NotFound(new { mesaj = "Hizmet bulunamadı." });

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            return Ok(saatler);
        }

        [Authorize]
        [HttpGet("asi-gecmisi/{hayvanId}")]
        public async Task<ActionResult<AsiGecmisiDto>> AsiGecmisi(int hayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == hayvanId);

            if (hayvan == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

            var kullaniciId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && hayvan.SahipId != kullaniciId)
                return Forbid();

            var tumAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiDetayDto
                {
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Notlar = a.Notlar
                }).ToList();

            var dto = new AsiGecmisiDto
            {
                HayvanAdi = hayvan.Ad,
                GecmisAsilar = tumAsilar,
                YaklasanAsilar = tumAsilar
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= DateTime.Today)
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .ToList()
            };

            return Ok(dto);
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpGet("ciro")]
        public async Task<ActionResult<List<HizmetCiroDto>>> CiroRaporu()
        {
            var rapor = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new HizmetCiroDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    ToplamCiro = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.ToplamCiro)
                .ToListAsync();

            return Ok(rapor);
        }
    }
}
