using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.ViewModels;

public class VeterinerFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçilmelidir.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Unvan { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Telefon { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> UzmanlikIdleri { get; set; } = [];

    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Yeni uzmanlıklar (virgülle ayırın)")]
    public string? YeniUzmanliklar { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> HizmetIdleri { get; set; } = [];

    // Yalnızca yeni kayıtta: hekimin sisteme giriş yapacağı hesap.
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "Giriş e-postası (isteğe bağlı)")]
    public string? HesapEposta { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string? HesapParola { get; set; }
}

public class RandevuFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçilmelidir.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmelidir.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Listeden bir hekim ve saat seçmelisiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçmelisiniz.")]
    [Display(Name = "Randevu Zamanı")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notunuz")]
    public string? Aciklama { get; set; }
}

public class AdminOzetModel
{
    public int KlinikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int BekleyenRandevu { get; set; }
    public List<Randevu> Bekleyenler { get; set; } = [];
    public List<VetKlinik.Web.Dtos.HizmetRaporuDto> Rapor { get; set; } = [];
}

public class CalismaSaatiSatiri
{
    public DayOfWeek Gun { get; set; }
    public bool Acik { get; set; }
    public TimeOnly Acilis { get; set; } = new(9, 0);
    public TimeOnly Kapanis { get; set; } = new(18, 0);
}
