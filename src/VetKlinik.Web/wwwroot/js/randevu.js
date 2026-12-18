// Randevu formu: hizmet ve tarih seçilince REST API'den (/api/uygun-hekimler) uygun hekim ve saatleri getirir.
// Seçilen saat gizli alanlara yazılır; sunucu aynı kuralları yeniden doğrular (istemciye güvenilmez).
$(function () {
    var $form = $('#randevuForm');
    if (!$form.length) return;

    var $hizmet = $('#HizmetId');
    var $tarih = $('#tarih');
    var $liste = $('#slotlar');
    var $vet = $('#VeterinerId');
    var $bas = $('#Baslangic');
    var $ozet = $('#secimOzeti');
    var $ozetKutu = $ozet.closest('.secim-ozeti');

    function pad(n) { return (n < 10 ? '0' : '') + n; }
    function saat(iso) { var d = new Date(iso); return pad(d.getHours()) + ':' + pad(d.getMinutes()); }
    function ikon(ad) { return '<svg class="ikon" aria-hidden="true"><use href="/images/ikonlar.svg#' + ad + '" /></svg>'; }
    function bilgi(ikonAd, metin) {
        return $('<div class="slot-yer"></div>').append(ikon(ikonAd)).append($('<span></span>').text(metin));
    }
    function basHarf(ad) {
        return $.map((ad || '').split(' ').filter(Boolean).slice(0, 2), function (p) { return p.charAt(0); }).join('');
    }

    function temizle() {
        $vet.val(''); $bas.val('');
        $ozet.text('Henüz saat seçilmedi.').removeClass('text-success');
        $ozetKutu.removeClass('secildi');
    }

    function yukle() {
        var hizmetId = $hizmet.val();
        var tarih = $tarih.val();
        temizle();
        $liste.empty();
        if (!hizmetId || hizmetId === '0' || !tarih) { $liste.append(bilgi('takvim', 'Uygun saatleri görmek için hizmet ve tarih seçin.')); return; }

        $liste.attr('aria-busy', 'true').html(
            '<div class="slot-yer"><div class="spinner-border spinner-border-sm text-success" role="status"></div><span>Uygun saatler aranıyor...</span></div>');
        // Düzenlemede randevunun kendi saati "dolu" sayılmasın diye mevcut randevu numarası da gönderilir.
        var sorgu = { hizmetId: hizmetId, tarih: tarih };
        var mevcutId = parseInt($form.find('input[name="Id"]').val(), 10);
        if (mevcutId > 0) sorgu.haricRandevuId = mevcutId;
        $.getJSON('/api/uygun-hekimler', sorgu)
            .done(function (hekimler) {
                $liste.empty();
                if (!hekimler.length) {
                    $liste.append(bilgi('uyari', 'Bu tarihte bu hizmet için uygun hekim/saat yok. Başka bir gün deneyin (klinik kapalı veya tüm saatler dolu olabilir).'));
                    return;
                }
                $.each(hekimler, function (_, h) {
                    var $kart = $('<div class="card hekim-slot"><div class="card-body p-3"></div></div>');
                    var $body = $kart.find('.card-body');
                    var $ust = $('<div class="hekim-ust"></div>')
                        .append($('<span class="avatar avatar-sm" aria-hidden="true"></span>').text(basHarf(h.adSoyad)))
                        .append($('<div></div>')
                            .append($('<div class="fw-semibold"></div>').text(h.adSoyad))
                            .append($('<div class="small text-muted"></div>').text((h.unvan ? h.unvan + ' · ' : '') + h.uygunSaatler.length + ' uygun saat')));
                    var $izgara = $('<div class="slot-izgara" role="group"></div>').attr('aria-label', h.adSoyad + ' için uygun saatler');
                    $.each(h.uygunSaatler, function (_, s) {
                        var $btn = $('<button type="button" class="btn btn-outline-success btn-sm slot-btn" aria-pressed="false"></button>')
                            .text(saat(s.baslangic))
                            .data({ vet: h.veterinerId, ad: h.adSoyad, bas: s.baslangic, bit: s.bitis });
                        $izgara.append($btn);
                    });
                    $body.append($ust).append($izgara);
                    $liste.append($kart);
                });
            })
            .fail(function () { $liste.empty().append(bilgi('uyari', 'Saatler alınamadı. Sayfayı yenileyip tekrar deneyin.')); })
            .always(function () { $liste.removeAttr('aria-busy'); });
    }

    $liste.on('click', '.slot-btn', function () {
        $liste.find('.slot-btn').removeClass('active').attr('aria-pressed', 'false');
        var $b = $(this).addClass('active').attr('aria-pressed', 'true');
        $vet.val($b.data('vet'));
        $bas.val($b.data('bas'));
        $ozet.text($b.data('ad') + ' · ' + $tarih.val().split('-').reverse().join('.') + ' ' + saat($b.data('bas')) + '-' + saat($b.data('bit')))
            .addClass('text-success');
        $ozetKutu.addClass('secildi');
        $form.find('[data-valmsg-for="VeterinerId"],[data-valmsg-for="Baslangic"]').empty();
    });

    $hizmet.on('change', yukle);
    $tarih.on('change', yukle);
    if ($hizmet.val() && $tarih.val()) yukle();
});
