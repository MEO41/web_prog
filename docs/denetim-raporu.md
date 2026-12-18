# Denetim raporu

Proje, beş ayrı denetçi (gereksinimler, arka uç, güvenlik, QA ve arayüz) tarafından incelendi. Her denetçi uygulamanın kendi kopyasını ayrı bir portta çalıştırdı ve bulgularını gerçek isteklerle yeniden üretti. Bu belge bulguları ve yapılan düzeltmeleri özetler.

## Arka uç

| Bulgu | Düzeltme |
|---|---|
| Aynı saate eşzamanlı 10 randevu isteğinin hepsi 201 alıyordu (çakışma kontrolü ile kayıt arasında kilit yoktu). | Kontrol ve kayıt tek bir kilit altına alındı (`RandevuService`). 8 eşzamanlı istekten biri 201, yedisi 409 alıyor. |
| API her hatada 409 dönüyordu (kayıt yok, geçersiz girdi dahil). Eksik `baslangic` 0001-01-01 olarak okunuyordu. | `HataTuru` ile 404 / 400 / 409 ayrıldı. `baslangic` zorunlu. |
| `...Z` ile gelen UTC saat yok sayılıyor, `+00:00` sunucu saatine çevriliyordu. | `Zaman` yardımcısı saatleri klinik saat dilimine (Europe/Istanbul) çevirir. |
| 15 dakikalık hizmette 30 dakikalık adım, 10:03 gibi saatler, gelecekteki randevuyu tamamlama, geçmiş randevuyu iptal. | Adım `min(30, süre)`, dakika 5'in katı olmalı, tamamlama ve iptal zaman kuralına bağlandı. |
| Rapor hizmet adına göre gruplanıyordu. | `HizmetId`'ye göre gruplanıyor. |

## Güvenlik

| Bulgu | Düzeltme |
|---|---|
| Hesap kilitleme yoktu (kaba kuvvet). | Giriş sayfasında ve Basic kimlik doğrulamada `lockoutOnFailure`. 5 hatalı denemeden sonra hesap geçici kilitlenir. |
| Veteriner, reddedilen randevusu olan hayvanı da sonsuza kadar görebiliyor, başka hekimlerin muayene notlarını okuyabiliyordu. | Yalnızca bekleyen, onaylı ve tamamlanmış randevusu olan hastalara erişir. Hayvan detayında yalnızca kendi randevularını ve notlarını görür. |
| `/Identity/Account/RegisterConfirmation?email=...` kullanıcı Id'sini ve doğrulama belirtecini sızdırıyordu. | Sayfa kapatıldı (404). |
| Fotoğraf yalnızca uzantıya göre denetleniyordu. | JPEG, PNG ve WebP imzası (ilk baytlar) denetlenir. |
| Dış adrese `returnUrl` giriş sayfasında 500 veriyordu. | Yalnızca yerel adresler kabul edilir. |
| Hayvan sahibi olarak üye olmayan bir hesap seçilebiliyordu. | Sahip "Üye" rolünde olmak zorunda. |
| Güvenlik başlıkları yoktu. | `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` eklendi. |

## QA

| Bulgu | Düzeltme |
|---|---|
| Veteriner eklerken aynı yeni uzmanlık iki kez yazılınca ya da "cerrahi" / "Cerrahi" girilince 500. | Uzmanlıklar tr-TR kurallarıyla büyük/küçük harf duyarsız tekilleştirilir. |
| Kayıt başarısız olunca yetim Identity hesabı kalıyordu. | Kayıt başarısız olursa hesap silinir. |
| Geçersiz `KlinikId` 500, `gun=9` müsaitlik olarak kaydediliyordu. | Doğrulama eklendi. |
| "Kişisel verilerimi sil" sayfası randevusu olan üyede 500 veriyordu. | Sayfa kapatıldı (404). |
| Yetkisiz sayfalar İngilizce AccessDenied sayfasına 200 ile gidiyordu. | Türkçe 403 sayfasına (`/Home/Yasak`) yönlenir. |
| Randevu düzenlerken kendi saati dolu görünüyordu. | `haricRandevuId` API parametresi ve `randevu.js` bunu iletir. |
| Aşı tarihi boş gönderilince 0001-01-01 kaydediliyordu. | Tarih zorunlu. |
| `?kod=abc` durum sayfası geçersiz HTTP kodu üretiyordu. | 400-599 dışı kodlar 404'e çevrilir. |
| Doğrulama ve Identity hata mesajları İngilizceydi, "e-posta zaten var" iki kez görünüyordu. | Mesajlar Türkçeleştirildi, tekrarlar ayıklandı. |
| Örnek veride hiç randevu yoktu. | Dört durumda (bekliyor, onaylı, tamamlanmış + muayene notu, reddedilmiş) bugüne göre hesaplanan randevu eklendi. |

## Arayüz

- Yeşil tema, CSS değişkenleri; menü bağlantı kontrastı yaklaşık 2,4:1'den yaklaşık 6:1'e çıktı.
- 390 px genişlikte her sayfada yatay taşma vardı (143-229 px), şimdi hiçbirinde yok.
- Emoji ikonlar SVG ikon setiyle değişti. Favicon eklendi.
- Atlama bağlantısı, odak halkası, `aria-current`, `aria-live`, `aria-pressed`, fieldset/legend.
- Yönetim bağlantıları açılır menüde, tablolar kart içinde, boş durum ekranları ve ortak silme sayfası düzeni.
- Randevu sayfası iki adım kartı, hekim kartları ve saat düğmeleriyle yeniden tasarlandı.
- Kullanılmayan `_Layout.cshtml.css` kaldırıldı. Üretim modunda bu paket dosyası 500 veriyordu.

## Açık kalanlar

- Ders grubu bilgisi README'de boş. Öğrencinin doldurması gerekiyor.
- README'de bir MCP istemcisinin (ör. MCP Inspector) ekran görüntüsü yok. Örnek istemci çıktısı `docs/mcp-istemci-ciktisi.txt` dosyasında.
- Kişi adı araması hayvanları bellekte filtreliyor ve listelerde sayfalama yok. Bu veri hacminde sorun çıkarmıyor.
- Hizmet başka bir kliniğe taşınırsa hekim bağlantıları temizlenmiyor.
- Demo parolaları (`vet123`, `uye123`, `sau`) depoda yer alıyor. Ödev admin parolasını `sau` olarak istiyor.
