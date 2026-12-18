using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Web.Models;

public enum RandevuDurumu
{
    Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    Reddedildi,
    [Display(Name = "İptal Edildi")] IptalEdildi,
    [Display(Name = "Tamamlandı")] Tamamlandi
}

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi. Çakışma kontrolü [Başlangıç, Bitiş) aralığıyla yapılır.
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Randevu anındaki ücret. Hizmetin ücreti sonradan değişse de randevunun ücreti değişmez.
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Sahibin Notu")]
    public string? Aciklama { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }

    [NotMapped]
    [Display(Name = "Süre (dk)")]
    public int SureDakika => (int)(BitisZamani - BaslangicZamani).TotalMinutes;
}
