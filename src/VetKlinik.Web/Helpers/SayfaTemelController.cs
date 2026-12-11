using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Web.Helpers;

// Controller'lar arasında ortak: işlem sonrası kullanıcıya gösterilen bilgi/hata iletileri.
public abstract class SayfaTemelController : Controller
{
    protected void Basari(string mesaj) => TempData["Basari"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;
}
