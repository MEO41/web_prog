namespace VetKlinik.Web.Services;

// Randevu saatleri klinik saatidir (Türkiye). Sunucu başka bir saat diliminde çalışsa da
// "şimdi" ve istemciden gelen UTC/ofsetli zamanlar bu saat dilimine göre yorumlanır.
public static class Zaman
{
    private static readonly TimeZoneInfo KlinikSaatDilimi = Bul();

    private static TimeZoneInfo Bul()
    {
        foreach (var id in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Local;
    }

    public static DateTime Simdi => Duz(TimeZoneInfo.ConvertTime(DateTime.UtcNow, KlinikSaatDilimi));

    // "2026-12-22T10:00:00Z" gibi UTC/yerel işaretli değerleri klinik saatine çevirir;
    // işaretsiz değer zaten klinik saati kabul edilir. Saniye ve altı atılır.
    public static DateTime KlinikSaatine(DateTime zaman)
    {
        var d = zaman.Kind switch
        {
            DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(zaman, KlinikSaatDilimi),
            DateTimeKind.Local => TimeZoneInfo.ConvertTime(zaman, KlinikSaatDilimi),
            _ => zaman
        };
        return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0, DateTimeKind.Unspecified);
    }

    private static DateTime Duz(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Unspecified);
}
