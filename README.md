# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** Y265012026
- **Ad Soyad:** Muhammed Emin ONAY
- **Ders Grubu:** _(doldurulacak)_
- **GitHub:** https://github.com/MEO41/web_prog

> Sakarya Üniversitesi, Web Programlama dersi, 2026-2027 Güz dönemi proje ödevi.

## 1. Projeyi Tanıtma

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama, bir veteriner kliniğinin günlük işlerini yönetir:

- **Klinik ve hizmetler:** kliniğin haftalık çalışma saatleri; muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım gibi hizmetlerin süre ve ücretleri.
- **Veteriner hekimler:** uzmanlık alanları, verebildikleri hizmetler ve haftalık müsaitlik saatleri.
- **Hayvan sahipleri ve evcil hayvanlar:** üyelik, birden fazla evcil hayvan (isteğe bağlı fotoğraf), aşı kayıtları ve muayene notları.
- **Randevu sistemi:** hekimin müsaitliği, kliniğin çalışma saatleri ve **hizmet süresi** dikkate alınarak çakışma kontrolü; `Bekliyor → Onaylandı / Reddedildi → Tamamlandı` onay akışı.
- **REST API:** LINQ ile filtreleme ve raporlama yapan, entity yerine DTO döndüren uç noktalar.
- **MCP sunucusu:** yapay zekâ asistanlarının çağırabileceği araçlar (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`, `hizmetleri_listele`).

### Kullanılan teknolojiler

ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First + Migration), LINQ, SQLite, ASP.NET Core Identity (roller: Admin, Veteriner, Üye), ModelContextProtocol.AspNetCore (resmî MCP C# SDK), Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (istemci doğrulaması + dinamik randevu saati seçimi).

### Mimari

```
Controllers (MVC + Api)  ┐
Mcp/VetKlinikTools       ├──►  Services (RandevuService, HayvanService, RaporService)  ──►  EF Core / SQLite
Razor görünümleri        ┘            ▲ iş kuralları tek yerde
```

MVC sayfaları, REST API ve MCP araçları **aynı servis katmanını** kullanır; çakışma hesabı, yetki filtresi ve rapor sorguları yalnızca `Services/` altında yazılmıştır.

### Rol ve yetki modeli

| Rol | Yapabilecekleri |
|---|---|
| **Admin** | Klinik, hizmet, veteriner (uzmanlık/hizmet/müsaitlik) CRUD; tüm hayvan ve randevuları görme/yönetme; randevu onay/ret; raporlar. |
| **Veteriner** | Yalnızca **kendi** randevularını görür, onaylar/reddeder; onaylı randevular için muayene notu girer; hastalarının aşı kayıtlarını ekler. |
| **Üye** | Kendi evcil hayvanları (CRUD + fotoğraf), aşı kayıtları, randevu alma/değiştirme/iptal. Üye ol sayfasından kayıt olan herkes bu rolü alır. |

**Id değiştirerek erişim engellenir:** hayvan, aşı kaydı ve randevu sorgularının hepsi `IHayvanService.ErisilebilirHayvanlar/ErisilebilirRandevular` filtresinden geçer. Başkasının kaydının id'si adres çubuğuna yazılırsa sunucu `404` döner (kaydın varlığı bile sızdırılmaz). Form alanları da (ör. `SahipId`) sunucuda yeniden belirlenir; istemciye güvenilmez.

### Randevu çakışma kuralları (`RandevuService`)

Bir randevu ancak şu koşulların **hepsi** sağlanırsa oluşur; aksi hâlde kullanıcıya nedeni yazılır:

1. Hizmet ve hekim mevcut; hekim bu hizmeti veriyor.
2. Zaman geçmişte değil ve randevu aynı gün içinde bitiyor.
3. Randevu `[başlangıç, başlangıç + hizmet süresi)` aralığı kliniğin o günkü çalışma saatinin içinde.
4. Aynı aralık hekimin o günkü müsaitlik aralıklarından birinin içinde.
5. Hekimin `Bekliyor`/`Onaylandı` durumundaki başka bir randevusuyla çakışmıyor (süre dahil; peş peşe randevular çakışmaz).
6. Aynı hayvanın aynı saatte başka randevusu yok.

Randevu anındaki ücret randevuya kopyalanır; hizmetin ücreti sonra değişse de eski randevular değişmez.

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip"
    ApplicationUser |o--o| Veteriner : "giriş hesabı"
    Klinik ||--o{ KlinikCalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalışır"
    Veteriner }o--o{ Uzmanlik : "uzmanlıkları"
    Veteriner }o--o{ Hizmet : "verebildiği"
    Veteriner ||--o{ MusaitlikSaati : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmet"
    Randevu ||--o| MuayeneNotu : "muayene notu"

    ApplicationUser { string Id PK  string AdSoyad  string Email }
    Klinik { int Id PK  string Ad  string Adres  string Telefon  string Eposta }
    KlinikCalismaSaati { int Id PK  int KlinikId FK  DayOfWeek Gun  TimeOnly Acilis  TimeOnly Kapanis }
    Hizmet { int Id PK  int KlinikId FK  string Ad  int SureDakika  decimal Ucret }
    Uzmanlik { int Id PK  string Ad }
    Veteriner { int Id PK  int KlinikId FK  string KullaniciId FK  string AdSoyad  string Unvan }
    MusaitlikSaati { int Id PK  int VeterinerId FK  DayOfWeek Gun  TimeOnly Baslangic  TimeOnly Bitis }
    EvcilHayvan { int Id PK  string SahipId FK  string Ad  string Tur  string Irk  date DogumTarihi  decimal Kilo  string FotografYolu }
    AsiKaydi { int Id PK  int EvcilHayvanId FK  string AsiAdi  date UygulamaTarihi  date SonrakiDozTarihi }
    Randevu { int Id PK  int EvcilHayvanId FK  int VeterinerId FK  int HizmetId FK  datetime Baslangic  datetime Bitis  decimal Ucret  string Durum }
    MuayeneNotu { int Id PK  int RandevuId FK  string Tani  string Tedavi  string Notlar }
```

- `Veteriner–Uzmanlik` ve `Veteriner–Hizmet` çoka-çok ilişkidir (`VeterinerUzmanliklari`, `VeterinerHizmetleri` ara tabloları).
- Silme davranışları: randevu geçmişi korunur (randevusu olan hayvan/hekim/hizmet silinemez, kullanıcıya bilgi verilir); hayvan silinince aşı kayıtları, klinik silinince çalışma saatleri, randevu silinince muayene notu da silinir.
- Enum'lar (`Durum`, `Tur`) veritabanında okunabilir metin olarak saklanır.
- Şema Code First ile oluşur: `src/VetKlinik.Web/Data/Migrations/`.

## 3. Çalıştırma

```bash
dotnet tool restore
dotnet run --project src/VetKlinik.Web      # veritabanını kendisi oluşturur ve örnek veriyi yükler
```

Uygulama `http://localhost:5101` adresinde açılır. İlk açılışta migration uygulanır; roller, admin hesabı ve örnek klinik/hekim/hayvan verileri yüklenir (`Data/SeedData.cs`). Veritabanı `src/VetKlinik.Web/app.db` (SQLite) dosyasıdır ve depoya konmaz. Depoda bağlantı parolası veya API anahtarı yoktur.

| Rol | E-posta | Parola |
|---|---|---|
| Admin | `y265012026@sakarya.edu.tr` | `sau` |
| Veteriner | `selin.arslan@vetklinik.example` / `burak.koc@vetklinik.example` | `vet123` |
| Üye | `deniz.celik@example.com` (Pamuk ve Karabaş'ın sahibi) | `uye123` |

> Parola kuralları ödevin admin parolası (`sau`) nedeniyle bilinçli olarak gevşetilmiştir (en az 3 karakter).

> Sunucuyu `dotnet run` ile başlatın; varsayılan başlatma profilini (`Development`) kullanır. Bir hesaba art arda 5 hatalı parola girilirse hesap birkaç dakika kilitlenir.

## 4. Ekran Görüntüleri

| | |
|---|---|
| ![Ana sayfa](docs/ekran/01-ana-sayfa.png) **Ana sayfa** | ![Üye ol](docs/ekran/02-uye-ol.png) **Üye ol** (kayıt olan herkes "Üye" rolü alır) |
| ![Admin paneli](docs/ekran/03-admin-paneli.png) **Admin paneli**: özet, bekleyen randevular, hizmet raporu | ![Hizmetler](docs/ekran/04-hizmetler-crud.png) **Hizmet CRUD** |
| ![Veterinerler](docs/ekran/05-veterinerler-crud.png) **Veteriner CRUD** (uzmanlık + hizmetler) | ![Müsaitlik](docs/ekran/06-hekim-musaitlik.png) **Hekim müsaitlik saatleri** |
| ![Klinik saatleri](docs/ekran/07-klinik-calisma-saatleri.png) **Klinik çalışma saatleri** | ![Randevular (admin)](docs/ekran/08-admin-randevular.png) **Admin: tüm randevular** |
| ![Hayvanlarım](docs/ekran/09-hayvanlarim.png) **Üye: hayvanlarım** | ![Hayvan detay](docs/ekran/10-hayvan-detay-asi.png) **Hayvan detayı: aşı kayıtları ve randevu geçmişi** |
| ![Randevu al](docs/ekran/11-randevu-al.png) **Randevu al**: jQuery ile REST API'den uygun hekim/saatler | ![Randevularım](docs/ekran/12-randevularim.png) **Üye: randevularım** |
| ![Veteriner randevuları](docs/ekran/13-veteriner-randevulari.png) **Veteriner: yalnızca kendi randevuları** | ![Muayene notu](docs/ekran/14-muayene-notu.png) **Tamamlanan randevu ve muayene notu** |
| ![Yetki](docs/ekran/15-yetki-404.png) **Yetki:** başka üyenin hayvanının id'si yazılınca 404 | |

Beş denetçinin (gereksinimler, arka uç, güvenlik, QA, arayüz) bulguları ve yapılan düzeltmeler [docs/denetim-raporu.md](docs/denetim-raporu.md) dosyasında.

## 5. REST API

Taban adres: `http://localhost:5101/api`. DTO döner; durum kodları `200`, `201`, `400`, `401`, `403`, `404`, `409`. Kimlik gerektiren uçlar tarayıcı çerezi **veya** `Authorization: Basic base64(eposta:parola)` ile çağrılır.

| Yöntem | Uç nokta | Açıklama | Yetki |
|---|---|---|---|
| GET | `/api/hizmetler` | Hizmetleri listeler | herkes |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Tüm veterinerler; uzmanlık/hizmete göre LINQ filtresi | herkes |
| GET | `/api/veterinerler/{id}` | Tek veteriner (`404` yoksa) | herkes |
| GET | `/api/uygun-hekimler?hizmetId=&tarih=` | Belirli tarihte, seçilen hizmet için uygun hekimler ve boş saatleri | herkes |
| GET | `/api/evcil-hayvanlar/{id}/asilar` | Aşı geçmişi + yaklaşan aşılar | sahibi / hastası olan hekim / admin |
| GET | `/api/randevular?durum=` | Kullanıcının görebildiği randevular | giriş yapmış |
| GET | `/api/randevular/{id}` | Tek randevu | yetkili kullanıcı |
| POST | `/api/randevular` | `Bekliyor` durumunda randevu oluşturur (`201` + `Location`) | Üye, Admin |
| GET | `/api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro | Admin |

**Örnek istek / cevap** (`GET /api/veterinerler?uzmanlik=Cerrahi`):

```json
[
  {
    "id": 2,
    "adSoyad": "Burak Koç",
    "unvan": "Op. Vet. Hek.",
    "klinik": "Patili Dostlar Veteriner Kliniği",
    "uzmanliklar": ["Egzotik Hayvan", "Cerrahi"],
    "hizmetler": ["Genel Muayene", "Kısırlaştırma", "Diş Temizliği"]
  }
]
```

**Randevu oluşturma** — `POST /api/randevular` (Üye hesabıyla):

```bash
curl -u deniz.celik@example.com:uye123 -H "Content-Type: application/json" \
     -d '{"evcilHayvanId":1,"hizmetId":1,"veterinerId":1,"baslangic":"2026-12-30T10:00:00","aciklama":"Kontrol"}' \
     http://localhost:5101/api/randevular
```

```
HTTP/1.1 201 Created
Location: http://localhost:5101/api/randevular/4

{ "id": 4, "hayvan": "Pamuk", "hizmet": "Genel Muayene", "sureDakika": 30, "ucret": 450.0,
  "veteriner": "Selin Arslan", "baslangic": "2026-12-30T10:00:00", "bitis": "2026-12-30T10:30:00",
  "durum": "Bekliyor", "aciklama": "Kontrol" }
```

Aynı hekime çakışan saat istenirse (`10:15`):

```
HTTP/1.1 409 Conflict
{ "hata": "Selin Arslan bu saat aralığında başka bir randevuya sahip (hizmet süresi 30 dk)." }
```

Geçersiz gövde `400` (alan bazlı doğrulama hataları), başkasının hayvanı/randevusu `404`, kimliksiz istek `401`, yetkisiz rol `403` döner.

**Rapor** — `GET /api/raporlar/hizmet-ozeti` (Admin): yalnızca onaylanan ve tamamlanan randevular sayılır.

```json
[ { "hizmet": "Diş Temizliği", "randevuSayisi": 1, "ciro": 1800.0 },
  { "hizmet": "Genel Muayene", "randevuSayisi": 1, "ciro": 450.0 } ]
```

| | | |
|---|---|---|
| ![API veterinerler](docs/ekran/16-api-veterinerler.png) | ![API rapor](docs/ekran/17-api-rapor.png) | ![API aşı](docs/ekran/18-api-asi.png) |

## 6. MCP Sunucusu

Uç nokta: `http://localhost:5101/mcp` (Streamable HTTP, `ModelContextProtocol.AspNetCore`). **Yetkilendirme zorunludur** (`Authorization: Basic ...`); yetkisiz istek `401` alır. Her araç çağıran kullanıcının erişebildiği verilerle sınırlıdır: bir üye yalnızca kendi hayvanlarının aşılarını görür ve yalnızca kendi hayvanı için randevu oluşturur. Araçlar REST API ve MVC ile aynı `Services/` katmanını kullanır (`Mcp/VetKlinikTools.cs`).

| Araç | Parametreler | Açıklama |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekim ve saatleri listeler. |
| `asi_takvimi` | `hayvanAdi` | Evcil hayvanın geçmiş ve yaklaşan aşıları. |
| `randevu_olustur` ✍️ | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic` (yyyy-MM-dd HH:mm), `aciklama?` | **Veri yazar:** `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar. |
| `hizmetleri_listele` | — | Hizmet id/ad/süre/ücret (diğer araçlar için yardımcı). |

### Bir MCP istemcisinden çağırma

Resmî MCP C# SDK'sıyla yazılmış örnek istemci [`tools/McpOrnekIstemci`](tools/McpOrnekIstemci/Program.cs) sunucuya bağlanır, araçları listeler ve çağırır:

```bash
dotnet run --project src/VetKlinik.Web                      # 1. terminal
dotnet run --project tools/McpOrnekIstemci                  # 2. terminal
```

Kısaltılmış gerçek çıktı (tam hâli: [docs/mcp-istemci-ciktisi.txt](docs/mcp-istemci-ciktisi.txt)):

```
Bağlandı: VetKlinik.Web 1.0.0.0

== tools/list ==
- hizmetleri_listele: Kliniğin sunduğu hizmetleri (id, ad, süre, ücret) listeler. ...
- uygun_saatler: Belirtilen hizmet için seçilen günde boş olan veteriner hekimleri ve randevu saatlerini listeler.
- asi_takvimi: Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner. ...
- randevu_olustur: Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. ...

== tools/call randevu_olustur {"hayvanAdi":"Pamuk","hizmetId":2,"veterinerId":1,"baslangic":"2026-12-28 15:00"} ==
Randevu oluşturuldu (no: 1). Durum: Bekliyor — hekim veya admin onayladığında kesinleşir. 28.12.2026 15:00-15:15, ücret: 300,00 ₺.

== tools/call randevu_olustur {"hayvanAdi":"Karabaş","hizmetId":2,"veterinerId":1,"baslangic":"2026-12-28 15:00"} ==
Randevu oluşturulamadı: Selin Arslan bu saat aralığında başka bir randevuya sahip (hizmet süresi 15 dk).
```

### MCP Inspector / VS Code ile bağlanma

- **MCP Inspector:** `npx @modelcontextprotocol/inspector` → Transport: *Streamable HTTP*, URL: `http://localhost:5101/mcp`, Authentication → *Custom Headers*: `Authorization: Basic <base64(eposta:parola)>` (ör. `deniz.celik@example.com:uye123`).
- **VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5101/mcp",
      "headers": { "Authorization": "Basic ZGVuaXouY2VsaWtAZXhhbXBsZS5jb206dXllMTIz" }
    }
  }
}
```

Ardından asistana *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorulduğunda asistan `asi_takvimi` aracını çağırır ve cevabı doğrudan bu uygulamadan alır.

## 7. Proje Yapısı

```
src/VetKlinik.Web/
  Controllers/        MVC controller'ları (Klinik, Hizmet, Veteriner, EvcilHayvan, AsiKaydi, Randevu, Admin, Home)
  Controllers/Api/    REST API (KatalogApiController, RandevuApiController)
  Services/           RandevuService, HayvanService (yetki filtresi), RaporService  ← ortak iş kuralları
  Mcp/                VetKlinikTools (MCP araçları)
  Auth/               BasicAuthenticationHandler (API ve MCP için)
  Models/ Dtos/ ViewModels/ Data/   varlıklar, DTO'lar, DbContext, migration, seed
  Views/ Areas/Identity/            Razor görünümleri, Türkçe giriş / üye ol sayfaları
  wwwroot/js/randevu.js             jQuery ile dinamik randevu saati seçimi
tools/McpOrnekIstemci/              örnek MCP istemcisi
docs/                               ekran görüntüleri, denetim raporu ve MCP istemci çıktısı
```

Doğrulama hem istemci tarafında (jQuery Validation + unobtrusive, `DataAnnotations`'tan üretilir) hem sunucu tarafında (`ModelState` ve servis kuralları) yapılır.
