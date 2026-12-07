using System.Linq;
using Godot;
using Krallik;
using Krallik.Hikaye;

public partial class HikayeTesti
{
    /// <summary>Ortam sesi verisinin dosyalarla, çekim planlarıyla ve sahne kurallarıyla tutarlılığı.</summary>
    private void OrtamSesi()
    {
        var sorunlar = HikayeAcilisSinematigi.OrtamSesiSorunlari();
        Kosul(sorunlar.Count == 0, $"Ortam sesi verisi tutarsız ({sorunlar.Count}): {string.Join("; ", sorunlar.Take(8))}");
        var veri = HikayeAcilisSinematigi.OrtamVerisi;
        Kosul(veri.Ortamlar.Values.All(t => t.Katmanlar.Any(k => k.Vakit == null)),
            "Her mekânın her vakitte çalan bir taban katmanı olmalı.");
        Kosul(veri.Ortamlar.Count >= 31 && veri.Sahneler.Count >= 101, "Her dekorun ve her sinematiğin ses kaydı olmalı.");

        static System.Collections.Generic.Dictionary<string, float> Hedef(string sahne, string dekor, float an) =>
            HikayeAcilisSinematigi.OrtamHedefleri(sahne, dekor, an);

        var acilis = Hedef("ch01_s01", "vadi", 1);
        Kosul(acilis.ContainsKey("ruzgar_hafif") && !acilis.ContainsKey("kus_safak") && !acilis.ContainsKey("dere"),
            "I.01 kılıç planı yalnız rüzgârla açılmalı.");
        Kosul(Hedef("ch01_s01", "vadi", 3).ContainsKey("kus_safak") && Hedef("ch01_s01", "cinar", 3).ContainsKey("kus_safak"),
            "I.01 çınar planında şafak kuşları duyulmalı; çınar dekoru vadinin tarifini kullanmalı.");
        Kosul(!Hedef("ch01_s01", "kaleler", 40).ContainsKey("yagmur") && Hedef("ch01_s01", "avlu", 48).ContainsKey("yagmur") &&
            !Hedef("ch01_s01", "avlu", 48).ContainsKey("sehir_uzak"),
            "I.01 yağmuru yalnız saray kapısındaki gece planında başlamalı.");
        var oda = Hedef("ch01_s02", "oda", 1);
        Kosul(oda.ContainsKey("yagmur_ic") && !oda.ContainsKey("yagmur") && oda.ContainsKey("ocak") &&
            Hedef("ch01_s02", "avlu", 10).ContainsKey("yagmur"), "I.02 odada boğuk, avluda açık yağmur çalmalı.");
        Kosul(HikayeAcilisSinematigi.SahneIsaretleri("ch01_s02").Contains((12f, "at_horlama")),
            "I.02 avlusunda atın solusu işaretlenmeli.");

        var hatira = Hedef("ch02_s04", "vadi", 20);
        var simdi = Hedef("ch02_s04", "vadi", 5);
        Kosul(HikayeAcilisSinematigi.SahneDurumu("ch02_s04", 20).Hatira && !HikayeAcilisSinematigi.SahneDurumu("ch02_s04", 5).Hatira &&
            Mathf.IsEqualApprox(hatira["ruzgar_hafif"], simdi["ruzgar_hafif"] + veri.Hatira.Db),
            "II.04 hatırası ortamı kısmalı ve yalnız kendi aralığında sürmeli.");
        Kosul(Hedef("ch05_s08_guvenlik", "divan", 5).ContainsKey("uzak_kargasa") &&
            !Hedef("ch05_s08_guvenlik", "kriz_avlusu_bes", 5).ContainsKey("uzak_kargasa"),
            "V.08 güvenlik gecesinde kargaşa iç mekânda duvar ardından duyulmalı.");
        Kosul(HikayeAcilisSinematigi.SahneDurumu("ch05_s09", 30).Vakit == "safak" &&
            Hedef("ch05_s09", "safak_odasi_bes", 30).Keys.Any(k => k.StartsWith("kus_")),
            "V.09 şafak odasında kuşlar duyulmalı.");
        Kosul(Hedef("ch06_s10", "vadi", 1).ContainsKey("kopuz_ezgi"), "VI.10 kapanışında kopuz ezgisi çalmalı.");
        KartOrtamSesi();
    }

