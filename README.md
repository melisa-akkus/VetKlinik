# PatiKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B221200008
- **Ad Soyad:** Melisa Akkuş
- **Ders Grubu:** —
- **GitHub:** https://github.com/melisa-akkus/VetKlinik

## Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi 2026-2027 Güz dönemi proje ödevi.
ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulamada hayvan sahipleri evcil
hayvanlarını kaydedip veteriner hekimlerden randevu alabilir, aşı takvimini takip
edebilir. Uygulama ayrıca bir yapay zekâ asistanının çağırabileceği araçlar sunan
bir **MCP (Model Context Protocol)** sunucusu içerir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQL Server (LocalDB)
- ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- ModelContextProtocol.AspNetCore
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Çalıştırma

1. `VetKlinik.slnx` dosyasını Visual Studio ile açın.
2. Uygulamayı başlatın (F5 veya `dotnet run`); veritabanı ilk açılışta migration'larla oluşturulur. Adres: http://localhost:5000
3. Admin girişi: `b221200008@sakarya.edu.tr` / `sau`

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibidir"
    ApplicationUser |o--o| Veteriner : "hesabı"
    Veteriner }o--o{ Hizmet : "verebilir (VeterinerHizmet)"
    Veteriner ||--o{ MusaitlikSaati : "çalışır"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "alır"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "için"

    Klinik {
        int Id
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id
        string Ad
        string Soyad
        string Uzmanlik
        string KullaniciId
    }
    MusaitlikSaati {
        int Id
        int VeterinerId
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string SahipId
    }
    AsiKaydi {
        int Id
        int EvcilHayvanId
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevu {
        int Id
        int EvcilHayvanId
        int VeterinerId
        int HizmetId
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

- Randevu **Bekliyor** durumunda oluşur; Admin veya ilgili veteriner **Onaylandı / Reddedildi** yapar, muayene sonrası **Tamamlandı** olur.
- Randevuda süre ve ücret o anki değerleriyle saklanır (hizmet fiyatı değişse de geçmiş korunur).
- Randevusu bulunan hizmet veya veteriner silinemez (Restrict); evcil hayvan silinirse aşı ve randevuları da silinir (Cascade).

## Yetkilendirme (Kim neyi görebilir?)

| İşlem | Admin | Veteriner | Üye |
|---|---|---|---|
| Admin paneli (hizmet, veteriner, klinik) | ✔ | ✖ | ✖ |
| Evcil hayvanları görme | Tümü | Tümü | Sadece kendi |
| Evcil hayvan ekleme | ✖ | ✖ | ✔ (kendi adına) |
| Aşı kaydı ekleme/düzenleme | ✔ | ✔ | Sadece kendi hayvanı |

Sahiplik kontrolü `Services/EvcilHayvanServisi.cs` içinde tek yerde yapılır: üye, adres çubuğundaki id'yi
değiştirse bile başka bir üyenin hayvanı sorguya hiç gelmez ve **404** döner.

## Randevu Kuralları

Tüm kurallar `Services/RandevuServisi.cs` içinde tek yerde yazılıdır (MVC, REST API ve MCP aynı servisi kullanır):

1. Hayvan randevuyu alan üyeye ait olmalı.
2. Veteriner seçilen hizmeti veriyor olmalı.
3. Randevu geçmişte olamaz ve klinik çalışma saatleri içinde olmalı.
4. Randevunun **başlangıcı + hizmet süresi** veterinerin o günkü müsaitlik aralığına sığmalı.
5. Veterinerin Bekliyor/Onaylandı durumundaki diğer randevularıyla **hizmet süresi dahil** çakışmamalı
   (`A.başlangıç < B.bitiş && B.başlangıç < A.bitiş`).
6. Randevu her zaman **Bekliyor** durumunda oluşur. Uygun değilse kullanıcıya nedeni gösterilir.

## Randevu Onay Akışı

```
Üye randevu alır ──► Bekliyor ──(Veteriner/Admin onaylar)──► Onaylandı ──(muayene notu girilir)──► Tamamlandı
                        │                                        │
                        └──(Reddet + neden)──► Reddedildi ◄──────┘
Üye, gelecekteki Bekliyor/Onaylandı randevusunu iptal edebilir ──► İptal Edildi
```

- Veteriner **Randevu Yönetimi** sayfasında yalnızca kendi randevularını görür; Admin hepsini görür ve silebilir.
- Muayene notu randevu günü gelince girilebilir; kaydedilince randevu **Tamamlandı** olur ve üye notu kendi sayfasında görür.

## REST API

API uçları `Controllers/Api` klasöründedir. Entity yerine **DTO** (`Dtos/ApiDtolari.cs`) döndürülür, filtrelemeler **LINQ** ile yapılır.
Giriş gerektiren uçlarda giriş yoksa **401**, yetki yoksa **403** döner. Örnek istekler: `VetKlinik/VetKlinik.http`.

| Metot | Uç | Açıklama | Kodlar |
|---|---|---|---|
| GET | `/api/hizmetler?maksSure=&maksUcret=` | Hizmet listesi (filtreli) | 200 |
| GET | `/api/hizmetler/{id}` | Tek hizmet | 200, 404 |
| POST | `/api/hizmetler` | Hizmet ekle (Admin) | 201, 400, 401, 403 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=&gun=` | Tüm veterinerler / filtreli liste | 200 |
| GET | `/api/veterinerler/{id}` | Tek veteriner | 200, 404 |
| GET | `/api/randevular/uygun-saatler?hizmetId=&tarih=` | Belirli tarihte, seçilen hizmet için uygun hekimler | 200, 400, 404 |
| GET | `/api/randevular` | Üyenin randevuları | 200, 401 |
| POST | `/api/randevular` | Randevu oluştur (Bekliyor) | 201, 400, 401 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Aşı geçmişi ve yaklaşan aşılar | 200, 401, 404 |
| GET | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro (Admin) | 200, 400, 401, 403 |

Admin panelindeki rapor tablosu bu API'den **jQuery AJAX** ile beslenir.

**Örnek istek:**

```http
GET /api/veterinerler?hizmetId=2&gun=1
```

**Örnek cevap (200 OK):**

```json
[
  {
    "id": 1,
    "adSoyad": "Melisa Akkuş",
    "uzmanlik": "Cerrahi",
    "hizmetler": ["Aşı"],
    "calismaSaatleri": ["Pazartesi 09:00-17:00"]
  }
]
```

![API cevabı](docs/ekran-goruntuleri/api-veterinerler.png)

## Yapay Zekâ Entegrasyonu – MCP Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle **http://localhost:5000/mcp** adresinde (Streamable HTTP) bir MCP sunucusu sunar.
Araçlar `Mcp/VetKlinikMcpAraclari.cs` dosyasındadır ve **MVC sayfaları ile REST API'nin kullandığı aynı servisleri**
(`RandevuServisi`, `EvcilHayvanServisi`) çağırır; iş kuralları tek yerde kalır.

| Araç | Ne yapar | Veri yazar mı? |
|---|---|---|
| `hizmetleri_listele()` | Hizmetleri süre ve ücretiyle listeler | Hayır |
| `uygun_saatler(hizmet, tarih)` | O gün boş olan hekim ve saatleri listeler | Hayır |
| `asi_takvimi(hayvanAdi)` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner | Hayır |
| `randevularim()` | Kullanıcının randevularını listeler | Hayır |
| `randevu_olustur(hayvanAdi, hizmet, veterinerId, tarih, saat)` | **Bekliyor** durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Evet** |

**Yetkilendirme:** `/mcp` ucu korumalıdır. Her kullanıcı sitede **MCP** menüsünden kişisel anahtar üretir; istemci
`Authorization: Bearer <anahtar>` başlığını gönderir (`Altyapi/McpAnahtarKimlikDogrulama.cs`). Veritabanında anahtarın yalnızca
SHA-256 özeti saklanır. Araçlar isteği yapan kullanıcının kimliğiyle (`ClaimsPrincipal`) çalışır, sadece onun hayvanlarını ve randevularını döndürür.

**Test:** `npx @modelcontextprotocol/inspector` → Transport: Streamable HTTP, URL: `http://localhost:5000/mcp`, Bearer anahtarı.

![MCP Inspector](docs/ekran-goruntuleri/mcp-asi-takvimi.png)

## Ekran Görüntüleri

| Sayfa | Görüntü |
|---|---|
| Ana sayfa | ![Ana sayfa](docs/ekran-goruntuleri/ana-sayfa.png) |
| Üye ol | ![Üye ol](docs/ekran-goruntuleri/uye-ol.png) |
| Admin paneli ve ciro raporu | ![Admin paneli](docs/ekran-goruntuleri/admin-panel.png) |
| Veteriner ve çalışma saatleri | ![Veteriner](docs/ekran-goruntuleri/veteriner-detay.png) |
| Hayvanlarım | ![Hayvanlarım](docs/ekran-goruntuleri/hayvanlarim.png) |
| Aşı kayıtları | ![Aşılar](docs/ekran-goruntuleri/asi-kayitlari.png) |
| Randevu al (uygun saatler) | ![Randevu al](docs/ekran-goruntuleri/randevu-al.png) |
| Çakışma uyarısı | ![Çakışma](docs/ekran-goruntuleri/cakisma-uyarisi.png) |
| Randevu yönetimi (onay/red) | ![Randevu yönetimi](docs/ekran-goruntuleri/randevu-yonetim.png) |
| Başka üyenin hayvanı (404) | ![404](docs/ekran-goruntuleri/yetkisiz-404.png) |
| REST API cevabı | ![API](docs/ekran-goruntuleri/api-veterinerler.png) |
| MCP Inspector – asi_takvimi | ![MCP aşı takvimi](docs/ekran-goruntuleri/mcp-asi-takvimi.png) |
| MCP Inspector – randevu_olustur | ![MCP randevu](docs/ekran-goruntuleri/mcp-randevu-olustur.png) |

