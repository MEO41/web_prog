using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Dtos;

// API ve MCP entity yerine bu sade nesneleri döndürür; böylece döngüsel ilişkiler
// ve gereksiz alanlar (ör. kullanıcı parolası hash'i) dışarı sızmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, string Klinik);

public record VeterinerDto(
    int Id, string AdSoyad, string? Unvan, string Klinik,
    IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> Hizmetler);

public record SaatDto(DateTime Baslangic, DateTime Bitis);

public record UygunHekimDto(int VeterinerId, string AdSoyad, string? Unvan, IReadOnlyList<SaatDto> UygunSaatler);

public record AsiDto(int Id, string AsiAdi, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi, string? Not);

public record AsiTakvimiDto(
    int HayvanId, string HayvanAdi, string Tur,
    IReadOnlyList<AsiDto> Gecmis, IReadOnlyList<AsiDto> Yaklasan);

public record RandevuDto(
    int Id, string Hayvan, string Hizmet, int SureDakika, decimal Ucret,
    string Veteriner, DateTime Baslangic, DateTime Bitis, string Durum, string? Aciklama);

public record HizmetRaporuDto(string Hizmet, int RandevuSayisi, decimal Ciro);

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçilmelidir.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmelidir.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçilmelidir.")]
    public int VeterinerId { get; set; }

    // Zorunlu: boş bırakılırsa 400 döner (eskiden 0001-01-01 olarak okunup "geçmiş zaman" hatası veriyordu).
    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Aciklama { get; set; }
}
