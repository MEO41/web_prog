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

    function pad(n) { return (n < 10 ? '0' : '') + n; }
    function saat(iso) { var d = new Date(iso); return pad(d.getHours()) + ':' + pad(d.getMinutes()); }

    function temizle() { $vet.val(''); $bas.val(''); $ozet.text('Henüz saat seçilmedi.').removeClass('text-success'); }

    function yukle() {
        var hizmetId = $hizmet.val();
        var tarih = $tarih.val();
        temizle();
        $liste.empty();
        if (!hizmetId || !tarih) { $liste.html('<p class="text-muted">Hizmet ve tarih seçin.</p>'); return; }

        $liste.html('<p class="text-muted">Uygun saatler aranıyor...</p>');
        $.getJSON('/api/uygun-hekimler', { hizmetId: hizmetId, tarih: tarih })
            .done(function (hekimler) {
                $liste.empty();
                if (!hekimler.length) {
                    $liste.html('<div class="alert alert-warning mb-0">Bu tarihte bu hizmet için uygun hekim/saat yok. Başka bir gün deneyin (klinik kapalı veya tüm saatler dolu olabilir).</div>');
                    return;
                }
                $.each(hekimler, function (_, h) {
                    var $kart = $('<div class="card mb-2"><div class="card-body py-2"></div></div>');
                    var $body = $kart.find('.card-body');
                    $body.append($('<div class="fw-semibold mb-2"></div>').text((h.unvan ? h.unvan + ' ' : '') + h.adSoyad));
                    $.each(h.uygunSaatler, function (_, s) {
                        var $btn = $('<button type="button" class="btn btn-outline-success btn-sm slot-btn me-1 mb-1"></button>')
                            .text(saat(s.baslangic))
                            .data({ vet: h.veterinerId, ad: h.adSoyad, bas: s.baslangic, bit: s.bitis });
                        $body.append($btn);
                    });
                    $liste.append($kart);
                });
            })
            .fail(function () { $liste.html('<div class="alert alert-danger mb-0">Saatler alınamadı. Sayfayı yenileyip tekrar deneyin.</div>'); });
    }

    $liste.on('click', '.slot-btn', function () {
        $liste.find('.slot-btn').removeClass('active');
        var $b = $(this).addClass('active');
        $vet.val($b.data('vet'));
        $bas.val($b.data('bas'));
        $ozet.text($b.data('ad') + ' · ' + $tarih.val().split('-').reverse().join('.') + ' ' + saat($b.data('bas')) + '-' + saat($b.data('bit')))
            .addClass('text-success');
        $form.find('[data-valmsg-for="VeterinerId"],[data-valmsg-for="Baslangic"]').empty();
    });

    $hizmet.on('change', yukle);
    $tarih.on('change', yukle);
    if ($hizmet.val() && $tarih.val()) yukle();
});
