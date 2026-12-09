using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Dictionary<string, CekimPlani> BolumBesPlanlari = new()
    {
        ["ch05_s01"] = Plan(65, [], [13, 41], ["arsiv", "saray_bahcesi"], ["elif", "aras", "ahu"],
            (4f, "tas"), (13.9f, "tas")),
        ["ch05_s02"] = Plan(13, [], [], ["oda"], ["aras", "selcen"], (3f, "kapi"), (8f, "tas")),
        ["ch05_s02_03"] = Plan(36, [], [25], ["oda"], ["aras", "selcen"], (26f, "metal")),
        ["ch05_s03"] = Plan(72, [], [18, 24], ["arsiv", "divan", "orhan_odasi"],
            ["elif", "idris", "aras", "selim", "aras_cocuk"], (5f, "tas"), (13.4f, "kapi"), (21f, "tas")),
        ["ch05_s03_04"] = Plan(15, [], [], ["oda"], ["elif", "aras"], (4f, "tas")),
        ["ch05_s04"] = Plan(91, [], [28, 42, 75], ["misafir_odasi"], ["selcen", "kutalmis", "aras"],
            (28f, "metal"), (42.8f, "kapi"), (72f, "tas")),
        ["ch05_s05"] = Plan(46, [], [25], ["ust_avlu_bes"], ["aras", "togan", "narin"], (2.8f, "nal"), (3.3f, "nal")),
        ["ch05_s06"] = Plan(45, [], [30], ["divan", "kriz_avlusu_bes"], ["aras", "togan", "timur", "elif", "idris", "kutalmis"],
            (5f, "tas"), (30.8f, "kapi")),
        ["ch05_s07"] = Plan(46, [], [10, 19, 38], ["arsiv", "kriz_avlusu_bes", "koridor"],
            ["elif", "aras", "umay", "idris", "sungur", "timur"]),
        ["ch05_s08"] = Plan(24, [], [13], ["oda", "koridor"], ["selcen", "ahu", "narin", "suna"], (14.8f, "tas")),
        ["ch05_s08_guvenlik"] = Plan(18, [], [8], ["kriz_avlusu_bes", "divan"], ["cemal", "sungur", "alper", "aras"]),
        ["ch05_s09"] = Plan(34, [], [11, 25], ["oda", "koridor", "safak_odasi_bes", "kriz_avlusu_bes"],
            ["aras", "cemal", "orhan"], (8.1f, "vurus"), (8.52f, "vurus")),
        ["ch05_s09_03"] = Plan(19, [], [7], ["safak_odasi_bes"], ["aras"], (4.7f, "metal"))
    };

    private static readonly Dictionary<string, string> BesKonusanKimlikleri = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ARAS"] = "aras", ["AHU"] = "ahu", ["SELCEN"] = "selcen", ["SELİM"] = "selim",
        ["KUTALMIŞ"] = "kutalmis", ["ELİF"] = "elif", ["TİMUR"] = "timur"
    };

    private static readonly Regex BesKonusanIsareti = new(
        @"(?<!\p{L})(ARAS|AHU|SELCEN|SELİM|KUTALMIŞ|ELİF|TİMUR):\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private HashSet<int> _besEtkinSatirlar;
    private Func<string, bool> _besOlayi;
    private bool BesDisMekan => _sahneId is "ch05_s01" or "ch05_s05" or "ch05_s06" or "ch05_s07" or
        "ch05_s08_guvenlik" or "ch05_s09" or "ch05_s09_03";

    private void BolumBesSozleriniKur(HikayeSahne etkin, HikayeSahne kaynak, Func<string, bool> oldu)
    {
        _besOlayi = oldu;
        _besEtkinSatirlar = Enumerable.Range(0, kaynak.Satirlar.Length)
            .Where(i => etkin.Satirlar.Contains(kaynak.Satirlar[i])).ToHashSet();
        var sozler = new List<HikayeSatir>();
        var isaretler = new List<Replik>();
        float an = 0;

        void Ekle(HikayeSatir satir, string kimlik, string metin)
        {
            foreach (string parca in AltyaziParcalari(metin.Trim()))
            {
                isaretler.Add(new(an, an + 1.75f, sozler.Count));
                sozler.Add(satir with { KonusanId = kimlik, Metin = parca });
                an += 2.5f;
            }
        }

        void Sozler(float bas, int ilk, int son)
        {
            an = Mathf.Max(an, bas);
            for (int i = ilk; i <= son; i++)
            {
                if (!_besEtkinSatirlar.Contains(i)) continue;
                var satir = kaynak.Satirlar[i];
                string metin = etkin.Id == "ch05_s01" && i == 19
                    ? satir.Metin.Split(" Aras, dostluğunu", 2)[0] : satir.Metin;
                var isaret = BesKonusanIsareti.Matches(metin);
                if (satir.KonusanId is { } kimlik)
                    Ekle(satir, kimlik, isaret.Count == 0 ? metin : metin[..isaret[0].Index]);
                for (int k = 0; k < isaret.Count; k++)
                {
                    int sozBasi = isaret[k].Index + isaret[k].Length;
                    int sozSonu = k + 1 < isaret.Count ? isaret[k + 1].Index : metin.Length;
                    string konusan = BesKonusanKimlikleri[isaret[k].Groups[1].Value];
                    Ekle(satir, konusan, metin[sozBasi..sozSonu]);
                }
            }
        }

        switch (etkin.Id)
        {
            case "ch05_s01": Sozler(5, 1, 2); Sozler(17, 4, 13); Sozler(43, 15, 19); break;
            case "ch05_s02_03": Sozler(4, 0, 3); break;
            case "ch05_s03": Sozler(5, 1, 2); Sozler(27, 4, 12); Sozler(48, 14, 17); break;
            case "ch05_s03_04": Sozler(5, 1, 1); break;
            case "ch05_s04": Sozler(4, 1, 5); Sozler(31, 7, 8); Sozler(46, 10, 16); Sozler(77, 17, 19); break;
            case "ch05_s05": Sozler(5, 1, 5); Sozler(28, 7, 9); break;
            case "ch05_s06": Sozler(6, 1, 3); Sozler(15, 5, 5); Sozler(20, 6, 9); break;
            case "ch05_s07":
                Sozler(5, 1, 1);
                Sozler(22, 4, 6);
                Sozler(22, 8, 8);
                Sozler(22, 10, 12);
                break;
            case "ch05_s08": Sozler(4, 1, 3); break;
            case "ch05_s08_guvenlik": Sozler(4, 0, 1); break;
            case "ch05_s09": Sozler(12, 3, 4); Sozler(19, 6, 7); break;
        }
        _sozler = sozler.ToArray();
        float[] kesimler = etkin.Id switch
        {
            "ch05_s06" when oldu("darbe_onlendi") => [30, 37],
            "ch05_s07" when oldu("elif_guvende") => [17, 32],
            "ch05_s07" when !oldu("elif_olum") => [10, 19],
            "ch05_s08" when _besEtkinSatirlar.Contains(4) => [],
            "ch05_s08" when _besEtkinSatirlar.Contains(7) => [13, 17.5f],
            _ => _bolumPlani.Kesimler
        };
        _bolumPlani = _bolumPlani with { Sozler = isaretler.ToArray(), Kesimler = kesimler };
    }

    private void BolumBesiniCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "ch05_s01": MuhurVeTas(kok, oran); break;
            case "ch05_s02":
            case "ch05_s02_03": EvdekiYabanci(kok, oran); break;
            case "ch05_s03":
            case "ch05_s03_04": VezirinEli(kok, oran); break;
            case "ch05_s04": BabaninPlani(kok, oran); break;
            case "ch05_s05": KardesinYuku(kok, oran); break;
            case "ch05_s06": TahtinTeklifi(kok, oran); break;
            case "ch05_s07": KayitlarinGecesi(kok, oran); break;
            case "ch05_s08": EviAyaktaTutmak(); break;
            case "ch05_s08_guvenlik": GuvenlikGecidi(); break;
            case "ch05_s09":
            case "ch05_s09_03": GeceninSonu(kok, oran); break;
        }
    }

    private void MuhurVeTas(Vector2 kok, float oran)
    {
        if (Zaman < 13)
        {
            Kamera(kok, oran, new Vector2(237, 376), 1 + .12f * Akis(4, 10));
            Dekor("arsiv");
            float aktar = Akis(4, 8.5f);
            var temas = new Vector2(231, 448);
            var elif = Oyuncu("elif", 171, 485, 202, sag: new(temas, Jest(1.8f, 4, 6, 8.3f), Vector2.Right));
            var aras = Oyuncu("aras", 291, 486, 201, sol: new(temas, Jest(4, 6, 9, 12), Vector2.Left));
            Masa(new Rect2(66, 467, 350, 59));
            var rapor = new Vector2(176, 437).Lerp(new Vector2(227, 437), aktar);
            Defter(rapor, 96, 41);
            Balmumu(rapor + new Vector2(63, 27), new Color("825469"));
            if (Zaman is >= 3 and < 8.3f) EliCiz(elif.Govde, elif.Sag);
            if (Zaman is >= 5 and < 11) EliCiz(aras.Govde, aras.Sol);
            return;
        }

        if (Zaman >= 41) Kamera(kok, oran, new Vector2(239, 375), 1.12f);
        Dekor("saray_bahcesi");
        Kuslar();
        // Duvarın (dibi 448) önündeki taş bank; ayakları 469'da çimene basar, gölgesi çiziminin içindedir.
        EsyaAlanda("tas_bank", new Rect2(266, 409, 140, 66), EsyaTonu);
        float ahuX = 325 + (_besEtkinSatirlar.Contains(14) ? 49 * Akis(33, 40) : 0);
        float arasX = 68 + 82 * Akis(13, 19);
        var elde = new Vector2(arasX + 48, 429 + 16 * Akis(17, 20));
        var arasBahce = Oyuncu("aras", arasX, 480, 197, sag: new(elde, 1 - Akis(20, 22), Vector2.Right));
        bool acikladi = _besOlayi("ahu_erken");
        float isaret = acikladi ? Jest(19, 21, 23, 25) : 0;
        var ahu = Oyuncu("ahu", ahuX, 466, 187,
            sol: new(new Vector2(276 + 12 * Akis(21, 23), 439), isaret, Vector2.Down, .13f),
            sag: SonJest(ahuX, 466, 187, 1, Jest(42, 45, 48, 51) * .65f));
        Masa(new Rect2(94, 467, 256, 48));
        if (Zaman < 20) TutulanBelge(arasBahce, arasBahce.Sag, new Vector2(83, 37), new Color("825469"));
        else
        {
            Defter(new Vector2(171, 441), 96, 42);
            Balmumu(new Vector2(233, 462), new Color("825469"));
        }
        if (acikladi)
        {
            Defter(new Vector2(259, 439), 66, 31);
            if (isaret > .28f) EliCiz(ahu.Govde, ahu.Sol);
        }
    }

    private void EvdekiYabanci(Vector2 kok, float oran)
    {
        bool sonra = _sahneId == "ch05_s02_03";
        if (sonra && Zaman >= 25) Kamera(kok, oran, new Vector2(237, 390), 1.27f);
        Dekor("oda");
        float arasX = sonra ? 154 : 60 + 94 * Akis(2, 8);
        Oyuncu("aras", arasX, 483, 184, sag: SonJest(arasX, 483, 184, 1, Jest(6, 8, 9.2f, 11) * .55f), ton: SogukGece);
        float kolye = sonra ? Jest(24, 26, 31, 33) : 0;
        var hedef = new Vector2(289, 395).Lerp(new Vector2(272, 446), kolye);
        var selcen = Oyuncu("selcen", 310, 479, 187, sol: sonra
            ? new(hedef, Jest(24, 25.4f, 32, 34), Vector2.Up, .8f)
            : new(new Vector2(277, 440), Jest(2, 4, 7.5f, 10), Vector2.Down, .16f));
        Masa(new Rect2(77, 469, 327, 57));
        Defter(new Vector2(sonra ? 136 : 226, 446), 101, 43);
        Balmumu(new Vector2(sonra ? 222 : 312, 469), new Color("906053"));
        Kandil(new Vector2(117, 476));
        if (sonra)
        {
            var boyun = selcen.Govde.Nokta(0, 56);
            if (Zaman is >= 27.2f and < 30) BesKolye(new Vector2(269, 453), .9f);
            else if (Zaman is >= 25.4f and < 32.6f)
                EldeNesne(selcen, selcen.Sol, el => BesKolye(el + new Vector2(3, 5), .9f));
            else BesKolye(boyun, .86f);
        }
    }

    private void VezirinEli(Vector2 kok, float oran)
    {
        if (_sahneId == "ch05_s03_04")
        {
            Kamera(kok, oran, new Vector2(233, 380), 1 + .12f * Akis(3, 13));
            Dekor("oda");
            Kisi("aras", 168, 475, 193, SogukGece);
            float x = 352 - 54 * Akis(0, 5);
            var elif = Oyuncu("elif", x, 478, 187, sol: new(new Vector2(x - 37, 438 + 21 * Akis(3, 5.5f)),
                1 - Akis(5.5f, 7.3f), Vector2.Left));
            Masa(new Rect2(69, 466, 341, 57));
            Kandil(new Vector2(111, 473));
            BesKalem(new Vector2(222, 473));
            if (Zaman < 5.5f) EldeNesne(elif, elif.Sol, el => Kase(el + new Vector2(-5, -4)));
            else Kase(new Vector2(256, 454));
            return;
        }

        if (Zaman is >= 18 and < 24)
        {
            Kamera(kok, oran, new Vector2(236, 389), 1.15f);
            Dekor("orhan_odasi");
            var kucuk = Oyuncu("aras_cocuk", 177, 471, 157, sag: new(new Vector2(218 + 8 * Akis(18.8f, 22), 428),
                1, Vector2.Right, .8f), ton: new Color("dbb99a"));
            var selim = Oyuncu("selim", 282, 465, 205, sol: new(kucuk.Sag.Bilek, Jest(18.1f, 19.4f, 22.2f, 23.8f),
                new Vector2(-.94f, .34f), .48f), ton: new Color("d7b6a0"));
            Masa(new Rect2(61, 450, 354, 65));
            Defter(new Vector2(175, 421), 104, 38);
            Yazarken(kucuk, kucuk.Sag, new Color("7c543f"));
            if (Zaman is >= 19.2f and <= 22.5f) EliCiz(selim.Govde, selim.Sol);
            return;
        }

        Dekor(Zaman < 18 ? "arsiv" : "divan");
        float davet = Jest(12.5f, 14.4f, 17, 18);
        Oyuncu("elif", 87, 468, 165, sag: SonJest(87, 468, 165, 1, davet), ton: SogukGece);
        Oyuncu("aras", 213, 481, 203, sag: SonJest(213, 481, 203, 1, Jest(30, 33, 38, 42) * .75f));
        SahneOyuncusu idris = default;
        if (Zaman < 18) idris = Oyuncu("idris", 336, 478, 194,
            sag: new(new Vector2(369, 448), Jest(2, 3.6f, 5.3f, 6.8f), Vector2.Down, .88f));
        if (Zaman >= 13)
        {
            float selimX = 469 - 119 * Akis(13.5f, 17);
            Oyuncu("selim", selimX, 481, 199, sol: SonJest(selimX, 481, 199, -1, Jest(49, 52, 60, 65) * .8f), ton: SogukGece);
        }
        Masa(new Rect2(58, 474, 362, 60));
        Defter(new Vector2(103, 448), 92, 43);
        Defter(new Vector2(212, 443), 109, 48);
        Defter(new Vector2(329, 450), 65, 37);
        Balmumu(new Vector2(277, 473), new Color("9c6554"));
        if (Zaman is >= 3.5f and < 5.35f)
            EldeNesne(idris, idris.Sag, el => Balmumu(el + new Vector2(0, 6), new Color("666f65")));
        else if (Zaman >= 5.35f) Balmumu(new Vector2(368, 458), new Color("666f65"));
        Kandil(new Vector2(395, 475));
    }

    private void BabaninPlani(Vector2 kok, float oran)
    {
        if (Zaman is >= 28 and < 42) Kamera(kok, oran, new Vector2(244, 379), 1.27f);
        if (Zaman >= 75) Kamera(kok, oran, new Vector2(242, 370), 1.13f);
        Dekor("misafir_odasi");
        // Kutalmış'ın yan yana koydurduğu iki minder.
        EsyaAlanda("minder", new Rect2(170, 456, 56, 22), EsyaTonu);
        EsyaAlanda("minder", new Rect2(250, 456, 56, 22), EsyaTonu);
        float cekilme = Jest(29.4f, 31.4f, 36, 40);
        var selcen = OyuncuPozu("selcen", 182 - 18 * cekilme, 467, 194, new Color("cbbba9"),
            sag: new(new Vector2(229 - 18 * cekilme, 416), cekilme, new Vector2(.55f, -.83f), .34f), egim: -.08f * cekilme);
        float uzan = Jest(28.5f, 31, 32.4f, 36.7f);
        float kutX = 316 - 47 * uzan;
        var kutalmis = Oyuncu("kutalmis", kutX, 473, 203,
            sol: new(new Vector2(211, 382), uzan, Vector2.Left, .18f),
            sag: SonJest(kutX, 473, 203, 1, Jest(42.9f, 44.6f, 47, 49) * .75f));
        OyuncuyuCiz(selcen, sagOnde: cekilme > 0);
        BesKolye(selcen.Govde.Nokta(0, 55), .95f);
        if (cekilme > .4f) EliCiz(selcen.Govde, selcen.Sag);
        if (Zaman >= 42)
        {
            float x = 6 + 78 * Akis(42.5f, 46);
            Oyuncu("aras", x, 476, 190, sag: SonJest(x, 476, 190, 1, Jest(53, 56, 63, 68) * .72f));
        }
        Masa(new Rect2(87, 478, 302, 54));
        if (Zaman >= 42)
        {
            Defter(new Vector2(134, 448), 94, 47);
            Defter(new Vector2(257 - 25 * Akis(73, 80), 451), 99, 45);
            Balmumu(new Vector2(180, 475), new Color("865660"));
            if (_besEtkinSatirlar.Contains(17) && Zaman >= 75)
                Balmumu(new Vector2(297 - 25 * Akis(73, 80), 473), new Color("526c6b"));
            if (kutalmis.Sag.Avuc.Y > 470 && Zaman < 49) EliCiz(kutalmis.Govde, kutalmis.Sag);
        }
    }

    private void KardesinYuku(Vector2 kok, float oran)
    {
        if (Zaman >= 25) Kamera(kok, oran, new Vector2(243, 370), 1.1f);
        Dekor("ust_avlu_bes");
        Kuslar();
        float kaldir = Akis(6, 11);
        var togan = Oyuncu("togan", 303, 487, 209, sol: new(new Vector2(274, 439 - 25 * kaldir),
            1, new Vector2(-1, -.22f), .79f), sag: new(new Vector2(317, 442), Jest(2, 4, 6, 8), Vector2.Down));
        float arasX = 60 + 91 * Akis(1.5f, 5);
        Oyuncu("aras", arasX, 488, 198, sag: SonJest(arasX, 488, 198, 1, Jest(12, 15, 17, 19) * .76f));
        TutulanBelge(togan, togan.Sol, new Vector2(46, 24));
        if (Zaman >= 25)
        {
            float x = 454 - 206 * Akis(25, 32);
            float yaklas = Jest(30, 33, 35, 39);
            Oyuncu("narin", x, 483, 178, sol: new(new Vector2(x - 62, 399), yaklas, Vector2.Left, .15f),
                sag: new(new Vector2(x + 39, 400), yaklas, Vector2.Right, .19f));
        }
    }

    private void TahtinTeklifi(Vector2 kok, float oran)
    {
        if (Zaman >= 30 && _besOlayi("darbe_aktif"))
        {
            KrizAvlusu("darbe_aktif");
            return;
        }
        if (Zaman >= 37 && _besOlayi("darbe_onlendi"))
        {
            KrizAvlusu("darbe_onlendi");
            float cikis = 238 + 122 * Akis(37.1f, 43);
            for (int i = 0; i < 3; i++)
                Nobetci(new Vector2(cikis + i * 28, 393 + 12 * i), new Color("786462"));
            return;
        }
        if (Zaman >= 30) Kamera(kok, oran, new Vector2(240, 372), 1.15f);
        Dekor("divan");
        bool ret = _besOlayi("togan_ret");
        float toganX = 238 + (ret ? -27 : 12) * Akis(6, 16);
        var aras = Oyuncu("aras", 119, 483, 190, sag: new(new Vector2(174, 444), ret ? Jest(11, 14, 17, 20) : 0, Vector2.Right));
        var togan = Oyuncu("togan", toganX, 478, 200, sol: new(new Vector2(ret ? 165 : 201, 443),
            ret ? Jest(10, 13.5f, 14.5f, 16.5f) : Jest(4, 6, 8, 11), Vector2.Left));
        float timurX = 368 - (_besOlayi("timur_togan") && !ret ? 60 : 0) * Akis(20, 26);
        Oyuncu("timur", timurX, 481, 195,
            sol: SonJest(timurX, 481, 195, -1, Jest(19.7f, 22, 25, 29) * .7f));
        if (Zaman >= 30) Kisi(_besOlayi("darbe_onlendi") ? "idris" : "kutalmis", 301, 446, 159);
        Masa(new Rect2(57, 470, 366, 55));
        if (ret && Zaman is >= 12 and < 17)
        {
            var el = Zaman < 14.6f ? togan : aras;
            TutulanBelge(el, Zaman < 14.6f ? el.Sol : el.Sag, new Vector2(89, 39), new Color("9c6554"));
        }
        else Defter(new Vector2(ret && Zaman >= 17 ? 119 : 195, 443), 101, 43);
        Defter(new Vector2(310, 451), 65, 34);
        Balmumu(new Vector2(351, 472), new Color("9c6554"));
        if (Zaman >= 30)
        {
            Defter(new Vector2(177 + 19 * Akis(31, 36), 453), 93, 36);
            Balmumu(new Vector2(239, 474), new Color("576e63"));
        }
    }

    private void KayitlarinGecesi(Vector2 kok, float oran)
    {
        bool kayip = _besOlayi("elif_olum");
        bool guvende = _besOlayi("elif_guvende");
        if (guvende)
        {
            if (Zaman is >= 17 and < 32)
            {
                // Koridorun zemini 474'te başlar: kafile kapının önünden (506) geçer, Aras önde (522) durur.
                Dekor("koridor");
                float gecis = 214 + 150 * Akis(17.5f, 28);
                Kandil(new Vector2(392, 421));
                Nobetci(new Vector2(gecis - 74, 506), new Color("756052"), olcek: 2.35f);
                Cocuk(new Vector2(gecis, 508), new Color("514b54"), 2.1f);
                Cocuk(new Vector2(gecis + 40, 506), new Color("685557"), 2.05f);
                Nobetci(new Vector2(gecis + 104, 506), new Color("756052"), olcek: 2.35f);
                Kisi("aras", 108, 524, 190, SogukGece);
                return;
            }
            Dekor("arsiv");
            float yaz = Zaman < 17 ? Jest(2, 4, 13, 16) : Jest(32, 34, 40, 43);
            var elif = Oyuncu("elif", 163, 477, 204,
                sag: new(new Vector2(205 + 12 * Akis(6, 12), 445 + 2 * Mathf.Sin(Zaman * 9)), yaz, Vector2.Right, .92f));
            string karsi = Zaman < 32 ? "aras" : "idris";
            var diger = Oyuncu(karsi, 318, 483, 190, sol: new(new Vector2(273, 450), Jest(6, 9, 14, 17), Vector2.Left));
            Masa(new Rect2(68, 471, 344, 55));
            Defter(new Vector2(156, 443), 104, 46);
            Defter(new Vector2(275, 442), 75, 40);
            Balmumu(new Vector2(335, 474), new Color("7f6655"));
            if (yaz > .4f) Yazarken(elif, elif.Sag, new Color("795e51"));
            if (Zaman is >= 9 and < 15) EliCiz(diger.Govde, diger.Sol);
            Kandil(new Vector2(108, 474));
            return;
        }

        if (Zaman is >= 10 and < 19)
        {
            Dekor("koridor");
            if (_besOlayi("elif_cekildi") && Zaman < 15) Kandil(new Vector2(384, 421));
            if (kayip)
            {
                // Lambrinin üstündeki kandil devrilip zemine düşer, kâğıtlar koridora saçılır.
                float dusus = Akis(13.5f, 15.2f);
                var kandil = new Vector2(384 + 22 * dusus, 421 + 85 * dusus * dusus);
                if (dusus >= 1) ZeminGolgesi(kandil + new Vector2(0, 1), 30, 6);
                Esya("kandil", kandil, 24, EsyaTonu, 1.7f * dusus, kandil - new Vector2(0, 8));
                DagilanKagitlar(dusus, 500);
            }
            for (int i = 0; i < 4; i++)
            {
                float ilerleme = Akis(10 + i * .85f, 15 + i * .85f);
                Nobetci(new Vector2(360 - 200 * ilerleme + i * 34, 488 + i * 9), new Color("665861"), olcek: 1.9f + .14f * i);
            }
            return;
        }

        if (Zaman >= 19 && !kayip)
        {
            KrizAvlusu(_besOlayi("elif_korundu") ? "v08_savunma" : "darbe_aktif");
            float x = 137 + 84 * Akis(19, 30);
            var elif = Oyuncu("elif", x, 480, 189, sag: new(new Vector2(x + 21, 421), 1, Vector2.Left), ton: SogukGece);
            TutulanBelge(elif, elif.Sag, new Vector2(58, 29));
            if (_besOlayi("elif_korundu")) Kisi("timur", 320, 476, 196, SogukGece);
            else if (_besOlayi("elif_tehlikeyi_atlatti")) Kisi("sungur", 325, 475, 196, SogukGece);
            else Kisi("idris", 320, 476, 185, SogukGece);
            return;
        }

        if (kayip && Zaman >= 19) Kamera(kok, oran, new Vector2(242, 397), 1 + .14f * Akis(19, 40));
        Dekor("arsiv");
        if (kayip && Zaman >= 19)
        {
            DagilanKagitlar(1);
            float tut = Jest(30, 33, 39, 42);
            var elif = OyuncuPozu("elif", 221, 505, 153, SogukGece,
                sol: new(new Vector2(184, 468), tut, new Vector2(-.91f, .41f), .32f), egim: .15f);
            Oyuncu("umay", 294, 501, 157, sol: new(new Vector2(251, 455), Jest(20, 25, 31, 35), Vector2.Left, .22f), ton: SogukGece);
            OyuncuyuCiz(elif, solOnde: true);
            var aras = OyuncuPozu("aras", 107 + 24 * Akis(19, 22), 500, 180, SogukGece,
                sag: new(elif.Sol.Bilek, tut, new Vector2(.93f, .36f), .64f),
                sol: new(new Vector2(116, 471), Akis(39, 43), Vector2.Up, .85f));
            OyuncuyuCiz(aras, solOnde: true, sagOnde: true);
            if (Zaman < 40) BesKalem(new Vector2(164, 504));
            else Yazarken(aras, aras.Sol, new Color("9d7c60"));
            return;
        }

        var ilkElif = Oyuncu("elif", 185, 477, 199,
            sag: new(new Vector2(230 + 16 * Akis(4, 8), 443), Jest(2, 4, 8, 9.8f), Vector2.Right), ton: SogukGece);
        Masa(new Rect2(63, 470, 354, 59));
        Defter(new Vector2(198, 441), 108, 51);
        if (Zaman is >= 4 and < 9.3f) Yazarken(ilkElif, ilkElif.Sag, new Color("846951"));
        Balmumu(new Vector2(293, 470), new Color("89645d"));
        Kandil(new Vector2(339, 473));
    }

    private void EviAyaktaTutmak()
    {
        bool birlikte = _besEtkinSatirlar.Contains(4);
        if (Zaman < 13 || birlikte)
        {
            Dekor("oda");
            float aktarim = birlikte ? Jest(10, 12, 15, 17) : 0;
            float ahuX = 326 - (birlikte ? 54 * Akis(4, 12) : 0);
            float selcenX = 149 + (birlikte ? 18 * Akis(8, 12) : 0);
            var hedef = new Vector2(220, 439);
            var selcen = Oyuncu("selcen", selcenX, 484, 192,
                sag: new(hedef, aktarim, Vector2.Right, .73f));
            var ahu = Oyuncu("ahu", ahuX, 483, 190,
                sol: new(hedef, aktarim, Vector2.Left, .8f), ton: SogukGece);
            Masa(new Rect2(66, 470, 347, 52));
            if (birlikte && Zaman is >= 11.7f and < 16)
            {
                var el = Zaman < 13.5f ? ahu : selcen;
                TutulanBelge(el, Zaman < 13.5f ? el.Sol : el.Sag, new Vector2(71, 36));
            }
            else Defter(new Vector2(birlikte && Zaman >= 16 ? 188 : 266, 447), 84, 39);
            Kandil(new Vector2(110, 476));
            return;
        }
        // Koridorun zemini 474'te başlar; konuşanlar 514–522 arasında, geride duran 508'de durur.
        Dekor("koridor");
        bool selcenGoster = _besEtkinSatirlar.Contains(5) || _besEtkinSatirlar.Contains(7) && Zaman < 17.5f;
        if (selcenGoster)
        {
            float x = 112 + 35 * Akis(13, 20);
            Kisi("narin", 262, 512, 170);
            Oyuncu("selcen", x, 518, 186,
                sag: SonJest(x, 518, 186, 1, Jest(13, 15, 17, 20), .46f));
        }
        else
        {
            float x = 319 + 32 * Akis(13, 19);
            Oyuncu("suna", 236, 508, 164, sag: SonJest(236, 508, 164, 1, Jest(17.5f, 19, 21, 23)), ton: SogukGece);
            var ahu = Oyuncu("ahu", x, 520, 192,
                sol: new(new Vector2(x - 38, 462), 1, Vector2.Left), ton: SogukGece);
            TutulanBelge(ahu, ahu.Sol, new Vector2(55, 28));
        }
    }

    private void GuvenlikGecidi()
    {
        string kriz = BesKrizGorunumu();
        if (Zaman >= 8 && kriz is "darbe_onlendi" or "darbe_uzlasildi")
        {
            Dekor("divan");
            Oyuncu("aras", 230, 478, 198, sag: SonJest(230, 478, 198, 1, Jest(9, 11, 13, 16) * .55f));
            var sungur = Oyuncu("sungur", 345, 480, 185,
                sol: new(new Vector2(300, 446), Jest(8, 10.5f, 13, 15.7f), Vector2.Left));
            Masa(new Rect2(66, 467, 347, 57));
            Defter(new Vector2(172, 445), 104, 43);
            if (Zaman is >= 10 and < 14) TutulanBelge(sungur, sungur.Sol, new Vector2(68, 35));
            else Defter(new Vector2(295, 450), 68, 35);
            return;
        }
        KrizAvlusu(kriz);
        Oyuncu("cemal", 142, 480, 195, sag: SonJest(142, 480, 195, 1, Jest(3, 4.4f, 5.3f, 7) * .65f), ton: SogukGece);
        Oyuncu("sungur", 326, 482, 198, sol: SonJest(326, 482, 198, -1, Jest(5.2f, 6.5f, 8.2f, 10)), ton: SogukGece);
    }

    private string BesKrizGorunumu()
    {
        if (_besOlayi("darbe_onlendi")) return "darbe_onlendi";
        if (_besOlayi("darbe_uzlasildi")) return "darbe_uzlasildi";
        return _besOlayi("v08_savunma") ? "v08_savunma" : "darbe_aktif";
    }

    private void KrizAvlusu(string durum)
    {
        Dekor("kriz_avlusu_bes");
        bool ayri = durum == "darbe_aktif";
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 125 : 350;
            float hareket = Mathf.Sin(OrtamZamani * 1.7f + i) * (ayri ? 12 : 2);
            if (durum == "darbe_onlendi") hareket += 19 * Mathf.Sin(OrtamZamani * .82f + i * 2);
            if (durum == "darbe_uzlasildi") hareket += (i == 0 ? -1 : 1) * 14 * Akis(8, 13);
            // Darbe gecesinde sağdaki sancak ve muhafızları Togan'ın moru taşır; öteki durumlarda ikisi de Akçay'ındır.
            Color kumas = i == 1 && ayri ? KrizMoru : AkcayOrtusu;
            Sancak(x, 435, kumas, 1.35f, 1.74f, ayri ? 2.4f : 1.3f);
            Nobetci(new Vector2(x - 28 + hareket, 438), kumas);
            Nobetci(new Vector2(x + 41 - hareket, 449), kumas.Darkened(.12f));
        }
        if (durum == "v08_savunma")
        {
            // İki hizmetli kapıyı kapatacak sürgüyü taşır.
            float x = 170 + 93 * Akis(10, 16);
            Cocuk(new Vector2(x + 2, 449), new Color("807176"), 1.35f);
            Cocuk(new Vector2(x + 66, 448), new Color("807176"), 1.35f);
            CizgiBoyunca("kapi_surgusu", new Vector2(x - 6, 428), new Vector2(x + 70, 428), 8, EsyaTonu);
        }
        Mangal(new Vector2(66, 470));
        Mangal(new Vector2(418, 470));
    }

    private static readonly Color KrizMoru = new("7d678b");

    /// <summary>Avludaki demir mangal: çizim, üstünde titreyen alevler ve yükselen kıvılcımlar.</summary>
    private void Mangal(Vector2 taban)
    {
        const float en = 40;
        ZeminGolgesi(taban + new Vector2(0, 1), 46, 8, .8f);
        var alan = Esya("mangal", taban, en, Colors.White.Lerp(EsyaTonu, .5f));
        float agiz = alan.Position.Y + alan.Size.Y * 12 / 52f;
        DrawCircle(new Vector2(taban.X, agiz - 12), 34 + Mathf.Sin(OrtamZamani * 6 + taban.X) * 4, new Color("ffa860", .12f));
        for (int k = 0; k < 4; k++)
        {
            float faz = OrtamZamani * (6 + k) + taban.X * .1f + k * 1.7f;
            float x = taban.X + (k - 1.5f) * 7;
            float boy = 15 + 5 * Mathf.Sin(faz) + (k is 1 or 2 ? 7 : 0);
            float salin = Mathf.Sin(faz * 1.3f) * 3;
            Cokgen(new Color("f08a3a"), new Vector2(x - 5, agiz + 1), new Vector2(x + 5, agiz + 1), new Vector2(x + salin, agiz - boy));
            Cokgen(new Color("ffd890"), new Vector2(x - 2.4f, agiz), new Vector2(x + 2.4f, agiz),
                new Vector2(x + salin * .6f, agiz - boy * .55f));
        }
        for (int k = 0; k < 5; k++)
        {
            float t = Mathf.PosMod(OrtamZamani * .7f + k * .21f + taban.X * .01f, 1);
            var kivilcim = new Vector2(taban.X + Mathf.Sin(k * 2.3f + t * 4) * 10, agiz - 10 - t * 46);
            DrawCircle(kivilcim, 1.3f * (1 - t), new Color("ffc070", 1 - t));
        }
    }

    private void GeceninSonu(Vector2 kok, float oran)
    {
        bool bitis = _sahneId == "ch05_s09_03";
        if (bitis)
        {
            float yakin = 1.2f - .2f * Akis(6, 15);
            Kamera(kok, oran, new Vector2(242, 381).Lerp(new Vector2(240, 360), Akis(6, 15)), yakin);
            Dekor("safak_odasi_bes");
            float gunes = Akis(5, 17);
            float yaricap = 15 + 4 * gunes;
            EsyaAlanda("gunes", new Rect2(new Vector2(299, 252 - 29 * gunes) - Vector2.One * yaricap * 3, Vector2.One * yaricap * 6),
                new Color(1, 1, 1, .45f + .5f * gunes));
            float x = 219 + 69 * Akis(6, 12);
            float takis = Jest(1.6f, 3.2f, 6.1f, 8.6f);
            var aras = OyuncuPozu("aras", x, 486, 202, new Color("e8cbb3"),
                sag: new(new Vector2(x + 17, 425), takis, Vector2.Up, .43f),
                sol: new(new Vector2(x + 9, 430), takis, Vector2.Right, .9f));
            OyuncuyuCiz(aras, solOnde: true, sagOnde: true);
            var parmak = Zaman < 4.7f ? aras.Sol.Avuc : aras.Sag.Avuc + aras.Sag.ElYonu * 3;
            if (Zaman >= 2.7f) AltiYuzuk(parmak, .57f);
            return;
        }

        if (Zaman is >= 11 and < 25)
        {
            // Aras odasının kapısını (koridordaki divan kapısının sol kanadı) içeri doğru açar; aralıktan odasının kandil
            // ışığı görünür. Koridorun zemini 474'te başlar, ikisi 518'de durur.
            Dekor("koridor");
            float acilis = _besEtkinSatirlar.Contains(5) ? Akis(15, 19) : 0;
            float kanat = 88 * (1 - .82f * acilis);
            if (acilis > 0)
            {
                EsyaAlanda("kapi_araligi", new Rect2(156, 112, 88, 362), Colors.White.Lerp(EsyaTonu, .3f));
                EsyaAlanda("kapi_kanadi", new Rect2(156, 218, kanat, 256), EsyaTonu);
            }
            float x = 340 - 22 * acilis;
            Oyuncu("cemal", x, 518, 190, sol: SonJest(x, 518, 190, -1, Jest(12, 14, 16, 18) * .65f), ton: SogukGece);
            if (acilis > .1f)
                Oyuncu("aras", 206, 520, 190, sol: new(new Vector2(160 + kanat, 452), Jest(15, 17.2f, 19, 21), Vector2.Left));
            return;
        }

        if (Zaman >= 25)
        {
            // Sabah: Aras balkona çıkıp avluya bakar; korkuluk 440–512, balkonun döşemesi 512'den aşağıdadır.
            KrizAvlusu(BesKrizGorunumu());
            EsyaAlanda("balkon_kemeri", new Rect2(0, 0, 480, 720), EsyaTonu);
            if (_besEtkinSatirlar.Contains(8)) Kisi("cemal", 392, 556, 166, SogukGece);
            Kisi("aras", 151 + 50 * Akis(25, 32), 562, 200, SogukGece);
            return;
        }

        Dekor("oda");
        float bas = 1 - Akis(4, 8);
        var arasOda = OyuncuPozu("aras", 229, 473, 180, SogukGece,
            sol: new(new Vector2(209, 384), bas, Vector2.Up, .34f),
            sag: new(new Vector2(249, 384), bas, Vector2.Up, .34f),
            egim: -.09f * bas);
        OyuncuyuCiz(arasOda, solOnde: true, sagOnde: true);
        Masa(new Rect2(87, 471, 320, 57));
        Kandil(new Vector2(359, 479));
        MasadakiPortre(new Rect2(102, 404, 50, 72));
        AltiYuzuk(new Vector2(248, 472));
        if (_besOlayi("elif_olum")) BesKalem(new Vector2(176, 474));
        else Defter(new Vector2(161, 441), 79, 45);
    }

    private void DagilanKagitlar(float acilma, float taban = 452)
    {
        for (int i = 0; i < 5; i++)
        {
            float x = 238 + (i - 2) * 41 * acilma + Mathf.Sin(OrtamZamani * 2 + i) * 6;
            float y = taban + i * 9 - (1 - acilma) * 45;
            Defter(new Vector2(x, y), 33, 18);
        }
    }

    /// <summary>Masada yatan kamış kalem; mürekkepli ucu sola bakar.</summary>
    private void BesKalem(Vector2 yer) =>
        CizgiBoyunca("kalem", yer + new Vector2(19, -11), yer - new Vector2(6, 0), 3.6f, EsyaTonu);

    /// <summary>Selcen'in annesinden kalan kolye; <paramref name="yer"/> zincirin boyna oturduğu orta noktadır.</summary>
    private void BesKolye(Vector2 yer, float boy) =>
        EsyaAlanda("kolye", new Rect2(yer + new Vector2(-14, -4.4f) * boy, new Vector2(28, 21) * boy), EsyaTonu);

    /// <summary>
    /// Orhan'ın portresi: boyalı tuval, Orhan ve köşesi yas şeritli yaldız çerçeve. Masada durursa altına gölge
    /// düşer; duvarda asılıysa düşmez.
    /// </summary>
    private void MasadakiPortre(Rect2 alan, bool duvarda = false)
    {
        var acik = new Rect2(alan.Position + new Vector2(6, 6) * alan.Size / new Vector2(60, 86),
            new Vector2(48, 66) * alan.Size / new Vector2(60, 86));
        if (!duvarda) ZeminGolgesi(new Vector2(alan.GetCenter().X, alan.End.Y), alan.Size.X * 1.1f, 7);
        EsyaAlanda("portre_tuval", acik, EsyaTonu);
        Doku("orhan", acik.Position.X + 2, acik.Position.Y + 3, acik.Size.X - 4, acik.Size.Y - 3,
            EsyaTonu * new Color("e6d2c2"));
        EsyaAlanda("portre_cercevesi", alan, EsyaTonu);
    }
}
