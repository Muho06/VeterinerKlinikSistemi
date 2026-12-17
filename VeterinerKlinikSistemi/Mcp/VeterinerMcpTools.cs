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

        private async Task<(ApplicationUser? user, bool yetkiliMi)> KullaniciyiBulAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return (null, false);

            ApplicationUser? user = null;

            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                user = await _userManager.GetUserAsync(httpContext.User);
            }
            else if (httpContext.Request.Headers.TryGetValue("X-User-Email", out var emailHeader))
            {
                user = await _userManager.FindByEmailAsync(emailHeader.ToString());
            }

            if (user == null) return (null, false);

            var roller = await _userManager.GetRolesAsync(user);
            bool yetkili = roller.Contains("Admin") || roller.Contains("Veteriner");
            return (user, yetkili);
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
            var (user, yetkiliMi) = await KullaniciyiBulAsync();
            if (user == null)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == hayvanId);

            if (hayvan == null)
                return JsonSerializer.Serialize(new { hata = "Evcil hayvan bulunamadı." });

            if (!yetkiliMi && hayvan.SahipId != user.Id)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            var sonuc = new
            {
                Hayvan = hayvan.Ad,
                Asilar = hayvan.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih).Select(a => new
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
            var (user, yetkiliMi) = await KullaniciyiBulAsync();
            if (user == null)
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." });

            if (!DateTime.TryParse(randevuTarihi, out var tarih))
                return JsonSerializer.Serialize(new { hata = "Tarih formatı geçersiz. (2026-12-21 10:00)" });

            var sonuc = await _randevuService.RandevuOlusturAsync(
                evcilHayvanId, veterinerId, hizmetId, tarih, user.Id, yetkiliMi);

            return JsonSerializer.Serialize(new
            {
                sonuc.Basarili,
                sonuc.Mesaj,
                RandevuId = sonuc.Randevu?.Id
            });
        }
    }
}
