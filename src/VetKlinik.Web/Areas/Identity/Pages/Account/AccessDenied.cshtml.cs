using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

// Yetkisiz sayfa isteği: İngilizce varsayılan sayfa yerine Türkçe 403 sayfasına yönlendirir.
public class AccessDeniedModel : PageModel
{
    public IActionResult OnGet() => RedirectToAction("Yasak", "Home", new { area = "" });
}
