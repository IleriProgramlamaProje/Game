using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Color SogukGece = new("91a9b3");
    private static readonly string[] DivanHeyeti = ["selim", "kemal", "elif"];
    private static readonly string[] KilicHeyeti = ["timur", "alper", "sungur"];
    private static readonly string[] BarisHeyeti = ["suna", "savci", "batur"];

    private static readonly Dictionary<string, CekimPlani> BolumUcPlanlari = new()
    {
        ["ch03_s01"] = Plan(49, [4, 9, 13, 22, 29, 33, 36, 40], [17, 46], ["arsiv"], ["elif", "aras", "suna", "selim"],
            (2.2f, "tas"), (18.3f, "kapi"), (47, "tas")),
        ["ch03_s02"] = Plan(55, [7, 11, 15, 24, 31, 35, 39, 46], [20, 43], ["sinir_kapisi", "elcilik_odasi", "at_govde"],
            ["aras", "turgut", "savci", "sungur", "suna", "batur", "ahu", "togan"], (3, "nal"), (4, "nal"), (22, "tas")),
        ["ch03_s03"] = Plan(53, [4, 8, 12, 19, 23, 34, 34, 43, 47], [16, 29],
            ["arsiv", "koy"], ["aras", "elif", "kemal", "gokce"], (30, "tas")),
        ["ch03_s04"] = Plan(33, [8, 12, 16, 20, 24], [4, 15], ["arsiv", "carsi_gun", "gecit", "at_govde"],
            ["aras", "eren", "elif", "cicek", "savci"], (5.2f, "kapi")),
        ["ch03_s05"] = Plan(59, [4, 9, 13, 24, 28, 36, 45, 49, 53], [18, 21.5f, 30, 41],
            ["orhan_odasi", "akcay_ovasi", "yamac_alti", "at_govde"], ["aras", "narin", "aras_genc", "togan_genc", "orhan"],
            (19.8f, "nal"), (20.7f, "nal"), (30.5f, "nal")),
        ["ch03_s05_03"] = Plan(21, [4, 9, 14], [], ["arsiv"], ["aras", "kutalmis"], (1.5f, "kapi")),
        ["ch03_s06"] = Plan(20, [4, 8, 12], [], ["misafir_odasi"], ["aras", "selcen"]),
        ["ch03_s06_03"] = Plan(46, [], [19], ["misafir_odasi", "gece_bahcesi"], ["aras", "selcen", "ahu"], (19.2f, "kapi")),
        ["ch03_s06_06"] = Plan(20, [], [], ["gece_bahcesi"], ["aras", "ahu"]),
        ["ch03_s06_aciklik"] = Plan(18, [4, 11], [], ["misafir_odasi"], ["aras", "selcen"], (1.4f, "kapi")),
        ["ch03_s07"] = Plan(26, [6, 11, 16], [4, 9, 14, 20], ["divan"],
            new[] { "aras" }.Concat(DivanHeyeti).Concat(KilicHeyeti).Concat(BarisHeyeti).ToArray()),
        ["ch03_s07_05"] = Plan(8, [], [], ["divan"], ["aras"], (5.1f, "tas")),
        ["ch03_s07_rota_divan_kilic_ilk_gorusme"] = RotaGorusmesi("selim", "timur"),
        ["ch03_s07_rota_divan_baris_gorusme"] = RotaGorusmesi("selim", "suna"),
        ["ch03_s07_rota_kilic_baris_gorusme"] = RotaGorusmesi("timur", "suna"),
        ["ch03_s07_rota_divan_kilic_gorusme"] = RotaGorusmesi("selim", "timur"),
    };

    private static CekimPlani RotaGorusmesi(string sol, string sag) =>
        Plan(17, [4, 9], [], ["divan"], ["aras", sol, sag]);

    private bool UcuncuBolumDisMekan => _sahneId is "ch03_s02" or "ch03_s05" or "ch03_s06_03" or "ch03_s06_06";
    private bool _selcenYakin;
    private bool _ahuKarsilikli;
    private bool _erenHanda;
    private bool _hasat;
    private bool _susuz;

    private void BolumUcSozleriniKur(HikayeSahne etkin, HikayeSahne kaynak, Func<string, bool> olayGerceklesti)
    {
        // Satır numarası kaynak sahneye aittir. Koşullar sonucu çıkarılan satırlar çekimleri kaydırmaz.
        var kaynakSozler = SahneReplikleri(kaynak);
        var sozler = new List<HikayeSatir>();
        var zamanlar = new List<Replik>();
        _erenHanda = etkin.Id == "ch03_s04" && olayGerceklesti("c018_a");
        _hasat = etkin.Id == "ch03_s03" && olayGerceklesti("c010_a");
        _susuz = etkin.Id == "ch03_s03" && olayGerceklesti("c010_b");
        _selcenYakin = etkin.Id == "ch03_s06_03" && etkin.Satirlar.Contains(kaynak.Satirlar[0]);
        _ahuKarsilikli = etkin.Id == "ch03_s06_06" && etkin.Satirlar.Contains(kaynak.Satirlar[0]);

        void Ekle(HikayeSatir satir, float an)
        {
            zamanlar.Add(new Replik(an, an + 1.8f, sozler.Count));
            sozler.Add(satir);
        }

        void KarsilikliSozleriEkle(HikayeSatir satir, float an, float aralik)
        {
            // Eylem yönergeleri ile aynı kaynak satırına gömülen konuşmaları ayır.
            var parcalar = Regex.Split(satir.Metin, @"\s*\b(ARAS|SELCEN|AHU):\s*");
            if (satir.KonusanId != null && parcalar[0].Length > 0)
            {
                Ekle(satir with { Metin = parcalar[0].Trim() }, an);
                an += aralik;
            }
            for (int i = 1; i < parcalar.Length; i += 2)
            {
                string metin = parcalar[i + 1].Split(" — ", 2)[0].Trim();
                Ekle(satir with { KonusanId = parcalar[i].ToLowerInvariant(), Metin = metin }, an);
                an += aralik;
            }
        }

        if (etkin.Id == "ch03_s06_03")
        {
            if (_selcenYakin)
            {
                KarsilikliSozleriEkle(kaynak.Satirlar[0], 3, 3);
                KarsilikliSozleriEkle(kaynak.Satirlar[2], 10, 3);
            }
            foreach (int sira in new[] { 8, 10, 3, 4, 5, 6, 7 })
                if (etkin.Satirlar.Contains(kaynak.Satirlar[sira]))
                    Ekle(kaynak.Satirlar[sira], sira is 8 or 10 ? 6 : 22 + (sira - 3) * 4.5f);
        }
        else if (etkin.Id == "ch03_s06_06")
        {
            foreach (var satir in SahneReplikleri(etkin))
                KarsilikliSozleriEkle(satir, 4, 3.5f);
        }
        else
        {
            foreach (var replik in _bolumPlani.Sozler)
            {
                var satir = kaynakSozler[replik.Satir];
                if (!etkin.Satirlar.Contains(satir)) continue;
                string[] ayraclar = (etkin.Id, replik.Satir) switch
                {
                    ("ch03_s01", 0) => ["Tarih de aynı."],
                    ("ch03_s01", 3) => ["Orhan, bunun"],
                    ("ch03_s01", 7) => ["Baban bir emir", "İkisi birbirinden"],
                    ("ch03_s02", 3) => ["Şimdi senin"],
                    ("ch03_s02", 7) => ["Karasu devriyeleri", "Kimin ilk"],
                    ("ch03_s03", 0) => ["Vergiyi artırmak"],
                    ("ch03_s03", 4) => ["Ben bir defter"],
                    ("ch03_s05", 0) => ["Birini sevdi"],
                    ("ch03_s06_aciklik", 0) => ["Bunu senden"],
                    _ => []
                };
                var parcalar = AltyaziyiBol(satir.Metin, ayraclar);
                for (int i = 0; i < parcalar.Length; i++)
                    Ekle(satir with { Metin = parcalar[i] }, replik.Bas + i * 2.6f);
            }
        }
        _sozler = sozler.ToArray();
        _bolumPlani = _bolumPlani with { Sozler = zamanlar.ToArray() };
    }

    private void BolumUcunuCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "ch03_s01": IkiMuhur(kok, oran); break;
            case "ch03_s02": GecidinIkiYuzu(kok, oran); break;
            case "ch03_s03": ToprakDefteri(kok, oran); break;
            case "ch03_s04": EreninTanikligi(kok, oran); break;
            case "ch03_s05": IkiOgul(kok, oran); break;
            case "ch03_s05_03": KutalmisinZiyareti(); break;
            case "ch03_s06":
            case "ch03_s06_aciklik": SelceninOdasi(); break;
            case "ch03_s06_03":
                if (Zaman < 19) SelceninOdasi();
                else GeceBahcesi(false);
                break;
            case "ch03_s06_06": GeceBahcesi(true); break;
            case "ch03_s07":
            case "ch03_s07_05": UcDosya(kok, oran); break;
            default: IkiHeyet(); break;
        }
    }

    private void IkiMuhur(Vector2 kok, float oran)
    {
        if (Zaman >= 46)
            Kamera(kok, oran, new Vector2(240, 408), 1.18f);
        Dekor("arsiv");
        var ortak = new Vector2(191, 443);
        var elif = Oyuncu("elif", 126, 495, 173, sag: new(ortak, Jest(1, 3, 4.5f, 6.5f), Vector2.Right),
            sol: new(new Vector2(145, 452), Jest(39, 42, 47, 48.6f), Vector2.Right, .2f));
        var aras = Oyuncu("aras", 246, 498, 188, sol: new(ortak, Jest(2.6f, 4.35f, 5.3f, 7.2f), Vector2.Left),
            sag: SelamJesti(246, 498, 188, Jest(28.5f, 29.7f, 31, 32.6f) + Jest(35.6f, 36.8f, 38, 39), 1));
        if (Zaman >= 17)
        {
            Oyuncu("suna", 438, 465, 131,
                sol: new(new Vector2(400, 417), Jest(17, 18.5f, 20, 21.8f), Vector2.Left, .28f));
            float selim = 480 - 103 * Akis(17, 21.3f);
            Oyuncu("selim", selim, 491, 182, sol: new(new Vector2(321, 448),
                Jest(21.6f, 23.1f, 26, 28) + Jest(39.4f, 41.2f, 44, 45.5f), Vector2.Left, .34f));
        }
        Masa(new Rect2(62, 473, 347, 56));
        Vector2 sol = AvuctanAvuca(elif.Sag, aras.Sol, 4.4f).Lerp(new Vector2(151, 459), Akis(5.35f, 7.2f)) - new Vector2(16, 10);
        Vector2 sag = new(270 + 23 * (1 - Akis(1.5f, 4)), 446);
        // Aynı mühürü taşıyan iki buyruk: katlanmış resmî suretler.
        EsyaAlanda("suret", new Rect2(sol, new Vector2(94, 44)), EsyaTonu);
        EsyaAlanda("suret", new Rect2(sag, new Vector2(96, 46)), EsyaTonu);
        Balmumu(sol + new Vector2(72, 30), new Color("9e4a43"));
        Balmumu(sag + new Vector2(73, 30), new Color("9e4a43"));
        if (Zaman < 7.2f)
        {
            EliCiz(elif.Govde, elif.Sag);
            if (Zaman > 2.6f) EliCiz(aras.Govde, aras.Sol);
        }
        if (Zaman >= 37)
        {
            Defter(new Vector2(151, 442), 58, 39);
            if (Zaman >= 42) EliCiz(elif.Govde, elif.Sol);
        }
        Kandil(new Vector2(91, 479));
    }

    private void GecidinIkiYuzu(Vector2 kok, float oran)
    {
        if (Zaman < 20)
        {
            Kamera(kok, oran, new Vector2(222 + 37 * Akis(1, 18), 375), 1.105f);
            Dekor("sinir_kapisi");
            Kuslar();
            // Sungur kapı kulesinin üstünde, mazgalların önünde nöbettedir.
            Oyuncu("sungur", 302, 301, 76,
                sag: new(new Vector2(323, 272), Jest(14, 15.3f, 17.2f, 19.3f), Vector2.Right, .18f));
            Atli("savci", 39 + 86 * Akis(0, 10), 449, .55f, .45f * (1 - Akis(8, 11)), new Color("cbbca5"));
            Oyuncu("turgut", 109, 498, 153,
                sag: new(new Vector2(164, 433), Jest(6.2f, 7.5f, 9.2f, 10.8f), Vector2.Right, .18f));
            Oyuncu("aras", 241, 505, 172, sol: SelamJesti(241, 505, 172, Jest(10.1f, 11.7f, 13, 14.9f), -1));
            for (int i = 0; i < 3; i++)
            {
                float y = 415 + Mathf.PosMod(OrtamZamani * 13 + i * 6, 12);
                DrawLine(new Vector2(372, y), new Vector2(370, y + 3), new Color("a9d0c3", .7f), 1.5f, true);
            }
            // Kervanla gelen çocukların testileri çeşmenin iki yanında dolmayı bekler.
            Testi(new Vector2(325, 460), 19);
            Testi(new Vector2(419, 462), 21);
            return;
        }
        if (Zaman >= 43) Kamera(kok, oran, new Vector2(271, 381), 1.14f);
        Dekor("elcilik_odasi");
        Oyuncu("suna", 63, 476, 135, sag: SelamJesti(63, 476, 135, Jest(20, 21.2f, 22.6f, 24), 1));
        var ortak = new Vector2(229, 444);
        var aras = Oyuncu("aras", 158, 493, 190, sag: new(ortak, Jest(23, 25, 26.6f, 29), Vector2.Right),
            sol: SelamJesti(158, 493, 190, Jest(30, 31, 32.6f, 34), -1));
        var batur = Oyuncu("batur", 300, 493, 192, sol: new(ortak, Jest(21, 24.7f, 25.2f, 27), Vector2.Left),
            sag: SelamJesti(300, 493, 192, Jest(34, 35.8f, 36.8f, 38.9f), 1));
        Oyuncu("ahu", 413, 479, 158, sol: new(new Vector2(366, 431),
            Jest(38.7f, 39.6f, 41.5f, 42.8f), Vector2.Left, .2f));
        if (Zaman >= 43)
            Oyuncu("togan", 215, 453, 148, sag: new(new Vector2(254, 394),
                Jest(43.5f, 45.6f, 48, 51), Vector2.Up, .22f));
        Masa(new Rect2(57, 475, 364, 58));
        Vector2 belge = AvuctanAvuca(batur.Sol, aras.Sag, 25.05f).Lerp(new Vector2(211, 461), Akis(27, 29)) - new Vector2(28, 10);
        // Orhan'ın mührünü taşıyan suret.
        EsyaAlanda("suret", new Rect2(belge, new Vector2(85, 42)), EsyaTonu);
        Balmumu(belge + new Vector2(64, 28), new Color("9e4a43"));
        if (Zaman < 29)
        {
            if (Zaman < 27) EliCiz(batur.Govde, batur.Sol);
            if (Zaman > 23) EliCiz(aras.Govde, aras.Sag);
        }
        if (Zaman >= 43)
        {
            Defter(new Vector2(124, 468), 70, 25);
            Defter(new Vector2(302, 464), 58, 28);
        }
        Kandil(new Vector2(370, 479));
    }

    private void ToprakDefteri(Vector2 kok, float oran)
    {
        if (Zaman is >= 29 and < 40 && (_hasat || _susuz))
        {
            KoyMeydani();
            Yapraklar();
            var gokce = Oyuncu("gokce", 261, 480, 193,
                sag: new(new Vector2(304, 416), _hasat ? .92f : Jest(32, 34.5f, 36, 39),
                    _hasat ? Vector2.Up : Vector2.Right, _hasat ? .93f : .16f));
            if (_hasat)
            {
                // Su yolu gelince kaldırılan ilk hasadın demeti.
                Basaklar(gokce.Sag.Avuc);
                EliCiz(gokce.Govde, gokce.Sag);
            }
            return;
        }
        if (Zaman is >= 16 and < 29) Kamera(kok, oran, new Vector2(243, 400), 1.15f);
        Dekor("arsiv");
        var yaz = new Vector2(150 + 13 * Akis(43, 48), 449);
        var elif = Oyuncu("elif", 112, 491, 178, sag: new(yaz, Jest(7.7f, 9, 10, 12) + Jest(42.6f, 44.7f, 49, 51), Vector2.Down));
        Oyuncu("aras", 244, 488, 186,
            sol: new(new Vector2(202, 451), Jest(17.3f, 19.2f, 21.5f, 23) + Jest(42.3f, 43.4f, 45, 47), Vector2.Left, .21f));
        float kemal = 402 - 30 * Akis(0, 4);
        Oyuncu("kemal", kemal, 493, 182, sol: new(new Vector2(314, 437),
            Jest(2.8f, 4.7f, 6.3f, 8) + Jest(22, 24, 26.4f, 28.5f), Vector2.Left, .26f));
        Masa(new Rect2(67, 472, 341, 60));
        // Eski toprak defteri: bazı aile adları kazınmıştır.
        EsyaAlanda("toprak_defteri", new Rect2(175, 442, 110, 62), EsyaTonu);
        if (Zaman >= 29)
        {
            // Gökçe'nin köyünden su yolu dilekçesi: yardım verildiyse yanında ilk hasat demeti, verilmediyse altında
            // çaprazla işaretlenmiş boş tarla.
            EsyaAlanda(_susuz ? "dilekce_bos_tarla" : "dilekce", new Rect2(303, 456, 56, 42), EsyaTonu);
            if (_hasat) Esya("basak_demeti", new Vector2(364, 486), 20, EsyaTonu, Mathf.Pi / 2 - .12f, new Vector2(364, 486));
        }
        if (Zaman is > 44 and < 51) Yazarken(elif, elif.Sag, new Color("725641"));
        Kandil(new Vector2(112, 477));
    }

    private void EreninTanikligi(Vector2 kok, float oran)
    {
        if (Zaman < 4)
        {
            Dekor(_erenHanda ? "carsi_gun" : "gecit");
            Yapraklar();
            float yuruyus = Akis(.4f, 3.7f);
            float eren = 186 + 49 * yuruyus;
            var tanik = Oyuncu("eren", eren, 485, 157,
                sag: _erenHanda ? new(new Vector2(eren + 37, 419), .86f, Vector2.Right) : null);
            if (_erenHanda)
            {
                Kisi("cicek", 327, 482, 155);
                TutulanBelge(tanik, tanik.Sag, new Vector2(30, 20));
            }
            else Atli("savci", 268 + 62 * yuruyus, 479, .54f, .65f, new Color("cbbca5"));
            return;
        }
        if (Zaman >= 15) Kamera(kok, oran, new Vector2(242, 385), 1.19f);
        Dekor("arsiv");
        var elif = Oyuncu("elif", 106, 490, 150,
            sag: new(new Vector2(149, 457), Jest(5, 6.5f, 10, 11.6f), Vector2.Right, .4f));
        Oyuncu("aras", 312, 492, 187, sol: new(new Vector2(261, 454), Jest(11.8f, 13.3f, 14.5f, 16), Vector2.Left, .2f),
            sag: SelamJesti(312, 492, 187, Jest(19.6f, 20.6f, 22, 24), 1));
        float erenX = 36 + 152 * Akis(4.3f, 7.7f);
        float diz = Jest(6.4f, 8.5f, 21, 26);
        float zemin = 487 + 12 * diz;
        Oyuncu("eren", erenX, zemin, 175 - 15 * diz,
            sol: new(new Vector2(erenX - 22, zemin - 23), diz, Vector2.Down, .14f),
            sag: new(new Vector2(erenX + 25, zemin - 25), diz, Vector2.Down, .15f));
        Masa(new Rect2(139, 474, 221, 57));
        // Toprak defterinde Eren'in babasının adı; Elif adın altını kırmızı mürekkeple çizer.
        EsyaAlanda("toprak_defteri", new Rect2(198, 446, 98, 56), EsyaTonu);
        DrawLine(new Vector2(206, 476), new Vector2(226, 476), new Color("a8402e"), 1.6f, true);
        if (Zaman is >= 6.5f and < 10) Yazarken(elif, elif.Sag, new Color("766046"));
        Kandil(new Vector2(332, 478));
    }

    private void IkiOgul(Vector2 kok, float oran)
    {
        if (Zaman is >= 18 and < 41)
        {
            if (Zaman < 21.5f)
            {
                Dekor("akcay_ovasi");
                Atli("aras_genc", 53 + 74 * Akis(19, 25), 470 + 12 * Akis(21, 24), .66f, .61f * (1 - Akis(22, 25)), new Color("d0bca8"));
                Atli("togan_genc", 183 + 46 * Akis(18, 24), 486, .65f, .52f * (1 - Akis(22, 25)), new Color("d0bca8"));
            }
            else if (Zaman < 30) YamactanCekis(kok, oran);
            else
            {
                Dekor("akcay_ovasi");
                float babaX = 449 - 196 * Akis(30, 33.8f) - 58 * Akis(36.9f, 39.2f);
                var gencAras = Oyuncu("aras_genc", 135, 507, 169, sag: SelamJesti(135, 507, 169, Jest(37, 38, 39, 40.8f), 1));
                var gencTogan = Oyuncu("togan_genc", 326, 508, 157,
                    sol: new(new Vector2(285, 448), Jest(31.7f, 33.9f, 39.1f, 40.8f), Vector2.Up),
                    sag: new(new Vector2(291, 452), Jest(37.3f, 38.8f, 40.2f, 41), Vector2.Left));
                Oyuncu("orhan", babaX, 487, 179,
                    sag: new(gencTogan.Sol.Bilek, Jest(32.7f, 34.3f, 36.1f, 37), Vector2.Right),
                    sol: new(OmuzKonumu(gencAras.Govde, 1) + new Vector2(2, 4),
                        Jest(37, 38.7f, 39.4f, 40.7f), Vector2.Left));
                if (Zaman >= 37.6f)
                {
                    DrawLine(gencTogan.Sol.Bilek + new Vector2(-4, 2), gencTogan.Sol.Bilek + new Vector2(6, 6),
                        new Color("c6af92"), 5, true);
                    EliCiz(gencTogan.Govde, gencTogan.Sol);
                }
            }
            Yapraklar();
            return;
        }
        Dekor("orhan_odasi");
        float kaldir = Zaman < 18 ? Akis(.6f, 3.8f) * (1 - Akis(14.6f, 17.8f)) : Jest(41, 42.6f, 43, 45);
        var narin = Oyuncu("narin", 149, 507, 182, sag: new(new Vector2(208, 443), kaldir, Vector2.Right, .92f));
        Oyuncu("aras", 317, 507, 203, sol: new(new Vector2(253, 447),
            Jest(8.7f, 9.8f, 12, 13.8f) + Jest(48.2f, 49.5f, 51.7f, 53), Vector2.Left, .18f));
        Masa(new Rect2(116, 492, 249, 48));
        Kandil(new Vector2(135, 495));
        // Togan'ın çocukluk kılıcı masadaki eski askıda durur; Narin kabzasından tutup kaldırır.
        EsyaAlanda("kilic_askisi", new Rect2(162, 476, 84, 22), EsyaTonu);
        Vector2 kabza = new Vector2(179, 486).Lerp(narin.Sag.Avuc - new Vector2(6, 1), Mathf.Min(1, kaldir * 2.7f));
        EsyaAlanda("cocuk_kilici", new Rect2(kabza - new Vector2(13, 8), new Vector2(80, 16)), EsyaTonu,
            -.15f * kaldir, kabza);
        if (kaldir > .3f) EliCiz(narin.Govde, narin.Sag);
    }

    private void YamactanCekis(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 395), 1.11f);
        // Patikanın ön kenarı ve altındaki kaygan taş yüzü dekorun içindedir; Aras kenardan aşağı kayar.
        Dekor("yamac_alti");

        var (aras, togan, tut) = YamactakiPozlar();
        OyuncuyuCiz(aras, sagOnde: tut > .04f);
        OyuncuyuCiz(togan, solOnde: tut > .04f);
        if (tut > .95f)
        {
            DrawLine(togan.Sol.Avuc - new Vector2(0, 1), togan.Sol.Avuc + new Vector2(3, -2),
                new Color("c1a589"), 1.5f, true);
        }
    }

    private (SahneOyuncusu Aras, SahneOyuncusu Togan, float Tutus) YamactakiPozlar()
    {
        float kayma = Akis(21.5f, 22.6f);
        float cekis = Akis(23.4f, 25.7f);
        float tut = Jest(21.7f, 23.4f, 25.45f, 26.85f);
        var temas = new Vector2(229 + 12 * cekis, 454 - 13 * cekis);
        var aras = OyuncuPozu("aras_genc", 170 - 12 * kayma + 17 * cekis, 503 + 47 * kayma - 50 * cekis,
            199, new("c1aa97"), sag: new(temas, tut, new Vector2(.94f, -.34f), .84f),
            egim: .24f * kayma * (1 - cekis));
        var togan = OyuncuPozu("togan_genc", 291 - 15 * kayma + 14 * cekis, 498, 187,
            new("c2b3a2"), sol: new(aras.Sag.Bilek, tut, new Vector2(-.95f, .31f), .91f),
            egim: -.095f * tut);
        return (aras, togan, tut);
    }

    internal float YamacTutusAraligi()
    {
        var (aras, togan, _) = YamactakiPozlar();
        return togan.Sol.Avuc.DistanceTo(aras.Sag.Bilek);
    }

    private void KutalmisinZiyareti()
    {
        Dekor("arsiv");
        Oyuncu("aras", 163, 488, 183, sag: new(new Vector2(221, 445), Jest(2, 3.3f, 6, 8), Vector2.Right, .23f));
        float x = 483 - 163 * Akis(.2f, 3.5f);
        Oyuncu("kutalmis", x, 488, 182, sol: new(new Vector2(270, 435),
            Jest(3.4f, 4.7f, 6.4f, 8.3f) + Jest(13.7f, 15.3f, 17, 18.5f), Vector2.Left, .28f));
        Masa(new Rect2(81, 482, 325, 55));
        Defter(new Vector2(154, 455), 98, 47);
        Kandil(new Vector2(369, 486));
    }

    private void SelceninOdasi()
    {
        Dekor("misafir_odasi");
        bool aciklik = _sahneId == "ch03_s06_aciklik";
        float aras = aciklik ? 113 + 44 * Akis(0, 3.5f) : 165;
        bool yakin = _sahneId == "ch03_s06_03" && _selcenYakin;
        bool besik = _sahneId == "ch03_s06";
        float selcen = yakin ? 325 - 57 * Akis(0, 4.2f) : 325;
        var han = Oyuncu("aras", aras, 485, 183, sag: new(new Vector2(yakin ? 225 : 216, yakin ? 436 : 450),
            yakin ? Jest(2, 3.1f, 5.4f, 6.9f) + Jest(8.3f, 10.2f, 12.6f, 15) :
                Jest(aciklik ? 3.5f : 7.8f, aciklik ? 4.7f : 9f, aciklik ? 5.9f : 10.6f, aciklik ? 7.4f : 11.9f),
            Vector2.Right, yakin ? .73f : .18f));
        var selcenOyuncu = Oyuncu("selcen", selcen, 484, 181,
            sol: new(yakin && Zaman < 7 ? OmuzKonumu(han.Govde, 1) + new Vector2(-3, 4) : new Vector2(besik ? 252 : 273, 449),
                yakin && Zaman < 7 ? Jest(1.4f, 2.9f, 4.2f, 6.9f) :
                aciklik ? Jest(10.45f, 11.8f, 14.2f, 16.5f) : Jest(3.3f, 4.7f, 6.4f, 7.7f) + Jest(10, 12, 14, 16),
                Vector2.Left, .28f));
        Masa(new Rect2(100, 480, 284, 57));
        Kandil(new Vector2(114, 484));
        // Demirhan'dan gelen aile mektubu.
        EsyaAlanda("mektup_acik", new Rect2(256, 456, 76, 43), EsyaTonu);
        if (besik)
        {
            // Selcen'in sipariş için çizdiği çocuk yatağı.
            EsyaAlanda("besik_eskizi", new Rect2(195, 457, 60, 40), EsyaTonu);
            if (Zaman is > 4.4f and < 6.8f) EliCiz(selcenOyuncu.Govde, selcenOyuncu.Sol);
        }
        if (yakin && Zaman is > 2.9f and < 6.5f)
            Kolye(han.Sag.Avuc + new Vector2(0, -3), .51f);
        if (yakin && Zaman >= 8)
        {
            // İçinde Selcen'in verdiği kurutulmuş çiçeğin saklandığı deri kap.
            Vector2 kutu = (han.Sag.Avuc + new Vector2(-12, -9)).Lerp(new Vector2(207, 457), Akis(13, 15));
            EsyaAlanda("deri_kap", new Rect2(kutu + new Vector2(-2, -4), new Vector2(40, 22)), EsyaTonu);
            if (Zaman < 14.2f) EliCiz(han.Govde, han.Sag);
        }
    }

    private void GeceBahcesi(bool ayrilik)
    {
        Dekor("gece_bahcesi");
        float yaklasma = ayrilik ? 1 : Akis(19, 22);
        float uzaklasma = ayrilik ? Akis(_ahuKarsilikli ? 13 : 10, 18) : 0;
        float temas = ayrilik && _ahuKarsilikli ? Jest(10, 11.9f, 13, 15) : 0;
        float arasX = 69 + 103 * yaklasma - 31 * uzaklasma, ahuX = 293 + 137 * uzaklasma;
        var bulusma = new Vector2(233, 430);
        var aras = Oyuncu("aras", arasX, 482, 183, sag: ayrilik
            ? new(bulusma, temas, Vector2.Right, .83f)
            : new(new Vector2(arasX + 54, 419), Jest(25.6f, 27.4f, 29, 30.8f), Vector2.Right, .18f),
            ton: SogukGece);
        var ahu = Oyuncu("ahu", ahuX, 479 - 20 * uzaklasma, 174 - 21 * uzaklasma, sol: ayrilik
            ? new(bulusma + new Vector2(1, -2), temas, Vector2.Left, .82f)
            : new(new Vector2(ahuX - 37, 417), Jest(19, 21.7f, 24, 27), Vector2.Up),
            ton: SogukGece);
        if (!ayrilik)
        {
            float kat = Akis(20, 22);
            TutulanBelge(ahu, ahu.Sol, new Vector2(Mathf.Lerp(25, 13, kat), 15));
        }
        if (temas > .92f) EliCiz(aras.Govde, aras.Sag);
        for (int i = 0; i < 11; i++)
        {
            Vector2 p = new(115 + (i * 41) % 340 + Mathf.Sin(OrtamZamani + i) * 9, 379 + (i * 23) % 106);
            DrawCircle(p, 1.3f, new Color("c9d4a3", .26f + .16f * Mathf.Sin(OrtamZamani * 2 + i)));
        }
    }

    private void UcDosya(Vector2 kok, float oran)
    {
        bool kapanis = _sahneId == "ch03_s07_05";
        string[][] heyetler = [DivanHeyeti, KilicHeyeti, BarisHeyeti];
        int odak = Zaman < 4 || Zaman >= 20 ? -1 : Zaman < 9 ? 0 : Zaman < 14 ? 1 : 2;
        if (!kapanis && odak >= 0)
            Kamera(kok, oran, new Vector2(142 + odak * 98, 375), 1.31f);
        Dekor("divan");
        if (!kapanis)
            for (int i = 0; i < 3; i++)
            {
                string[] heyet = heyetler[i];
                float x = 101 + i * 138;
                Kisi(heyet[2], x - 44, 443, 103);
                Kisi(heyet[1], x + 43, 446, 111);
                float an = 6 + i * 5;
                int taraf = i == 2 ? -1 : 1;
                var jest = new KolIstegi(new Vector2(x + taraf * 34, 443), Jest(an - .5f, an + .8f, an + 1.6f, an + 2.6f),
                    new Vector2(taraf, -.38f).Normalized(), .22f);
                Oyuncu(heyet[0], x, 488, 155, taraf < 0 ? jest : null, taraf > 0 ? jest : null);
            }
        var aras = Oyuncu("aras", 242, kapanis ? 491 : 398, kapanis ? 191 : 131,
            sag: kapanis ? new(new Vector2(279, 461), Jest(1.2f, 4.8f, 5.12f, 6.8f), Vector2.Down, .92f) : null);
        Masa(new Rect2(40, 482, 400, 60));
        for (int i = 0; i < 3; i++)
            RotaDosyasi(new Vector2(85 + i * 120, 461), heyetler[i][0]);
        if (kapanis)
        {
            Vector2 muhur = Zaman < 5.12f ? aras.Sag.Avuc + new Vector2(0, 4) : new(279, 465);
            Balmumu(muhur, new Color("9e4a43"));
            if (Zaman < 5.12f) EliCiz(aras.Govde, aras.Sag);
        }
        Kandil(new Vector2(54, 495));
        Kandil(new Vector2(426, 495));
    }

    private void IkiHeyet()
    {
        Dekor("divan");
        string sol = _bolumPlani.Kisiler[1];
        string sag = _bolumPlani.Kisiler[2];
        Oyuncu("aras", 244, 421, 146, sag: SelamJesti(244, 421, 146, Jest(11.7f, 13, 14.4f, 16), 1));
        Oyuncu(sol, 128, 489, 182, sag: new(new Vector2(171, 439), Jest(3.1f, 4.75f, 6.2f, 7.7f), Vector2.Right, .2f));
        Oyuncu(sag, 353, 489, 182, sol: new(new Vector2(303, 435), Jest(8.4f, 9.8f, 11.6f, 13.4f), Vector2.Left, .2f));
        Masa(new Rect2(58, 480, 362, 54));
        RotaDosyasi(new Vector2(104, 460), sol);
        RotaDosyasi(new Vector2(289, 460), sag);
        Kandil(new Vector2(240, 483));
    }

    private void RotaDosyasi(Vector2 yer, string temsilci)
    {
        Color renk = temsilci switch
        {
            "selim" => new Color("596478"),
            "timur" => AkcayOrtusu,
            _ => KarasuOrtusu
        };
        // Kâğıt destesinin üstünde heyetin rengindeki dosya kapağı ve kordonu mühürleyen balmumu.
        Defter(yer, 64, 35);
        EsyaAlanda("dosya_kapagi", new Rect2(yer + new Vector2(9, 3), new Vector2(44, 28)), EsyaTonu * renk.Lightened(.18f));
        Balmumu(yer + new Vector2(46, 25), renk.Darkened(.1f));
    }

    /// <summary>Elde tutulan başak demeti: tutulan yer demetin dibinin biraz üstündedir.</summary>
    private void Basaklar(Vector2 avuc) =>
        Esya("basak_demeti", avuc + new Vector2(0, 11), 26, EsyaTonu, .12f + Mathf.Sin(OrtamZamani * 1.9f) * .03f, avuc);

    /// <summary>Balmumu mühür: açık renkli <c>muhur</c> çizimi verilen renge boyanır.</summary>
    private void Balmumu(Vector2 yer, Color renk) =>
        EsyaAlanda("muhur", new Rect2(yer - new Vector2(8, 8), new Vector2(16, 16)), EsyaTonu * renk.Lightened(.12f));

    /// <summary>Çeşme başında dolmayı bekleyen toprak testi; tabanı <paramref name="taban"/>'dadır.</summary>
    private void Testi(Vector2 taban, float en)
    {
        ZeminGolgesi(taban + new Vector2(0, -1), en * 1.5f, en * .32f, .9f);
        Esya("testi", taban, en, EsyaTonu);
    }
}
