using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Krallik.Hikaye;

public partial class HikayeTesti
{
    /// <summary>Müzik verisinin dosyalarla ve senaryoyla tutarlılığı; yönetmenin geçişleri, dalgaları ve vurguları.</summary>
    private void Muzik()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        var sahneler = paket.Sahneler.Keys.Concat(["ch06_s06_devir_gonullu", "ch06_s06_devir_zorunlu"]).ToArray();
        var sorunlar = MuzikYonetmeni.Sorunlar(sahneler);
        Kosul(sorunlar.Count == 0, $"Müzik verisi tutarsız ({sorunlar.Count}): {string.Join("; ", sorunlar.Take(8))}");
        var veri = MuzikYonetmeni.Veri;
        // Metinli işaret altyazısı açılan tek bir konuşmayı, saniyeli işaret çekimin süresi içindeki bir anı tutmalı.
        foreach (var (id, tarif) in veri.Sahneler.Where(s => s.Value.Isaretler != null))
        {
            var sahne = paket.Sahneler[id];
            foreach (bool olay in new[] { false, true })
            {
                var sinematik = new HikayeAcilisSinematigi();
                sinematik.Kur(sahne, null, null, null, () => 55, sahne, _ => olay);
                var sozler = sinematik.Sozler.Select(s => s.Metin).ToArray();
                float sure = sinematik.OynatmaSuresi(_ => 0).Cekim;
                sinematik.Free();
                foreach (var isaret in tarif.Isaretler)
                    Kosul(isaret.Metin != null ? sozler.Count(s => s.Contains(isaret.Metin, StringComparison.Ordinal)) == 1
                            : isaret.An > 0 && isaret.An < sure,
                        $"{id} müzik işareti çekimde yerini bulmalı: {isaret.Metin ?? isaret.An.ToString()}");
            }
        }
        Kosul(veri.Parcalar.Where(p => p.Key.StartsWith("M", StringComparison.Ordinal))
                .All(p => MuzikYonetmeni.Yol(p.Key) == $"{MuzikYonetmeni.SunoKlasoru}{p.Key}.ogg") &&
            MuzikYonetmeni.Yol("bolum_1") == $"{MuzikYonetmeni.KodKlasoru}bolum_1.ogg",
            "Suno parçaları suno, kodla üretilenler kod klasöründen okunmalı.");
        var eksikDosya = veri.Parcalar.Keys.Where(p => !ResourceLoader.Exists(MuzikYonetmeni.Yol(p))).ToArray();
        Kosul(eksikDosya.Length == 0, $"Bütün müzik parçalarının dosyası olmalı: {string.Join(", ", eksikDosya)}");
        foreach (var (ad, parca) in veri.Parcalar.Where(p => ResourceLoader.Exists(MuzikYonetmeni.Yol(p.Key))))
        {
            var akis = GD.Load<AudioStream>(MuzikYonetmeni.Yol(ad));
            Kosul(akis is AudioStreamOggVorbis && akis.GetLength() > (parca.Dongu ? 10 : 2) &&
                (!ad.StartsWith('M') || ad == "M01_donus" || akis.GetLength() > 60),
                $"{ad}: OGG olarak içe aktarılmış ve beklenen uzunlukta olmalı.");
        }
        Kosul(MuzikYonetmeni.KartFonu(1, "gece", null).SequenceEqual(["M05_kandil_isiginda"]) &&
            MuzikYonetmeni.KartFonu(1, "gun", null).SequenceEqual(["M04_saray_gunleri"]) &&
            MuzikYonetmeni.KartFonu(4, "gun", "kilic").Contains("M14_sinir_hazirligi") &&
            MuzikYonetmeni.KartFonu(4, "gun", "baris").SequenceEqual(["M19_golgeler"]) &&
            MuzikYonetmeni.KartFonu(9, "gun", null).Length == 0,
            "Kart fonu bölüme, vakte ve rotaya göre seçilmeli.");

        // Geçiş eğrisi: uçlar yumuşak, çapraz geçişte toplam güç sabit.
        bool esGuclu = true;
        for (float k = 0; k <= 1; k += .05f)
            esGuclu &= Mathf.IsEqualApprox(Mathf.Pow(MuzikYonetmeni.Genlik(k), 2) + Mathf.Pow(MuzikYonetmeni.Genlik(1 - k), 2), 1, .001f);
        Kosul(esGuclu && MuzikYonetmeni.Genlik(0) == 0 && Mathf.IsEqualApprox(MuzikYonetmeni.Genlik(1), 1) &&
            MuzikYonetmeni.Genlik(.05f) < .02f && MuzikYonetmeni.Genlik(.95f) > .99f,
            "Müzik geçişi eş güçlü olmalı, başı ve sonu yumuşak açılıp kapanmalı.");
        Kosul(veri.Sahneler.Values.All(s => s.Db is null or >= -3 and <= 3) &&
            veri.Sahneler.Values.SelectMany(s => s.Isaretler ?? []).All(i => i.Gecis is null or >= 1.5f),
            "Sahne düzey ayarları ±3 dB içinde, sahne içi geçişler en az 1,5 saniye olmalı.");

