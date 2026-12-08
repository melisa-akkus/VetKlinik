using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Veritabanı bağlamı. Identity tabloları (kullanıcı, rol...) IdentityDbContext'ten gelir.
// Klinik varlıkları (Hizmet, Veteriner, EvcilHayvan...) sonraki adımda buraya DbSet olarak eklenecek.
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }
}
