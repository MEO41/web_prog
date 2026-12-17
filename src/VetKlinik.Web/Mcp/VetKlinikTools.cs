using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar. MVC sayfaları ve REST API ile AYNI servis
// katmanını kullanır (iş kuralları tek yerde). Uç nokta yetkilendirme ister ve her araç,
// çağıran kullanıcının erişebildiği verilerle sınırlıdır.
[McpServerToolType]
public class VetKlinikTools(
    IRandevuService randevular, IHayvanService hayvanlar, ApplicationDbContext db, IHttpContextAccessor http)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Türkçe karakterler \u0131 gibi kaçış dizilerine çevrilmesin; model düz metni okusun.
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private ClaimsPrincipal Kullanici => http.HttpContext?.User ?? new ClaimsPrincipal();

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin sunduğu hizmetleri (id, ad, süre, ücret) listeler. Diğer araçlar için hizmet id'sini bulmakta kullanılır.")]
    public async Task<string> HizmetleriListele()
    {
        var liste = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik!.Ad)).ToListAsync();
        return JsonSerializer.Serialize(liste, Json);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen hizmet için seçilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-21)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-21).";
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return $"{hizmetId} numaralı hizmet bulunamadı. Önce hizmetleri_listele aracını çağırın.";

        var sonuc = await randevular.UygunHekimleriGetirAsync(hizmetId, gun);
        if (sonuc.Count == 0) return $"{tarih} tarihinde bu hizmet için boş hekim/saat yok (klinik kapalı olabilir veya tüm saatler dolu).";

        var ozet = sonuc.Select(h => new
        {
            veterinerId = h.VeterinerId,
            hekim = $"{h.Unvan} {h.AdSoyad}".Trim(),
            bosSaatler = h.UygunSaatler.Select(s => s.Baslangic.ToString("HH:mm") + "-" + s.Bitis.ToString("HH:mm"))
        });
        return JsonSerializer.Serialize(ozet, Json);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner. Yalnızca çağıran kullanıcının erişebildiği hayvanlar aranır.")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi)) return "Hayvan adı boş olamaz.";
        var sonuc = await hayvanlar.AsiTakvimiAdaGoreAsync(hayvanAdi, Kullanici);
        if (sonuc.Count == 0) return $"'{hayvanAdi}' adında, hesabınıza kayıtlı bir evcil hayvan bulunamadı.";
        return JsonSerializer.Serialize(sonuc, Json);
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Hekim müsait değilse veya çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Veteriner id'si (uygun_saatler aracından alınır)")] int veterinerId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-21 10:30)")] string baslangic,
        [Description("İsteğe bağlı not")] string? aciklama = null)
    {
        if (Kullanici.IsInRole(Roller.Veteriner) && !Kullanici.IsInRole(Roller.Admin))
            return "Veteriner hesapları randevu oluşturamaz; randevuyu hayvan sahibi veya admin oluşturur.";
        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
            return "Başlangıç yyyy-MM-dd HH:mm biçiminde olmalıdır (ör. 2026-12-21 10:30).";

        var eslesen = await hayvanlar.AsiTakvimiAdaGoreAsync(hayvanAdi, Kullanici);
        if (eslesen.Count == 0) return $"'{hayvanAdi}' adında, hesabınıza kayıtlı bir evcil hayvan bulunamadı.";
        if (eslesen.Count > 1) return $"'{hayvanAdi}' adında birden fazla hayvan var; lütfen web arayüzünden randevu alın.";

        var sonuc = await randevular.OlusturAsync(eslesen[0].HayvanId, hizmetId, veterinerId, zaman, aciklama);
        if (!sonuc.Basarili) return $"Randevu oluşturulamadı: {sonuc.Hata}";

        var r = sonuc.Randevu!;
        return $"Randevu oluşturuldu (no: {r.Id}). Durum: Bekliyor — hekim veya admin onayladığında kesinleşir. " +
               $"{r.BaslangicZamani:dd.MM.yyyy HH:mm}-{r.BitisZamani:HH:mm}, ücret: {r.Ucret:N2} ₺.";
    }
}
