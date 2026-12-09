using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Hizmet CRUD (Create, Read, Update, Delete) – sadece Admin.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _db;
    public HizmetController(ApplicationDbContext db) => _db = db;

    // READ: liste
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hizmetler);
    }

    // READ: detay
    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await _db.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    // CREATE
    public IActionResult Create() => View(new Hizmet { SureDakika = 30 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet model)
    {
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == model.Ad))
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir hizmet zaten var.");

        if (!ModelState.IsValid) return View(model);

        _db.Hizmetler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = $"\"{model.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet model)
    {
        if (id != model.Id) return BadRequest();

        if (await _db.Hizmetler.AnyAsync(h => h.Ad == model.Ad && h.Id != id))
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir hizmet zaten var.");

        if (!ModelState.IsValid) return View(model);

        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        hizmet.Ad = model.Ad;
        hizmet.Aciklama = model.Aciklama;
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: onay sayfası
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        // Randevusu olan hizmet silinemez (geçmiş kayıtlar bozulmasın)
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
