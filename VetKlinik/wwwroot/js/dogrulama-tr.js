// jQuery Validation varsayılan olarak ondalık ayıracı nokta (750.50) kabul eder.
// Uygulama Türkçe kültürde çalıştığı için virgül (750,50) kullanıyoruz;
// number ve range kurallarını buna göre değiştiriyoruz.
(function ($) {
    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?\d+(,\d+)?$/.test(deger);
    };
    $.validator.methods.range = function (deger, eleman, sinir) {
        var sayi = parseFloat(String(deger).replace(',', '.'));
        return this.optional(eleman) || (sayi >= sinir[0] && sayi <= sinir[1]);
    };
})(jQuery);
