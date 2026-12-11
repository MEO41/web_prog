using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Helpers;

public static class EnumExtensions
{
    // Enum değerinin [Display(Name)] ile verilen Türkçe adını döner (yoksa değerin kendi adı).
    public static string Ad(this Enum deger)
        => deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();

    public static string Rozet(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "bg-warning text-dark",
        RandevuDurumu.Onaylandi => "bg-success",
        RandevuDurumu.Reddedildi => "bg-danger",
        RandevuDurumu.IptalEdildi => "bg-secondary",
        RandevuDurumu.Tamamlandi => "bg-info text-dark",
        _ => "bg-light text-dark"
    };

    private static readonly CultureInfo Tr = new("tr-TR");

    public static string GunAdi(this DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);
    public static string Para(this decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
}
