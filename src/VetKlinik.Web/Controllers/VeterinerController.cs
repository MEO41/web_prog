using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerController(ApplicationDbContext db, UserManager<ApplicationUser> kullanicilar) : SayfaTemelController
{
    public async Task<IActionResult> Index()
        => View(await db.Veterinerler.AsNoTracking().Include(v => v.Klinik).Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var vet = await db.Veterinerler.AsNoTracking().Include(v => v.Klinik).Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);
        return vet is null ? NotFound() : View(vet);
    }

    public async Task<IActionResult> Create()
    {
        await ListeleriYukle();
        return View(new VeterinerFormModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.HesapEposta) && string.IsNullOrWhiteSpace(model.HesapParola))
            ModelState.AddModelError(nameof(model.HesapParola), "Hesap oluşturmak için parola da girilmelidir.");
        if (!ModelState.IsValid)
        {
            await ListeleriYukle();
            return View(model);
        }

        var vet = new Veteriner { KlinikId = model.KlinikId!.Value };
        await AlanlariUygula(vet, model);

        if (!string.IsNullOrWhiteSpace(model.HesapEposta))
        {
            var hesap = new ApplicationUser
            {
                UserName = model.HesapEposta, Email = model.HesapEposta, EmailConfirmed = true, AdSoyad = model.AdSoyad
            };
            var sonuc = await kullanicilar.CreateAsync(hesap, model.HesapParola!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors) ModelState.AddModelError("", hata.Description);
                await ListeleriYukle();
                return View(model);
            }
            await kullanicilar.AddToRoleAsync(hesap, Roller.Veteriner);
            vet.Kullanici = hesap;
        }

        db.Veterinerler.Add(vet);
        await db.SaveChangesAsync();
        Basari("Veteriner eklendi. Müsaitlik saatlerini tanımlamayı unutmayın.");
        return RedirectToAction(nameof(Musaitlik), new { id = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await db.Veterinerler.AsNoTracking().Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();
        await ListeleriYukle();
        return View(new VeterinerFormModel
        {
            Id = vet.Id, KlinikId = vet.KlinikId, AdSoyad = vet.AdSoyad, Unvan = vet.Unvan, Telefon = vet.Telefon,
            UzmanlikIdleri = vet.Uzmanliklar.Select(u => u.Id).ToList(),
            HizmetIdleri = vet.Hizmetler.Select(h => h.Id).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormModel model)
    {
        if (id != model.Id) return BadRequest();
        // Hesap alanları yalnızca ekleme formunda vardır.
        ModelState.Remove(nameof(model.HesapEposta));
        ModelState.Remove(nameof(model.HesapParola));
        if (!ModelState.IsValid)
        {
            await ListeleriYukle();
            return View(model);
        }
        var vet = await db.Veterinerler.Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null) return NotFound();
        vet.KlinikId = model.KlinikId!.Value;
        await AlanlariUygula(vet, model);
        await db.SaveChangesAsync();
        Basari("Veteriner güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await db.Veterinerler.AsNoTracking().Include(v => v.Klinik).FirstOrDefaultAsync(v => v.Id == id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await db.Veterinerler.FindAsync(id);
        if (vet is null) return NotFound();
        try
        {
            db.Veterinerler.Remove(vet);
            await db.SaveChangesAsync();
            Basari("Veteriner silindi.");
        }
        catch (DbUpdateException)
        {
            Hata("Bu hekimin randevu kayıtları olduğu için silinemez.");
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Musaitlik(int id)
    {
        var vet = await db.Veterinerler.AsNoTracking().Include(v => v.MusaitlikSaatleri).FirstOrDefaultAsync(v => v.Id == id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int id, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (!await db.Veterinerler.AnyAsync(v => v.Id == id)) return NotFound();
        if (bitis <= baslangic)
        {
            Hata("Bitiş saati başlangıçtan sonra olmalıdır.");
            return RedirectToAction(nameof(Musaitlik), new { id });
        }
        var cakisiyor = await db.MusaitlikSaatleri.AnyAsync(m =>
            m.VeterinerId == id && m.Gun == gun && m.BaslangicSaati < bitis && baslangic < m.BitisSaati);
        if (cakisiyor)
        {
            Hata("Bu aralık, aynı günde tanımlı başka bir aralıkla çakışıyor.");
            return RedirectToAction(nameof(Musaitlik), new { id });
        }
        db.MusaitlikSaatleri.Add(new MusaitlikSaati { VeterinerId = id, Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis });
        await db.SaveChangesAsync();
        Basari("Müsaitlik aralığı eklendi.");
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int musaitlikId)
    {
        var kayit = await db.MusaitlikSaatleri.FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == id);
        if (kayit is null) return NotFound();
        db.MusaitlikSaatleri.Remove(kayit);
        await db.SaveChangesAsync();
        Basari("Müsaitlik aralığı silindi.");
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    // Formdaki alanları Veteriner'e yazar; seçili uzmanlık/hizmetleri ve yeni yazılan uzmanlıkları bağlar.
    private async Task AlanlariUygula(Veteriner vet, VeterinerFormModel model)
    {
        vet.AdSoyad = model.AdSoyad; vet.Unvan = model.Unvan; vet.Telefon = model.Telefon;

        var uzmanliklar = await db.Uzmanliklar.Where(u => model.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        foreach (var ad in (model.YeniUzmanliklar ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var varOlan = await db.Uzmanliklar.FirstOrDefaultAsync(u => u.Ad == ad) ?? new Uzmanlik { Ad = ad };
            if (!uzmanliklar.Contains(varOlan)) uzmanliklar.Add(varOlan);
        }
        vet.Uzmanliklar.Clear();
        foreach (var u in uzmanliklar) vet.Uzmanliklar.Add(u);

        // Yalnızca hekimin kendi kliniğinin hizmetleri seçilebilir.
        var hizmetler = await db.Hizmetler.Where(h => model.HizmetIdleri.Contains(h.Id) && h.KlinikId == vet.KlinikId).ToListAsync();
        vet.Hizmetler.Clear();
        foreach (var h in hizmetler) vet.Hizmetler.Add(h);
    }

    private async Task ListeleriYukle()
    {
        ViewBag.Klinikler = new SelectList(await db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
        ViewBag.Uzmanliklar = await db.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
    }
}
