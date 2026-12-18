using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Auth;

// REST API ve MCP ucu için: tarayıcı çerezi olmayan istemciler (MCP Inspector, Claude Desktop, curl)
// "Authorization: Basic base64(eposta:parola)" başlığıyla aynı Identity hesaplarıyla giriş yapar.
public class BasicAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    UserManager<ApplicationUser> kullaniciYoneticisi, SignInManager<ApplicationUser> girisYoneticisi)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Sema = "Basic";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var baslik)
            || !AuthenticationHeaderValue.TryParse(baslik, out var deger)
            || !Sema.Equals(deger.Scheme, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(deger.Parameter))
            return AuthenticateResult.NoResult(); // başlık yok: diğer şema (çerez) denensin

        string eposta, parola;
        try
        {
            var parcalar = Encoding.UTF8.GetString(Convert.FromBase64String(deger.Parameter)).Split(':', 2);
            if (parcalar.Length != 2) return AuthenticateResult.Fail("Geçersiz Basic başlığı.");
            (eposta, parola) = (parcalar[0], parcalar[1]);
        }
        catch (FormatException)
        {
            return AuthenticateResult.Fail("Geçersiz Basic başlığı.");
        }

        var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
        if (kullanici is null)
            return AuthenticateResult.Fail("E-posta veya parola hatalı.");
        // lockoutOnFailure: hatalı denemeler sayılır; 5 yanlıştan sonra hesap birkaç dakika kilitlenir (kaba kuvveti yavaşlatır).
        var giris = await girisYoneticisi.CheckPasswordSignInAsync(kullanici, parola, lockoutOnFailure: true);
        if (!giris.Succeeded)
            return AuthenticateResult.Fail(giris.IsLockedOut ? "Hesap geçici olarak kilitlendi." : "E-posta veya parola hatalı.");

        // Rol claim'leri de dahil tam kimlik üretilir; [Authorize(Roles=...)] çalışır.
        var kimlik = await girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Sema));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = $"{Sema} realm=\"VetKlinik\", charset=\"UTF-8\"";
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
}
