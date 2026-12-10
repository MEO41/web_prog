namespace VetKlinik.Web.Services;

// Uygulamadaki üç rol. Rol adlarını tek yerde tutuyoruz ki yazım hatası olmasın.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Hepsi = [Admin, Veteriner, Uye];
}
