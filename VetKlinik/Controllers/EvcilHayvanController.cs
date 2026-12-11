using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Evcil hayvan CRUD. Üye kendi hayvanlarını, Admin ve Veteriner tüm hayvanları görür.
// Sahiplik kontrolü servis katmanında yapılır: başkasının hayvanı için servis null döner -> 404.
[Authorize]
public class EvcilHayvanController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaksDosyaBoyutu = 2 * 1024 * 1024; // 2 MB

    private readonly EvcilHayvanServisi _servis;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
    private readonly IWebHostEnvironment _ortam;

    public EvcilHayvanController(EvcilHayvanServisi servis,
                                 UserManager<ApplicationUser> kullaniciYoneticisi,
                                 IWebHostEnvironment ortam)
    {
        _servis = servis;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _ortam = ortam;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
    private bool TumunuGorebilir => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    // READ: liste
    public async Task<IActionResult> Index()
    {
        ViewBag.TumunuGorebilir = TumunuGorebilir;
        return View(await _servis.ListeleAsync(KullaniciId, TumunuGorebilir));
    }

    // READ: detay + aşı kayıtları
    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _servis.GetirAsync(id, KullaniciId, TumunuGorebilir);
        if (hayvan == null) return NotFound();   // başkasının hayvanı da buraya düşer
        return View(hayvan);
    }

    // CREATE: sadece üyeler kendi adına hayvan ekler
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create() => View(new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        TarihVeDosyaKontrol(model);
        if (!ModelState.IsValid) return View(model);

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value,
            SahipId = KullaniciId,   // sahip her zaman giriş yapan kullanıcı
            FotografYolu = await FotografKaydetAsync(model.Fotograf)
        };
        await _servis.EkleAsync(hayvan);

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    // UPDATE: sahibi veya Admin
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _servis.GetirAsync(id, KullaniciId, User.IsInRole(Roller.Admin));
        if (hayvan == null) return NotFound();

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var hayvan = await _servis.GetirAsync(id, KullaniciId, User.IsInRole(Roller.Admin));
        if (hayvan == null) return NotFound();

        TarihVeDosyaKontrol(model);
        if (!ModelState.IsValid)
        {
            model.MevcutFotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi!.Value;
        hayvan.Kilo = model.Kilo!.Value;
        if (model.Fotograf != null)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);
        }
        await _servis.GuncelleAsync(hayvan);

        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // DELETE: sahibi veya Admin
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _servis.GetirAsync(id, KullaniciId, User.IsInRole(Roller.Admin));
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _servis.GetirAsync(id, KullaniciId, User.IsInRole(Roller.Admin));
        if (hayvan == null) return NotFound();

        FotografSil(hayvan.FotografYolu);
        await _servis.SilAsync(hayvan);
        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Yardımcılar ----

    private void TarihVeDosyaKontrol(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi ileri bir tarih olamaz.");

        if (model.Fotograf != null)
        {
            var uzanti = Path.GetExtension(model.Fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(model.Fotograf), "Sadece JPG, PNG veya WEBP yükleyebilirsiniz.");
            if (model.Fotograf.Length > MaksDosyaBoyutu)
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
        }
    }

    // Fotoğrafı wwwroot/uploads/hayvanlar altına benzersiz bir adla kaydeder
    private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;

        var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = Guid.NewGuid() + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        await using var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create);
        await dosya.CopyToAsync(akis);
        return "/uploads/hayvanlar/" + dosyaAdi;
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol)) System.IO.File.Delete(tamYol);
    }
}
