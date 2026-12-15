using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Evcil hayvan ve aşı kayıtlarıyla ilgili iş kuralları burada, TEK YERDE yazılır.
// MVC controller'ları, REST API ve MCP araçları bu servisi kullanır.
//
// En önemli kural: SAHİPLİK KONTROLÜ.
// Üye yalnızca kendi hayvanlarını görebilir/değiştirebilir. Adres çubuğunda id değiştirse
// bile başka birinin hayvanı sorguya hiç gelmez (null döner -> 404).
// Admin ve Veteriner tüm hayvanları görebilir.
public class EvcilHayvanServisi
{
    private readonly ApplicationDbContext _db;
    public EvcilHayvanServisi(ApplicationDbContext db) => _db = db;

    // Kullanıcının erişebileceği hayvanları döndüren temel sorgu
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar(string kullaniciId, bool tumunuGorebilir)
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();
        if (!tumunuGorebilir)
            sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
        return sorgu;
    }

    public Task<List<EvcilHayvan>> ListeleAsync(string kullaniciId, bool tumunuGorebilir) =>
        ErisilebilirHayvanlar(kullaniciId, tumunuGorebilir)
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .OrderBy(e => e.Ad)
            .ToListAsync();

    public Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId, bool tumunuGorebilir) =>
        ErisilebilirHayvanlar(kullaniciId, tumunuGorebilir)
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);

    // MCP gibi isimle soran yerler için: "Pamuk'un aşıları"
    public Task<EvcilHayvan?> IsimleGetirAsync(string ad, string kullaniciId, bool tumunuGorebilir) =>
        ErisilebilirHayvanlar(kullaniciId, tumunuGorebilir)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Ad == ad);

    public async Task EkleAsync(EvcilHayvan hayvan)
    {
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
    }

    public async Task GuncelleAsync(EvcilHayvan hayvan)
    {
        _db.EvcilHayvanlar.Update(hayvan);
        await _db.SaveChangesAsync();
    }

    public async Task SilAsync(EvcilHayvan hayvan)
    {
        _db.EvcilHayvanlar.Remove(hayvan);   // aşı ve randevuları Cascade ile silinir
        await _db.SaveChangesAsync();
    }

    // ---- Aşı kayıtları ----

    // Aşı kaydını, hayvanın sahiplik kontrolüyle birlikte getirir
    public Task<AsiKaydi?> AsiGetirAsync(int asiId, string kullaniciId, bool tumunuGorebilir) =>
        _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => tumunuGorebilir || a.EvcilHayvan!.SahipId == kullaniciId)
            .FirstOrDefaultAsync(a => a.Id == asiId);

    public async Task AsiEkleAsync(AsiKaydi asi)
    {
        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
    }

    public async Task AsiGuncelleAsync(AsiKaydi asi)
    {
        _db.AsiKayitlari.Update(asi);
        await _db.SaveChangesAsync();
    }

    public async Task AsiSilAsync(AsiKaydi asi)
    {
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
    }

    // Aşı kaydı iş kuralları (hem MVC hem API hem MCP aynı kuralları kullanır)
    public static List<string> AsiKurallariniKontrolEt(AsiKaydi asi, EvcilHayvan hayvan)
    {
        var hatalar = new List<string>();
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (asi.YapildigiTarih > bugun)
            hatalar.Add("Aşının yapıldığı tarih ileri bir tarih olamaz.");
        if (asi.YapildigiTarih < hayvan.DogumTarihi)
            hatalar.Add("Aşı tarihi hayvanın doğum tarihinden önce olamaz.");
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            hatalar.Add("Sonraki doz tarihi, aşı tarihinden sonra olmalı.");
        return hatalar;
    }

    // Hayvanın aşı takvimi: geçmiş aşılar ve yaklaşan (sonraki doz tarihi gelecekte olan) aşılar.
    // REST API ve MCP aracı "asi_takvimi" aynı metodu kullanır.
    public static AsiTakvimiDto AsiTakvimiOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        AsiDto Cevir(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, AsiDurumu(a));

        var gecmis = hayvan.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih).Select(Cevir).ToList();
        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(Cevir)
            .ToList();
        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    // Aşının durumunu metin olarak verir: tablo rozetleri ve API/MCP cevapları için
    public static string AsiDurumu(AsiKaydi asi)
    {
        if (asi.SonrakiDozTarihi is not DateOnly sonraki) return "Tamamlandı";
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (sonraki < bugun) return "Gecikti";
        if (sonraki <= bugun.AddDays(30)) return "Yaklaşıyor";
        return "Planlandı";
    }
}
