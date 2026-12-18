using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

// Kimlik gerektiren uçlar: tarayıcı çerezi veya "Authorization: Basic ..." ile çağrılabilir.
[ApiController]
[Route("api")]
[Authorize(Policy = "ApiKullanicisi")]
public class RandevuApiController(IRandevuService randevular, IHayvanService hayvanlar, IRaporService raporlar) : ControllerBase
{
    private static RandevuDto Esle(Randevu r) => new(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.SureDakika, r.Ucret,
        r.Veteriner!.AdSoyad, r.BaslangicZamani, r.BitisZamani, r.Durum.ToString(), r.Aciklama);

    /// <summary>Giriş yapan kullanıcının görebildiği randevular (üye: kendi, veteriner: kendi hastaları, admin: hepsi).</summary>
    [HttpGet("randevular")]
    public async Task<ActionResult<List<RandevuDto>>> Randevular([FromQuery] RandevuDurumu? durum)
    {
        var sorgu = hayvanlar.ErisilebilirRandevular(User).AsNoTracking()
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner).AsQueryable();
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
        return liste.Select(Esle).ToList();
    }

    /// <summary>Tek randevu. Başkasının randevusu için de 404 döner (varlığı sızdırılmaz).</summary>
    [HttpGet("randevular/{id:int}", Name = "RandevuGetir")]
    public async Task<ActionResult<RandevuDto>> Randevu(int id)
    {
        var r = await hayvanlar.ErisilebilirRandevular(User).AsNoTracking()
            .Include(x => x.EvcilHayvan).Include(x => x.Hizmet).Include(x => x.Veteriner)
            .FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? NotFound(new { hata = $"{id} numaralı randevu bulunamadı." }) : Esle(r);
    }

    /// <summary>"Bekliyor" durumunda yeni randevu oluşturur. 201, 400, 404 veya 409 döner.</summary>
    [HttpPost("randevular")]
    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}", AuthenticationSchemes = "Basic,Identity.Application")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur(RandevuOlusturDto dto)
    {
        // Hayvan, çağıran kullanıcının erişebildiği hayvanlardan biri olmalı.
        var hayvanVar = await hayvanlar.ErisilebilirHayvanlar(User).AnyAsync(e => e.Id == dto.EvcilHayvanId);
        if (!hayvanVar) return NotFound(new { hata = $"{dto.EvcilHayvanId} numaralı evcil hayvan bulunamadı." });

        var sonuc = await randevular.OlusturAsync(dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic!.Value, dto.Aciklama);
        if (!sonuc.Basarili)
        {
            // 404: kayıt yok, 400: geçersiz istek (geçmiş zaman, hekim hizmeti vermiyor...), 409: çakışma.
            var hata = new { hata = sonuc.Hata };
            return sonuc.Tur switch
            {
                HataTuru.Bulunamadi => NotFound(hata),
                HataTuru.Gecersiz => BadRequest(hata),
                _ => Conflict(hata)
            };
        }

        var kayit = await hayvanlar.ErisilebilirRandevular(User).AsNoTracking()
            .Include(x => x.EvcilHayvan).Include(x => x.Hizmet).Include(x => x.Veteriner)
            .FirstAsync(x => x.Id == sonuc.Randevu!.Id);
        return CreatedAtRoute("RandevuGetir", new { id = kayit.Id }, Esle(kayit));
    }

    /// <summary>Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları.</summary>
    [HttpGet("evcil-hayvanlar/{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await hayvanlar.AsiTakvimiAsync(id, User);
        return takvim is null ? NotFound(new { hata = $"{id} numaralı evcil hayvan bulunamadı." }) : takvim;
    }

    /// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu (yalnızca Admin).</summary>
    [HttpGet("raporlar/hizmet-ozeti")]
    [Authorize(Roles = Roller.Admin, AuthenticationSchemes = "Basic,Identity.Application")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> HizmetOzeti([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic is not null && bitis is not null && bitis < baslangic)
            return BadRequest(new { hata = "bitis tarihi baslangic tarihinden önce olamaz." });
        return await raporlar.HizmetBazliRaporAsync(baslangic, bitis);
    }
}
