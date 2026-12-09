using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Hekimin haftalık müsaitlik aralığı. Randevular yalnızca bu aralıkların içine alınabilir.
// Aynı güne birden çok aralık eklenebilir (ör. 09:00-12:00 ve 13:00-17:00).
public class MusaitlikSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
