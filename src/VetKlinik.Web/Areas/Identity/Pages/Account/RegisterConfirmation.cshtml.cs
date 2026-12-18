using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

// Varsayılan sayfa, e-posta doğrulama bağlantısını ve kullanıcı Id'sini herkese gösteriyordu
// (hesap var mı diye yoklamaya izin veriyordu). Uygulama e-posta doğrulaması kullanmadığından kapatıldı.
public class RegisterConfirmationModel : PageModel
{
    public IActionResult OnGet() => NotFound();
}
