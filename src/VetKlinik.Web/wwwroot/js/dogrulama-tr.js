// jQuery Validation varsayılan olarak "4,5" gibi virgüllü ondalıkları reddeder; oysa uygulama tr-TR
// kültüründe çalışır ve formlar "4,20" biçiminde doldurulur. Sayı ve aralık kuralları virgülü kabul eder (min/max'a dokunulmaz: tarih alanlarında da kullanılır).
(function ($) {
    if (!$ || !$.validator) return;
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/.test(value);
    };
    function sayi(deger) { return parseFloat(String(deger).replace(/\./g, '').replace(',', '.')); }
    $.validator.methods.range = function (value, element, param) {
        var d = sayi(value);
        return this.optional(element) || (d >= param[0] && d <= param[1]);
    };
})(window.jQuery);
