# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** _(doldurulacak)_
- **Ad Soyad:** _(doldurulacak)_
- **Ders Grubu:** _(doldurulacak)_
- **GitHub:** https://github.com/MEO41/web_prog

> Sakarya Üniversitesi, Web Programlama dersi, 2026-2027 Güz dönemi proje ödevi.

## Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama, bir veteriner kliniğinin günlük işlerini yönetir:

- **Klinik ve hizmetler:** çalışma saatleri; muayene, aşı, kısırlaştırma gibi hizmetlerin süre ve ücretleri
- **Veteriner hekimler:** uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleri
- **Hayvan sahipleri ve evcil hayvanlar:** üyelik, birden fazla evcil hayvan kaydı, aşı geçmişi ve muayene notları
- **Randevu sistemi:** hekim müsaitliğine ve hizmet süresine göre çakışma kontrolü; "Bekliyor / Onaylandı / Reddedildi" onay akışı
- **REST API:** LINQ ile filtreleme ve raporlama yapan, DTO döndüren uç noktalar
- **MCP sunucusu:** yapay zekâ asistanlarının çağırabileceği araçlar (`uygun_saatler`, `asi_takvimi`, `randevu_olustur`)

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ, SQLite
- ASP.NET Core Identity (roller: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Çalıştırma

```bash
dotnet restore
dotnet ef database update --project src/VetKlinik.Web
dotnet run --project src/VetKlinik.Web
```

## Proje Durumu

Proje geliştirme aşamasındadır. Veritabanı modeli (ER diyagramı), ekran görüntüleri, REST API uçları ve MCP araçları proje ilerledikçe bu dosyaya eklenecektir.
