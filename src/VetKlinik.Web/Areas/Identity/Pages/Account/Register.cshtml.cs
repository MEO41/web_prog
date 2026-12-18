using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

// Varsayılan Identity kayıt sayfasının yerine geçer: Türkçe, "Ad Soyad" alanı var
// ve kayıt olan herkes otomatik olarak "Uye" (hayvan sahibi) rolüne atanır.
public class RegisterModel(
    UserManager<ApplicationUser> kullanicilar, SignInManager<ApplicationUser> girisYoneticisi) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parola zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parola")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Parola (tekrar)")]
        [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null) => ReturnUrl = returnUrl;

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return Page();

        var kullanici = new ApplicationUser
        {
            UserName = Input.Email, Email = Input.Email, EmailConfirmed = true, AdSoyad = Input.AdSoyad.Trim()
        };
        var sonuc = await kullanicilar.CreateAsync(kullanici, Input.Password);
        if (!sonuc.Succeeded)
        {
            // DuplicateUserName ve DuplicateEmail birlikte gelir; aynı mesajı bir kez göster.
            foreach (var mesaj in sonuc.Errors.Select(h => h.Description).Distinct())
                ModelState.AddModelError(string.Empty, mesaj);
            return Page();
        }

        await kullanicilar.AddToRoleAsync(kullanici, Roller.Uye);
        await girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
        return LocalRedirect(returnUrl);
    }
}
