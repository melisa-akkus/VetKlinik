using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Identity'nin hazır kullanıcı sınıfını ad ve soyad ile genişletiyoruz.
public class ApplicationUser : IdentityUser
{
    public string Ad { get; set; } = string.Empty;
    public string Soyad { get; set; } = string.Empty;
}
