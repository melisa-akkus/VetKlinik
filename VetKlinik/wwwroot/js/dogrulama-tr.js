// jQuery Validation varsayılan olarak sadece noktalı ondalığı (750.50) kabul eder.
// Uygulama Türkçe kültürde çalıştığı için hem virgül (750,50) hem nokta (750.50) kabul ediyoruz.
// Sunucu tarafında da Altyapi/OndalikModelBinder.cs aynı kuralı uygular.
(function ($) {
    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(',', '.'));
    }
    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?\d+([.,]\d{1,2})?$/.test(deger);
    };
    $.validator.methods.range = function (deger, eleman, sinir) {
        var sayi = sayiyaCevir(deger);
        return this.optional(eleman) || (sayi >= sinir[0] && sayi <= sinir[1]);
    };
})(jQuery);
