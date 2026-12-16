// Randevu formu: Bakım seçilince veterinerleri, tarih seçilince boş saatleri sunucudan (AJAX) getirir.
$(function () {
    var form = $("#randevu-formu");
    if (form.length === 0) {
        return;
    }

    var bakim = $("#BakimId");
    var veteriner = $("#VeterinerId");
    var tarih = $("#Tarih");
    var saat = $("#Saat");
    var bilgi = $("#saat-bilgisi");
    var seciliSaat = form.data("secili-saat");

    // Açılır listeyi temizleyip ilk seçeneği koyar.
    function listeyiSifirla(liste, yazi) {
        liste.empty().append($("<option>").val("").text(yazi));
    }

    // Seçili veteriner, bakım ve tarih için boş saatleri getirir.
    function saatleriGetir() {
        listeyiSifirla(saat, "Önce tarih seçin");
        bilgi.text("");
        if (!veteriner.val() || !bakim.val() || !tarih.val()) {
            return;
        }

        $.getJSON(form.data("saat-adresi"), {
            veterinerId: veteriner.val(),
            bakimId: bakim.val(),
            tarih: tarih.val(),
            haricId: form.data("randevu-id")
        }).done(function (saatler) {
            if (saatler.length === 0) {
                listeyiSifirla(saat, "Boş saat yok");
                bilgi.text("Bu gün veteriner nöbette değil ya da tüm saatler dolu.");
                return;
            }
            listeyiSifirla(saat, "Saat seçin");
            $.each(saatler, function (_, s) {
                saat.append($("<option>").val(s).text(s));
            });
            // Düzenlemede eski saat hâlâ boşsa seçili gelsin.
            if (seciliSaat) {
                saat.val(seciliSaat);
                seciliSaat = null;
            }
            bilgi.text(saatler.length + " uygun saat bulundu.");
        });
    }

    // Bakım değişince o bakımı veren veterinerleri getir.
    bakim.on("change", function () {
        listeyiSifirla(veteriner, "Önce bakım seçin");
        saatleriGetir();
        if (!bakim.val()) {
            return;
        }

        $.getJSON(form.data("veteriner-adresi"), { bakimId: bakim.val() }).done(function (liste) {
            listeyiSifirla(veteriner, liste.length ? "Veteriner seçin" : "Bu bakımı veren veteriner yok");
            $.each(liste, function (_, v) {
                veteriner.append($("<option>").val(v.id).text(v.ad));
            });
        });
    });

    veteriner.on("change", saatleriGetir);
    tarih.on("change", saatleriGetir);

    // Sayfa hata ile geri döndüyse veya düzenleme ise saatleri hemen doldur.
    saatleriGetir();
});