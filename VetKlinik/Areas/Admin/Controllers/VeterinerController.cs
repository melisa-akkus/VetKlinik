using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Areas.Admin.Models;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Veteriner CRUD + verebildiği hizmetler + müsaitlik saatleri – sadece Admin.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public VeterinerController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // READ: liste
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();
        return View(veterinerler);
    }

    // READ: detay + müsaitlik saatleri yönetimi
    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        ViewBag.YeniMusaitlik = new MusaitlikFormViewModel { VeterinerId = id };
        return View(veteriner);
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        var model = new VeterinerFormViewModel();
        await HizmetListesiniDoldur(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni veteriner için şifre zorunludur.");

        if (await _kullaniciYoneticisi.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir kullanıcı var.");

        if (!ModelState.IsValid)
        {
            await HizmetListesiniDoldur(model);
            return View(model);
        }

        // 1) Veterinerin giriş yapacağı hesabı oluştur ve "Veteriner" rolü ver
        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            Ad = model.Ad,
            Soyad = model.Soyad,
            PhoneNumber = model.Telefon
        };
        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await HizmetListesiniDoldur(model);
            return View(model);
        }
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);

        // 2) Veteriner kaydını oluştur ve seçilen hizmetleri bağla
        var veteriner = new Veteriner
        {
            Ad = model.Ad,
            Soyad = model.Soyad,
            Uzmanlik = model.Uzmanlik,
            Telefon = model.Telefon,
            KullaniciId = kullanici.Id,
            Hizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetIdler.Contains(h.Id)).ToListAsync()
        };
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi çalışma saatlerini tanımlayın.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad,
            Uzmanlik = veteriner.Uzmanlik,
            Telefon = veteriner.Telefon,
            Email = veteriner.Kullanici?.Email ?? string.Empty,
            SeciliHizmetIdler = veteriner.Hizmetler.Select(h => h.Id).ToList()
        };
        await HizmetListesiniDoldur(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        // E-posta başka bir kullanıcıya ait mi?
        var ayniEpostali = await _kullaniciYoneticisi.FindByEmailAsync(model.Email);
        if (ayniEpostali != null && ayniEpostali.Id != veteriner.KullaniciId)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta başka bir kullanıcıya ait.");

        if (!ModelState.IsValid)
        {
            await HizmetListesiniDoldur(model);
            return View(model);
        }

        veteriner.Ad = model.Ad;
        veteriner.Soyad = model.Soyad;
        veteriner.Uzmanlik = model.Uzmanlik;
        veteriner.Telefon = model.Telefon;

        // Hizmetleri yeniden bağla (çoka-çok ilişkide EF ara tabloyu kendisi günceller)
        veteriner.Hizmetler.Clear();
        foreach (var hizmet in await _db.Hizmetler.Where(h => model.SeciliHizmetIdler.Contains(h.Id)).ToListAsync())
            veteriner.Hizmetler.Add(hizmet);

        // Bağlı hesabı güncelle
        if (veteriner.Kullanici != null)
        {
            veteriner.Kullanici.Ad = model.Ad;
            veteriner.Kullanici.Soyad = model.Soyad;
            veteriner.Kullanici.PhoneNumber = model.Telefon;
            veteriner.Kullanici.Email = model.Email;
            veteriner.Kullanici.UserName = model.Email;
            await _kullaniciYoneticisi.UpdateAsync(veteriner.Kullanici);

            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                var token = await _kullaniciYoneticisi.GeneratePasswordResetTokenAsync(veteriner.Kullanici);
                await _kullaniciYoneticisi.ResetPasswordAsync(veteriner.Kullanici, token, model.Sifre);
            }
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = veteriner.Kullanici;
        _db.Veterinerler.Remove(veteriner);   // müsaitlik saatleri Cascade ile silinir
        await _db.SaveChangesAsync();

        // Giriş hesabını da kaldır
        if (kullanici != null)
            await _kullaniciYoneticisi.DeleteAsync(kullanici);

        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Müsaitlik saatleri ----

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikFormViewModel model)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);
        if (veteriner == null) return NotFound();

        var klinik = await _db.Klinikler.FirstAsync();
        string? hata = null;

        if (model.BitisSaati <= model.BaslangicSaati)
            hata = "Bitiş saati başlangıçtan sonra olmalı.";
        else if (model.BaslangicSaati < klinik.AcilisSaati || model.BitisSaati > klinik.KapanisSaati)
            hata = $"Saatler klinik çalışma saatleri ({klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm}) içinde olmalı.";
        // Aynı gün için çakışan bir aralık var mı? (iki aralık çakışır: A.bas < B.bit ve B.bas < A.bit)
        else if (veteriner.MusaitlikSaatleri.Any(m => m.Gun == model.Gun &&
                     model.BaslangicSaati < m.BitisSaati && m.BaslangicSaati < model.BitisSaati))
            hata = "Bu gün için girilen saatler mevcut bir aralıkla çakışıyor.";

        if (hata != null)
        {
            TempData["Hata"] = hata;
        }
        else
        {
            _db.MusaitlikSaatleri.Add(new MusaitlikSaati
            {
                VeterinerId = model.VeterinerId,
                Gun = model.Gun,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = model.BitisSaati
            });
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Çalışma saati eklendi.";
        }
        return RedirectToAction(nameof(Details), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await _db.MusaitlikSaatleri.FindAsync(id);
        if (musaitlik == null) return NotFound();

        _db.MusaitlikSaatleri.Remove(musaitlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
    }

    private async Task HizmetListesiniDoldur(VeterinerFormViewModel model)
    {
        model.TumHizmetler = await _db.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk)",
                Selected = model.SeciliHizmetIdler.Contains(h.Id)
            })
            .ToListAsync();
    }
}
