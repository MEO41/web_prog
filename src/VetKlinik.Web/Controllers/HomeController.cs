using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await db.Klinikler.AsNoTracking().Include(k => k.CalismaSaatleri).OrderBy(k => k.Id).FirstOrDefaultAsync();
        ViewBag.Hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Veterinerler = await db.Veterinerler.AsNoTracking().Include(v => v.Uzmanliklar).OrderBy(v => v.AdSoyad).ToListAsync();
        return View();
    }

    public IActionResult Privacy() => View();

    // 403/404 gibi durum kodları için ortak sayfa (UseStatusCodePagesWithReExecute buraya yönlendirir).
    public IActionResult Durum(int kod)
    {
        Response.StatusCode = kod;
        ViewBag.Kod = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