        var muzik = new MuzikYonetmeni();
        AddChild(muzik);
        void Isle(float saniye)
        {
            for (float t = 0; t < saniye; t += .25f) muzik._Process(.25);
        }
        float Kazanc(string parca) => muzik.Kazanclar.GetValueOrDefault(parca);
        AudioStreamPlayer Oynatici(string parca) => muzik.Oynaticilar
            .FirstOrDefault(o => o.Stream?.ResourcePath == MuzikYonetmeni.Yol(parca));

        muzik.SahneBasladi("ch04_s07_04");
        Isle(3);
        Kosul(Kazanc("atmosfer_gergin") == 1 && Kazanc("nabiz_56") == 1 && Oynatici("nabiz_56") is { Playing: true } nabiz &&
            nabiz.Bus == OyunAyarlari.Kanal(SesTuru.Muzik) && ((AudioStreamOggVorbis)nabiz.Stream).Loop,
            "İtiraf sahnesinde gergin atmosfer ve nabız katman katman, müzik kanalında ve döngüde çalmalı.");
        float konum = Oynatici("atmosfer_gergin").GetPlaybackPosition();
        muzik.SahneBasladi("ch03_s07_rota_divan_baris_gorusme");
        Isle(1);
        Kosul(Oynatici("atmosfer_gergin").GetPlaybackPosition() >= konum && Kazanc("atmosfer_gergin") == 1 &&
            Kazanc("nabiz_56") is > 0 and < 1, "Aynı parça sahneden sahneye kesilmeden sürmeli, düşen katman sönmeli.");
        Isle(2);
        Kosul(Kazanc("nabiz_56") == 0 && !Oynatici("nabiz_56").Playing, "Sönen katman sonunda durmalı.");

        muzik.SahneBasladi("ch01_s04_07");
        Isle(3);
        Kosul(muzik.Kazanclar.Where(k => k.Key != "M03_divan").All(k => k.Value == 0) && Kazanc("M03_divan") == 1 &&
            Oynatici("atmosfer_gergin") is not { Playing: true },
            "Yeni sahnenin parçası girince öncekiler sönüp durmalı.");
        muzik.SahneBasladi("ch06_s05");
        Isle(3);
        float hanedanDb = veri.Parcalar["M13_parcalanan_hanedan"].Db + (veri.Sahneler["ch06_s05"].Db ?? 0);
        Kosul(Kazanc("M13_parcalanan_hanedan") == 1 && Oynatici("M13_parcalanan_hanedan") is { Playing: true } hanedan &&
            ((AudioStreamOggVorbis)hanedan.Stream).Loop && Mathf.IsEqualApprox(hanedan.VolumeDb, hanedanDb),
            "Suno parçası sahnesinde kendi düzeyi ve sahnenin ortam dengesiyle, döngüde çalmalı.");
        muzik.ZamanGecti("ch06_s05", 8.9f);
        Kosul(muzik.Yatak.SequenceEqual(["M13_parcalanan_hanedan"]), "VI.05 yamaç anından önce kriz müziği sürmeli.");
        muzik.ZamanGecti("ch06_s04", 30);
        Kosul(muzik.Yatak.SequenceEqual(["M13_parcalanan_hanedan"]), "Başka sahnenin saati çalan sahneyi değiştirmemeli.");
        muzik.ZamanGecti("ch06_s05", 12);
        Kosul(muzik.Yatak.SequenceEqual(["M11_yamac"]), "VI.05'te ses yavaşlayınca yamaç müziği girmeli; atlanan an da sayılmalı.");
        muzik.SahneBasladi("ch01_s09");
        muzik.SatirAcildi("ch01_s09", paket.Sahneler["ch01_s09"].Satirlar[1].Metin);
        Kosul(muzik.Yatak.SequenceEqual(["M06_muhursuz_mektup"]), "I.09'da Elif kâğıdı okuyunca mektup müziği girmeli.");
        muzik.SahneBasladi("ch06_s07b");
        muzik.ZamanGecti("ch06_s07b", 27.7f);
        Kosul(muzik.Yatak.SequenceEqual(["M22_demir_taht"]), "VI.07b'de Demir Taht kapılar kapanana dek sürmeli.");
        muzik.ZamanGecti("ch06_s07b", 27.9f);
        Kosul(muzik.Yatak.Count == 0, "VI.07b'de kapılar kapanınca müzik kesilmeli.");

