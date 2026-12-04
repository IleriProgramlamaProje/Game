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
            ["aras", "cemal", "orhan"], (8.1f, "kapi"), (8.52f, "kapi")),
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
            Kisi("elif", 148, 485, 202);
            Kisi("aras", 330, 486, 201);
            Masa(new Rect2(66, 467, 350, 59));
            Defter(new Vector2(168 + 55 * Akis(2, 8), 442), 96, 46);
            Balmumu(new Vector2(234 + 55 * Akis(2, 8), 468), new Color("825469"));
            return;
        }

        if (Zaman >= 41) Kamera(kok, oran, new Vector2(239, 375), 1.12f);
        Dekor("saray_bahcesi");
        Kuslar();
        DrawRect(new Rect2(267, 411, 139, 22), new Color("9d8b81"));
        DrawRect(new Rect2(281, 433, 14, 40), new Color("756e69"));
        DrawRect(new Rect2(381, 433, 14, 40), new Color("756e69"));
        Kisi("ahu", 325 + (_besEtkinSatirlar.Contains(14) ? 49 * Akis(33, 40) : 0), 466, 187);
        Kisi("aras", 68 + 82 * Akis(13, 19), 480, 197);
        Masa(new Rect2(94, 467, 256, 48));
        Defter(new Vector2(164 + 58 * Akis(14, 19), 442), 96, 44);
        Balmumu(new Vector2(231 + 58 * Akis(14, 19), 466), new Color("825469"));
        if (_besOlayi("ahu_erken"))
        {
            Defter(new Vector2(268, 451), 65, 29);
            DrawLine(new Vector2(278, 465), new Vector2(306 + 8 * Akis(19, 24), 465), new Color("87683d"), 2, true);
        }
    }

    private void EvdekiYabanci(Vector2 kok, float oran)
    {
        bool sonra = _sahneId == "ch05_s02_03";
        if (sonra && Zaman >= 25) Kamera(kok, oran, new Vector2(237, 390), 1.27f);
        Dekor("oda");
        Kisi("aras", sonra ? 154 : 60 + 94 * Akis(2, 8), 483, 184, SogukGece);
        Kisi("selcen", 310, 479, 187);
        Masa(new Rect2(77, 469, 327, 57));
        Defter(new Vector2(226, 446), 101, 43);
        Balmumu(new Vector2(312, 469), new Color("906053"));
        Kandil(new Vector2(117, 476));
        if (sonra)
        {
            float hareket = Akis(24.5f, 27.5f) * (1 - Akis(30, 33));
            BesKolye(new Vector2(310, 378).Lerp(new Vector2(203, 471), hareket), 1.15f);
        }
    }

    private void VezirinEli(Vector2 kok, float oran)
    {
        if (_sahneId == "ch05_s03_04")
        {
            Kamera(kok, oran, new Vector2(233, 380), 1 + .12f * Akis(3, 13));
            Dekor("oda");
            Kisi("aras", 168, 475, 193, SogukGece);
            Kisi("elif", 352 - 54 * Akis(0, 5), 478, 187);
            Masa(new Rect2(69, 466, 341, 57));
            Kandil(new Vector2(111, 473));
            BesKalem(new Vector2(222, 473));
            Kase(new Vector2(306 - 30 * Akis(2, 5), 466));
            return;
        }

        if (Zaman is >= 18 and < 24)
        {
            Kamera(kok, oran, new Vector2(236, 389), 1.15f);
            Dekor("orhan_odasi");
            Kisi("aras_cocuk", 161, 471, 149, new Color("dbb99a"));
            Kisi("selim", 286, 465, 210, new Color("d7b6a0"));
            Masa(new Rect2(61, 450, 354, 65));
            Defter(new Vector2(164, 423), 104, 42);
            Vector2 el = new(190 + 22 * Akis(18.8f, 22), 447);
            DrawLine(new Vector2(282, 411), el, new Color("b58c6f"), 8, true);
            BesKalem(el - new Vector2(6, 0));
            return;
        }

        Dekor(Zaman < 18 ? "arsiv" : "divan");
        Kisi("elif", 87, 468, 165, SogukGece);
        Kisi("aras", 213, 481, 203);
        if (Zaman < 18) Kisi("idris", 336, 478, 194);
        if (Zaman >= 13) Kisi("selim", 469 - 119 * Akis(13.5f, 17), 481, 199, SogukGece);
        Masa(new Rect2(58, 474, 362, 60));
        Defter(new Vector2(103, 448), 92, 43);
        Defter(new Vector2(212, 443), 109, 48);
        Defter(new Vector2(329, 450), 65, 37);
        Balmumu(new Vector2(277, 473), new Color("9c6554"));
        Balmumu(new Vector2(368, 469 - 13 * (1 - Akis(3.6f, 5.3f))), new Color("666f65"));
        Kandil(new Vector2(395, 475));
    }

    private void BabaninPlani(Vector2 kok, float oran)
    {
        if (Zaman is >= 28 and < 42) Kamera(kok, oran, new Vector2(244, 379), 1.27f);
        if (Zaman >= 75) Kamera(kok, oran, new Vector2(242, 370), 1.13f);
        Dekor("misafir_odasi");
        DrawRect(new Rect2(172, 464, 51, 11), new Color("81535d"));
        DrawRect(new Rect2(252, 464, 51, 11), new Color("81535d"));
        Kisi("selcen", 174, 467, 194);
        Kisi("kutalmis", 316, 473, 203);
        BesKolye(new Vector2(174, 365), .95f);
        if (Zaman is >= 28 and < 42)
        {
            Vector2 el = new Vector2(306, 385).Lerp(new Vector2(195, 370), Akis(28.5f, 31) * (1 - Akis(33, 36)));
            DrawLine(new Vector2(278, 380), el, new Color("ab8067"), 9, true);
            DrawCircle(el, 5, new Color("d6ac86"));
        }
        if (Zaman >= 42) Kisi("aras", 6 + 78 * Akis(42.5f, 46), 476, 190);
        Masa(new Rect2(87, 478, 302, 54));
        if (Zaman >= 42)
        {
            Defter(new Vector2(134, 448), 94, 47);
            Defter(new Vector2(257 - 25 * Akis(73, 80), 451), 99, 45);
            Balmumu(new Vector2(180, 475), new Color("865660"));
            if (_besEtkinSatirlar.Contains(17) && Zaman >= 75)
                Balmumu(new Vector2(297 - 25 * Akis(73, 80), 473), new Color("526c6b"));
        }
    }

    private void KardesinYuku(Vector2 kok, float oran)
    {
        if (Zaman >= 25) Kamera(kok, oran, new Vector2(243, 370), 1.1f);
        Dekor("ust_avlu_bes");
        Kuslar();
        Kisi("togan", 303, 487, 209);
        Kisi("aras", 60 + 91 * Akis(1.5f, 5), 488, 198);
        DrawRect(new Rect2(284, 436, 41, 5), new Color("7d5542"));
        DrawRect(new Rect2(300, 434, 9, 8), new Color("ce9e5a"));
        Vector2 teklif = new(278 + 8 * Akis(7, 11), 423 - 11 * Akis(7, 11));
        Defter(teklif, 46, 24);
        if (Zaman >= 25) Kisi("narin", 454 - 73 * Akis(25, 30), 482, 178);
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
        Kisi("aras", 103, 483, 190);
        Kisi("togan", 222 + (_besOlayi("togan_ret") ? -21 : 16) * Akis(6, 16), 478, 200);
        Kisi("timur", 368 - (_besOlayi("timur_togan") && !_besOlayi("togan_ret") ? 60 : 0) * Akis(20, 26), 481, 195);
        if (Zaman >= 30) Kisi(_besOlayi("darbe_onlendi") ? "idris" : "kutalmis", 301, 446, 159);
        Masa(new Rect2(57, 470, 366, 55));
        float kagit = _besOlayi("togan_ret") ? 107 * Akis(12, 16) : 15 * Akis(5, 9);
        Defter(new Vector2(208 - kagit, 443), 101, 48);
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
                Dekor("koridor");
                float gecis = 160 + 166 * Akis(17.5f, 28);
                Nobetci(new Vector2(gecis - 38, 445), new Color("756052"));
                Kisi("aras", 121, 486, 185, SogukGece);
                Cocuk(new Vector2(gecis, 442), new Color("514b54"), 1.48f);
                Cocuk(new Vector2(gecis + 21, 443), new Color("685557"), 1.48f);
                Nobetci(new Vector2(gecis + 59, 443), new Color("756052"));
                Kandil(new Vector2(392, 421));
                return;
            }
            Dekor("arsiv");
            Kisi("elif", 163, 477, 204);
            Kisi(Zaman < 32 ? "aras" : "idris", 318, 483, 190);
            Masa(new Rect2(68, 471, 344, 55));
            Defter(new Vector2(156, 443), 104, 46);
            Defter(new Vector2(281 + 16 * Akis(9, 17), 451), 75, 40);
            Balmumu(new Vector2(335, 474), new Color("7f6655"));
            Kandil(new Vector2(108, 474));
            return;
        }

        if (Zaman is >= 10 and < 19)
        {
            Dekor("koridor");
            for (int i = 0; i < 4; i++)
            {
                float ilerleme = Akis(10 + i * .85f, 15 + i * .85f);
                Nobetci(new Vector2(344 - 177 * ilerleme + i * 27, 421 + i * 11), new Color("665861"));
            }
            if (_besOlayi("elif_cekildi") && Zaman < 15) Kandil(new Vector2(334, 438));
            if (kayip)
            {
                float dusus = Akis(13.5f, 15.2f);
                Vector2 kandil = new(334 + 25 * dusus, 411 + 63 * dusus);
                DrawLine(kandil, kandil + new Vector2(1 + 16 * dusus, -16 + 17 * dusus), new Color("a0754f"), 8, true);
                DagilanKagitlar(dusus);
            }
            return;
        }

        if (Zaman >= 19 && !kayip)
        {
            KrizAvlusu(_besOlayi("elif_korundu") ? "v08_savunma" : "darbe_aktif");
            float x = 137 + 84 * Akis(19, 30);
            Kisi("elif", x, 480, 189, SogukGece);
            Defter(new Vector2(x - 25, 411), 58, 29);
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
            Kisi("elif", 207, 500, 143 - 12 * Akis(35, 39), SogukGece);
            Kisi("umay", 292, 501, 157, SogukGece);
            Kisi("aras", 99 + 29 * Akis(19, 22), 500, 181, SogukGece);
            Vector2 el = new(176 + 22 * Akis(32, 38), 458 + 5 * Akis(34, 39));
            DrawLine(new Vector2(142, 432), el, new Color("af896e"), 6, true);
            DrawCircle(el, 4, new Color("b08b77"));
            BesKalem(new Vector2(221, 505).Lerp(new Vector2(165, 449), Akis(38, 43)));
            return;
        }

        Kisi("elif", 185, 477, 199, SogukGece);
        Masa(new Rect2(63, 470, 354, 59));
        Defter(new Vector2(198 + 29 * Akis(3, 9), 441), 108, 51);
        Balmumu(new Vector2(293, 470), new Color("89645d"));
        Kandil(new Vector2(339, 473));
    }

    private void EviAyaktaTutmak()
    {
        bool birlikte = _besEtkinSatirlar.Contains(4);
        if (Zaman < 13 || birlikte)
        {
            Dekor("oda");
            Kisi("selcen", 144, 484, 192);
            Kisi("ahu", 332 - (birlikte ? 35 * Akis(4, 12) : 0), 483, 190, SogukGece);
            Masa(new Rect2(66, 470, 347, 52));
            float x = 281 - (birlikte ? 108 * Akis(11, 17) : 0);
            Defter(new Vector2(x, 447), 84, 42);
            Kandil(new Vector2(110, 476));
            return;
        }
        Dekor("koridor");
        bool selcenGoster = _besEtkinSatirlar.Contains(5) || _besEtkinSatirlar.Contains(7) && Zaman < 17.5f;
        if (selcenGoster)
        {
            Kisi("selcen", 112 + 35 * Akis(13, 20), 472, 180);
            Kisi("narin", 248, 491, 167);
        }
        else
        {
            Kisi("ahu", 319 + 32 * Akis(13, 19), 474, 187, SogukGece);
            Kisi("suna", 253, 436, 156, SogukGece);
            Defter(new Vector2(298, 412), 55, 28);
        }
    }

    private void GuvenlikGecidi()
    {
        string kriz = BesKrizGorunumu();
        if (Zaman >= 8 && kriz is "darbe_onlendi" or "darbe_uzlasildi")
        {
            Dekor("divan");
            Kisi("aras", 230, 478, 198);
            Kisi("sungur", 345, 480, 185);
            Masa(new Rect2(66, 467, 347, 57));
            Defter(new Vector2(172, 445), 104, 43);
            Defter(new Vector2(295, 450), 68, 35);
            return;
        }
        KrizAvlusu(kriz);
        if (_besOlayi("v08_savunma"))
        {
            Kisi("cemal", 142, 480, 195, SogukGece);
            Kisi("sungur", 326, 482, 198, SogukGece);
        }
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
        float ruzgar = Mathf.Sin(OrtamZamani * 2.8f) * (ayri ? 11 : 5);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 125 : 350;
            float hareket = Mathf.Sin(OrtamZamani * 1.7f + i) * (ayri ? 12 : 2);
            if (durum == "darbe_onlendi") hareket += 19 * Mathf.Sin(OrtamZamani * .82f + i * 2);
            if (durum == "darbe_uzlasildi") hareket += (i == 0 ? -1 : 1) * 14 * Akis(8, 13);
            Color kumas = new(i == 0 || !ayri ? "7e7065" : "775461");
            DrawLine(new Vector2(x, 271), new Vector2(x, 435), new Color("66534e"), 3, true);
            Cokgen(kumas, new Vector2(x, 276), new Vector2(x + 42 + ruzgar, 280), new Vector2(x + 37 + ruzgar, 310),
                new Vector2(x, 306));
            Nobetci(new Vector2(x - 28 + hareket, 438), kumas);
            Nobetci(new Vector2(x + 41 - hareket, 449), kumas.Darkened(.12f));
        }
        if (durum == "v08_savunma")
        {
            float x = 170 + 93 * Akis(10, 16);
            DrawLine(new Vector2(x, 428), new Vector2(x + 62, 428), new Color("9b806c"), 6, true);
            Cocuk(new Vector2(x + 2, 449), new Color("807176"), 1.35f);
            Cocuk(new Vector2(x + 66, 448), new Color("807176"), 1.35f);
        }
        Kandil(new Vector2(74, 415));
        Kandil(new Vector2(412, 415));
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
            DrawCircle(new Vector2(299, 252 - 29 * gunes), 15 + 4 * gunes, new Color("ffd697", .45f + .48f * gunes));
            float x = 219 + 69 * Akis(6, 12);
            Kisi("aras", x, 486, 202, new Color("e8cbb3"));
            Vector2 el = new Vector2(223, 445).Lerp(new Vector2(x + 16, 423), Akis(2.6f, 6));
            DrawArc(el, 6, 0, Mathf.Tau, 20, new Color("e5bb6a"), 2, true);
            if (Zaman < 7) DrawLine(new Vector2(x + 20, 414), el, new Color("bc9174"), 7, true);
            return;
        }

        if (Zaman is >= 11 and < 25)
        {
            Dekor("koridor");
            float acilis = _besEtkinSatirlar.Contains(5) ? Akis(15, 19) : 0;
            DrawRect(new Rect2(175, 199, 97 - 48 * acilis, 267), new Color("4c363d"));
            DrawLine(new Vector2(178, 205), new Vector2(178, 465), new Color("916b56"), 3, true);
            Kisi("cemal", 332 - 22 * acilis, 486, 187, SogukGece);
            if (acilis > .1f) Kisi("aras", 153, 487, 181);
            return;
        }

        if (Zaman >= 25)
        {
            KrizAvlusu(BesKrizGorunumu());
            DrawRect(new Rect2(0, 0, 38, 720), new Color("4b413f"));
            DrawRect(new Rect2(441, 0, 39, 720), new Color("4b413f"));
            DrawRect(new Rect2(0, 535, 480, 185), new Color("4b413f"));
            Kisi("aras", 151 + 50 * Akis(25, 32), 502, 197, SogukGece);
            if (_besEtkinSatirlar.Contains(8)) Kisi("cemal", 399, 507, 155, SogukGece);
            return;
        }

        Dekor("oda");
        DrawRect(new Rect2(65, 235, 76, 109), new Color("91725b"));
        Doku("orhan", 66, 239, 72, 102, new Color("a68d7e"));
        Kisi("aras", 229, 473, 180, SogukGece);
        float bas = 1 - Akis(4, 8);
        for (int i = -1; i <= 1; i += 2)
            DrawLine(new Vector2(229 + i * 27, 414), new Vector2(229 + i * 9, 382 + 35 * (1 - bas)),
                new Color("a48374"), 7, true);
        Masa(new Rect2(87, 471, 320, 57));
        Kandil(new Vector2(359, 479));
        DrawArc(new Vector2(248, 471), 7, 0, Mathf.Tau, 20, new Color("e5bb6a"), 2, true);
        if (_besOlayi("elif_olum")) BesKalem(new Vector2(176, 474));
        else Defter(new Vector2(161, 441), 79, 45);
    }

    private void DagilanKagitlar(float acilma)
    {
        for (int i = 0; i < 5; i++)
        {
            float x = 238 + (i - 2) * 41 * acilma + Mathf.Sin(OrtamZamani * 2 + i) * 6;
            float y = 452 + i * 9 - (1 - acilma) * 45;
            Defter(new Vector2(x, y), 33, 18);
        }
    }

    private void BesKalem(Vector2 yer) =>
        DrawLine(yer - new Vector2(6, 0), yer + new Vector2(19, -11), new Color("7c543f"), 3, true);

    private void BesKolye(Vector2 yer, float boy)
    {
        DrawArc(yer - new Vector2(0, 3), 12 * boy, .05f, Mathf.Pi - .05f, 18, new Color("cdaa71"), 1.5f, true);
        DrawCircle(yer + new Vector2(0, 9) * boy, 3.8f * boy, new Color("a06c62"));
    }
}
