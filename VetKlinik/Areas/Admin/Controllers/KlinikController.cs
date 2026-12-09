using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Tek klinik olduğu için sadece bilgileri görüntüleme ve düzenleme var.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _db;
    public KlinikController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Edit()
    {
        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalı.");

        if (!ModelState.IsValid) return View(model);

        var klinik = await _db.Klinikler.FindAsync(model.Id);
        if (klinik == null) return NotFound();

        klinik.Ad = model.Ad;
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}
