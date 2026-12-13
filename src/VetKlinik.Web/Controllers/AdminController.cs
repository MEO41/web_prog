using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController(ApplicationDbContext db, IRaporService raporlar) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AdminOzetModel
        {
            KlinikSayisi = await db.Klinikler.CountAsync(),
            HizmetSayisi = await db.Hizmetler.CountAsync(),
            VeterinerSayisi = await db.Veterinerler.CountAsync(),
            HayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevu = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            Bekleyenler = await db.Randevular.AsNoTracking().Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
                .OrderBy(r => r.BaslangicZamani).Take(10).ToListAsync(),
            Rapor = await raporlar.HizmetBazliRaporAsync(null, null)
        };
        return View(model);
    }
}
