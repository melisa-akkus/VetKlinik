using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Bir veterinerin bir gündeki boş randevu saatleri
public record VeterinerUygunSaatleri(int VeterinerId, string VeterinerAdi, string Uzmanlik, List<DateTime> Saatler);

// Randevu iş kuralları TEK YERDE: müsaitlik, hizmet süresine göre çakışma, sahiplik.
// MVC sayfaları, REST API ve MCP araçları bu servisi kullanır.
public class RandevuServisi
{
    // Takvimde kaç dakikada bir başlangıç saati önerileceği
    public const int SlotAraligiDakika = 15;

    // Bu durumdaki randevular saati "dolu" sayar (reddedilen/iptal edilen saymaz)
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly ApplicationDbContext _db;
    public RandevuServisi(ApplicationDbContext db) => _db = db;

    // İki zaman aralığı çakışır mı?  [aBas, aBit) ile [bBas, bBit)
    public static bool CakisiyorMu(DateTime aBas, DateTime aBit, DateTime bBas, DateTime bBit) =>
        aBas < bBit && bBas < aBit;

    // Bir veterinerin belirli bir gündeki aktif randevuları
    private Task<List<Randevu>> GunlukRandevularAsync(int veterinerId, DateOnly tarih)
    {
        var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBit = gunBas.AddDays(1);
        return _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunBit)
            .ToListAsync();
    }

    // Seçilen hizmet ve tarih için, o hizmeti veren veterinerlerin boş saatlerini döndürür.
    // (MCP aracı "uygun_saatler" de bunu kullanır.)
    public async Task<List<VeterinerUygunSaatleri>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return new();

        var klinik = await _db.Klinikler.FirstAsync();
        var simdi = DateTime.Now;

        // Haftanın gününü C# tarafında hesaplayıp sorguya sabit değer olarak veriyoruz.
        // (Sorgunun içinde tarih.DayOfWeek yazılırsa SQL Server'ın dil ayarına göre
        //  günler kayabiliyor; Türkçe SQL Server'da Pazartesi, Pazar gibi algılanabiliyor.)
        var gun = tarih.DayOfWeek;

        // LINQ: bu hizmeti verebilen ve o gün çalışan veterinerler
        var veterinerler = await _db.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Where(v => v.MusaitlikSaatleri.Any(m => m.Gun == gun))
            .OrderBy(v => v.Ad)
            .ToListAsync();

        var sonuc = new List<VeterinerUygunSaatleri>();
        foreach (var vet in veterinerler)
        {
            var randevular = await GunlukRandevularAsync(vet.Id, tarih);
            var saatler = new List<DateTime>();

            foreach (var aralik in vet.MusaitlikSaatleri.Where(m => m.Gun == gun).OrderBy(m => m.BaslangicSaati))
            {
                // Çalışma aralığını klinik saatleriyle sınırla
                var bas = aralik.BaslangicSaati < klinik.AcilisSaati ? klinik.AcilisSaati : aralik.BaslangicSaati;
                var bit = aralik.BitisSaati > klinik.KapanisSaati ? klinik.KapanisSaati : aralik.BitisSaati;

                for (var t = tarih.ToDateTime(bas); t.AddMinutes(hizmet.SureDakika) <= tarih.ToDateTime(bit); t = t.AddMinutes(SlotAraligiDakika))
                {
                    if (t <= simdi) continue; // geçmiş saat olmaz
                    var tBit = t.AddMinutes(hizmet.SureDakika);
                    // Hizmet süresi boyunca başka bir randevuyla çakışıyor mu?
                    if (randevular.Any(r => CakisiyorMu(t, tBit, r.BaslangicZamani, r.BaslangicZamani.AddMinutes(r.SureDakika))))
                        continue;
                    saatler.Add(t);
                }
            }

            if (saatler.Count > 0)
                sonuc.Add(new VeterinerUygunSaatleri(vet.Id, vet.AdSoyad, vet.Uzmanlik, saatler));
        }
        return sonuc;
    }

    // Hiç boş saat çıkmazsa kullanıcıya NEDENİNİ açıklar
    public async Task<string> UygunSaatYokNedeniAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return "Hizmet bulunamadı.";

        var veterinerler = await _db.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .ToListAsync();
        if (!veterinerler.Any())
            return $"\"{hizmet.Ad}\" hizmetini veren bir veteriner tanımlı değil.";

        var gun = GunAdlari.Turkce(tarih.DayOfWeek);
        var calisanlar = veterinerler.Where(v => v.MusaitlikSaatleri.Any(m => m.Gun == tarih.DayOfWeek)).ToList();
        if (!calisanlar.Any())
            return $"\"{hizmet.Ad}\" hizmetini veren veterinerler {gun} günü çalışmıyor " +
                   $"({string.Join(", ", veterinerler.Select(v => v.AdSoyad + ": " + CalismaGunleri(v)))}).";

        var klinik = await _db.Klinikler.FirstAsync();
        return $"{gun} günü çalışan veterinerlerin ({string.Join(", ", calisanlar.Select(v => v.AdSoyad))}) " +
               $"tüm saatleri dolu ya da {hizmet.SureDakika} dakikalık hizmet çalışma saatlerine " +
               $"(klinik: {klinik.AcilisSaati:HH:mm}-{klinik.KapanisSaati:HH:mm}) sığmıyor.";
    }

    private static string CalismaGunleri(Veteriner v) =>
        v.MusaitlikSaatleri.Any()
            ? string.Join("/", v.MusaitlikSaatleri.Select(m => GunAdlari.Turkce(m.Gun)).Distinct())
            : "çalışma saati yok";

    // Randevu oluşturur. Kurallardan biri tutmazsa randevu oluşmaz ve NEDENİ döner.
    // Randevu her zaman "Bekliyor" durumunda oluşur.
    public async Task<(Randevu? Randevu, List<string> Hatalar)> OlusturAsync(
        string kullaniciId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        var hatalar = new List<string>();

        // 1) Hayvan bu kullanıcının mı? (başkasının hayvanına randevu alınamaz)
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
        if (hayvan == null) hatalar.Add("Evcil hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) hatalar.Add("Hizmet bulunamadı.");

        var vet = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet == null) hatalar.Add("Veteriner bulunamadı.");

        if (hatalar.Any()) return (null, hatalar);

        var bitis = baslangic.AddMinutes(hizmet!.SureDakika);
        var klinik = await _db.Klinikler.FirstAsync();

        // 2) Geçmiş zaman olamaz
        if (baslangic <= DateTime.Now)
            hatalar.Add("Geçmiş bir tarihe randevu alınamaz.");

        // 3) Veteriner bu hizmeti veriyor mu?
        if (!vet!.Hizmetler.Any(h => h.Id == hizmetId))
            hatalar.Add($"{vet.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor.");

        // 4) Klinik saatleri ve hizmet aynı gün bitmeli
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        if (bitis.Date != baslangic.Date || basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            hatalar.Add($"Klinik {klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm} saatleri arasında açık. " +
                        $"Bu hizmet {hizmet.SureDakika} dk sürdüğü için en geç {klinik.KapanisSaati.AddMinutes(-hizmet.SureDakika):HH:mm}'de başlamalı.");

        // 5) Veterinerin müsaitlik saatleri içinde mi? (hizmet süresinin tamamı sığmalı)
        var gunAraliklari = vet.MusaitlikSaatleri.Where(m => m.Gun == baslangic.DayOfWeek).ToList();
        if (!gunAraliklari.Any(m => basSaat >= m.BaslangicSaati && bitSaat <= m.BitisSaati && bitis.Date == baslangic.Date))
        {
            var calisma = gunAraliklari.Any()
                ? string.Join(", ", gunAraliklari.OrderBy(m => m.BaslangicSaati).Select(m => $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}"))
                : "bu gün çalışmıyor";
            hatalar.Add($"{vet.AdSoyad} {GunAdlari.Turkce(baslangic.DayOfWeek)} günü müsait değil ({calisma}).");
        }

        // 6) Çakışma: hizmet süresi dahil, veterinerin diğer randevularıyla
        var cakisan = (await GunlukRandevularAsync(veterinerId, DateOnly.FromDateTime(baslangic)))
            .FirstOrDefault(r => CakisiyorMu(baslangic, bitis, r.BaslangicZamani, r.BaslangicZamani.AddMinutes(r.SureDakika)));
        if (cakisan != null)
            hatalar.Add($"{vet.AdSoyad}'nin {cakisan.BaslangicZamani:HH:mm} - {cakisan.BaslangicZamani.AddMinutes(cakisan.SureDakika):HH:mm} " +
                        $"arasında başka bir randevusu var. Seçtiğiniz saat ({baslangic:HH:mm} - {bitis:HH:mm}) bununla çakışıyor.");

        // 7) Aynı hayvanın aynı saatte başka randevusu olmasın
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == evcilHayvanId
                                               && AktifDurumlar.Contains(r.Durum)
                                               && r.BaslangicZamani < bitis
                                               && baslangic < r.BaslangicZamani.AddMinutes(r.SureDakika)))
            hatalar.Add($"{hayvan!.Ad} için bu saatlerde zaten bir randevu var.");

        if (hatalar.Any()) return (null, hatalar);

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,   // o anki süre ve ücret saklanır
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return (randevu, hatalar);
    }

    // ---- Veteriner / Admin: randevu yönetimi ----

    // Admin tüm randevuları, veteriner sadece KENDİ randevularını görür
    public IQueryable<Randevu> YonetilebilirRandevular(string kullaniciId, bool adminMi) =>
        _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => adminMi || r.Veteriner!.KullaniciId == kullaniciId);

    public async Task<List<Randevu>> YonetimListesiAsync(string kullaniciId, bool adminMi, RandevuDurumu? durum)
    {
        var sorgu = YonetilebilirRandevular(kullaniciId, adminMi);
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);
        return await sorgu
            .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)   // bekleyenler en üstte
            .ThenByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<Randevu?> YonetimIcinGetirAsync(int id, string kullaniciId, bool adminMi) =>
        YonetilebilirRandevular(kullaniciId, adminMi).FirstOrDefaultAsync(r => r.Id == id);

    // Onay: yalnızca "Bekliyor" randevu onaylanabilir
    public async Task<string?> OnaylaAsync(int id, string kullaniciId, bool adminMi)
    {
        var r = await YonetimIcinGetirAsync(id, kullaniciId, adminMi);
        if (r == null) return "Randevu bulunamadı.";
        if (r.Durum != RandevuDurumu.Bekliyor) return "Sadece bekleyen randevular onaylanabilir.";
        if (r.BaslangicZamani <= DateTime.Now) return "Saati geçmiş randevu onaylanamaz.";

        r.Durum = RandevuDurumu.Onaylandi;
        r.RedNedeni = null;
        await _db.SaveChangesAsync();
        return null;
    }

    // Red: "Bekliyor" ya da "Onaylandı" randevu, bir nedenle reddedilebilir
    public async Task<string?> ReddetAsync(int id, string kullaniciId, bool adminMi, string? neden)
    {
        var r = await YonetimIcinGetirAsync(id, kullaniciId, adminMi);
        if (r == null) return "Randevu bulunamadı.";
        if (r.Durum != RandevuDurumu.Bekliyor && r.Durum != RandevuDurumu.Onaylandi)
            return "Bu randevu reddedilemez.";
        if (string.IsNullOrWhiteSpace(neden)) return "Red nedeni yazmalısınız.";

        r.Durum = RandevuDurumu.Reddedildi;
        r.RedNedeni = neden.Trim();
        await _db.SaveChangesAsync();
        return null;
    }

    // Tamamla + muayene notu: onaylı randevu, randevu günü geldiyse tamamlanır.
    // Tamamlanmış randevunun notu sonradan düzenlenebilir.
    public async Task<string?> MuayeneNotuKaydetAsync(int id, string kullaniciId, bool adminMi, string? not)
    {
        var r = await YonetimIcinGetirAsync(id, kullaniciId, adminMi);
        if (r == null) return "Randevu bulunamadı.";
        if (string.IsNullOrWhiteSpace(not)) return "Muayene notu boş olamaz.";
        if (not.Length > 2000) return "Muayene notu en fazla 2000 karakter olabilir.";

        if (r.Durum == RandevuDurumu.Onaylandi)
        {
            if (r.BaslangicZamani.Date > DateTime.Today)
                return "Randevu günü gelmeden muayene tamamlanamaz.";
            r.Durum = RandevuDurumu.Tamamlandi;
        }
        else if (r.Durum != RandevuDurumu.Tamamlandi)
        {
            return "Muayene notu sadece onaylanmış veya tamamlanmış randevuya girilebilir.";
        }

        r.MuayeneNotu = not.Trim();
        await _db.SaveChangesAsync();
        return null;
    }

    // Admin silme (CRUD'un Delete adımı)
    public async Task<string?> SilAsync(int id, string kullaniciId, bool adminMi)
    {
        if (!adminMi) return "Randevuyu sadece Admin silebilir.";
        var r = await YonetimIcinGetirAsync(id, kullaniciId, adminMi);
        if (r == null) return "Randevu bulunamadı.";
        _db.Randevular.Remove(r);
        await _db.SaveChangesAsync();
        return null;
    }

    // Üyenin kendi randevuları
    public Task<List<Randevu>> UyeRandevulariAsync(string kullaniciId) =>
        _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

    // Üye yalnızca kendi, henüz gerçekleşmemiş, Bekliyor/Onaylandı randevusunu iptal edebilir
    public async Task<string?> UyeIptalEtAsync(int randevuId, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);
        if (randevu == null) return "Randevu bulunamadı.";
        if (!AktifDurumlar.Contains(randevu.Durum)) return "Bu randevu iptal edilemez.";
        if (randevu.BaslangicZamani <= DateTime.Now) return "Geçmiş randevu iptal edilemez.";

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return null;
    }
}
