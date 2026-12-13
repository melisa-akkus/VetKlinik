using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Veteriner ve Admin için randevu yönetimi: onayla, reddet, muayene notu gir.
// Veteriner yalnızca KENDİ randevularını görür ve yönetir (kontrol RandevuServisi'nde).
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class RandevuYonetimController : Controller
{
    private readonly RandevuServisi _servis;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public RandevuYonetimController(RandevuServisi servis, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _servis = servis;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
    private bool AdminMi => User.IsInRole(Roller.Admin);

    // Liste (durum filtresiyle)
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        ViewBag.SeciliDurum = durum;
        return View(await _servis.YonetimListesiAsync(KullaniciId, AdminMi, durum));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id) =>
        Sonuc(await _servis.OnaylaAsync(id, KullaniciId, AdminMi), "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? redNedeni) =>
        Sonuc(await _servis.ReddetAsync(id, KullaniciId, AdminMi, redNedeni), "Randevu reddedildi.");

    // Muayene notu formu
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await _servis.YonetimIcinGetirAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
    {
        var hata = await _servis.MuayeneNotuKaydetAsync(id, KullaniciId, AdminMi, muayeneNotu);
        if (hata == null)
        {
            TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        var randevu = await _servis.YonetimIcinGetirAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        ModelState.AddModelError(string.Empty, hata);
        randevu.MuayeneNotu = muayeneNotu;
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id) =>
        Sonuc(await _servis.SilAsync(id, KullaniciId, AdminMi), "Randevu silindi.");

    private IActionResult Sonuc(string? hata, string basariMesaji)
    {
        if (hata == null) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = hata;
        return RedirectToAction(nameof(Index));
    }
}
