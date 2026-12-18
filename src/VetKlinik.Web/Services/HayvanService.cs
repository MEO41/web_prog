using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public interface IHayvanService
{
    // Kullanıcının görmeye yetkili olduğu hayvanlar: üye kendi hayvanlarını, veteriner kendi hastalarını,
    // admin hepsini görür. Id tahminiyle başkasının hayvanına ulaşmayı bu filtre engeller.
    IQueryable<EvcilHayvan> ErisilebilirHayvanlar(ClaimsPrincipal kullanici);
    IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal kullanici);
    Task<AsiTakvimiDto?> AsiTakvimiAsync(int hayvanId, ClaimsPrincipal kullanici);
    Task<List<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string hayvanAdi, ClaimsPrincipal kullanici);
    Task<int?> VeterinerIdAsync(ClaimsPrincipal kullanici);
}

public class HayvanService(ApplicationDbContext db) : IHayvanService
{
    public IQueryable<EvcilHayvan> ErisilebilirHayvanlar(ClaimsPrincipal kullanici)
    {
        var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullanici.IsInRole(Roller.Admin)) return db.EvcilHayvanlar;
        if (kullanici.IsInRole(Roller.Veteriner))
            // Reddedilen veya iptal edilen randevu hekime o hayvanın kaydını açmaz; yalnızca gerçek hastalar.
            return db.EvcilHayvanlar.Where(e => e.Randevular.Any(r => r.Veteriner!.KullaniciId == id
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)));
        return db.EvcilHayvanlar.Where(e => e.SahipId == id);
    }

    public IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal kullanici)
    {
        var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullanici.IsInRole(Roller.Admin)) return db.Randevular;
        if (kullanici.IsInRole(Roller.Veteriner)) return db.Randevular.Where(r => r.Veteriner!.KullaniciId == id);
        return db.Randevular.Where(r => r.EvcilHayvan!.SahipId == id);
    }

    public async Task<int?> VeterinerIdAsync(ClaimsPrincipal kullanici)
    {
        var id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        return await db.Veterinerler.Where(v => v.KullaniciId == id).Select(v => (int?)v.Id).FirstOrDefaultAsync();
    }

    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(int hayvanId, ClaimsPrincipal kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici).AsNoTracking()
            .Include(e => e.AsiKayitlari).FirstOrDefaultAsync(e => e.Id == hayvanId);
        return hayvan is null ? null : Olustur(hayvan);
    }

    public async Task<List<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string hayvanAdi, ClaimsPrincipal kullanici)
    {
        var ad = hayvanAdi.Trim().ToLower();
        var hayvanlar = await ErisilebilirHayvanlar(kullanici).AsNoTracking()
            .Include(e => e.AsiKayitlari).ToListAsync();
        // SQLite'ın ToLower'ı Türkçe karakterleri çevirmez; karşılaştırmayı bellekte yapıyoruz.
        return hayvanlar.Where(e => e.Ad.ToLower(new System.Globalization.CultureInfo("tr-TR")) ==
                                    ad.ToLower(new System.Globalization.CultureInfo("tr-TR")))
            .Select(Olustur).ToList();
    }

    // "Yaklaşan": sonraki doz tarihi bugün veya sonrası olan aşılar. "Geçmiş": yapılmış tüm aşılar.
    private static AsiTakvimiDto Olustur(EvcilHayvan h)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var gecmis = h.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi)
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi, a.Not)).ToList();
        var yaklasan = h.AsiKayitlari.Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi, a.Not)).ToList();
        return new AsiTakvimiDto(h.Id, h.Ad, h.Tur.ToString(), gecmis, yaklasan);
    }
}
