using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// GET /api/evcilhayvanlar/5/asilar -> hayvanın geçmiş ve yaklaşan aşıları
// Sahiplik kontrolü servis katmanında: başkasının hayvanı için 404 döner.
[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize]
public class EvcilHayvanlarController : ControllerBase
{
    private readonly EvcilHayvanServisi _servis;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public EvcilHayvanlarController(EvcilHayvanServisi servis, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _servis = servis;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var tumunuGorebilir = User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);
        var hayvan = await _servis.GetirAsync(id, _kullaniciYoneticisi.GetUserId(User)!, tumunuGorebilir);
        if (hayvan == null) return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

        return EvcilHayvanServisi.AsiTakvimiOlustur(hayvan);
    }
}
