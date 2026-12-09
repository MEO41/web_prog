using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Kliniğin haftanın bir günündeki açılış-kapanış saati. Kapalı günler için satır eklenmez.
public class KlinikCalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly KapanisSaati { get; set; }
}
