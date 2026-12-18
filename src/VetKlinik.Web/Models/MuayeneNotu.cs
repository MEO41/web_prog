using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Tamamlanan randevu için hekimin girdiği not. Her randevunun en fazla bir notu olur (bire-bir).
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tanı")]
    public string? Tani { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string Notlar { get; set; } = string.Empty;

    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}