        muzik.SahneBasladi("ch02_s02");
        Isle(.5f);
        Kosul(muzik.CalanVurgular.Last() == "deniz_calisma" && Oynatici("deniz_calisma") is { Playing: true } calisma &&
            Mathf.IsEqualApprox(calisma.VolumeDb, veri.Parcalar["deniz_calisma"].Db),
            "II.02 pazarında Deniz'in çalışması sahnenin içinden duyulmalı.");

        muzik.SahneBasladi("ch01_s08", gecikme: 2);
        Kosul(muzik.Yatak.SequenceEqual(["atmosfer_sakin"]) && Oynatici("atmosfer_sakin") is not { Playing: true },
            "Bölüm açılışında sahnenin müziği vurgu bitene kadar beklemeli.");
        Isle(2.5f);
        Kosul(Oynatici("atmosfer_sakin") is { Playing: true } && Kazanc("atmosfer_sakin") > 0, "Bekleme bitince yatak girmeli.");

        // Aynı parça düzeyi farklı sahneye geçince kesilmeden, sıçramadan yeni düzeyine kayar.
        string selcen = "M08_selcen";
        float Duzey(string sahne) => veri.Parcalar[selcen].Db + (veri.Sahneler[sahne].Db ?? 0);
        muzik.SahneBasladi("ch01_s05");
        Isle(3);
        Kosul(Mathf.IsEqualApprox(muzik.Duzeyler[selcen], Duzey("ch01_s05")), "Sahne düzeyi uygulanmalı.");
        muzik.SahneBasladi("ch04_s05");
        Isle(1);
        float arada = muzik.Duzeyler[selcen];
        Kosul(Duzey("ch04_s05") < Duzey("ch01_s05") - 3 && arada < Duzey("ch01_s05") && arada > Duzey("ch04_s05") &&
            Kazanc(selcen) == 1 && Oynatici(selcen) is { Playing: true }, "Düzey farkı geçiş boyunca yavaşça kapanmalı.");
        Isle(2);
        Kosul(Mathf.IsEqualApprox(muzik.Duzeyler[selcen], Duzey("ch04_s05")), "Geçiş sonunda yeni sahnenin düzeyine varmalı.");

        muzik.SahneBasladi("ch06_s10");
        Isle(.5f);
        var donus = Oynatici("M01_donus");
        Kosul(muzik.Yatak.SequenceEqual(["M01_donus"]) && donus is { Playing: true } && !((AudioStreamOggVorbis)donus.Stream).Loop,
            "VI.10 açılış parçasının dönüşüyle başlamalı.");
        donus.Seek((float)donus.Stream.GetLength() - veri.Gecis + .3f);
        Isle(.25f);
        Kosul(muzik.Yatak.SequenceEqual(["M02_ulu_cinar"]) && Oynatici("M02_ulu_cinar") is { Playing: true } && donus.Playing,
            "Dönüşün son geçiş süresinde Ulu Çınar, sönen kuyruğun üstüne çapraz geçerek girmeli.");
        muzik.Sus(.05f);
        Isle(.5f);
        muzik.SahneBasladi("ch06_s10");
        Isle(.5f);
        Kosul(muzik.Yatak.SequenceEqual(["M01_donus"]), "VI.10 yeniden açılınca dönüş baştan çalmalı.");
        Oynatici("M01_donus").EmitSignal(AudioStreamPlayer.SignalName.Finished);
        Isle(.5f);
        Kosul(muzik.Yatak.SequenceEqual(["M02_ulu_cinar"]) && Oynatici("M02_ulu_cinar") is { Playing: true },
            "Dönüş bitince Ulu Çınar başlamalı.");

