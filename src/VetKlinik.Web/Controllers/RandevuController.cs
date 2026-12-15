using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevuController(ApplicationDbContext db, IRandevuService randevular, IHayvanService hayvanlar) : SayfaTemelController
{
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var sorgu = Detayli(hayvanlar.ErisilebilirRandevular(User).AsNoTracking());
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        ViewBag.Durum = durum;
        return View(await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await Detayli(hayvanlar.ErisilebilirRandevular(User).AsNoTracking())
            .Include(r => r.MuayeneNotu).FirstOrDefaultAsync(r => r.Id == id);
        return randevu is null ? NotFound() : View(randevu);
    }

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        await ListeleriYukle();
        return View(new RandevuFormModel { EvcilHayvanId = hayvanId ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create(RandevuFormModel model)
    {
        // Hayvan, kullanıcının erişebildiği hayvanlardan biri olmalı (başkasının hayvanına randevu alınamaz).
        if (!await hayvanlar.ErisilebilirHayvanlar(User).AnyAsync(e => e.Id == model.EvcilHayvanId))
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Geçerli bir evcil hayvan seçin.");
        if (ModelState.IsValid)
        {
            var sonuc = await randevular.OlusturAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId, model.Baslangic!.Value, model.Aciklama);
            if (sonuc.Basarili)
            {
                Basari("Randevu talebiniz alındı. Hekim veya admin onayladığında kesinleşecek.");
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }
        await ListeleriYukle();
        return View(model);
    }

    // Tarih/saat veya hekim değiştirme: sahibi (yalnızca "Bekliyor" iken) ve admin yapabilir.
    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await Detayli(hayvanlar.ErisilebilirRandevular(User).AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        if (!DegistirilebilirMi(r)) { Hata("Yalnızca bekleyen randevu değiştirilebilir."); return RedirectToAction(nameof(Details), new { id }); }
        ViewBag.Randevu = r;
        return View(new RandevuFormModel
        {
            Id = r.Id, EvcilHayvanId = r.EvcilHayvanId, HizmetId = r.HizmetId, VeterinerId = r.VeterinerId,
            Baslangic = r.BaslangicZamani, Aciklama = r.Aciklama
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id, RandevuFormModel model)
    {
        if (id != model.Id) return BadRequest();
        var r = await Detayli(hayvanlar.ErisilebilirRandevular(User)).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        if (!DegistirilebilirMi(r)) { Hata("Yalnızca bekleyen randevu değiştirilebilir."); return RedirectToAction(nameof(Details), new { id }); }

        // Hayvan ve hizmet sabittir; yalnızca hekim, saat ve not değişebilir.
        model.EvcilHayvanId = r.EvcilHayvanId; model.HizmetId = r.HizmetId;
        if (ModelState.IsValid)
        {
            var sonuc = await randevular.TarihDegistirAsync(id, model.VeterinerId, model.Baslangic!.Value);
            if (sonuc.Basarili)
            {
                r.Aciklama = model.Aciklama;
                await db.SaveChangesAsync();
                Basari("Randevu güncellendi ve yeniden onaya gönderildi.");
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError("", sonuc.Hata!);
        }
        ViewBag.Randevu = r;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        if (!await YonetebilirMiAsync(id)) return NotFound();
        Sonuc(await randevular.OnaylaAsync(id), "Randevu onaylandı.");
        return DonusYeri(id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden)
    {
        if (!await YonetebilirMiAsync(id)) return NotFound();
        Sonuc(await randevular.ReddetAsync(id, neden), "Randevu reddedildi.");
        return DonusYeri(id);
    }

    // Sahibi veya admin iptal eder; veteriner iptal yerine reddeder.
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> IptalEt(int id)
    {
        if (!await hayvanlar.ErisilebilirRandevular(User).AnyAsync(r => r.Id == id)) return NotFound();
        Sonuc(await randevular.IptalEtAsync(id), "Randevu iptal edildi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public async Task<IActionResult> Tamamla(int id)
    {
        var r = await Detayli(hayvanlar.ErisilebilirRandevular(User).AsNoTracking()).Include(x => x.MuayeneNotu).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        ViewBag.Randevu = r;
        return View(r.MuayeneNotu ?? new MuayeneNotu { RandevuId = id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Veteriner},{Roller.Admin}")]
    public async Task<IActionResult> Tamamla(int id, [Bind("Tani,Tedavi,Notlar")] MuayeneNotu model)
    {
        var r = await Detayli(hayvanlar.ErisilebilirRandevular(User).AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        ModelState.Remove(nameof(MuayeneNotu.Randevu));
        if (ModelState.IsValid)
        {
            var hata = await randevular.TamamlaAsync(id, model.Tani, model.Tedavi, model.Notlar);
            if (hata is null)
            {
                Basari("Muayene notu kaydedildi, randevu tamamlandı.");
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError("", hata);
        }
        ViewBag.Randevu = r;
        model.RandevuId = id;
        return View(model);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await Detayli(db.Randevular.AsNoTracking()).FirstOrDefaultAsync(x => x.Id == id);
        return r is null ? NotFound() : View(r);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var r = await db.Randevular.FindAsync(id);
        if (r is null) return NotFound();
        db.Randevular.Remove(r);
        await db.SaveChangesAsync();
        Basari("Randevu silindi.");
        return RedirectToAction(nameof(Index));
    }

    private static IQueryable<Randevu> Detayli(IQueryable<Randevu> q)
        => q.Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip).Include(r => r.Hizmet).Include(r => r.Veteriner);

    private bool DegistirilebilirMi(Randevu r) => r.Durum == RandevuDurumu.Bekliyor || User.IsInRole(Roller.Admin) && r.Durum == RandevuDurumu.Onaylandi;

    // Onay/ret yetkisi: Admin her randevuyu, veteriner yalnızca kendisine ait olanları yönetir.
    private async Task<bool> YonetebilirMiAsync(int id)
    {
        if (User.IsInRole(Roller.Admin)) return await db.Randevular.AnyAsync(r => r.Id == id);
        if (!User.IsInRole(Roller.Veteriner)) return false;
        return await hayvanlar.ErisilebilirRandevular(User).AnyAsync(r => r.Id == id);
    }

    private void Sonuc(string? hata, string basariMesaji)
    {
        if (hata is null) Basari(basariMesaji); else Hata(hata);
    }

    private IActionResult DonusYeri(int id)
        => Url.IsLocalUrl(Request.Headers.Referer) ? Redirect(Request.Headers.Referer.ToString()) : RedirectToAction(nameof(Details), new { id });

    private async Task ListeleriYukle()
    {
        ViewBag.Hayvanlar = new SelectList(await hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking().OrderBy(e => e.Ad).ToListAsync(), "Id", "Ad");
        ViewBag.Hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
    }
}
