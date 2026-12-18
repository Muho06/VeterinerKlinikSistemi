using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Services
{
    public class RandevuService : IRandevuService
    {
        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var saatler = new List<UygunSaatDto>();
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return saatler;

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.Randevular)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .ToListAsync();

            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

            foreach (var vet in veterinerler)
            {
                var musaitlikler = vet.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).ToList();
                var aktifRandevular = vet.Randevular
                    .Where(r => r.RandevuTarihi.Date == tarih.Date
                             && r.Durum != RandevuDurumu.Reddedildi
                             && r.Durum != RandevuDurumu.IptalEdildi)
                    .ToList();

                foreach (var m in musaitlikler)
                {
                    var saat = m.BaslangicSaati;
                    while (saat + sure <= m.BitisSaati)
                    {
                        var baslangic = tarih.Date + saat;
                        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                        if (baslangic > DateTime.Now && !CakisiyorMu(aktifRandevular, baslangic, bitis))
                        {
                            saatler.Add(new UygunSaatDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdi = vet.AdSoyad,
                                Saat = saat.ToString(@"hh\:mm")
                            });
                        }

                        saat = saat.Add(TimeSpan.FromMinutes(30));
                    }
                }
            }

            return saatler.OrderBy(x => x.Saat).ThenBy(x => x.VeterinerAdi).ToList();
        }

        public async Task<RandevuSonuc> RandevuOlusturAsync(
            int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi, string userId, bool yetkiliMi)
        {
            if (randevuTarihi <= DateTime.Now)
                return new RandevuSonuc { Basarili = false, Mesaj = "Geçmiş bir tarihe randevu alınamaz." };

            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return new RandevuSonuc { Basarili = false, Mesaj = "Evcil hayvan bulunamadı." };

            if (!yetkiliMi && hayvan.SahipId != userId)
                return new RandevuSonuc { Basarili = false, Mesaj = "Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz." };

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return new RandevuSonuc { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

            bool hizmetVar = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!hizmetVar)
                return new RandevuSonuc { Basarili = false, Mesaj = "Bu veteriner seçilen hizmeti vermiyor." };

            var baslangicSaat = randevuTarihi.TimeOfDay;
            var bitisSaat = baslangicSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            bool musait = await _context.VeterinerMusaitlikler
                .AnyAsync(m => m.VeterinerId == veterinerId
                            && m.Gun == randevuTarihi.DayOfWeek
                            && m.BaslangicSaati <= baslangicSaat
                            && m.BitisSaati >= bitisSaat);

            if (!musait)
                return new RandevuSonuc { Basarili = false, Mesaj = "Veteriner bu gün ve saatte müsait değil." };

            var aktifRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.RandevuTarihi.Date == randevuTarihi.Date
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var bitisTarihi = randevuTarihi.AddMinutes(hizmet.SureDakika);
            if (CakisiyorMu(aktifRandevular, randevuTarihi, bitisTarihi))
                return new RandevuSonuc { Basarili = false, Mesaj = "Bu saatte hekimin başka randevusu var." };

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = randevuTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.Now
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return new RandevuSonuc
            {
                Basarili = true,
                Mesaj = "Randevu oluşturuldu ve onay bekliyor.",
                Randevu = yeniRandevu
            };
        }

        public async Task<bool> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return false;

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> MuayeneNotuKaydetAsync(int randevuId, string not)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null) return false;

            randevu.MuayeneNotu = not;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _context.SaveChangesAsync();
            return true;
        }

        private bool CakisiyorMu(List<Randevu> randevular, DateTime baslangic, DateTime bitis)
        {
            foreach (var r in randevular)
            {
                var rBaslangic = r.RandevuTarihi;
                var rBitis = r.RandevuTarihi.AddMinutes(r.SureDakika);

                if (baslangic < rBitis && bitis > rBaslangic)
                    return true;
            }
            return false;
        }
    }
}
