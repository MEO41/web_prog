using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

// Varsayılan Identity giriş sayfasının Türkçe ve sadeleştirilmiş hâli (harici sağlayıcı yok).
public class LoginModel(SignInManager<ApplicationUser> girisYoneticisi) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parola zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool RememberMe { get; set; }
    }

    public void OnGet(string? returnUrl = null) => ReturnUrl = YerelAdres(returnUrl);

    // Dış bir adres verilirse (open redirect denemesi) ana sayfaya düşer; 500 hatası vermez.
    private string YerelAdres(string? adres) => Url.IsLocalUrl(adres) ? adres! : Url.Content("~/");

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl = YerelAdres(returnUrl);
        ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return Page();

        var sonuc = await girisYoneticisi.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
        if (sonuc.Succeeded) return LocalRedirect(returnUrl);
        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Hesap birkaç dakika kilitlendi, sonra tekrar deneyin.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
        return Page();
    }
}
