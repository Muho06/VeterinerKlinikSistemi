using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinikSistemi.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        [Display(Name = "Randevu Tarihi")]
        public DateTime RandevuTarihi { get; set; }

        [Required]
        [Display(Name = "Süre")]
        public int SureDakika { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ücret")]
        public decimal Ucret { get; set; }

        [Required]
        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}