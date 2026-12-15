using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// GET /api/veterinerler                         -> tüm veterinerler
// GET /api/veterinerler?uzmanlik=cerrahi        -> uzmanlığa göre filtre (LINQ)
// GET /api/veterinerler?hizmetId=2&gun=1        -> o hizmeti veren ve o gün (1=Pazartesi) çalışanlar
// GET /api/veterinerler/5                       -> 200 / 404
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public VeterinerlerController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] string? uzmanlik, [FromQuery] int? hizmetId, [FromQuery] DayOfWeek? gun)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanlik.Contains(uzmanlik));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        if (gun.HasValue)
            sorgu = sorgu.Where(v => v.MusaitlikSaatleri.Any(m => m.Gun == gun));

        var liste = await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
        return liste.Select(DtoyaCevir).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var v = await _db.Veterinerler
            .Include(x => x.Hizmetler)
            .Include(x => x.MusaitlikSaatleri)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound(new { mesaj = $"{id} numaralı veteriner bulunamadı." });
        return DtoyaCevir(v);
    }

    private static VeterinerDto DtoyaCevir(Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.Uzmanlik,
        v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
        v.MusaitlikSaatleri
            .OrderBy(m => Array.IndexOf(GunAdlari.HaftaSirasi, m.Gun)).ThenBy(m => m.BaslangicSaati)
            .Select(m => $"{GunAdlari.Turkce(m.Gun)} {m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}")
            .ToList());
}
