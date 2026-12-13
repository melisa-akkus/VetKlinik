using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetKlinik.Altyapi;

// Formdan gelen ondalık sayıları (ücret, kilo) hem "60,50" hem "60.50" biçiminde doğru okur.
// Neden? Türkçe kültürde nokta BİNLİK ayıracıdır; "60.00" yazılınca 6000 olarak kaydediliyordu.
// Kural: virgül varsa Türkçe okunur; virgül yoksa ve noktadan sonra 1-2 hane varsa nokta ondalık sayılır.
public class OndalikModelBinder : IModelBinder
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public Task BindModelAsync(ModelBindingContext baglam)
    {
        var deger = baglam.ValueProvider.GetValue(baglam.ModelName).FirstValue?.Trim();
        if (string.IsNullOrEmpty(deger))
            return Task.CompletedTask; // boşsa [Required] doğrulaması karar verir

        baglam.ModelState.SetModelValue(baglam.ModelName, deger, deger);

        decimal sonuc;
        bool basarili;
        if (!deger.Contains(',') && System.Text.RegularExpressions.Regex.IsMatch(deger, @"^-?\d+\.\d{1,2}$"))
            basarili = decimal.TryParse(deger, NumberStyles.Number, CultureInfo.InvariantCulture, out sonuc);
        else
            basarili = decimal.TryParse(deger, NumberStyles.Number, Tr, out sonuc);

        if (basarili)
            baglam.Result = ModelBindingResult.Success(sonuc);
        else
            baglam.ModelState.TryAddModelError(baglam.ModelName, "Geçerli bir sayı girin (örn: 750 veya 750,50).");
        return Task.CompletedTask;
    }
}

// decimal ve decimal? alanları için yukarıdaki binder'ı devreye sokar
public class OndalikModelBinderSaglayici : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext baglam) =>
        baglam.Metadata.UnderlyingOrModelType == typeof(decimal) ? new OndalikModelBinder() : null;
}
