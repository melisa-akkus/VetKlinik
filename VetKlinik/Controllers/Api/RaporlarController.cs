using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31  (Admin)
// Hizmet türüne göre randevu sayısı ve ciro (LINQ GroupBy).
// Ciroya yalnızca Onaylandı ve Tamamlandı randevular dahil edilir.
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public RaporlarController(ApplicationDbContext db) => _db = db;

    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetCiro([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new { mesaj = "Bitiş tarihi başlangıçtan önce olamaz." });

        var sorgu = _db.Randevular.AsQueryable();
        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (bitis.HasValue)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        var rapor = await sorgu
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                 .Sum(r => (decimal?)r.Ucret) ?? 0))
            .ToListAsync();

        return rapor.OrderByDescending(r => r.Ciro).ToList();
    }
}
