using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KlinikController(ApplicationDbContext db) : SayfaTemelController
{
    public async Task<IActionResult> Index()
        => View(await db.Klinikler.AsNoTracking().Include(k => k.Hizmetler).Include(k => k.Veterinerler).OrderBy(k => k.Ad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var klinik = await db.Klinikler.AsNoTracking()
            .Include(k => k.CalismaSaatleri).Include(k => k.Hizmetler).Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
        return klinik is null ? NotFound() : View(klinik);
    }

    public IActionResult Create() => View(new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Klinik model)
    {
        if (!ModelState.IsValid) return View(model);
        db.Klinikler.Add(model);
        await db.SaveChangesAsync();
        Basari("Klinik eklendi. Şimdi çalışma saatlerini tanımlayabilirsiniz.");
        return RedirectToAction(nameof(CalismaSaatleri), new { id = model.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Klinik model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik is null) return NotFound();
        klinik.Ad = model.Ad; klinik.Adres = model.Adres; klinik.Telefon = model.Telefon; klinik.Eposta = model.Eposta;
        await db.SaveChangesAsync();
        Basari("Klinik güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await db.Klinikler.AsNoTracking().Include(k => k.Hizmetler).Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik is null) return NotFound();
        try
        {
            db.Klinikler.Remove(klinik);
            await db.SaveChangesAsync();
            Basari("Klinik silindi.");
        }
        catch (DbUpdateException)
        {
            Hata("Hizmeti veya veteriner hekimi olan klinik silinemez. Önce bunları silin.");
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> CalismaSaatleri(int id)
    {
        var klinik = await db.Klinikler.AsNoTracking().Include(k => k.CalismaSaatleri).FirstOrDefaultAsync(k => k.Id == id);
        if (klinik is null) return NotFound();
        ViewBag.Klinik = klinik;
        // Pazartesi'den Pazar'a 7 satır; kayıtlı olmayan günler "kapalı" gelir.
        var satirlar = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
            .Select(g =>
            {
                var kayit = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == g);
                return kayit is null
                    ? new CalismaSaatiSatiri { Gun = g }
                    : new CalismaSaatiSatiri { Gun = g, Acik = true, Acilis = kayit.AcilisSaati, Kapanis = kayit.KapanisSaati };
            }).ToList();
        return View(satirlar);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatleri(int id, List<CalismaSaatiSatiri> satirlar)
    {
        var klinik = await db.Klinikler.Include(k => k.CalismaSaatleri).FirstOrDefaultAsync(k => k.Id == id);
        if (klinik is null) return NotFound();

        foreach (var s in satirlar.Where(s => s.Acik && s.Kapanis <= s.Acilis))
            ModelState.AddModelError("", $"{s.Gun.GunAdi()}: kapanış saati açılıştan sonra olmalıdır.");
        if (!ModelState.IsValid)
        {
            ViewBag.Klinik = klinik;
            return View(satirlar);
        }

        db.KlinikCalismaSaatleri.RemoveRange(klinik.CalismaSaatleri);
        foreach (var s in satirlar.Where(s => s.Acik))
            klinik.CalismaSaatleri.Add(new KlinikCalismaSaati { Gun = s.Gun, AcilisSaati = s.Acilis, KapanisSaati = s.Kapanis });
        await db.SaveChangesAsync();
        Basari("Çalışma saatleri kaydedildi.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
