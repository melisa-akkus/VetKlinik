using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP (Model Context Protocol) araçları.
// Bir yapay zekâ asistanı (Claude Desktop, VS Code, MCP Inspector) bu metotları "araç" olarak çağırır.
// ÖNEMLİ: Araçlar iş kuralı YAZMAZ; MVC sayfalarının ve REST API'nin kullandığı
// RandevuServisi ve EvcilHayvanServisi'ni çağırır. Kurallar tek yerde kalır.
// Her araç, isteği yapan kullanıcının (ClaimsPrincipal) kimliğiyle çalışır ve sadece onun verisini döndürür.
[McpServerToolType]
public class VetKlinikMcpAraclari
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string KullaniciId(ClaimsPrincipal? k) =>
        k?.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("Giriş gerekli.");

    private static bool TumunuGorebilir(ClaimsPrincipal? k) =>
        k != null && (k.IsInRole(Roller.Admin) || k.IsInRole(Roller.Veteriner));

    // Hizmeti id ya da ad ile bulur ("2", "Aşı", "aşı")
    private static async Task<Hizmet?> HizmetBulAsync(ApplicationDbContext db, string hizmet)
    {
        if (int.TryParse(hizmet, out var id)) return await db.Hizmetler.FindAsync(id);
        var tumu = await db.Hizmetler.ToListAsync();
        return tumu.FirstOrDefault(h => string.Equals(h.Ad, hizmet.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }

    private static bool TarihOku(string tarih, out DateOnly sonuc) =>
        DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out sonuc)
        || DateOnly.TryParseExact(tarih, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out sonuc);

    [McpServerTool(Name = "hizmetleri_listele"), Description("Klinikte verilen hizmetleri id, süre (dakika) ve ücret (TL) bilgisiyle listeler.")]
    public static async Task<string> HizmetleriListele(ApplicationDbContext db)
    {
        var liste = await db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, h.SureDakika, Ucret = h.Ucret })
            .ToListAsync();
        return JsonSerializer.Serialize(liste, Json);
    }

    [McpServerTool(Name = "uygun_saatler"), Description("Verilen tarihte, seçilen hizmet için boş olan veteriner hekimleri ve başlangıç saatlerini listeler.")]
    public static async Task<string> UygunSaatler(
        ApplicationDbContext db, RandevuServisi randevuServisi,
        [Description("Hizmetin id'si ya da adı, örn: \"Aşı\" veya \"2\"")] string hizmet,
        [Description("Tarih, yyyy-MM-dd biçiminde, örn: 2026-12-21")] string tarih)
    {
        var h = await HizmetBulAsync(db, hizmet);
        if (h == null) return $"\"{hizmet}\" adında bir hizmet bulunamadı. hizmetleri_listele aracıyla hizmetleri görebilirsiniz.";
        if (!TarihOku(tarih, out var gun)) return "Tarih yyyy-MM-dd biçiminde olmalı (örn: 2026-12-21).";
        if (gun < DateOnly.FromDateTime(DateTime.Today)) return "Geçmiş bir tarih için randevu aranamaz.";

        var sonuc = await randevuServisi.UygunSaatleriGetirAsync(h.Id, gun);
        if (!sonuc.Any())
            return $"{gun:dd.MM.yyyy} için \"{h.Ad}\" hizmetinde boş saat yok. Neden: " +
                   await randevuServisi.UygunSaatYokNedeniAsync(h.Id, gun);

        return JsonSerializer.Serialize(new
        {
            Hizmet = h.Ad,
            Tarih = gun.ToString("yyyy-MM-dd"),
            h.SureDakika,
            Veterinerler = sonuc.Select(v => new
            {
                v.VeterinerId,
                v.VeterinerAdi,
                v.Uzmanlik,
                Saatler = v.Saatler.Select(s => s.ToString("HH:mm"))
            })
        }, Json);
    }

    [McpServerTool(Name = "asi_takvimi"), Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan (sonraki doz) aşılarını döndürür. Örn: \"Pamuk'un bir sonraki aşısı ne zaman?\"")]
    public static async Task<string> AsiTakvimi(
        EvcilHayvanServisi hayvanServisi, ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi)
    {
        // Sahiplik kontrolü serviste: üye sadece KENDİ hayvanını bulabilir
        var hayvan = await hayvanServisi.IsimleGetirAsync(hayvanAdi.Trim(), KullaniciId(kullanici), TumunuGorebilir(kullanici));
        if (hayvan == null) return $"\"{hayvanAdi}\" adında size ait bir evcil hayvan bulunamadı.";

        return JsonSerializer.Serialize(EvcilHayvanServisi.AsiTakvimiOlustur(hayvan), Json);
    }

    [McpServerTool(Name = "randevularim"), Description("Kullanıcının randevularını (tarih, hayvan, hizmet, veteriner, durum) listeler.")]
    public static async Task<string> Randevularim(RandevuServisi randevuServisi, ClaimsPrincipal? kullanici)
    {
        var liste = await randevuServisi.UyeRandevulariAsync(KullaniciId(kullanici));
        if (!liste.Any()) return "Hiç randevunuz yok.";
        return JsonSerializer.Serialize(liste.Select(r => new
        {
            r.Id,
            Tarih = r.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
            Hayvan = r.EvcilHayvan?.Ad,
            Hizmet = r.Hizmet?.Ad,
            Veteriner = r.Veteriner?.AdSoyad,
            Durum = RandevuGorunum.Metin(r.Durum)
        }), Json);
    }

    [McpServerTool(Name = "randevu_olustur"), Description("Kullanıcının evcil hayvanı için \"Bekliyor\" durumunda randevu oluşturur. Saat uygun değilse (çakışma, müsaitlik dışı vb.) nedenini açıklar. Önce uygun_saatler ile boş saatleri kontrol etmek önerilir.")]
    public static async Task<string> RandevuOlustur(
        ApplicationDbContext db, RandevuServisi randevuServisi, ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi,
        [Description("Hizmetin id'si ya da adı, örn: \"Aşı\"")] string hizmet,
        [Description("Veterinerin id'si (uygun_saatler sonucundaki VeterinerId)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde, örn: 09:30")] string saat)
    {
        if (kullanici == null || !kullanici.IsInRole(Roller.Uye))
            return "Randevuyu yalnızca üye (hayvan sahibi) hesabıyla oluşturabilirsiniz.";

        var kullaniciId = KullaniciId(kullanici);
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.SahipId == kullaniciId && e.Ad == hayvanAdi.Trim());
        if (hayvan == null) return $"\"{hayvanAdi}\" adında size ait bir evcil hayvan bulunamadı.";

        var h = await HizmetBulAsync(db, hizmet);
        if (h == null) return $"\"{hizmet}\" adında bir hizmet bulunamadı.";
        if (!TarihOku(tarih, out var gun)) return "Tarih yyyy-MM-dd biçiminde olmalı.";
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
            return "Saat HH:mm biçiminde olmalı (örn: 09:30).";

        // Tüm kurallar (müsaitlik, hizmet süresine göre çakışma...) RandevuServisi'nde
        var (randevu, hatalar) = await randevuServisi.OlusturAsync(kullaniciId, hayvan.Id, veterinerId, h.Id, gun.ToDateTime(s));
        if (randevu == null)
            return "Randevu oluşturulamadı:\n- " + string.Join("\n- ", hatalar);

        return $"Randevu talebi oluşturuldu (No: {randevu.Id}). {hayvan.Ad} - {h.Ad}, " +
               $"{randevu.BaslangicZamani:dd.MM.yyyy HH:mm} ({randevu.SureDakika} dk, {randevu.Ucret:N2} TL). " +
               "Durum: Bekliyor. Veteriner onayladığında kesinleşecek.";
    }
}
