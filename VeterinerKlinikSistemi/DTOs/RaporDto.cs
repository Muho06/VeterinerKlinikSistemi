namespace VeterinerKlinikSistemi.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }

    public class AsiGecmisiDto
    {
        public string HayvanAdi { get; set; } = string.Empty;
        public List<AsiDetayDto> GecmisAsilar { get; set; } = new();
        public List<AsiDetayDto> YaklasanAsilar { get; set; } = new();
    }

    public class AsiDetayDto
    {
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class HizmetCiroDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}
