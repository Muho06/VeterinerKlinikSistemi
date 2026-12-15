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
            var sonuc = new List<UygunSaatDto>();
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return sonuc;

            var gun = tarih.DayOfWeek;

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.Randevular)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .ToListAsync();

            foreach (var vet in veterinerler)
            {
                var gunlukMusaitlikler = vet.Musaitlikler.Where(m => m.Gun == gun).ToList();
                var gunlukRandevular = vet.Randevular
                    .Where(r => r.RandevuTarihi.Date == tarih.Date &&
                                r.Durum != RandevuDurumu.Reddedildi &&
                                r.Durum != RandevuDurumu.IptalEdildi)
                    .ToList();

                foreach (var m in gunlukMusaitlikler)
                {
                    var simdiki = m.BaslangicSaati;
                    var hizmetSuresi = TimeSpan.FromMinutes(hizmet.SureDakika);

                    while (simdiki + hizmetSuresi <= m.BitisSaati)
                    {
                        var baslangic = tarih.Date + simdiki;
                        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                        bool cakisiyor = gunlukRandevular.Any(r =>
                        {
                            var rBas = r.RandevuTarihi;
                            var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                            return baslangic < rBit && bitis > rBas;
                        });

                        if (!cakisiyor && baslangic > DateTime.Now)
                        {
                            sonuc.Add(new UygunSaatDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdi = vet.AdSoyad,
                                Saat = simdiki.ToString(@"hh\:mm")
                            });
                        }

                        simdiki = simdiki.Add(TimeSpan.FromMinutes(30));
                    }
                }
            }

            return sonuc.OrderBy(x => x.Saat).ThenBy(x => x.VeterinerAdi).ToList();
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

            var hizmetVeriyorMu = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!hizmetVeriyorMu)
                return new RandevuSonuc { Basarili = false, Mesaj = "Bu veteriner seçilen hizmeti vermiyor." };

            var baslangicSaat = randevuTarihi.TimeOfDay;
            var bitisSaat = baslangicSaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            var musaitMi = await _context.VeterinerMusaitlikler
                .AnyAsync(m => m.VeterinerId == veterinerId &&
                               m.Gun == randevuTarihi.DayOfWeek &&
                               m.BaslangicSaati <= baslangicSaat &&
                               m.BitisSaati >= bitisSaat);

            if (!musaitMi)
                return new RandevuSonuc { Basarili = false, Mesaj = "Veteriner bu gün ve saatte müsait değil." };

            var yeniBitis = randevuTarihi.AddMinutes(hizmet.SureDakika);
            var gunlukRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId &&
                            r.RandevuTarihi.Date == randevuTarihi.Date &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            bool cakismaVar = gunlukRandevular.Any(r =>
            {
                var rBas = r.RandevuTarihi;
                var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                return randevuTarihi < rBit && yeniBitis > rBas;
            });

            if (cakismaVar)
                return new RandevuSonuc { Basarili = false, Mesaj = "Bu saatte hekimin başka randevusu var." };

            var randevu = new Randevu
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

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return new RandevuSonuc { Basarili = true, Mesaj = "Randevu oluşturuldu ve onay bekliyor.", Randevu = randevu };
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
    }
}