        muzik.Kart(["atmosfer_sakin"]);
        Kosul(muzik.DalgaAcik && !muzik.DalgaCaliyor && muzik.Yatak.Count == 0, "Kart ekranı ortamla, müziksiz açılmalı.");
        Isle(veri.KartDalgasi.IlkSessizlik[^1] + .5f);
        var dalga = Oynatici("atmosfer_sakin");
        Kosul(muzik.DalgaCaliyor && dalga is { Playing: true }, "İlk sessizliğin ardından kart fonu gelmeli.");
        Isle(veri.KartDalgasi.Acilis + .5f);
        Kosul(Kazanc("atmosfer_sakin") == 1 && Mathf.IsEqualApprox(dalga.VolumeDb,
                veri.Parcalar["atmosfer_sakin"].Db + veri.KartDalgasi.Db),
            "Kart dalgası sinematik düzeyinin altında çalmalı.");
        muzik.Kart(["atmosfer_sakin"]);
        Kosul(muzik.DalgaCaliyor && Kazanc("atmosfer_sakin") == 1, "Sonraki kart dalgayı bozmamalı.");
        Isle(veri.KartDalgasi.Muzik[^1] + veri.KartDalgasi.Kapanis + 1);
        Kosul(!muzik.DalgaCaliyor && Kazanc("atmosfer_sakin") == 0 && !dalga.Playing, "Dalga sönüp yerini ortama bırakmalı.");
        for (float t = 0; t < veri.KartDalgasi.Sessizlik[^1] + veri.KartDalgasi.Kapanis + 1 && !muzik.DalgaCaliyor; t += .25f)
            muzik._Process(.25);
        Kosul(muzik.DalgaCaliyor, "Sessizliğin ardından yeni dalga gelmeli.");

        muzik.Vurgu("bolum_3");
        Isle(.25f);
        var vurgu = Oynatici("bolum_3");
        Kosul(vurgu is { Playing: true } && muzik.DuyulanVar, "Vurgu çalmalı ve müzik duyuluyor sayılmalı.");
        muzik.Ekran("ana_menu");
        Kosul(!muzik.DalgaAcik && muzik.Yatak.SequenceEqual(["M00_ana_tema"]), "Menü kart dalgasını kapatıp kendi müziğine geçmeli.");
        Isle(veri.Gecis / 2);
        Kosul(vurgu.Playing && vurgu.VolumeDb < veri.Parcalar["bolum_3"].Db - 1, "Menüye dönülünce vurgu kesilmeden sönmeli.");
        Isle(veri.Gecis / 2 + .5f);
        Kosul(!vurgu.Playing, "Sönen vurgu sonunda durmalı.");
        muzik.Vurgu("yok_boyle_bir_parca");
        Kosul(muzik.CalanVurgular.Last() != "yok_boyle_bir_parca", "Dosyası olmayan vurgu çalmamalı.");
        muzik.Sus(1);
        Isle(1.5f);
        Kosul(!muzik.DuyulanVar, "Susunca müzik duyulmuyor sayılmalı; ayarlardaki müzik örneği o zaman çalar.");

        int bus = MuzikYonetmeni.MuzikBusu();
        var kisma = AudioServer.GetBusEffect(bus, MuzikYonetmeni.KismaSirasi) as AudioEffectCompressor;
        Kosul(kisma != null && kisma.Sidechain == OyunAyarlari.Kanal(SesTuru.Efekt) && AudioServer.IsBusEffectEnabled(bus, MuzikYonetmeni.KismaSirasi),
            "Müzik kanalı sahne efekti çalarken kısılmalı (efekt kanalından beslenen sıkıştırıcı).");
        int efekt = OyunAyarlari.Duzey(SesTuru.Efekt);
        OyunAyarlari.SesiAyarla(SesTuru.Efekt, 50);
        muzik._Process(.1);
        Kosul(Mathf.IsEqualApprox(kisma.Threshold, MuzikYonetmeni.KismaEsigiDb - OyunAyarlari.KazancDb(50)),
            "Efektler kısılınca müzik de daha az kısılmalı.");
        OyunAyarlari.SesiAyarla(SesTuru.Efekt, 0);
        muzik._Process(.1);
        Kosul(!AudioServer.IsBusEffectEnabled(bus, MuzikYonetmeni.KismaSirasi), "Efektler kapalıyken müzik kısılmamalı.");
        OyunAyarlari.SesiAyarla(SesTuru.Efekt, efekt);
        muzik._Process(.1);
        MuzikYonetmeni.Hatira(1, 2400);
        Kosul(AudioServer.IsBusEffectEnabled(bus, 0) &&
            Mathf.IsEqualApprox(((AudioEffectLowPassFilter)AudioServer.GetBusEffect(bus, 0)).CutoffHz, 2400, .5f) &&
            AudioServer.GetBusSend(bus) == "Master", "Hatırada müzik kanalı süzgeçten geçmeli.");
        MuzikYonetmeni.Hatira(0, 2400);
        Kosul(!AudioServer.IsBusEffectEnabled(bus, 0), "Hatıra bitince süzgeç kapanmalı.");
        RemoveChild(muzik);
        muzik.Free();
    }
}
