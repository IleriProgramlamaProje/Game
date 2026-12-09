using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Dictionary<string, CekimPlani> BolumDortPlanlari = new()
    {
        ["rota_divan"] = Plan(12, [], [], ["divan"], ["elif", "selim"], (2f, "tas")),
        ["rota_kilic"] = Plan(12, [], [], ["kale_meclisi"], ["sungur", "timur"], (2f, "metal")),
        ["rota_baris"] = Plan(12, [], [], ["elcilik_odasi"], ["suna"], (2f, "tas"), (3f, "tas")),
        ["ch04_s01d"] = Plan(28, [], [6, 22], ["saray_onu", "divan"],
            ["aras", "elif", "selim", "kemal", "idris", "mahmud", "leyla", "gokce"], (3f, "kapi")),
        ["ch04_s01d_07"] = Plan(12, [], [], ["divan"], ["kemal", "aras", "elif"], (4f, "tas")),
        ["ch04_s02d"] = Plan(48, [], [8, 15, 33], ["saray_onu", "koy", "arsiv"],
            ["eren", "elif", "aras", "kemal", "selim", "gokce", "leyla"], (9.8f, "tas"), (19f, "tas")),
        ["ch04_s01k"] = Plan(33, [], [19], ["kale_meclisi"],
            ["timur", "alper", "sungur", "aras", "togan"], (2f, "metal"), (20f, "tas")),
        ["ch04_s02k"] = Plan(38, [], [9, 18], ["sinir_karakolu", "sinir_kapisi", "koy", "at_govde"],
            ["aras", "alper", "sungur", "umay", "togan", "suna", "savci"], (2f, "metal"), (5.5f, "nal"), (6f, "nal")),
        ["ch04_s02k_05"] = Plan(13, [], [], ["sinir_karakolu"], ["togan", "aras", "savci"]),
        ["ch04_s01b"] = Plan(35, [], [15], ["elcilik_odasi"],
            ["suna", "savci", "batur", "aras", "sungur"], (3f, "tas")),
        ["ch04_s02b"] = Plan(33, [], [17], ["sinir_kapisi", "at_govde"],
            ["savci", "sungur", "batur", "aras", "suna"], (5.3f, "nal"), (6f, "nal"), (8f, "tas")),
        ["ch04_s02b_04"] = Plan(14, [], [], ["sinir_kapisi"], ["aras", "batur"], (5f, "tas")),
        ["ch04_s03"] = Plan(36, [], [6, 21, 28], ["carsi_gun", "kervan_hani"],
            ["aras_yolcu", "cemal", "cicek", "demir", "gokce", "kaya", "mahmud", "alper"], (22f, "metal")),
        ["ch04_s03_04"] = Plan(27, [], [16], ["carsi_gun"], ["aras_yolcu", "cemal", "mahmud", "demir", "gokce", "deniz"],
            (18f, "kopuz"), (18.4f, "kopuz"), (19.3f, "kopuz"), (22f, "kopuz")),
        ["ch04_s04"] = Plan(48, [], [17, 28], ["vadi", "cinar"],
            ["aras", "kutalmis", "alper", "sungur"], (5f, "metal")),
        ["ch04_s05"] = Plan(39, [], [17, 32], ["misafir_odasi"], ["selcen", "ahu", "narin"], (1.5f, "kapi"), (33f, "kapi")),
        ["ch04_s06"] = Plan(42, [], [5, 22], ["misafir_odasi", "oda"], ["selcen", "aras"], (2f, "tas")),
        ["ch04_s07"] = Plan(13, [], [6], ["arsiv"], ["elif"], (5f, "tas")),
        ["ch04_s07_04"] = Plan(57, [], [22, 42], ["oda", "gece_bahcesi", "arsiv"], ["aras", "selim", "ahu", "elif", "alper"],
            (2.5f, "kapi"), (32f, "tas"), (51f, "kapi"))
    };

    private bool _iadeBasladi, _ateskes, _gecitHazir, _gecitAnlasmasi, _ekineYardim;
    private bool _selcenErken, _selcenGec, _selimErken, _selimIma, _ahuErken, _ahuDortYakin;
    private int _kemalTutumu;
    private string _rotaDort;

    private bool DorduncuBolumDisMekan => _sahneId is "ch04_s02d" or "ch04_s02k" or "ch04_s02k_05" or
        "ch04_s02b" or "ch04_s02b_04" or "ch04_s03" or "ch04_s03_04" or "ch04_s04" or "ch04_s07_04";

    private void BolumDortSozleriniKur(HikayeSahne etkin, HikayeSahne kaynak, Func<string, bool> oldu)
    {
        _iadeBasladi = oldu("iade_basladi");
        _ateskes = oldu("sinir_ateskes");
        _gecitHazir = oldu("gecit_hazir");
        _gecitAnlasmasi = _gecitHazir && oldu("c084_a");
        _ekineYardim = oldu("c010_a");
        _selcenErken = oldu("selcen_erken");
        _selcenGec = oldu("selcen_gec");
        _selimErken = oldu("selim_erken");
        _selimIma = oldu("selim_ima");
        _ahuErken = oldu("ahu_erken");
        _ahuDortYakin = oldu("ahu_karsilikli");
        _rotaDort = oldu("rota_divan") ? "divan" : oldu("rota_kilic") ? "kilic" : "baris";
        if (etkin.Id == "ch04_s01d_07")
            _kemalTutumu = Array.IndexOf(kaynak.Satirlar, etkin.Satirlar.FirstOrDefault());

        var sozler = new List<HikayeSatir>();
        var plan = new List<Replik>();

        void Ekle(HikayeSatir satir, float an)
        {
            foreach (string parca in AltyaziParcalari(satir.Metin))
            {
                plan.Add(new Replik(an, an + 1.65f, sozler.Count));
                sozler.Add(satir with { Metin = parca });
                an += 2.25f;
            }
        }

        void Soz(int sira, float an)
        {
            var satir = kaynak.Satirlar[sira];
            if (etkin.Satirlar.Contains(satir)) Ekle(satir, an);
        }

        void Sirali(int ilk, params float[] anlar)
        {
            for (int i = 0; i < anlar.Length; i++) Soz(ilk + i, anlar[i]);
        }

        void Gomme(int sira, float an, string sondaKes = null)
        {
            var satir = kaynak.Satirlar[sira];
            if (!etkin.Satirlar.Contains(satir)) return;
            string metin = sondaKes == null ? satir.Metin : satir.Metin.Split(sondaKes, 2)[0].Trim();
            string[] parcalar = Regex.Split(metin, @"\s*\b(ARAS|Aras|EREN|SELCEN(?: \(MEKTUP\))?|SELİM|AHU):\s*");
            if (satir.KonusanId != null)
            {
                Ekle(satir with { Metin = parcalar[0].Trim() }, an);
                an += 4.5f;
            }
            for (int i = 1; i < parcalar.Length; i += 2)
            {
                string id = parcalar[i] switch { "SELİM" => "selim", "SELCEN (MEKTUP)" => "selcen", _ => parcalar[i].ToLowerInvariant() };
                Ekle(satir with { KonusanId = id, Metin = parcalar[i + 1].Trim() }, an);
                an += 4.5f;
            }
        }

        void Mektup(float an, string text) => Ekle(kaynak.Satirlar[0] with
        {
            KonusanBasligi = "Kutalmış’ın mektubu", Metin = text
        }, an);

        switch (etkin.Id)
        {
            case "rota_divan":
            case "rota_kilic":
            case "rota_baris": Soz(1, 5); break;
            case "ch04_s01d": Sirali(1, 8, 12, 15, 18); break;
            case "ch04_s02d":
                Soz(1, 18);
                Gomme(2, 22, " Eren kâğıdı");
                Soz(3, 18);
                Gomme(4, 22);
                Sirali(7, 35, 39, 42);
                break;
            case "ch04_s01k": Sirali(1, 5, 9, 13, 21, 25); break;
            case "ch04_s02k":
                // Geri çekilme dalında kırık sancak ve yaralı listesi bu karşılaşmaya ait değildir.
                if (!_ateskes) Soz(3, 20);
                Soz(4, 26);
                if (!_ateskes) Soz(5, 30);
                break;
            case "ch04_s01b": Sirali(1, 5, 10, 17, 22, 28); break;
            case "ch04_s02b":
                Sirali(1, 12, 12, 19, 25);
                break;
            case "ch04_s03": Sirali(1, 8, 13, 16); break;
            case "ch04_s03_04": Sirali(0, 4, 8, 11); break;
            case "ch04_s04":
                Sirali(1, 7, 14, 19, 23);
                Sirali(6, 33, 39, 42);
                break;
            case "ch04_s05":
                Sirali(1, 6, 10, 14);
                Gomme(4, 19);
                Gomme(5, 19);
                Sirali(6, 26, 29);
                break;
            case "ch04_s06":
                Mektup(7, "Bazı Akçay beyleri düzenin yeniden kurulmasını istiyor. Togan’ı destekleyen bir teklif hazırlıyorlar.");
                Mektup(12, "Bir kriz çıkarsa Demirhan heyetiyle saraydan ayrıl. Güvenliğin için hazırlık yaptım.");
                Soz(1, 18);
                Gomme(2, 25);
                Sirali(3, 31, 35);
                Gomme(6, 29);
                break;
            case "ch04_s07_04":
                Gomme(0, 5);
                if (_selimIma)
                    Ekle(kaynak.Satirlar[2] with
                    {
                        KonusanId = "selim", Metin = kaynak.Satirlar[2].Metin.Split('“', '”')[1]
                    }, 7);
                Gomme(4, 25);
                break;
        }
        _sozler = sozler.ToArray();
        _bolumPlani = _bolumPlani with
        {
            Sozler = plan.Select((replik, i) => i + 1 < plan.Count
                ? replik with { Son = Mathf.Min(replik.Son, plan[i + 1].Bas) } : replik).ToArray()
        };
    }

    private static IEnumerable<string> AltyaziParcalari(string metin)
    {
        // Uzun konuşmalarda önce cümle ve yan cümle sınırını, sonra en yakın kelime sonunu kullan.
        const int ustSinir = 115;
        while (metin.Length > ustSinir)
        {
            int kesim = metin.LastIndexOfAny(['.', '?', '!', ';', ','], ustSinir - 1, 62);
            if (kesim >= 0) kesim++;
            else kesim = metin.LastIndexOf(' ', ustSinir);
            if (kesim <= 0) kesim = ustSinir;
            yield return metin[..kesim].Trim();
            metin = metin[kesim..].TrimStart();
        }
        if (metin.Length != 0) yield return metin;
    }

    private void BolumDordunuCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "rota_divan":
            case "rota_kilic":
            case "rota_baris": RotaDosyasiAciliyor(); break;
            case "ch04_s01d":
            case "ch04_s01d_07":
            case "ch04_s02d": AcikDivan(kok, oran); break;
            case "ch04_s01k":
            case "ch04_s02k":
            case "ch04_s02k_05": KaleVeKoy(); break;
            case "ch04_s01b":
            case "ch04_s02b":
            case "ch04_s02b_04": IkiTarafinKapisi(kok, oran); break;
            case "ch04_s03":
            case "ch04_s03_04": IsimsizZiyaret(); break;
            case "ch04_s04": CinardaKutalmis(kok, oran); break;
            case "ch04_s05":
            case "ch04_s06": SelceninMektubu(kok, oran); break;
            case "ch04_s07":
            case "ch04_s07_04": Itiraflar(kok, oran); break;
        }
    }

    private void RotaDosyasiAciliyor()
    {
        string dekor = _bolumPlani.Dekorlar[0];
        Dekor(dekor);
        bool baris = dekor == "elcilik_odasi", divan = dekor == "divan";
        float x = baris ? 238 : 174;
        float hareket = Akis(1, 4);
        var islem = new Vector2((divan ? 211 : 207) + 22 * hareket, 451);
        var sorumlu = Oyuncu(_bolumPlani.Kisiler[0], x, 496, 185,
            sol: baris ? new(new Vector2(195, 461), Jest(.4f, 2, 2.4f, 3.4f), Vector2.Down, .9f) : null,
            sag: new(baris ? new Vector2(282, 461) : islem, baris ? Jest(1.6f, 3, 3.45f, 4.6f) : Jest(.3f, 1.2f, 4.1f, 5),
                baris ? Vector2.Down : Vector2.Right));
        if (!baris)
            Oyuncu(_bolumPlani.Kisiler[1], 335, 489, 181,
                sol: new(new Vector2(294, 434), Jest(4.7f, 5.8f, 7.2f, 9), Vector2.Left, .2f));
        Masa(new Rect2(66, 468, 348, 54));
        if (divan)
        {
            for (int i = 0; i < 3; i++) Defter(new Vector2(153 + i * (36 - 21 * hareket), 444 + i * 4), 93, 45);
        }
        else if (dekor == "kale_meclisi")
        {
            var harita = new Vector2(174 + 30 * hareket, 444);
            float donus = Mathf.Lerp(-.17f, 0, hareket);
            DrawSetTransformMatrix(_sahneKamerasi * new Transform2D(donus, harita));
            HaritaVeTaslar(Vector2.Zero);
            DrawSetTransformMatrix(_sahneKamerasi);
        }
        else
        {
            Defter(new Vector2(176, 441), 126, 48);
            Balmumu(Zaman < 2.4f ? sorumlu.Sol.Avuc + new Vector2(0, 5) : new Vector2(195, 466), AkcayOrtusu);
            Balmumu(Zaman < 3.45f ? sorumlu.Sag.Avuc + new Vector2(0, 5) : new Vector2(282, 466), KarasuOrtusu);
            if (Zaman < 3.2f) EliCiz(sorumlu.Govde, sorumlu.Sol);
        }
        if (Zaman < 5) EliCiz(sorumlu.Govde, sorumlu.Sag);
        Kandil(new Vector2(95, 477));
    }

    private void AcikDivan(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s01d" && Zaman < 6 || _sahneId == "ch04_s02d" && Zaman < 8)
        {
            Dekor("saray_onu");
            Yapraklar();
            float akis = Akis(.4f, 6);
            float gokce = 52 + 86 * akis;
            Oyuncu("gokce", gokce, 494, 155, sag: SelamJesti(gokce, 494, 155, Akis(2.7f, 5), 1));
            var basvuru = Oyuncu(_sahneId == "ch04_s01d" ? "mahmud" : "eren", 144 + 73 * akis, 492, 166,
                sag: new(new Vector2(198 + 73 * akis, 454), Akis(2, 5.5f), Vector2.Right));
            var elif = Oyuncu("elif", 327, 489, 170,
                sol: new(new Vector2(278, 449), Akis(3.8f, 5.7f), Vector2.Left));
            Masa(new Rect2(275, 474, 125, 45));
            Vector2 merkez = AvuctanAvuca(basvuru.Sag, elif.Sol, 5.73f);
            Defter(merkez - new Vector2(16, 11), 39, 22);
            EliCiz(basvuru.Govde, basvuru.Sag);
            if (Zaman > 4.2f) EliCiz(elif.Govde, elif.Sol);
            return;
        }
        if (_sahneId == "ch04_s02d" && Zaman is >= 8 and < 15)
        {
            KoyMeydani();
            Yapraklar();
            float pay = Akis(8.5f, 12.5f);
            float kemalX = 139, gokceX = 331 - 32 * Akis(8, 11.8f);
            var kemal = Oyuncu("kemal", kemalX, 504, 164, sag: new(new Vector2(181, 464), .97f, Vector2.Right));
            var gokce = Oyuncu("gokce", gokceX, 506, 167,
                sol: new(new Vector2(gokceX - 44, 466), Akis(8.1f, 11.8f), Vector2.Left),
                sag: _iadeBasladi ? new(new Vector2(gokceX + 39, 460), .89f, Vector2.Up) : null);
            // Kemal ölçü ipinin bir kazığını tutar, Gökçe öbür kazığı alıp ipi gerer.
            Vector2 sol = kemal.Sag.Avuc, sag = sol.Lerp(gokce.Sol.Avuc, pay);
            DrawLine(sol + new Vector2(0, 7.5f), sag + new Vector2(0, 7.5f), new Color("5e4830", .45f), 2.2f, true);
            DrawLine(sol + new Vector2(0, 6), sag + new Vector2(0, 6), EsyaTonu * new Color("d8c08a"), 1.5f, true);
            Esya("olcu_kazigi", sol + new Vector2(0, 16), 7, EsyaTonu);
            Esya("olcu_kazigi", sag + new Vector2(0, 16), 7, EsyaTonu);
            Masa(new Rect2(186, 491, 101, 32));
            Defter(new Vector2(203, 468), 66, 36);
            if (_iadeBasladi) Basaklar(gokce.Sag.Avuc);
            EliCiz(kemal.Govde, kemal.Sag);
            EliCiz(gokce.Govde, gokce.Sol);
            if (_iadeBasladi) EliCiz(gokce.Govde, gokce.Sag);
            return;
        }
        if (_sahneId == "ch04_s02d")
        {
            if (Zaman < 33) Kamera(kok, oran, new Vector2(241, 391), 1.13f);
            Dekor("arsiv");
            var aras = Oyuncu("aras", 328, 494, 188, sol: new(new Vector2(273, 446),
                Jest(21, 22.6f, 25.8f, 28.2f) + Jest(37.7f, 39.5f, 41, 42.8f), Vector2.Left, .22f));
            var elif = Oyuncu("elif", 110, 491, 157, sag: new(new Vector2(157 + 15 * Akis(27, 31), 452),
                Jest(15, 17, 18.2f, 19.7f) + Jest(25, 26.3f, 30, 31.8f), Vector2.Right));
            float tut = Akis(15.3f, 19);
            var ortak = new Vector2(160, 446);
            var konuk = Zaman < 33
                ? Oyuncu("eren", 214, 495, 180, sol: new(ortak.Lerp(new Vector2(187, 449), tut), .98f, Vector2.Up),
                    sag: new(new Vector2(236, 450), Akis(17.3f, 19.2f), Vector2.Up))
                : Oyuncu("selim", 213, 492, 176, sag: new(new Vector2(258, 446), Jest(33, 35.1f, 39, 43), Vector2.Right));
            Masa(new Rect2(72, 474, 334, 51));
            if (Zaman < 33)
            {
                Vector2 kagit = Zaman < 18.5f ? AvuctanAvuca(elif.Sag, konuk.Sol, 17.7f)
                    : (konuk.Sol.Avuc + konuk.Sag.Avuc) * .5f;
                Defter(kagit - new Vector2(24, 11), 54, 25);
                EliCiz(konuk.Govde, konuk.Sol);
                if (Zaman > 18.3f) EliCiz(konuk.Govde, konuk.Sag);
                if (Zaman is >= 26.4f and < 31.5f) Yazarken(elif, elif.Sag, new Color("785b47"));
            }
            else TutulanBelge(konuk, konuk.Sag, new Vector2(53, 27));
            if (!_iadeBasladi || Zaman >= 33) Defter(new Vector2(280, 450), 59, 41);
            if (Zaman is >= 39 and < 42) EliCiz(aras.Govde, aras.Sol);
            Kandil(new Vector2(361, 483));
            return;
        }
        Dekor("divan");
        if (_sahneId == "ch04_s01d_07")
        {
            Oyuncu("aras", 117, 480, 171, sag: new(new Vector2(171, 442), Jest(5.6f, 7.3f, 8.2f, 10), Vector2.Right, .25f));
            float kemalX = 362 - (_kemalTutumu == 2 ? -30 : 107) * Akis(2, 7);
            var kemal = Oyuncu("kemal", kemalX, 493, 182,
                sol: new(new Vector2(kemalX - (_kemalTutumu == 0 ? 48 : 30), 448),
                    _kemalTutumu == 0 ? Akis(1.8f, 5.3f) : Jest(1.8f, 4f, 7.5f, 9.6f), Vector2.Left, .84f));
            Kisi("elif", 397, 475, 150);
            Masa(new Rect2(68, 474, 340, 56));
            var defter = (kemal.Sol.Avuc - new Vector2(23, 10)).Lerp(new Vector2(193, 455),
                _kemalTutumu == 0 ? Akis(6, 8.6f) : .04f);
            Defter(defter, 57, 31);
            if (Zaman < 8.6f || _kemalTutumu != 0) EliCiz(kemal.Govde, kemal.Sol);
            if (_kemalTutumu != 0) Defter(new Vector2(285, 453), 67, 44);
        }
        else
        {
            Oyuncu("aras", 253, 419, 150, sag: new(new Vector2(305, 370), Jest(17.1f, 18.6f, 20.5f, 22), Vector2.Right, .21f));
            var elif = Oyuncu("elif", 108, 491, 172, sag: new(new Vector2(160, 454),
                Jest(6, 7.3f, 8.5f, 10.1f) + Jest(11.2f, 12.8f, 14, 15), Vector2.Right));
            Oyuncu("selim", 218, 492, 178, sag: new(new Vector2(267, 443), Jest(7.4f, 8.8f, 10.3f, 12), Vector2.Right, .23f));
            var kemal = Oyuncu("kemal", 362, 492, 180, sol: new(new Vector2(312, 448),
                Jest(13.5f, 15.2f, 16.6f, 18.4f), Vector2.Left));
            if (Zaman >= 22)
            {
                var idris = Oyuncu("idris", 54, 476, 131, sag: new(new Vector2(83, 424), .82f, Vector2.Up));
                TutulanBelge(idris, idris.Sag, new Vector2(28, 18));
                Oyuncu("mahmud", 423, 483, 147, sol: SelamJesti(423, 483, 147, Jest(22.7f, 24.4f, 26, 27.8f), -1));
                float x = 470 - 62 * Akis(22, 26);
                Oyuncu("leyla", x, 438, 116, sol: new(new Vector2(x - 34, 401), Akis(23, 26), Vector2.Left, .23f));
            }
            Masa(new Rect2(66, 476, 352, 55));
            for (int i = 0; i < 3; i++) Defter(new Vector2(95 + i * 102, 453), 77, 42);
            if (Zaman < 10.1f) TutulanBelge(elif, elif.Sag, new Vector2(43, 23));
            if (Zaman is >= 14.2f and < 18.4f) TutulanBelge(kemal, kemal.Sol, new Vector2(52, 24));
        }
        Kandil(new Vector2(78, 483));
    }

    private void HaritaVeTaslar(Vector2 yer)
    {
        Defter(yer, 133, 57);
        HaritaCizgileri(yer + new Vector2(11, 7), .42f);
        HaritaTasi(yer + new Vector2(35, 23), AkcayOrtusu);
        HaritaTasi(yer + new Vector2(93, 31), KarasuOrtusu);
    }

    /// <summary>Haritadaki ordu taşı: açık renkli ahşap piyon ordunun rengine boyanır.</summary>
    private void HaritaTasi(Vector2 yer, Color renk) =>
        Esya("harita_tasi", yer + new Vector2(0, 4), 9, EsyaTonu * renk.Lightened(.18f));

    private void KaleVeKoy()
    {
        if (_sahneId == "ch04_s01k")
        {
            Dekor("kale_meclisi");
            Oyuncu("timur", 245, 444, 167,
                sol: new(new Vector2(207, 411), Jest(12.4f, 13.8f, 15.6f, 17.5f), Vector2.Left, .25f));
            Oyuncu("alper", 87, 484, 162, sag: new(new Vector2(153, 445), Jest(3.5f, 5.4f, 7.4f, 8.7f), Vector2.Right, .24f));
            Oyuncu("sungur", 374, 487, 161, sol: new(new Vector2(311, 450), Jest(8.4f, 9.8f, 11.4f, 13), Vector2.Left, .24f));
            float hanX = Zaman < 19 ? 177 : 139;
            Oyuncu("aras", hanX, 497, 176,
                sag: new(new Vector2(hanX + 54, 445), Jest(19.7f, 21.3f, 23.1f, 24.9f), Vector2.Right, .25f));
            float toganX = 422 - 140 * Akis(19, 25);
            var togan = Zaman >= 19 ? Oyuncu("togan", toganX, 510, 182,
                sag: new(new Vector2(toganX + 37, 456), Jest(22.3f, 25.4f, 27.4f, 30), Vector2.Right, .82f))
                : (SahneOyuncusu?)null;
            Masa(new Rect2(56, 473, 360, 57));
            HaritaVeTaslar(new Vector2(152, 443));
            if (togan is { } komutan)
            {
                if (Zaman < 29) TutulanBelge(komutan, komutan.Sag, new Vector2(50, 25));
                else Defter(new Vector2(316, 456), 72, 36);
            }
            Kandil(new Vector2(79, 478));
            return;
        }
        if (_sahneId == "ch04_s02k_05")
        {
            Dekor("sinir_karakolu");
            Otlar();
            float toganX = 173 + 23 * Akis(1, 5.2f);
            var ortak = new Vector2(247, 461);
            var togan = Oyuncu("togan", toganX, 505, 179 - 19 * Jest(3, 5.8f, 8, 10), sag: new(ortak,
                Jest(2.7f, 6.1f, 7.2f, 8.7f), Vector2.Right, .79f));
            Oyuncu("aras", 326, 486, 154, sol: SelamJesti(326, 486, 154, Jest(6.8f, 8.4f, 10.2f, 12), -1));
            Oyuncu("savci", 409, 459, 104, sol: SelamJesti(409, 459, 104, Akis(4, 6.7f), -1));
            float yaklas = Akis(4.8f, 7.2f);
            Vector2 cocukEli = Cocuk(new Vector2(277 - 15 * yaklas, 490), new Color("638d88"), 1.12f, -1,
                new(ortak, Jest(5, 7.05f, 7.4f, 9.6f), Vector2.Left, .88f));
            Vector2 tas = togan.Sag.Avuc.Lerp(cocukEli, Akis(7.07f, 7.32f)) - new Vector2(0, 2);
            SuTasi(tas, 1);
            if (Zaman < 7.2f) EliCiz(togan.Govde, togan.Sag);
            return;
        }
        if (Zaman < 9)
        {
            Dekor("sinir_karakolu");
            Sancak(58, 385, AkcayOrtusu);
            Sancak(427, 410, KarasuOrtusu);
            Atli("alper", 35 + 86 * Akis(1, 8), 488, .61f, .62f, new Color("cbbba9"));
            Oyuncu("sungur", 354, 496, 173, sol: new(new Vector2(309, 440),
                Jest(3.5f, 5, 6.5f, 8), Vector2.Left, .22f));
            if (!_ateskes) KapiKanatlari(Akis(4, 8));
        }
        else if (Zaman < 18)
        {
            Dekor("sinir_kapisi");
            float mesafe = _ateskes ? 110 * Akis(12, 17.5f) : 0;
            float alper = 156 - mesafe, sungur = 102 - mesafe;
            Oyuncu("alper", alper, 484, 159, sag: SelamJesti(alper, 484, 159, Jest(9, 11, 12.2f, 14), 1));
            Oyuncu("sungur", sungur, 466, 130, sag: new(new Vector2(sungur + 38, 414),
                Jest(10, 11.6f, 13.9f, 16), Vector2.Right, .19f));
            Nobetci(new Vector2(340 + mesafe, 476), KarasuOrtusu, .6f + .3f * Akis(11, 15));
            Nobetci(new Vector2(389 + mesafe, 464), KarasuOrtusu, .74f);
            if (_ateskes)
            {
                var suna = Oyuncu("suna", 243, 494, 172,
                    sag: new(new Vector2(263, 428), Jest(9.1f, 10.5f, 14.7f, 17), Vector2.Up));
                TutulanBelge(suna, suna.Sag, new Vector2(39, 27), KarasuOrtusu);
            }
            else
            {
                KapiKanatlari(1);
                Araba(new Vector2(299, 491), 0, true);
            }
        }
        else
        {
            KoyMeydani();
            Yapraklar();
            Oyuncu("aras", 241, 485, 163, sol: SelamJesti(241, 485, 163, Jest(23.5f, 24.7f, 25.6f, 26.7f), -1));
            Oyuncu("togan", 427, 511, 145,
                sol: new(new Vector2(408, 485), Jest(21, 22.8f, 27, 31), Vector2.Down, .8f));
            Oyuncu("sungur", 329, 486, 159, sol: new(new Vector2(285, 440),
                Jest(25.8f, 27.4f, 28.5f, 30), Vector2.Left, .23f));
            if (!_ateskes)
            {
                var umay = Oyuncu("umay", 63, 481, 151,
                    sag: new(new Vector2(97, 432), .95f, Vector2.Up));
                float alperX = 50 + 87 * Akis(18, 22);
                var alper = Oyuncu("alper", alperX, 496, 176,
                    sag: new(new Vector2(alperX + 28, 416), .84f, Vector2.Up));
                TutulanBelge(umay, umay.Sag, new Vector2(38, 33));
                // Omzuna aldığı kopmuş Akçay sancağı parçası elinden sırtına sarkar.
                EsyaAlanda("yirtik_sancak", new Rect2(alper.Sag.Avuc + new Vector2(-12, -6), new Vector2(28, 37)), EsyaTonu);
                EliCiz(alper.Govde, alper.Sag);
            }
            else
            {
                var suna = Oyuncu("suna", 132, 487, 160, sag: new(new Vector2(173, 440), .9f, Vector2.Right));
                TutulanBelge(suna, suna.Sag, new Vector2(36, 22), KarasuOrtusu);
            }
        }
    }

    private void IkiTarafinKapisi(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s01b")
        {
            if (Zaman >= 15) Kamera(kok, oran, new Vector2(239, 386), 1.12f);
            Dekor("elcilik_odasi");
            var suna = Oyuncu("suna", 239, 479, 155,
                sol: new(new Vector2(201, 434), Jest(.2f, 2.1f, 2.65f, 3.9f), Vector2.Left),
                sag: new(new Vector2(275, 431), Jest(1.8f, 3.6f, 4.1f, 5.3f), Vector2.Right));
            var savci = Oyuncu("savci", 83, 495, 155,
                sag: new(new Vector2(121, 461), Jest(.8f, 3.2f, 5.2f, 6.3f), Vector2.Right),
                sol: SelamJesti(83, 495, 155, Jest(9.4f, 10.7f, 12.1f, 13.6f), -1));
            Oyuncu("aras", 169, 493, 175,
                sag: new(new Vector2(219, 443), Jest(21.3f, 22.7f, 25.6f, 27.6f), Vector2.Right, .27f));
            Oyuncu("batur", 362, 492, 186, sol: new(new Vector2(309, 444),
                Jest(16, 17.8f, 19.5f, 21) + Jest(27.5f, 28.9f, 30.6f, 32.7f), Vector2.Left, .21f));
            Masa(new Rect2(51, 475, 376, 54));
            Vector2 sol = (suna.Sol.Avuc - new Vector2(31, 6)).Lerp(new Vector2(139, 449), Akis(2.5f, 3.5f));
            Vector2 sag = (suna.Sag.Avuc - new Vector2(11, 5)).Lerp(new Vector2(282, 449), Akis(3.8f, 5));
            Defter(sol, 65, 37);
            Defter(sag, 65, 37);
            if (Zaman < 3.35f) EliCiz(suna.Govde, suna.Sol);
            if (Zaman < 4.8f) EliCiz(suna.Govde, suna.Sag);
            // Un, tuz ve geçit yolundan alınmış kırmızı toprak: üç torba Savcı'nın elinden masaya iner.
            string[] torbalar = ["torba_un", "torba_tuz", "torba_toprak"];
            for (int i = 0; i < 3; i++)
            {
                Vector2 torba = (savci.Sag.Avuc + new Vector2((i - 1) * 12, -6))
                    .Lerp(new Vector2(73 + i * 18, 477), Akis(3.5f + i * .35f, 4.55f + i * .4f));
                Esya(torbalar[i], torba + new Vector2(0, 8), 15, EsyaTonu);
            }
            if (Zaman < 5) EliCiz(savci.Govde, savci.Sag);
            Kandil(new Vector2(404, 483));
            return;
        }
        Dekor("sinir_kapisi");
        Kuslar();
        if (_sahneId == "ch04_s02b_04")
        {
            Oyuncu("aras", 158, 503, 183, sag: new(new Vector2(216, 453),
                Jest(2.1f, 3.7f, 5, 6.4f), Vector2.Right, .22f));
            var isaret = new Vector2(252 - 20 * Akis(4.1f, 7.4f), 449 + 6 * Akis(5.5f, 8));
            var batur = Oyuncu("batur", 313, 514, 186,
                sol: new(isaret, Jest(2.7f, 4.3f, 7.9f, 9.7f), Vector2.Left, .17f));
            // Eski sınır taşı; Batur parmağıyla tozu sildikçe üç sancak işareti belirir.
            var tasAlani = new Rect2(222, 436, 32, 36);
            ZeminGolgesi(new Vector2(240, 471), 46, 9);
            EsyaAlanda("sinir_tasi", tasAlani, EsyaTonu);
            EsyaAlanda("sinir_tasi_isaret", tasAlani, new Color(EsyaTonu, Akis(3, 8)));
            if (Zaman is >= 3.9f and < 9.2f) EliCiz(batur.Govde, batur.Sol);
            if (_gecitAnlasmasi) Defter(new Vector2(328, 446), 54, 29);
            return;
        }
        float gelis = Akis(1, 10), donus = Akis(11, 17);
        float x = 70 + 143 * gelis + (_gecitHazir ? 112 : -103) * donus;
        KapiKanatlari(1 - (_gecitHazir ? Akis(8, 14) : .1f));
        if (Zaman < 17)
        {
            Araba(new Vector2(x, 473 - 45 * gelis), Zaman * 3, false);
            float savciX = x - 36, savciY = 480 - 23 * gelis;
            Oyuncu("savci", savciX, savciY, 133,
                sag: new(new Vector2(savciX + 41, savciY - 44), Jest(10.7f, 12, 14.2f, 16), Vector2.Right, .24f));
            var sungur = Oyuncu("sungur", 312, 474, 141,
                sag: new(new Vector2(337, 420), Jest(4.4f, 5.7f, 9.5f, 11.2f), Vector2.Up));
            Oyuncu("suna", 409, 475, 147, sol: new(new Vector2(372, 430),
                Jest(9, 10.3f, 11.9f, 13.5f), Vector2.Left, .21f));
            Nobetci(new Vector2(356, 469), KarasuOrtusu, .86f);
            if (Zaman is >= 5 and < 11.2f) TutulanBelge(sungur, sungur.Sag, new Vector2(36, 22));
            Cocuk(new Vector2(104, 452), KarasuOrtusu, .9f, 1,
                new(new Vector2(116, 420), Jest(6, 7.1f, 8.2f, 10), Vector2.Up, .13f));
            Cocuk(new Vector2(406, 491), AkcayOrtusu, .9f, -1,
                new(new Vector2(393, 459), Jest(7.4f, 8.4f, 9.8f, 11), Vector2.Up, .13f));
        }
        else
        {
            Oyuncu("aras", 156, 496, 185, sag: new(new Vector2(217, 442), Jest(24.6f, 25.9f, 28.1f, 30.8f), Vector2.Right, .19f));
            Oyuncu("batur", 338, 496, 188, sol: SelamJesti(338, 496, 188, Jest(18.6f, 19.8f, 21.9f, 23.7f), -1));
            if (_gecitHazir) Araba(new Vector2(224 + 86 * Akis(17, 27), 393 - 19 * Akis(17, 27)), Zaman * 3, false, .6f);
        }
    }

    /// <summary>
    /// Sınır kapısının ve karakolun kemerli kapısına (x 196–284, kemer tepesi 342, eşik 442) oturan iki kanat.
    /// Kapalılık 1'de kanatlar kemeri doldurur; açıldıkça menteşelerine doğru daralır.
    /// </summary>
    private void KapiKanatlari(float kapalilik)
    {
        if (kapalilik <= 0) return;
        float en = 44 * Mathf.Min(1, kapalilik);
        EsyaAlanda("kale_kapisi_kanadi", new Rect2(196, 342, en, 100), EsyaTonu);
        EsyaAlanda("kale_kapisi_kanadi", new Rect2(284 - en, 342, en, 100), EsyaTonu, ayna: true);
    }

    /// <summary>
    /// Yük arabası (yandan): kasa ve yük tek çizim, iki tekerlek ayrı çizilip döner. Kırık arabada sağ tekerlek
    /// kopmuş ve gömülmüştür, kasa o yana yatar.
    /// </summary>
    private void Araba(Vector2 yer, float donus, bool kirik, float boy = 1)
    {
        ZeminGolgesi(yer + new Vector2(2, 13) * boy, 100 * boy, 11 * boy);
        EsyaAlanda("araba", new Rect2(yer + new Vector2(-38, -46) * boy, new Vector2(84, 40) * boy), EsyaTonu,
            kirik ? .07f : 0, yer + new Vector2(-25, 0) * boy);
        for (int i = -1; i <= 1; i += 2)
        {
            bool kopuk = kirik && i == 1;
            Vector2 merkez = yer + new Vector2(i * 25, kopuk ? 8 : 0) * boy;
            EsyaAlanda(kopuk ? "kirik_teker" : "teker", new Rect2(merkez - Vector2.One * 14 * boy, Vector2.One * 28 * boy),
                EsyaTonu, kopuk ? .9f : donus, merkez);
        }
    }

    /// <summary>
    /// Mızraklı nöbetçi: gövde çizimi, devletin rengine boyanan kaftan ve mızrağı tutan sağ kol. Tutuş 0'da
    /// mızrak dik durur; arttıkça nöbetçi mızrağı öne eğip yolu keser.
    /// </summary>
    private void Nobetci(Vector2 yer, Color kumas, float tutus = 0, float olcek = 1)
    {
        float sallan = Mathf.Sin(OrtamZamani * 1.7f) * 1.1f * olcek;
        var ust = yer + new Vector2(0, -54 * olcek + sallan);
        var ton = SahneTonu;
        TemasGolgesi(yer, 66 * olcek);
        var alan = new Rect2(yer.X - 18 * olcek, yer.Y - 68 * olcek + sallan * .5f, 36 * olcek, 68 * olcek);
        EsyaAlanda("nobetci", alan, ton);
        EsyaAlanda("nobetci_cubbe", alan, ton * kumas.Lightened(.12f));
        Vector2 avuc = ust + (tutus > 0 ? new Vector2(15 + 4 * tutus, 19 - 7 * tutus) : new Vector2(14, 16)) * olcek;
        Vector2 tepe = tutus > 0 ? avuc - new Vector2(tutus * 4, 32) * olcek : ust + new Vector2(14, -22) * olcek;
        Vector2 dip = tutus > 0 ? avuc + new Vector2(tutus * 4, 34) * olcek : ust + new Vector2(14, 54) * olcek;
        CizgiBoyunca("mizrak", tepe, dip, 5 * olcek, ton);
        var kol = ton * kumas.Darkened(.06f);
        DrawLine(ust + new Vector2(8, 8) * olcek, avuc + new Vector2(-5, 5) * olcek, kol, 5 * olcek, true);
        DrawLine(avuc + new Vector2(-5, 5) * olcek, avuc, kol, 4 * olcek, true);
        DrawCircle(avuc, 2.6f * olcek, ton * new Color("c8967a"), true, -1, true);
    }

    /// <summary>
    /// Çocuk: gövde çizimi ve kumaş rengine boyanan entari. Jest verilirse bir kolu jesti yapar ve el konumu
    /// döner; verilmezse iki kolu yanlarında sarkar.
    /// </summary>
    private Vector2 Cocuk(Vector2 yer, Color kumas, float boy, int taraf = 1, KolIstegi? jest = null)
    {
        var kok = yer + new Vector2(Mathf.Sin(OrtamZamani * 2) * 1.2f, 0);
        var ton = SahneTonu;
        TemasGolgesi(yer, 48 * boy);
        var alan = new Rect2(kok - new Vector2(12, 48) * boy, new Vector2(24, 48) * boy);
        EsyaAlanda("cocuk", alan, ton);
        EsyaAlanda("cocuk_entari", alan, ton * kumas.Lightened(.1f));
        var ten = ton * new Color("c88e6e");
        var kol = ton * kumas.Darkened(.08f);
        if (jest is not { } hareket)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var omuz = kok + new Vector2(s * 6, -31) * boy;
                var el = omuz + new Vector2(s * 3, 15) * boy;
                DrawLine(omuz, el, kol, 4 * boy, true);
                DrawCircle(el + new Vector2(0, 1) * boy, 2.1f * boy, ten, true, -1, true);
            }
            return yer;
        }

        var omuzJest = kok + new Vector2(taraf * 5, -31) * boy;
        var dinlenme = omuzJest + new Vector2(taraf * 4, 18) * boy;
        var avuc = dinlenme.Lerp(hareket.Hedef, hareket.Oran);
        var kolPozu = KolEklemleriniHesapla(omuzJest, avuc, hareket.Yon ?? Vector2.Down, 10 * boy, 9 * boy, 1.5f * boy,
            hareket.Yon == Vector2.Up ? -taraf : taraf, hareket.Kavrama);
        DrawPolyline([kolPozu.Omuz, kolPozu.Dirsek, kolPozu.Bilek], kol, 4 * boy, true);
        DrawCircle(kolPozu.Avuc, 2.3f * boy, ten, true, -1, true);
        var dis = kok + new Vector2(-taraf * 6, -30) * boy;
        DrawLine(dis, dis + new Vector2(-taraf * 4, 16) * boy, kol, 4 * boy, true);
        DrawCircle(dis + new Vector2(-taraf * 4, 17) * boy, 2.1f * boy, ten, true, -1, true);
        return kolPozu.Avuc;
    }

    /// <summary>Bakır su tası; tabanı <paramref name="yer"/>'in biraz altındadır.</summary>
    private void SuTasi(Vector2 yer, float boy) => Esya("bardak", yer + new Vector2(0, 7) * boy, 13 * boy, EsyaTonu);

    private void IsimsizZiyaret()
    {
        bool senlik = _sahneId == "ch04_s03_04";
        bool han = !senlik && Zaman is >= 6 and < 21;
        Dekor(han ? "kervan_hani" : "carsi_gun");
        Yapraklar();
        float aras = 93 + 45 * Akis(.3f, 5);
        var yolcu = Oyuncu("aras_yolcu", aras, 495, 175,
            sag: han ? new(new Vector2(179, 445), Jest(16.8f, 18.35f, 19.3f, 20.9f), Vector2.Right)
                : SelamJesti(aras, 495, 175, senlik ? Jest(7, 8.8f, 10.2f, 11.6f) : Jest(2.5f, 4.2f, 5.2f, 5.9f), 1));
        Oyuncu("cemal", 221, 492, 164, sag: new(new Vector2(267, 451),
            senlik ? Jest(3.2f, 4.85f, 6.3f, 7.9f) + Jest(10.5f, 11.7f, 13.8f, 15.6f)
                : Jest(2, 3.35f, 4.75f, 5.9f) + Jest(12.4f, 13.65f, 15.3f, 16.9f), Vector2.Right, .19f),
            sol: han ? new(new Vector2(180, 444), Jest(7.5f, 9.2f, 9.7f, 11), Vector2.Left) : null);
        if (han)
        {
            var cicek = Oyuncu("cicek", 313, 490, 176,
                sol: new(new Vector2(265, 454), Jest(6.6f, 8.8f, 9.5f, 11.7f), Vector2.Left));
            Masa(new Rect2(78, 477, 335, 53));
            // Çiçek'in uzattığı sıcak çorba: kâse Aras'ın elinden masaya iner.
            Vector2 kase = yolcu.Sag.Avuc.Lerp(new Vector2(175, 474), 1 - Jest(16.8f, 18.35f, 19.3f, 20.9f));
            Esya("kase", kase + new Vector2(0, 6), 22, EsyaTonu);
            Kase(cicek.Sol.Avuc.Lerp(new Vector2(263, 477), Akis(9, 10.6f)));
            if (Zaman is >= 7 and < 10.5f) EliCiz(cicek.Govde, cicek.Sol);
            if (Zaman is >= 17.2f and <= 20.5f) EliCiz(yolcu.Govde, yolcu.Sag);
            Kandil(new Vector2(361, 485));
        }
        else if (senlik && Zaman >= 16)
        {
            KopuzluDeniz(388, 477, 161, Akis(16.7f, 18));
            var mahmud = Oyuncu("mahmud", 266, 477, 145,
                sol: new(new Vector2(232, 426), Jest(16.3f, 18, 20.3f, 22), Vector2.Left, .24f));
            Oyuncu("demir", 63, 465, 134, sag: SelamJesti(63, 465, 134, Jest(18.4f, 19.7f, 21.6f, 23), 1));
            // Mahmud, çırağın ilk dövdüğü bakır kâseyi Demir'e gösterir.
            if (Zaman < 21.6f) Esya("bakir_kase", mahmud.Sol.Avuc + new Vector2(0, 4), 19, EsyaTonu);
            Vector2 tok = new(349, 473);
            Vector2 sagEl = Cocuk(new Vector2(313 + 18 * Akis(17, 22.4f), 505), KarasuOrtusu, .93f, 1,
                new(tok, Jest(18.5f, 22.2f, 23.7f, 25), Vector2.Right, .88f));
            Vector2 solEl = Cocuk(new Vector2(389 - 23 * Akis(17, 22.4f), 507), AkcayOrtusu, .92f, -1,
                new(tok, Jest(19.4f, 22.5f, 24.4f, 25.6f), Vector2.Left, .87f));
            // Yanlış sancak renginde kurdele bir çocuğun elinden ötekine geçer.
            var sancakEli = sagEl.Lerp(solEl, Akis(22.45f, 22.78f));
            Esya("kurdele", sancakEli + new Vector2(5.8f, 7), 14, EsyaTonu);
        }
        else if (Zaman >= 21)
        {
            var gokce = Oyuncu("gokce", 354, 493, 153, sol: new(new Vector2(317, 449),
                Jest(23, 24.5f, 26.2f, 28.4f), _ekineYardim ? Vector2.Up : Vector2.Left, .65f));
            if (Zaman < 28)
            {
                var demir = Oyuncu("demir", 428, 487, 138, sol: new(new Vector2(391, 440),
                    Jest(21.1f, 22.4f, 23.5f, 24.6f), Vector2.Left));
                Oyuncu("kaya", 262, 470, 133, sag: SelamJesti(262, 470, 133, Jest(24, 25.1f, 26, 27.7f), 1));
                // Demir yeni kapı menteşesini gösterir.
                if (Zaman is > 21.7f and < 24.4f) Esya("mentese", demir.Sol.Avuc + new Vector2(-3, 2), 14, EsyaTonu);
                if (_ekineYardim) Basaklar(gokce.Sol.Avuc);
            }
            else if (_rotaDort == "divan")
            {
                var mahmud = Oyuncu("mahmud", 424, 493, 149, sol: new(new Vector2(390, 441),
                    Jest(28, 30.3f, 32.6f, 34), Vector2.Up));
                TutulanBelge(mahmud, mahmud.Sol, new Vector2(35, 24));
            }
            else if (_rotaDort == "kilic")
            {
                var alper = Oyuncu("alper", 419, 495, 154, sol: new(new Vector2(379, 445),
                    Jest(28.1f, 30, 31.8f, 34), Vector2.Left));
                // Bir askerin ailesine ulaşan eşyaları: düğümlü bohça.
                Esya("bohca", alper.Sol.Avuc + new Vector2(5, 10), 30, EsyaTonu);
                EliCiz(alper.Govde, alper.Sol);
            }
            else
            {
                Oyuncu("cicek", 422, 488, 151, sol: new(new Vector2(378, 445),
                    Jest(28.2f, 29.5f, 32, 34.4f), Vector2.Left, .24f));
                if (_gecitHazir) Araba(new Vector2(360, 498), Zaman * .5f, false, .7f);
                else Masa(new Rect2(308, 469, 89, 26));
            }
        }
    }

    private void CinardaKutalmis(Vector2 kok, float oran)
    {
        if (Zaman >= 17) Kamera(kok, oran, new Vector2(245, 380), 1.15f);
        Dekor("vadi");
        float ruzgar = Mathf.Sin(OrtamZamani * .65f);
        Dekor("cinar", new Vector2(-9 + ruzgar * 2, -2));
        Yapraklar();
        Kisi("alper", 68, 440, 107);
        Kisi("sungur", 431, 437, 100);
        Oyuncu("aras", 178, 496, 182, sag: new(new Vector2(221, 430),
            Jest(13.1f, 15, 16.4f, 17.9f) + Jest(22.4f, 24.2f, 26.2f, 27.9f), Vector2.Right, .21f));
        float egil = Jest(28, 30.9f, 31.35f, 33),
            birak = Akis(35.6f, 38.2f);
        float kutalmisY = 490 + 15 * egil;
        var kutalmis = Oyuncu("kutalmis", 326, kutalmisY, 187 - 13 * egil,
            sol: new(new Vector2(284, 454 + 28 * egil), Zaman < 17 ? .86f : Jest(27.8f, 32.6f, 35.9f, 39),
                Zaman < 17 ? Vector2.Left : Vector2.Down, .9f),
            sag: new(new Vector2(367 - 11 * Akis(32, 35), 452 + 15 * egil), Jest(30.5f, 32.8f, 35.9f, 38.7f),
                Vector2.Down, .92f));
        if (Zaman < 17)
        {
            // Demirhan'a düşen kılıç parçası: kabzası Kutalmış'ın elinde, kırık ağzı sağa bakar.
            Vector2 yer = kutalmis.Sol.Avuc, yon = Vector2.FromAngle(-.2f);
            CizgiBoyunca("kilic_kabza", yer - yon * 12, yer + yon * 36, 30, EsyaTonu);
            EliCiz(kutalmis.Govde, kutalmis.Sol);
        }
        if (Zaman >= 28)
        {
            float tut = Akis(29.3f, 31.7f);
            Vector2 sol = new Vector2(277, 502).Lerp(kutalmis.Sol.Avuc, tut).Lerp(new Vector2(294, 502), birak);
            Vector2 sag = new Vector2(344, 505).Lerp(kutalmis.Sag.Avuc, tut).Lerp(new Vector2(361, 505), birak);
            // Kuru dal ortasından eğilir ama kırılmaz; iki yarısı ortada buluşur.
            Vector2 orta = (sol + sag) * .5f + new Vector2(2, -8 * Jest(32.6f, 34.2f, 35.4f, 36.8f));
            if (birak > .9f) ZeminGolgesi((sol + sag) * .5f + new Vector2(0, 3), 76, 7, .7f);
            CizgiBoyunca("kuru_dal", sol, orta, 6, EsyaTonu);
            CizgiBoyunca("kuru_dal", sag, orta, 6, EsyaTonu);
            if (tut > .65f && birak < .8f)
            {
                EliCiz(kutalmis.Govde, kutalmis.Sol);
                EliCiz(kutalmis.Govde, kutalmis.Sag);
            }
        }
        CinarCentikleri(new Vector2(-9 + ruzgar * 2, -2));
    }

    /// <summary>Çınarın gövdesindeki üç eski çentik (I.01'deki oyma); ağaçla birlikte salınır.</summary>
    private void CinarCentikleri(Vector2 cinar)
    {
        for (int i = 0; i < 3; i++)
        {
            var ust = new Vector2(227 + i * 9, 408) + cinar;
            DrawLine(ust + new Vector2(1.6f, 0), ust + new Vector2(-.4f, 18), new Color("2e231c", .78f), 3.2f, true);
            DrawLine(ust - new Vector2(.8f, 0), ust + new Vector2(-2.6f, 18), EsyaTonu * new Color("c39a6c", .7f), 1.2f, true);
        }
    }

    private void SelceninMektubu(Vector2 kok, float oran)
    {
        bool mektup = _sahneId == "ch04_s06";
        bool aras = mektup && _selcenErken && Zaman >= 22;
        if (mektup && Zaman is >= 5 and < 22) Kamera(kok, oran, new Vector2(233, 420), 1.20f);
        Dekor(aras ? "oda" : "misafir_odasi");
        if (!mektup)
        {
            var selcen = Oyuncu("selcen", 139, 492, 186,
                sag: new(new Vector2(185, 451), Jest(4, 6.9f, 8.2f, 9.8f) + Jest(26.3f, 29.7f, 30.8f, 32.9f), Vector2.Right, .26f));
            float ahuX = Mathf.Lerp(454, 300, Akis(0, 5)) - 31 * Akis(32, 34.3f);
            var ahu = Zaman < 34.3f ? Oyuncu("ahu", ahuX, 489, 183,
                sol: new(new Vector2(ahuX - 42, 466 - 23 * Akis(29.2f, 31.7f)),
                    Jest(28.1f, 29.6f, 32.5f, 34.25f), Vector2.Up))
                : (SahneOyuncusu?)null;
            if (Zaman >= 32)
            {
                float narinX = 483 - 94 * Akis(32, 37.8f);
                Oyuncu("narin", narinX, 486, 163, sol: new(new Vector2(narinX - 46, 435), Akis(34.1f, 36.4f), Vector2.Left, .24f));
            }
            Masa(new Rect2(69, 476, 344, 58));
            Kandil(new Vector2(102, 483));
            Kolye(selcen.Govde.Nokta(0, 53), .55f);
            // Masada iki fincan: davet önceden hazırlanmıştır.
            Esya("fincan", new Vector2(176, 475), 13, EsyaTonu);
            float al = Jest(28.1f, 29.6f, 32.5f, 34.25f);
            Vector2 fincan = ahu is { } konuk ? new Vector2(269, 470).Lerp(konuk.Sol.Avuc - new Vector2(0, 4), al) : new(269, 470);
            Esya("fincan", fincan + new Vector2(0, 5), 13, EsyaTonu);
            if (ahu is { } tutan && al > .25f) EliCiz(tutan.Govde, tutan.Sol);
            if (Zaman >= 32) Balmumu(new Vector2(347, 473), new Color("986846"));
            return;
        }
        var eldenEle = new Vector2(231, 437);
        var yaz = new Vector2(211 + 25 * Akis(25, 38), 449 + 2 * Mathf.Sin(Zaman * 9));
        float selcenX = aras ? 170 : 181;
        var kadin = Oyuncu("selcen", selcenX, 496, 188,
            sol: !aras && Zaman < 22 ? new(new Vector2(164, 446), Jest(.4f, 2, 17, 20.6f), Vector2.Up) : null,
            sag: aras ? new(eldenEle, Jest(22, 25.8f, 31, 33.2f), Vector2.Right, .85f)
                : new(Zaman >= 22 ? yaz : new Vector2(217, 445 - 13 * Akis(2, 5)),
                    Zaman >= 22 ? Jest(22.5f, 24.6f, 38.3f, 41) : Jest(.4f, 2.2f, 18.2f, 21.7f),
                    Zaman >= 22 ? Vector2.Down : Vector2.Up, .85f));
        var han = aras ? Oyuncu("aras", 298, 490, 184, sol: new(eldenEle, Jest(26.5f, 30.8f, 33.5f, 38.6f), Vector2.Left),
            sag: SelamJesti(298, 490, 184, Jest(30.8f, 31.9f, 33.3f, 35), 1), ton: new Color("c1b0a8")) : (SahneOyuncusu?)null;
        Masa(new Rect2(69, 476, 344, 58));
        Kandil(new Vector2(102, 483));
        if (han is { } alan)
        {
            var avuc = AvuctanAvuca(kadin.Sag, alan.Sol, 30.88f);
            MektubuCiz(avuc + new Vector2(0, -5), Mathf.Lerp(-.14f, .12f, Akis(25, 31.2f)));
            if (Zaman < 33.2f) EliCiz(kadin.Govde, kadin.Sag);
            if (Zaman > 27.5f) EliCiz(alan.Govde, alan.Sol);
        }
        else if (Zaman < 22)
        {
            float acil = Akis(2.65f, 5.35f);
            Vector2 belge = kadin.Sag.Avuc;
            if (Zaman < 3.05f) MektubuCiz(belge + new Vector2(-11, -2), -.14f);
            else Defter((kadin.Sol.Avuc + belge) * .5f - new Vector2(25 + acil * 8, 13), 52 + acil * 28, 25 + acil * 8);
            EliCiz(kadin.Govde, kadin.Sag);
            if (Zaman >= 3.05f) EliCiz(kadin.Govde, kadin.Sol);
            if (Zaman >= 5) Defter(new Vector2(277, 451), 57, 31);
        }
        else
        {
            Defter(new Vector2(163, 450), 61, 34);
            Defter(new Vector2(214, 452), 79, 38);
            if (Zaman is > 23.3f and < 40.3f)
                Yazarken(kadin, kadin.Sag, new Color(_selcenGec ? "755a4b" : "6a5753"));
        }
    }

    private void Itiraflar(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s07")
        {
            if (Zaman >= 6) Kamera(kok, oran, new Vector2(243, 417), 1.22f);
            Dekor("arsiv");
            var elif = Oyuncu("elif", 221, 494, 192, sol: new(new Vector2(162, 446),
                Jest(1.2f, 2.4f, 4.2f, 5.8f), Vector2.Left), sag: new(new Vector2(271 + 24 * Akis(7, 10.5f), 451),
                Jest(5.6f, 7.2f, 10.4f, 11.9f), Vector2.Right));
            Masa(new Rect2(70, 473, 346, 56));
            Defter(new Vector2(139, 445), 82, 46);
            Vector2 kopya = (elif.Sag.Avuc - new Vector2(17, 7)).Lerp(new Vector2(268, 453), Akis(10.2f, 11.8f));
            Defter(kopya, 66, 37);
            if (Zaman is >= 6.6f and < 11.3f) EliCiz(elif.Govde, elif.Sag);
            Balmumu(new Vector2(199, 476), new Color("9b6555"));
            Kandil(new Vector2(372, 482));
            return;
        }
        if (Zaman < 22)
        {
            Dekor("oda");
            float giris = Akis(1.5f, 5), cikis = _selimErken ? 0 : Akis(16, 21);
            float selimX = 455 - 163 * giris + 142 * cikis;
            var ortak = new Vector2(226, 447);
            var aras = Oyuncu("aras", 161, 492, 184, sag: _selimErken
                ? new(ortak, Jest(10.5f, 13.6f, 16.2f, 19.2f), Vector2.Right)
                : SelamJesti(161, 492, 184, Jest(5, 6.3f, 8, 10), 1));
            var selim = Oyuncu("selim", selimX, 495, 186,
                sol: _selimErken ? new(ortak, Jest(6.6f, 13.2f, 14, 17.5f), Vector2.Left)
                    : new(new Vector2(selimX - 31, 438), .79f, Vector2.Left));
            Masa(new Rect2(78, 478, 321, 54));
            if (_selimErken || Zaman < 17)
            {
                Vector2 belge = _selimErken ? AvuctanAvuca(selim.Sol, aras.Sag, 13.72f).Lerp(new Vector2(221, 460), Akis(16.2f, 19.2f))
                    : selim.Sol.Avuc;
                Defter(belge - new Vector2(16, 9), 57, 33);
                if (_selimErken) Balmumu(belge + new Vector2(23, 12), new Color("986846"));
                if (!_selimErken || Zaman < 14) EliCiz(selim.Govde, selim.Sol);
                if (_selimErken && Zaman is > 12.5f and < 18.4f) EliCiz(aras.Govde, aras.Sag);
            }
            Kandil(new Vector2(103, 484));
        }
        else if (Zaman < 42 && _ahuErken)
        {
            Dekor("gece_bahcesi");
            float yaklasma = _ahuDortYakin ? 39 * Akis(34, 39) : 0;
            var aras = Oyuncu("aras", 167 + yaklasma, 492, 182,
                sag: new(new Vector2(221 + yaklasma * .9f, 445), Jest(29, 32, 35, 37.5f), Vector2.Right, .25f), ton: SogukGece);
            float ahuX = 429 - 120 * Akis(22, 25);
            var ahu = Oyuncu("ahu", ahuX, 484, 180, sol: new(new Vector2(ahuX - 46, 438),
                Jest(23, 25.5f, 32.5f, 37), Vector2.Left), ton: SogukGece);
            TutulanBelge(ahu, ahu.Sol, new Vector2(43, 25), KarasuOrtusu);
            if (Zaman >= 34)
            {
                var tas = aras.Sag.Avuc.Lerp(new Vector2(239, 465), Akis(35.1f, 38));
                HatiraTasi(tas, 13);
                if (Zaman < 36) EliCiz(aras.Govde, aras.Sag);
            }
            for (int i = 0; i < 4; i++)
                DrawCircle(new Vector2(78 + i * 94 + Mathf.Sin(OrtamZamani + i) * 6, 410 - i * 6), 1.3f, new Color("cdd0a8", .48f));
        }
        else if (Zaman < 42 || !_selimErken && !_ahuErken)
        {
            Dekor("arsiv");
            var elif = Oyuncu("elif", 211, 494, 187,
                sag: new(new Vector2(255, 450), Jest(42.8f, 45, 50, 53), Vector2.Right, .88f));
            float alperX = 478 - 60 * Akis(43, 53);
            Oyuncu("alper", alperX, 464, 131, sol: SelamJesti(alperX, 464, 131, Jest(45, 48.4f, 51, 54.5f), -1), ton: SogukGece);
            Masa(new Rect2(96, 479, 291, 48));
            Defter(new Vector2(172, 446), 113, 48);
            if (Zaman >= 44) TutulanBelge(elif, elif.Sag, new Vector2(45, 24));
            Kandil(new Vector2(322, 484));
        }
        else
        {
            Dekor("oda");
            Oyuncu("aras", 245, 489, 190,
                sol: _selimErken ? new(new Vector2(188, 447), Jest(43, 45.5f, 51.2f, 54), Vector2.Left, .2f) : null,
                sag: _ahuErken ? new(new Vector2(291, 449), Jest(46, 48.1f, 52.2f, 55), Vector2.Right, .2f) : null);
            float alperX = 475 - 75 * Akis(44, 54);
            Oyuncu("alper", alperX, 454, 124, sol: SelamJesti(alperX, 454, 124, Jest(48, 51.8f, 53.1f, 55.7f), -1), ton: SogukGece);
            Masa(new Rect2(83, 479, 315, 52));
            if (_selimErken) Defter(new Vector2(154, 449), 90, 45);
            if (_ahuErken) Defter(new Vector2(251, 445), 82, 47);
            Kandil(new Vector2(363, 485));
        }
    }
}
