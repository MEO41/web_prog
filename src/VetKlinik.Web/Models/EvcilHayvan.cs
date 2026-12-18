using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public enum HayvanTuru
{
    Kedi,
    [Display(Name = "Köpek")] Kopek,
    [Display(Name = "Kuş")] Kus,
    [Display(Name = "Tavşan")] Tavsan,
    Kemirgen,
    [Display(Name = "Sürüngen")] Surungen,
    [Display(Name = "Diğer")] Diger
}

public class EvcilHayvan
{
    public int Id { get; set; }

    // Sahibin Identity kullanıcı Id'si. Yetki kontrolleri bu alana göre yapılır.
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Türü")]
    public HayvanTuru Tur { get; set; }

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // wwwroot altındaki fotoğraf dosyasının yolu (isteğe bağlı).
    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
