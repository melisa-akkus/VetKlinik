using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin (hayvan sahibinin) randevu alma ve kendi randevularını görme sayfaları.
// Bütün kurallar RandevuServisi'nde; controller sadece formu servise iletir.
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly RandevuServisi _randevuServisi;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public RandevuController(RandevuServisi randevuServisi, ApplicationDbContext db,
                             UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _randevuServisi = randevuServisi;
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

    // Randevularım
    public async Task<IActionResult> Index() =>
        View(await _randevuServisi.UyeRandevulariAsync(KullaniciId));

    // Randevu al: GET ile seçimler gelirse uygun saatler de listelenir
    [HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId, DateOnly? tarih)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        if (evcilHayvanId.HasValue && hizmetId.HasValue && tarih.HasValue)
        {
            if (tarih < DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.Tarih), "Geçmiş bir tarih seçilemez.");
            else
            {
                model.UygunSaatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);
                if (!model.UygunSaatler.Any())
                    ViewBag.SaatYokNedeni = await _randevuServisi.UygunSaatYokNedeniAsync(hizmetId.Value, tarih.Value);
            }
        }

        await ListeleriDoldurAsync(model);
        if (!model.Hayvanlar.Any())
        {
            TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "EvcilHayvan");
        }
        return View(model);
    }

    // Randevuyu kaydet (uygun saat butonundan ya da elle girilen saatten)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RandevuAlViewModel model)
    {
        if (model.VeterinerId == null) ModelState.AddModelError(string.Empty, "Veteriner seçin.");
        if (model.Saat == null) ModelState.AddModelError(string.Empty, "Saat seçin.");

        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
            var (randevu, hatalar) = await _randevuServisi.OlusturAsync(
                KullaniciId, model.EvcilHayvanId!.Value, model.VeterinerId!.Value, model.HizmetId!.Value, baslangic);

            if (randevu != null)
            {
                TempData["Basari"] = $"Randevu talebiniz alındı ({randevu.BaslangicZamani:dd.MM.yyyy HH:mm}). " +
                                     "Veteriner onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Index));
            }
            // Uygun değilse kullanıcıyı NEDENİYLE uyar
            foreach (var hata in hatalar)
                ModelState.AddModelError(string.Empty, hata);
        }

        if (model.HizmetId.HasValue && model.Tarih.HasValue)
            model.UygunSaatler = await _randevuServisi.UygunSaatleriGetirAsync(model.HizmetId.Value, model.Tarih.Value);
        await ListeleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var hata = await _randevuServisi.UyeIptalEtAsync(id, KullaniciId);
        if (hata == null) TempData["Basari"] = "Randevu iptal edildi.";
        else TempData["Hata"] = hata;
        return RedirectToAction(nameof(Index));
    }

    private async Task ListeleriDoldurAsync(RandevuAlViewModel model)
    {
        model.Hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == KullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem(e.Ad + " (" + e.Tur + ")", e.Id.ToString()))
            .ToListAsync();

        model.Hizmetler = (await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
            .Select(h => new SelectListItem($"{h.Ad} - {h.SureDakika} dk - {h.Ucret:C0}", h.Id.ToString()))
            .ToList();

        // Elle saat girme formu için: seçilen hizmeti veren veterinerler
        model.TumVeterinerler = await _db.Veterinerler
            .Where(v => model.HizmetId == null || v.Hizmetler.Any(h => h.Id == model.HizmetId))
            .OrderBy(v => v.Ad)
            .Select(v => new SelectListItem(v.Ad + " " + v.Soyad, v.Id.ToString()))
            .ToListAsync();
    }
}
