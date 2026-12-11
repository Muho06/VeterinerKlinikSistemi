using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Hekim Adı Soyadı")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Uzmanlık Alanları")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Biyografi")]
        public string? Biyografi { get; set; }

        [Required]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        [Display(Name = "Kullanıcı Hesabı")]
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
        public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}