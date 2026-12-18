using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetKlinik.Web.Areas.Identity.Pages.Account.Manage;

// Varsayılan "hesabı sil" sayfası randevusu olan üyede veritabanı hatasıyla 500 veriyordu
// (randevu geçmişi korunur). Kendi kendine hesap silme bu uygulamada desteklenmiyor.
public class DeletePersonalDataModel : PageModel
{
    public IActionResult OnGet() => NotFound();
    public IActionResult OnPost() => NotFound();
}