    /// <summary>Kart, mekân ve klasik oyun ekranları gösterdikleri zeminin ortamını çalar.</summary>
    private void KartOrtamSesi()
    {
        var veri = HikayeAcilisSinematigi.OrtamVerisi;
        foreach (var (mekan, ortam) in veri.Mekanlar)
            Kosul(HikayeAcilisSinematigi.ZeminOrtami(GD.Load<Texture2D>(KarakterGorselleri.MekanCizimi(mekan))) == ortam,
                $"{mekan} çizimi {ortam} ortamını çalmalı.");
        var dekor = new AtlasTexture { Atlas = GD.Load<Texture2D>($"{HikayeAcilisSinematigi.DekorKlasoru}arsiv.svg") };
        Kosul(HikayeAcilisSinematigi.ZeminOrtami(dekor) == "arsiv" &&
            HikayeAcilisSinematigi.ZeminOrtami(GD.Load<Texture2D>(KarakterGorselleri.HukumdarYolu)) == null,
            "Senaryo kartının dekoru kendi ortamını çalmalı; portre gibi zeminler sessiz kalmalı.");

        var gece = HikayeAcilisSinematigi.SonDurum("ch01_s02");
        Kosul(gece.Vakit == "gece" && gece.Hava == "yagmur" &&
            HikayeAcilisSinematigi.DurumHedefleri("oda", gece).ContainsKey("yagmur_ic"),
            "I.02’den sonraki kart gecenin yağmurunu sürdürmeli.");
        Kosul(!HikayeAcilisSinematigi.SonDurum("ch02_s04").Hatira && HikayeAcilisSinematigi.SonDurum("ch05_s07").Kargasa &&
            HikayeAcilisSinematigi.SonDurum("bilinmeyen").Vakit == "gun",
            "Kart ekranı hatırayı taşımamalı, V.07 kargaşasını sürdürmeli, bilinmeyen sahnede gündüz olmalı.");
        var sinematik = HikayeAcilisSinematigi.DurumHedefleri("divan", HikayeAcilisSinematigi.SonDurum(null));
        var kart = MekanOrtamSesi.KartHedefleri("divan", HikayeAcilisSinematigi.SonDurum(null));
        Kosul(sinematik.Count > 0 && sinematik.All(h => Mathf.IsEqualApprox(kart[h.Key], h.Value + veri.KartOrtami.Db)),
            "Kart ortamı sinematik düzeyinin kart ayarı kadar altında çalmalı.");

        static void Isle(MekanOrtamSesi ses, float saniye)
        {
            for (float t = 0; t < saniye; t += .25f) ses._Process(.25);
        }
        var salon = new SahneGorunumu { Size = new Vector2(400, 300) };
        AddChild(salon);
        salon.TahtSalonu(GD.Load<Texture2D>(KarakterGorselleri.MekanCizimi("koy_tarla")), null);
        Isle(salon.OrtamSesi, 3);
        Kosul(salon.OrtamSesi.Ortam == "koy" && salon.OrtamSesi.Etkin && salon.OrtamSesi.EtkinKatmanlar.ContainsKey("cesme"),
            "Köy çizimi gösterilince köyün çeşmesi duyulmalı.");
        var kartOynaticilari = salon.OrtamSesi.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        int sinematikKanali = HikayeAcilisSinematigi.OrtamBusu();
        Kosul(kartOynaticilari.Length > 0 && kartOynaticilari.All(o => o.Bus == OyunAyarlari.Kanal(SesTuru.Ortam)) &&
            AudioServer.GetBusSend(sinematikKanali) == OyunAyarlari.Kanal(SesTuru.Ortam) &&
            sinematikKanali > AudioServer.GetBusIndex(OyunAyarlari.Kanal(SesTuru.Ortam)),
            "Kart ve sinematik ortamı ayarlardaki ortam kanalına akmalı.");
        var ziyaret = new SahneGorunumu { Size = new Vector2(400, 300) };
        AddChild(ziyaret);
        ziyaret.Mekan(GD.Load<Texture2D>(KarakterGorselleri.MekanCizimi("carsi")), [], Colors.White);
        Isle(salon.OrtamSesi, 4);
        Isle(ziyaret.OrtamSesi, 4);
        Kosul(ziyaret.OrtamSesi.Etkin && !salon.OrtamSesi.Etkin && salon.OrtamSesi.EtkinKatmanlar.Count == 0 &&
            ziyaret.OrtamSesi.EtkinKatmanlar.ContainsKey("carsi"),
            "Üstte açılan mekân ziyaretinde yalnız o mekânın sesi duyulmalı.");
        RemoveChild(ziyaret);
        ziyaret.Free();
        Kosul(salon.OrtamSesi.Etkin, "Ziyaret kapanınca alttaki ekranın sesi dönmeli.");
        salon.Hide();
        Isle(salon.OrtamSesi, 4);
        Kosul(!salon.OrtamSesi.Etkin && salon.OrtamSesi.EtkinKatmanlar.Count == 0,
            "Görünüm gizlenince (sinematik açılınca) kart ortamı susmalı.");
        salon.Show();
        salon.Mekan(dekor, [], Colors.White);
        salon.OrtamSesi.Ayarla("arsiv", gece);
        Isle(salon.OrtamSesi, 3);
        Kosul(salon.OrtamSesi.EtkinKatmanlar.ContainsKey("pencere_gece") && !salon.OrtamSesi.EtkinKatmanlar.ContainsKey("pencere_gun"),
            "Gece biten sinematiğin kartında arşivin gece katmanları çalmalı.");
        RemoveChild(salon);
        salon.Free();
    }
}
