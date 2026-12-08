namespace VetKlinik.Models;

// Rol adlarını tek yerde tutuyoruz; [Authorize(Roles = Roller.Admin)] gibi kullanılır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
