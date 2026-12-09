using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Areas.Admin.Models;

// Veteriner ekleme/düzenleme formu.
// Eklerken veterinerin giriş yapacağı hesap (e-posta + şifre) da oluşturulur.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Uzmanlik { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    // Sadece eklemede zorunlu; düzenlemede boş bırakılırsa şifre değişmez.
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdler { get; set; } = new();

    // Formdaki onay kutuları için hizmet listesi
    public List<SelectListItem> TumHizmetler { get; set; } = new();
}
