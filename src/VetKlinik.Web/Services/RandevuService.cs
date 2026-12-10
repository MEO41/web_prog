using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public record RandevuSonucu(bool Basarili, string? Hata, Randevu? Randevu)
{
    public static RandevuSonucu Ok(Randevu r) => new(true, null, r);
    public static RandevuSonucu Hatali(string hata) => new(false, hata, null);
}

public interface IRandevuService
{
    // Seçilen gün ve hizmet için, hizmeti verebilen her hekimin boş başlangıç saatleri.
    Task<List<UygunHekimDto>> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih);

    // Belirli bir hekim/hizmet/başlangıç için randevu alınabilir mi? Alınamıyorsa nedenini döner.
    Task<string?> UygunsuzlukNedeniAsync(int veterinerId, int hizmetId, DateTime baslangic,
        int? evcilHayvanId = null, int? haricRandevuId = null);

    Task<RandevuSonucu> OlusturAsync(int evcilHayvanId, int hizmetId, int veterinerId,
        DateTime baslangic, string? aciklama);

    Task<RandevuSonucu> TarihDegistirAsync(int randevuId, int veterinerId, DateTime baslangic);
    Task<string?> OnaylaAsync(int randevuId);
    Task<string?> ReddetAsync(int randevuId, string? neden);
    Task<string?> IptalEtAsync(int randevuId);
    Task<string?> TamamlaAsync(int randevuId, string? tani, string? tedavi, string notlar);
}

// Randevu iş kuralları TEK yerde: MVC sayfaları, REST API ve MCP araçları bu sınıfı kullanır.
public class RandevuService(ApplicationDbContext db) : IRandevuService
{
    // Önerilen saatler bu aralıkla üretilir (09:00, 09:30, ...).
    private const int AdimDakika = 30;

