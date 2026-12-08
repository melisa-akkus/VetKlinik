using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında rolleri ve admin kullanıcısını oluşturur.
public static class SeedData
{
    public const string AdminEmail = "b221200008@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task BaslatAsync(IServiceProvider services)
    {
        var rolYoneticisi = services.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = services.GetRequiredService<UserManager<ApplicationUser>>();

        // 1) Üç rolü oluştur (yoksa)
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin kullanıcısını oluştur (yoksa)
        var admin = await kullaniciYoneticisi.FindByEmailAsync(AdminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                Ad = "Melisa",
                Soyad = "Akkuş"
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
                throw new Exception("Admin oluşturulamadı: " +
                    string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(admin, Roller.Admin))
            await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
    }
}
