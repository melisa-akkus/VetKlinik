using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Tek klinik üzerinde çalışıyoruz (ödev bunu kabul ediyor).
// Kliniğin genel bilgileri ve çalışma saatleri burada tutulur.
public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }
}
