using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetController(ApplicationDbContext db) : SayfaTemelController
{
    public async Task<IActionResult> Index()
        => View(await db.Hizmetler.AsNoTracking().Include(h => h.Klinik).OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik).Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    public async Task<IActionResult> Create()
    {
        await KlinikleriYukle();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet model)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(model.KlinikId);
            return View(model);
        }
        db.Hizmetler.Add(model);
        await db.SaveChangesAsync();
        Basari("Hizmet eklendi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        await KlinikleriYukle(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,KlinikId,Ad,Aciklama,SureDakika,Ucret")] Hizmet model)
    {
        if (id != model.Id) return BadRequest();
        if (!await db.Klinikler.AnyAsync(k => k.Id == model.KlinikId))
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
        if (!ModelState.IsValid)
        {
            await KlinikleriYukle(model.KlinikId);
            return View(model);
        }
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        hizmet.KlinikId = model.KlinikId; hizmet.Ad = model.Ad; hizmet.Aciklama = model.Aciklama;
        hizmet.SureDakika = model.SureDakika; hizmet.Ucret = model.Ucret;
        await db.SaveChangesAsync();
        Basari("Hizmet güncellendi. (Mevcut randevuların ücreti değişmez.)");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        try
        {
            db.Hizmetler.Remove(hizmet);
            await db.SaveChangesAsync();
            Basari("Hizmet silindi.");
        }
        catch (DbUpdateException)
        {
            Hata("Bu hizmete ait randevu kayıtları olduğu için silinemez.");
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriYukle(int? secili = null)
        => ViewBag.Klinikler = new SelectList(await db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", secili);
}
