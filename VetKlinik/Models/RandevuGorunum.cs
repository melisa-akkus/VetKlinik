namespace VetKlinik.Models;

// Randevu durumunun ekranda Türkçe metni ve Bootstrap rozet rengi
public static class RandevuGorunum
{
    public static string Metin(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => "İptal Edildi"
    };

    public static string Renk(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "warning",
        RandevuDurumu.Onaylandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.Tamamlandi => "primary",
        _ => "secondary"
    };
}
