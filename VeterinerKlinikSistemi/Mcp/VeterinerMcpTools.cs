using System.ComponentModel;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private readonly ApplicationDbContext _context;
        private readonly IRandevuService _randevuService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerMcpTools(
            ApplicationDbContext context,
            IRandevuService randevuService,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _randevuService = randevuService;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        private async Task<ApplicationUser?> AktifKullaniciGetir()
        {
            var http = _httpContextAccessor.HttpContext;
            if (http == null) return null;

            if (http.User.Identity != null && http.User.Identity.IsAuthenticated)
                return await _userManager.GetUserAsync(http.User);

            if (http.Request.Headers.TryGetValue("X-User-Email", out var email))
                return await _userManager.FindByEmailAsync(email.ToString());

            return null;
        }

        private async Task<bool> YoneticiVeyaVetMi(ApplicationUser kullanici)
        {
            return await _userManager.IsInRoleAsync(kullanici, "Admin")
                || await _userManager.IsInRoleAsync(kullanici, "Veteriner");
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmet ve tarih için uygun veteriner randevu saatlerini listeler.")]
        public async Task<string> UygunSaatler(int hizmetId, string tarih)
        {
            if (!DateTime.TryParse(tarih, out var secilenTarih))
                return JsonSerializer.Serialize(new { hata = "Tarih formatı geçersiz. (2026-12-25)" });

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
            return JsonSerializer.Serialize(saatler);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Belirtilen evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını getirir.")]
        public async Task<string> AsiTakvimi(int hayvanId)
        {
            var kullanici = await AktifKullaniciGetir();
            if (kullanici == null)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == hayvanId);

            if (hayvan == null)
                return JsonSerializer.Serialize(new { hata = "Evcil hayvan bulunamadı." });

            bool yetkili = await YoneticiVeyaVetMi(kullanici);
            if (!yetkili && hayvan.SahipId != kullanici.Id)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            var sonuc = new
            {
                Hayvan = hayvan.Ad,
                Asilar = hayvan.AsiKayitlari
                    .OrderByDescending(a => a.YapildigiTarih)
                    .Select(a => new
                    {
                        a.AsiAdi,
                        YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                        SonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") ?? "-",
                        a.Notlar
                    })
            };

            return JsonSerializer.Serialize(sonuc);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Evcil hayvan için kontrol ederek yeni randevu oluşturur.")]
        public async Task<string> RandevuOlustur(int evcilHayvanId, int veterinerId, int hizmetId, string randevuTarihi)
        {
            var kullanici = await AktifKullaniciGetir();
            if (kullanici == null)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            if (!DateTime.TryParse(randevuTarihi, out var tarih))
                return JsonSerializer.Serialize(new { hata = "Tarih formatı geçersiz. (2026-12-21 10:00)" });

            bool yetkili = await YoneticiVeyaVetMi(kullanici);
            var sonuc = await _randevuService.RandevuOlusturAsync(
                evcilHayvanId, veterinerId, hizmetId, tarih, kullanici.Id, yetkili);

            return JsonSerializer.Serialize(new
            {
                sonuc.Basarili,
                sonuc.Mesaj,
                RandevuId = sonuc.Randevu?.Id
            });
        }
    }
}
