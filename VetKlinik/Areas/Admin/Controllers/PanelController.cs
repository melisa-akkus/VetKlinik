using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Areas.Admin.Models;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin panelinin ana sayfası. [Authorize(Roles = "Admin")] sayesinde
// Admin rolü olmayan kullanıcılar bu alana giremez (AccessDenied sayfasına düşer).
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public PanelController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var ozet = new PanelOzetViewModel
        {
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            UyeSayisi = (await _kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye)).Count,
            EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevuSayisi = await _db.Randevular.CountAsync(r =>
                r.BaslangicZamani >= bugun && r.BaslangicZamani < bugun.AddDays(1))
        };
        return View(ozet);
    }
}
