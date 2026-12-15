namespace VetKlinik.Dtos;

// REST API entity DÖNDÜRMEZ, bu DTO'ları döndürür.
// Neden? Entity'lerde gezinme özellikleri (döngüsel ilişkiler), Identity kullanıcısı gibi
// dışarıya açılmaması gereken alanlar var. DTO ile sadece gereken alanlar gönderilir.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, List<string> Hizmetler, List<string> CalismaSaatleri);

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, string Uzmanlik, List<string> Saatler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi, string Durum);

public record AsiTakvimiDto(int EvcilHayvanId, string EvcilHayvanAdi, List<AsiDto> GecmisAsilar, List<AsiDto> YaklasanAsilar);

public record RandevuDto(int Id, DateTime BaslangicZamani, int SureDakika, decimal Ucret, string Durum,
                         string EvcilHayvan, string Hizmet, string Veteriner);

public record HizmetRaporDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

// İstek (request) DTO'ları
public class HizmetOlusturDto
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(100)]
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    [System.ComponentModel.DataAnnotations.Range(5, 480)]
    public int SureDakika { get; set; }
    [System.ComponentModel.DataAnnotations.Range(0, 100000)]
    public decimal Ucret { get; set; }
}

public class RandevuOlusturDto
{
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }
}
