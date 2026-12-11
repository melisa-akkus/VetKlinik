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
2. Uygulamayı başlatın; veritabanı ilk açılışta migration'larla oluşturulur.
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

_Rapor bölümleri (ekran görüntüleri, REST API, MCP) proje ilerledikçe eklenecektir._
