using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    public HomeController(ApplicationDbContext db) => _db = db;

    // Ana sayfa: klinik bilgisi, hizmetler ve veterinerler herkese açık gösterilir
    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await _db.Klinikler.FirstOrDefaultAsync();
        ViewBag.Veterinerler = await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync();
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ucret).ToListAsync();
        return View(hizmetler);
    }

    public IActionResult Error() => View();
}