    // Çakışma hesabına yalnızca hâlâ yer tutan randevular girer.
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    public async Task<List<UygunHekimDto>> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null) return [];

        var gun = tarih.DayOfWeek;
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        var klinikSaatleri = await db.KlinikCalismaSaatleri.AsNoTracking()
            .Where(c => c.KlinikId == hizmet.KlinikId && c.Gun == gun).ToListAsync();
        if (klinikSaatleri.Count == 0) return []; // klinik o gün kapalı

        var hekimler = await db.Veterinerler.AsNoTracking()
            .Where(v => v.KlinikId == hizmet.KlinikId && v.Hizmetler.Any(h => h.Id == hizmetId))
            .Include(v => v.MusaitlikSaatleri.Where(m => m.Gun == gun))
            .OrderBy(v => v.AdSoyad).ToListAsync();

        var hekimIdleri = hekimler.Select(v => v.Id).ToList();
        var mevcutlar = await db.Randevular.AsNoTracking()
            .Where(r => hekimIdleri.Contains(r.VeterinerId) && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gunBasi)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani }).ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunHekimDto>();
        foreach (var hekim in hekimler)
        {
            var saatler = new List<SaatDto>();
            foreach (var aralik in hekim.MusaitlikSaatleri.OrderBy(m => m.BaslangicSaati))
            {
                var bas = gunBasi + aralik.BaslangicSaati.ToTimeSpan();
                var bit = gunBasi + aralik.BitisSaati.ToTimeSpan();
                for (var s = bas; s.AddMinutes(hizmet.SureDakika) <= bit; s = s.AddMinutes(AdimDakika))
                {
                    var e = s.AddMinutes(hizmet.SureDakika);
                    if (s <= simdi) continue;
                    if (!KlinikAcikMi(klinikSaatleri, s, e)) continue;
                    if (mevcutlar.Any(m => m.VeterinerId == hekim.Id && Cakisir(s, e, m.BaslangicZamani, m.BitisZamani))) continue;
                    saatler.Add(new SaatDto(s, e));
                }
            }
            if (saatler.Count > 0)
                sonuc.Add(new UygunHekimDto(hekim.Id, hekim.AdSoyad, hekim.Unvan, saatler));
        }
        return sonuc;
    }

    public async Task<string?> UygunsuzlukNedeniAsync(int veterinerId, int hizmetId, DateTime baslangic,
        int? evcilHayvanId = null, int? haricRandevuId = null)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null) return "Seçilen hizmet bulunamadı.";

        var hekim = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim is null) return "Seçilen veteriner bulunamadı.";
        if (hekim.KlinikId != hizmet.KlinikId || hekim.Hizmetler.All(h => h.Id != hizmetId))
            return $"{hekim.AdSoyad} bu hizmeti vermiyor.";

        if (baslangic <= DateTime.Now) return "Geçmiş bir zamana randevu alınamaz.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var gun = DateOnly.FromDateTime(baslangic).DayOfWeek;
        if (DateOnly.FromDateTime(bitis) != DateOnly.FromDateTime(baslangic))
            return "Randevu aynı gün içinde bitmelidir.";

        var klinikSaatleri = await db.KlinikCalismaSaatleri.AsNoTracking()
            .Where(c => c.KlinikId == hizmet.KlinikId && c.Gun == gun).ToListAsync();
        if (!KlinikAcikMi(klinikSaatleri, baslangic, bitis))
            return "Klinik bu saat aralığında kapalı.";

        var gunBasi = baslangic.Date;
        var musaitlikler = await db.MusaitlikSaatleri.AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == gun).ToListAsync();
        var musaitMi = musaitlikler.Any(m =>
            gunBasi + m.BaslangicSaati.ToTimeSpan() <= baslangic && bitis <= gunBasi + m.BitisSaati.ToTimeSpan());
        if (!musaitMi)
            return $"{hekim.AdSoyad} bu saat aralığında ({hizmet.SureDakika} dk) müsait değil.";

        var hekimCakisma = await db.Randevular.AsNoTracking().AnyAsync(r =>
            r.VeterinerId == veterinerId && r.Id != (haricRandevuId ?? 0) && AktifDurumlar.Contains(r.Durum)
            && r.BaslangicZamani < bitis && r.BitisZamani > baslangic);
        if (hekimCakisma)
            return $"{hekim.AdSoyad} bu saat aralığında başka bir randevuya sahip (hizmet süresi {hizmet.SureDakika} dk).";

        if (evcilHayvanId is int hayvanId)
        {
            var hayvanCakisma = await db.Randevular.AsNoTracking().AnyAsync(r =>
                r.EvcilHayvanId == hayvanId && r.Id != (haricRandevuId ?? 0) && AktifDurumlar.Contains(r.Durum)
                && r.BaslangicZamani < bitis && r.BitisZamani > baslangic);
            if (hayvanCakisma) return "Bu evcil hayvanın aynı saat aralığında başka bir randevusu var.";
        }
        return null;
    }

    public async Task<RandevuSonucu> OlusturAsync(int evcilHayvanId, int hizmetId, int veterinerId,
        DateTime baslangic, string? aciklama)
    {
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);
        var neden = await UygunsuzlukNedeniAsync(veterinerId, hizmetId, baslangic, evcilHayvanId);
        if (neden is not null) return RandevuSonucu.Hatali(neden);

        var hizmet = await db.Hizmetler.AsNoTracking().FirstAsync(h => h.Id == hizmetId);
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret, // randevu anındaki ücret saklanır
            Durum = RandevuDurumu.Bekliyor,
            Aciklama = aciklama
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        return RandevuSonucu.Ok(randevu);
    }

    public async Task<RandevuSonucu> TarihDegistirAsync(int randevuId, int veterinerId, DateTime baslangic)
    {
        var randevu = await db.Randevular.Include(r => r.Hizmet).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return RandevuSonucu.Hatali("Randevu bulunamadı.");
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return RandevuSonucu.Hatali("Yalnızca bekleyen veya onaylı randevu değiştirilebilir.");

        var neden = await UygunsuzlukNedeniAsync(veterinerId, randevu.HizmetId, baslangic, randevu.EvcilHayvanId, randevuId);
        if (neden is not null) return RandevuSonucu.Hatali(neden);

        randevu.VeterinerId = veterinerId;
        randevu.BaslangicZamani = baslangic;
        randevu.BitisZamani = baslangic.AddMinutes(randevu.Hizmet!.SureDakika);
        randevu.Durum = RandevuDurumu.Bekliyor; // zaman değişince yeniden onay gerekir
        await db.SaveChangesAsync();
        return RandevuSonucu.Ok(randevu);
    }

    public async Task<string?> OnaylaAsync(int randevuId)
    {
        var r = await db.Randevular.FindAsync(randevuId);
        if (r is null) return "Randevu bulunamadı.";
        if (r.Durum != RandevuDurumu.Bekliyor) return "Yalnızca bekleyen randevu onaylanabilir.";
        r.Durum = RandevuDurumu.Onaylandi;
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ReddetAsync(int randevuId, string? neden)
    {
        var r = await db.Randevular.FindAsync(randevuId);
        if (r is null) return "Randevu bulunamadı.";
        if (r.Durum != RandevuDurumu.Bekliyor) return "Yalnızca bekleyen randevu reddedilebilir.";
        r.Durum = RandevuDurumu.Reddedildi;
        r.RedNedeni = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim();
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> IptalEtAsync(int randevuId)
    {
        var r = await db.Randevular.FindAsync(randevuId);
        if (r is null) return "Randevu bulunamadı.";
        if (r.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return "Bu randevu artık iptal edilemez.";
        r.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> TamamlaAsync(int randevuId, string? tani, string? tedavi, string notlar)
    {
        var r = await db.Randevular.Include(x => x.MuayeneNotu).FirstOrDefaultAsync(x => x.Id == randevuId);
        if (r is null) return "Randevu bulunamadı.";
        if (r.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return "Muayene notu yalnızca onaylanmış randevular için girilebilir.";
        if (string.IsNullOrWhiteSpace(notlar)) return "Muayene notu zorunludur.";

        if (r.MuayeneNotu is null)
            r.MuayeneNotu = new MuayeneNotu { Tani = tani, Tedavi = tedavi, Notlar = notlar.Trim() };
        else
        {
            r.MuayeneNotu.Tani = tani;
            r.MuayeneNotu.Tedavi = tedavi;
            r.MuayeneNotu.Notlar = notlar.Trim();
        }
        r.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return null;
    }

    // [bas1, bit1) ile [bas2, bit2) çakışır mı? Bitiş anı dahil değildir; peş peşe randevular çakışmaz.
    private static bool Cakisir(DateTime bas1, DateTime bit1, DateTime bas2, DateTime bit2)
        => bas1 < bit2 && bas2 < bit1;

    private static bool KlinikAcikMi(List<KlinikCalismaSaati> saatler, DateTime bas, DateTime bit)
    {
        var gunBasi = bas.Date;
        return saatler.Any(c => gunBasi + c.AcilisSaati.ToTimeSpan() <= bas && bit <= gunBasi + c.KapanisSaati.ToTimeSpan());
    }
}
