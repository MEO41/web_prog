using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // Veterinerin giriş yaptığı Identity hesabı. Kendi randevularını bu hesapla görür.
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Telefon { get; set; }

    // Çoka-çok: bir hekimin birden çok uzmanlığı ve verebildiği birden çok hizmet olabilir.
    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
