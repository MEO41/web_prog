using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class EvcilHayvanController(
    ApplicationDbContext db, IHayvanService hayvanlar, UserManager<ApplicationUser> kullanicilar, IWebHostEnvironment ortam)
    : SayfaTemelController
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long EnFazlaFotografBayti = 2 * 1024 * 1024;

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
        => View(await hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking().Include(e => e.Sahip).OrderBy(e => e.Ad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        // Erişilebilir hayvanlar içinde aranır: başkasının hayvanının id'si girilirse 404 döner.
        var hayvan = await hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking()
            .Include(e => e.Sahip).Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular.OrderByDescending(r => r.BaslangicZamani)).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .Include(e => e.Randevular).ThenInclude(r => r.MuayeneNotu)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null) return NotFound();

        // Başka hekimlerin yazdığı muayene notları ve randevuları veterinere gösterilmez
        // (hayvan değişiklik izlenmeden yüklendi, bu atama veritabanına yazılmaz).
        if (User.IsInRole(Roller.Veteriner) && !User.IsInRole(Roller.Admin))
            hayvan.Randevular = hayvan.Randevular.Where(r => r.Veteriner?.KullaniciId == KullaniciId).ToList();
        return View(hayvan);
    }

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create()
    {
        await SahipleriYukle();
        return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan model, IFormFile? fotograf)
    {
        // Üye yalnızca kendi adına kayıt açabilir; formdaki SahipId'ye güvenilmez.
        if (!User.IsInRole(Roller.Admin)) model.SahipId = KullaniciId;
        await ModelDogrula(model, fotograf);
        if (!ModelState.IsValid)
        {
            await SahipleriYukle(model.SahipId);
            return View(model);
        }
        model.FotografYolu = await FotografKaydet(fotograf);
        db.EvcilHayvanlar.Add(model);
        await db.SaveChangesAsync();
        Basari($"{model.Ad} kaydedildi.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null) return NotFound();
        await SahipleriYukle(hayvan.SahipId);
        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan model, IFormFile? fotograf)
    {
        if (id != model.Id) return BadRequest();
        var hayvan = await hayvanlar.ErisilebilirHayvanlar(User).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null) return NotFound();

        model.SahipId = User.IsInRole(Roller.Admin) ? model.SahipId : hayvan.SahipId;
        await ModelDogrula(model, fotograf);
        if (!ModelState.IsValid)
        {
            await SahipleriYukle(model.SahipId);
            model.FotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        hayvan.Ad = model.Ad; hayvan.Tur = model.Tur; hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi; hayvan.Kilo = model.Kilo; hayvan.SahipId = model.SahipId;
        if (fotograf is { Length: > 0 })
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydet(fotograf);
        }
        await db.SaveChangesAsync();
        Basari("Evcil hayvan güncellendi.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await hayvanlar.ErisilebilirHayvanlar(User).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = $"{Roller.Uye},{Roller.Admin}")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await hayvanlar.ErisilebilirHayvanlar(User).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan is null) return NotFound();
        try
        {
            db.EvcilHayvanlar.Remove(hayvan);
            await db.SaveChangesAsync();
            FotografSil(hayvan.FotografYolu);
            Basari("Evcil hayvan silindi.");
        }
        catch (DbUpdateException)
        {
            Hata("Randevu geçmişi olan hayvan silinemez.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ModelDogrula(EvcilHayvan model, IFormFile? fotograf)
    {
        // SahipId formdan değil sunucuda atanır; bu alanın otomatik doğrulamasını (zorunlu) atla.
        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        var sahip = string.IsNullOrEmpty(model.SahipId) ? null : await kullanicilar.FindByIdAsync(model.SahipId);
        // Sahip yalnızca "Üye" rolündeki bir hesap olabilir (veteriner/admin hesabı hayvan sahibi yapılamaz).
        if (sahip is null || !await kullanicilar.IsInRoleAsync(sahip, Roller.Uye))
            ModelState.AddModelError(nameof(EvcilHayvan.SahipId), "Geçerli bir sahip seçin.");
        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        if (fotograf is { Length: > 0 })
        {
            if (!IzinliUzantilar.Contains(Path.GetExtension(fotograf.FileName).ToLowerInvariant()))
                ModelState.AddModelError("fotograf", "Yalnızca jpg, png veya webp yüklenebilir.");
            else if (fotograf.Length > EnFazlaFotografBayti)
                ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            else if (!await GercektenResimMi(fotograf))
                ModelState.AddModelError("fotograf", "Dosya geçerli bir resim değil.");
        }
    }

    // Uzantıya değil dosyanın ilk baytlarına (JPEG/PNG/WebP imzası) bakılır; adı .png olan HTML reddedilir.
    private static async Task<bool> GercektenResimMi(IFormFile dosya)
    {
        var b = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAsync(b);
        if (okunan < 12) return false;
        var jpeg = b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
        var png = b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
        var webp = b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';
        return jpeg || png || webp;
    }

    private async Task<string?> FotografKaydet(IFormFile? dosya)
    {
        if (dosya is not { Length: > 0 }) return null;
        var klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);
        // Dosya adı kullanıcıdan alınmaz: rastgele ad, yalnızca izinli uzantı.
        var ad = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        await using var akis = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return $"/uploads/hayvanlar/{ad}";
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tam = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tam)) System.IO.File.Delete(tam);
    }

    private async Task SahipleriYukle(string? secili = null)
    {
        if (!User.IsInRole(Roller.Admin)) return;
        var uyeler = await kullanicilar.GetUsersInRoleAsync(Roller.Uye);
        ViewBag.Sahipler = new SelectList(uyeler.OrderBy(u => u.AdSoyad), "Id", "AdSoyad", secili);
    }
}
