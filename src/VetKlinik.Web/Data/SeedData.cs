using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Data;

// Uygulama ilk açıldığında roller, ödevde istenen admin hesabı ve örnek veriler oluşturulur.
// Veri zaten varsa hiçbir şey yapılmaz; bu yüzden her açılışta güvenle çağrılabilir.
public static class SeedData
{
    public const string AdminEposta = "y265012026@sakarya.edu.tr";
    public const string AdminParola = "sau";

    public static async Task UygulaAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roller = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller.Hepsi)
            if (!await roller.RoleExistsAsync(rol))
                await roller.CreateAsync(new IdentityRole(rol));

        var kullanicilar = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await KullaniciOlusturAsync(kullanicilar, AdminEposta, AdminParola, "Sistem Yöneticisi", Roller.Admin);

        if (await db.Klinikler.AnyAsync()) return;

        var klinik = new Klinik
        {
            Ad = "Patili Dostlar Veteriner Kliniği",
            Adres = "Sakarya Üniversitesi Esentepe Kampüsü, 54187 Serdivan / Sakarya",
            Telefon = "0264 252 22 61",
            Eposta = "iletisim@patilidostlar.example"
        };
        // Pazartesi-Cuma 09:00-18:00, Cumartesi 10:00-14:00; Pazar kapalı.
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            klinik.CalismaSaatleri.Add(new KlinikCalismaSaati { Gun = gun, AcilisSaati = new(9, 0), KapanisSaati = new(18, 0) });
        klinik.CalismaSaatleri.Add(new KlinikCalismaSaati { Gun = DayOfWeek.Saturday, AcilisSaati = new(10, 0), KapanisSaati = new(14, 0) });

        var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve muayene.", SureDakika = 30, Ucret = 450 };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz ve diğer aşılar.", SureDakika = 15, Ucret = 300 };
        var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Ameliyat ve sonrası kontrol.", SureDakika = 90, Ucret = 3500 };
        var dis = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Anestezi altında diş taşı temizliği.", SureDakika = 60, Ucret = 1800 };
        var tras = new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Yıkama, tıraş ve tırnak bakımı.", SureDakika = 45, Ucret = 600 };
        foreach (var h in new[] { muayene, asi, kisirlastirma, dis, tras }) klinik.Hizmetler.Add(h);

        var kucukHayvan = new Uzmanlik { Ad = "Küçük Hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik Hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };
        db.Uzmanliklar.AddRange(kucukHayvan, egzotik, cerrahi, dermatoloji);

        var hekimHesap1 = await KullaniciOlusturAsync(kullanicilar, "selin.arslan@vetklinik.example", "vet123", "Selin Arslan", Roller.Veteriner);
        var hekimHesap2 = await KullaniciOlusturAsync(kullanicilar, "burak.koc@vetklinik.example", "vet123", "Burak Koç", Roller.Veteriner);

        var selin = new Veteriner
        {
            AdSoyad = "Selin Arslan", Unvan = "Uzm. Vet. Hek.", Telefon = "0543 192 43 27", Kullanici = hekimHesap1,
            Uzmanliklar = { kucukHayvan, dermatoloji },
            Hizmetler = { muayene, asi, dis, tras }
        };
        var burak = new Veteriner
        {
            AdSoyad = "Burak Koç", Unvan = "Op. Vet. Hek.", Telefon = "0545 474 61 12", Kullanici = hekimHesap2,
            Uzmanliklar = { cerrahi, egzotik },
            Hizmetler = { muayene, kisirlastirma, dis }
        };
        // Hekim müsaitlikleri: Selin Hanım hafta içi, Burak Bey salı-perşembe-cumartesi çalışır.
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            selin.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = gun, BaslangicSaati = new(9, 0), BitisSaati = new(12, 30) });
            selin.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = gun, BaslangicSaati = new(13, 30), BitisSaati = new(17, 30) });
        }
        foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday })
            burak.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = gun, BaslangicSaati = new(10, 0), BitisSaati = new(17, 0) });
        burak.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = DayOfWeek.Saturday, BaslangicSaati = new(10, 0), BitisSaati = new(14, 0) });
        klinik.Veterinerler.Add(selin);
        klinik.Veterinerler.Add(burak);
        db.Klinikler.Add(klinik);

        var uye = await KullaniciOlusturAsync(kullanicilar, "deniz.celik@example.com", "uye123", "Deniz Çelik", Roller.Uye);
        var pamuk = new EvcilHayvan { Sahip = uye, Ad = "Pamuk", Tur = HayvanTuru.Kedi, Irk = "Van Kedisi", DogumTarihi = new(2022, 5, 14), Kilo = 4.2m };
        var karabas = new EvcilHayvan { Sahip = uye, Ad = "Karabaş", Tur = HayvanTuru.Kopek, Irk = "Kangal", DogumTarihi = new(2021, 3, 2), Kilo = 48m };
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı", UygulamaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) });
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz Aşısı", UygulamaTarihi = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) });
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Lösemi Aşısı", UygulamaTarihi = bugun.AddMonths(-18) });
        karabas.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı (DHPPi)", UygulamaTarihi = bugun.AddMonths(-10), SonrakiDozTarihi = bugun.AddMonths(2) });
        db.EvcilHayvanlar.AddRange(pamuk, karabas);

        // Örnek randevular, bugüne göre hesaplanır; her açılışta geçmiş/gelecek ayrımı doğru kalır.
        // Dördü de Selin Arslan'ın hafta içi müsaitlik saatlerine denk gelir (Pzt-Cum 09:00-12:30 ve 13:30-17:30).
        var gecmis = HaftaIci(DateTime.Today.AddDays(-3), -1);
        var yarin = HaftaIci(DateTime.Today.AddDays(1), +1);
        var sonraki = HaftaIci(yarin.AddDays(1), +1);
        var dahaSonra = HaftaIci(sonraki.AddDays(1), +1);

        Randevu Yeni(EvcilHayvan hayvan, Hizmet hizmet, DateTime gun, int saat, int dakika, RandevuDurumu durum, string? aciklama = null)
        {
            var baslangic = gun.Date.AddHours(saat).AddMinutes(dakika);
            return new Randevu
            {
                EvcilHayvan = hayvan, Veteriner = selin, Hizmet = hizmet, Durum = durum, Aciklama = aciklama,
                BaslangicZamani = baslangic, BitisZamani = baslangic.AddMinutes(hizmet.SureDakika), Ucret = hizmet.Ucret
            };
        }

        var tamamlanan = Yeni(pamuk, muayene, gecmis, 10, 0, RandevuDurumu.Tamamlandi, "Son günlerde iştahı azaldı.");
        tamamlanan.MuayeneNotu = new MuayeneNotu
        {
            Tani = "Hafif diş eti iltihabı",
            Tedavi = "Ağız bakımı önerildi, 7 gün antiseptik jel.",
            Notlar = "Genel durum iyi. Ateş normal. İki hafta sonra diş kontrolü için tekrar gelmesi önerildi."
        };
        var onayli = Yeni(karabas, asi, yarin, 11, 0, RandevuDurumu.Onaylandi);
        var bekleyen = Yeni(pamuk, tras, sonraki, 14, 0, RandevuDurumu.Bekliyor, "Tüyleri çok dolaştı, tıraş gerekebilir.");
        var reddedilen = Yeni(karabas, dis, dahaSonra, 15, 30, RandevuDurumu.Reddedildi);
        reddedilen.RedNedeni = "Bu saatte cihaz bakımda; lütfen başka bir gün seçin.";
        db.Randevular.AddRange(tamamlanan, onayli, bekleyen, reddedilen);

        await db.SaveChangesAsync();
    }

    // Verilen günden başlayarak (yön -1: geriye, +1: ileriye) ilk hafta içi gününü bulur.
    private static DateTime HaftaIci(DateTime gun, int yon)
    {
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) gun = gun.AddDays(yon);
        return gun.Date;
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> yonetici, string eposta, string parola, string adSoyad, string rol)
    {
        var kullanici = await yonetici.FindByEmailAsync(eposta);
        if (kullanici is not null) return kullanici;

        kullanici = new ApplicationUser { UserName = eposta, Email = eposta, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await yonetici.CreateAsync(kullanici, parola);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException($"{eposta} oluşturulamadı: {string.Join(", ", sonuc.Errors.Select(e => e.Description))}");
        await yonetici.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
