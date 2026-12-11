// jQuery Validation sayıları İngilizce biçimde (12.50) bekler, sunucu ise Türkçe (12,50) okur.
// Bu dosya istemci tarafını da Türkçe biçime (1.250,50) uyarlar (H06).
(function ($) {
    // "1.250,50" → 1250.50 sayısına çevirir.
    function turkceSayiyaCevir(deger) {
        return parseFloat(deger.replace(/\./g, "").replace(",", "."));
    }

    // Sayı kuralı: 150 / 150,50 / 1.250,50 geçer; 12.50 geçmez.
    $.validator.methods.number = function (deger, eleman) {
        return this.optional(eleman) || /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/.test(deger);
    };

    // Aralık kuralı ([Range]): Türkçe yazılmış sayıyı çevirip sınırlarla karşılaştırır.
    $.validator.methods.range = function (deger, eleman, sinirlar) {
        var sayi = turkceSayiyaCevir(deger);
        return this.optional(eleman) || (sayi >= sinirlar[0] && sayi <= sinirlar[1]);
    };
}(jQuery));