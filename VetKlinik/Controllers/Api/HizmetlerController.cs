using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// GET  /api/hizmetler            -> 200 + liste
// GET  /api/hizmetler/5          -> 200 / 404
// POST /api/hizmetler (Admin)    -> 201 Created / 400 BadRequest / 401 / 403
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public HizmetlerController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] int? maksSure, [FromQuery] decimal? maksUcret)
    {
        // LINQ ile isteğe bağlı filtreleme
        var sorgu = _db.Hizmetler.AsQueryable();
        if (maksSure.HasValue) sorgu = sorgu.Where(h => h.SureDakika <= maksSure);
        if (maksUcret.HasValue) sorgu = sorgu.Where(h => h.Ucret <= maksUcret);

        return await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        if (h == null) return NotFound(new { mesaj = $"{id} numaralı hizmet bulunamadı." });
        return new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    public async Task<ActionResult<HizmetDto>> Olustur(HizmetOlusturDto dto)
    {
        // [ApiController] model doğrulaması başarısızsa otomatik 400 döner.
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == dto.Ad))
            return BadRequest(new { mesaj = "Bu adda bir hizmet zaten var." });

        var hizmet = new Hizmet { Ad = dto.Ad, Aciklama = dto.Aciklama, SureDakika = dto.SureDakika, Ucret = dto.Ucret };
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();

        var sonuc = new HizmetDto(hizmet.Id, hizmet.Ad, hizmet.Aciklama, hizmet.SureDakika, hizmet.Ucret);
        return CreatedAtAction(nameof(Getir), new { id = hizmet.Id }, sonuc);   // 201 + Location başlığı
    }
}
