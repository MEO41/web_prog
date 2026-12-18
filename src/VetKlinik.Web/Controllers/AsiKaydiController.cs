using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Aşı kayıtları her zaman bir evcil hayvana bağlıdır. Hayvana erişimi olan kullanıcı
// (sahip, hastası olan veteriner, admin) kayıt ekleyebilir; id değiştirerek başkasının
// aşı kaydına ulaşılamaz çünkü her sorgu erişilebilir hayvanlarla sınırlıdır.
[Authorize]
public class AsiKaydiController(ApplicationDbContext db, IHayvanService hayvanlar) : SayfaTemelController
{
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await HayvanGetir(hayvanId);
        if (hayvan is null) return NotFound();
        ViewBag.Hayvan = hayvan;
        return View(new AsiKaydi { EvcilHayvanId = hayvanId, UygulamaTarihi = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Not")] AsiKaydi model)
    {
        var hayvan = await HayvanGetir(model.EvcilHayvanId);
        if (hayvan is null) return NotFound();
        Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View(model);
        }
        db.AsiKayitlari.Add(model);
        await db.SaveChangesAsync();
        Basari("Aşı kaydı eklendi.");
        return RedirectToAction("Details", "EvcilHayvan", new { id = model.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await KayitGetir(id);
        if (kayit is null) return NotFound();
        ViewBag.Hayvan = kayit.EvcilHayvan;
        return View(kayit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,UygulamaTarihi,SonrakiDozTarihi,Not")] AsiKaydi model)
    {
        if (id != model.Id) return BadRequest();
        var kayit = await KayitGetir(id, izle: true);
        if (kayit is null) return NotFound();
        Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.EvcilHayvanId = kayit.EvcilHayvanId;
            ViewBag.Hayvan = kayit.EvcilHayvan;
            return View(model);
        }
        kayit.AsiAdi = model.AsiAdi; kayit.UygulamaTarihi = model.UygulamaTarihi;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi; kayit.Not = model.Not;
        await db.SaveChangesAsync();
        Basari("Aşı kaydı güncellendi.");
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await KayitGetir(id);
        return kayit is null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await KayitGetir(id, izle: true);
        if (kayit is null) return NotFound();
        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        Basari("Aşı kaydı silindi.");
        return RedirectToAction("Details", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    private Task<EvcilHayvan?> HayvanGetir(int id)
        => hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

    private async Task<AsiKaydi?> KayitGetir(int id, bool izle = false)
    {
        var erisilebilir = hayvanlar.ErisilebilirHayvanlar(User).Select(e => e.Id);
        var sorgu = db.AsiKayitlari.Include(a => a.EvcilHayvan).Where(a => erisilebilir.Contains(a.EvcilHayvanId));
        return await (izle ? sorgu : sorgu.AsNoTracking()).FirstOrDefaultAsync(a => a.Id == id);
    }

    private void Dogrula(AsiKaydi model)
    {
        ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));
        if (model.UygulamaTarihi == default)
            ModelState.AddModelError(nameof(AsiKaydi.UygulamaTarihi), "Yapıldığı tarih zorunludur.");
        if (model.SonrakiDozTarihi is DateOnly sonraki && sonraki <= model.UygulamaTarihi)
            ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
        if (model.UygulamaTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AsiKaydi.UygulamaTarihi), "Yapıldığı tarih gelecekte olamaz.");
    }
}
