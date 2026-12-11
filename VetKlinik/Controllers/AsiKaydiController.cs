using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Aşı kaydı ekleme/düzenleme/silme. Listeleme hayvanın detay sayfasında yapılır.
// Hayvanın sahibi, Admin veya Veteriner aşı kaydı girebilir.
[Authorize]
public class AsiKaydiController : Controller
{
    private readonly EvcilHayvanServisi _servis;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public AsiKaydiController(EvcilHayvanServisi servis, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _servis = servis;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
    private bool TumunuGorebilir => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    // CREATE
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await _servis.GetirAsync(hayvanId, KullaniciId, TumunuGorebilir);
        if (hayvan == null) return NotFound();

        ViewBag.Hayvan = hayvan;
        return View(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi model)
    {
        var hayvan = await _servis.GetirAsync(model.EvcilHayvanId, KullaniciId, TumunuGorebilir);
        if (hayvan == null) return NotFound();

        foreach (var hata in EvcilHayvanServisi.AsiKurallariniKontrolEt(model, hayvan))
            ModelState.AddModelError(string.Empty, hata);

        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View(model);
        }

        await _servis.AsiEkleAsync(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = model.AsiAdi,
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi
        });
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvan.Id });
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await _servis.AsiGetirAsync(id, KullaniciId, TumunuGorebilir);
        if (asi == null) return NotFound();

        ViewBag.Hayvan = asi.EvcilHayvan;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydi model)
    {
        if (id != model.Id) return BadRequest();

        var asi = await _servis.AsiGetirAsync(id, KullaniciId, TumunuGorebilir);
        if (asi == null) return NotFound();

        foreach (var hata in EvcilHayvanServisi.AsiKurallariniKontrolEt(model, asi.EvcilHayvan!))
            ModelState.AddModelError(string.Empty, hata);

        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = asi.EvcilHayvan;
            return View(model);
        }

        asi.AsiAdi = model.AsiAdi;
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _servis.AsiGuncelleAsync(asi);

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    // DELETE (detay sayfasındaki onaylı form ile)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await _servis.AsiGetirAsync(id, KullaniciId, TumunuGorebilir);
        if (asi == null) return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        await _servis.AsiSilAsync(asi);
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId });
    }
}
