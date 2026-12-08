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

        // Henüz üretilmemiş (dosyası da yedeği de olmayan) bir parçanın sahnesi; hepsi üretildiyse denetim düşer.
        var (eksikSahne, eksikTarif) = veri.Sahneler.FirstOrDefault(s => s.Value.Parca is { Length: > 0 } p &&
            s.Value.Vurgu == null && s.Value.Ardindan == null && p.All(x => MuzikYonetmeni.Calinabilir(x) == null));
        if (eksikSahne != null)
        {
            muzik.SahneBasladi(eksikSahne);
            Kosul(muzik.Yatak.SequenceEqual(eksikTarif.Parca), $"{eksikSahne}: henüz üretilmemiş parça yatakta yerini korumalı.");
            Isle(3);
            Kosul(muzik.Kazanclar.Values.All(k => k == 0) && muzik.Oynaticilar.All(o => !o.Playing),
                $"{eksikSahne}: dosyası olmayan parça sessizce atlanmalı, önceki müzik susmalı.");
        }
        muzik.SahneBasladi("ch06_s05");
        Isle(3);
        Kosul(Kazanc("M13_parcalanan_hanedan") == 1 && Oynatici("M13_parcalanan_hanedan") is { Playing: true } hanedan &&
            ((AudioStreamOggVorbis)hanedan.Stream).Loop && Mathf.IsEqualApprox(hanedan.VolumeDb, veri.Parcalar["M13_parcalanan_hanedan"].Db),
            "Suno parçası sahnesinde kendi düzeyinde ve döngüde çalmalı.");
        muzik.ZamanGecti("ch06_s05", 8.9f);
        Kosul(muzik.Yatak.SequenceEqual(["M13_parcalanan_hanedan"]), "VI.05 yamaç anından önce kriz müziği sürmeli.");
        muzik.ZamanGecti("ch06_s04", 30);
        Kosul(muzik.Yatak.SequenceEqual(["M13_parcalanan_hanedan"]), "Başka sahnenin saati çalan sahneyi değiştirmemeli.");
        muzik.ZamanGecti("ch06_s05", 12);
        Kosul(muzik.Yatak.SequenceEqual(["M11_yamac"]), "VI.05'te ses yavaşlayınca yamaç müziği girmeli; atlanan an da sayılmalı.");
        muzik.SahneBasladi("ch01_s09");
        muzik.SatirAcildi("ch01_s09", paket.Sahneler["ch01_s09"].Satirlar[1].Metin);
        Kosul(muzik.Yatak.SequenceEqual(["M06_muhursuz_mektup"]), "I.09'da Elif kâğıdı okuyunca mektup müziği girmeli.");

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

        muzik.SahneBasladi("ch06_s10");
        Isle(.5f);
        var donus = Oynatici("M01_donus");
        Kosul(muzik.Yatak.SequenceEqual(["M01_donus"]) && donus is { Playing: true } && !((AudioStreamOggVorbis)donus.Stream).Loop,
            "VI.10 açılış parçasının dönüşüyle başlamalı.");
        donus.EmitSignal(AudioStreamPlayer.SignalName.Finished);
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

        muzik.Ekran("ana_menu");
        Kosul(!muzik.DalgaAcik && muzik.Yatak.SequenceEqual(["M00_ana_tema"]), "Menü kart dalgasını kapatıp kendi müziğine geçmeli.");
        muzik.Vurgu("yok_boyle_bir_parca");
        Kosul(muzik.CalanVurgular.Last() != "yok_boyle_bir_parca", "Dosyası olmayan vurgu çalmamalı.");

        int bus = MuzikYonetmeni.MuzikBusu();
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
