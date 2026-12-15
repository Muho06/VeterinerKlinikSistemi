using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Services
{
    public class UygunSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public string Saat { get; set; } = string.Empty;
    }

    public class RandevuSonuc
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public Randevu? Randevu { get; set; }
    }

    public interface IRandevuService
    {
        Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<RandevuSonuc> RandevuOlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi, string userId, bool yetkiliMi);
        Task<bool> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum);
        Task<bool> MuayeneNotuKaydetAsync(int randevuId, string not);
    }
}