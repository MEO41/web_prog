using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public interface IRaporService
{
    Task<List<HizmetRaporuDto>> HizmetBazliRaporAsync(DateOnly? baslangic, DateOnly? bitis);
}

public class RaporService(ApplicationDbContext db) : IRaporService
{
    // Ciro: iptal/ret/bekleyen randevular sayılmaz; yalnızca onaylanan ve tamamlanan randevular.
    public async Task<List<HizmetRaporuDto>> HizmetBazliRaporAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = db.Randevular.AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);
        if (baslangic is DateOnly b)
        {
            var dt = b.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= dt);
        }
        if (bitis is DateOnly s)
        {
            var dt = s.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < dt);
        }

        // SQLite decimal toplamını SQL'de yapamadığı için gruplamayı bellekte tamamlıyoruz.
        // Hizmet adı değil Id'ye göre gruplanır: iki klinikte aynı adlı hizmet tek satırda birleşmesin.
        var satirlar = await sorgu.Select(r => new { r.HizmetId, Hizmet = r.Hizmet!.Ad, r.Ucret }).ToListAsync();
        return satirlar.GroupBy(x => x.HizmetId)
            .Select(g => new HizmetRaporuDto(g.First().Hizmet, g.Count(), g.Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro).ToList();
    }
}
