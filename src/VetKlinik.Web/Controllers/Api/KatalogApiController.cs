using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

// Herkese açık katalog uçları: hizmetler, veterinerler ve uygun hekim/saat sorgusu.
[ApiController]
[Route("api")]
[AllowAnonymous]
public class KatalogApiController(ApplicationDbContext db, IRandevuService randevular) : ControllerBase
{
    /// <summary>Hizmetleri listeler.</summary>
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetDto>>> Hizmetler()
        => await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik!.Ad)).ToListAsync();

    /// <summary>Veteriner hekimleri listeler; uzmanlık ve hizmete göre süzülebilir (LINQ ile).</summary>
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> Veterinerler([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        var sorgu = db.Veterinerler.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));
        if (hizmetId is int hid)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hid));

        return await sorgu.OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Unvan, v.Klinik!.Ad,
                v.Uzmanliklar.Select(u => u.Ad).ToList(), v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();
    }

    /// <summary>Tek bir veterineri getirir.</summary>
    [HttpGet("veterinerler/{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Veteriner(int id)
    {
        var v = await db.Veterinerler.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new VeterinerDto(x.Id, x.AdSoyad, x.Unvan, x.Klinik!.Ad,
                x.Uzmanliklar.Select(u => u.Ad).ToList(), x.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();
        return v is null ? NotFound(new { hata = $"{id} numaralı veteriner bulunamadı." }) : v;
    }

    /// <summary>Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir.</summary>
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler(
        [FromQuery] int hizmetId, [FromQuery] DateOnly tarih, [FromQuery] int? haricRandevuId = null)
    {
        if (hizmetId <= 0 || tarih == default)
            return BadRequest(new { hata = "hizmetId ve tarih (yyyy-MM-dd) zorunludur." });
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { hata = $"{hizmetId} numaralı hizmet bulunamadı." });
        return await randevular.UygunHekimleriGetirAsync(hizmetId, tarih, haricRandevuId);
    }
}
