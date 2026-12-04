using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Color AltiAkcay = new("a76555");
    private static readonly Color AltiKarasu = new("658c90");
    private static readonly Color AltiDemirhan = new("bd995f");
    private static readonly Color AltiTogan = new("7d678b");

    private void AltinCag(Vector2 kok, float oran)
    {
        bool ideal = _altiOlayi("altin_cag_ideal");
        bool ortak = ideal || _altiOlayi("uclu_onayli");
        if (Zaman < 29)
        {
            Kamera(kok, oran, new Vector2(239, 407), 1 + .12f * Akis(5, 10));
            Dekor("divan");
            AltiKisi("aras", 123, 488, 194);
            AltiKisi("suna", 249, 453, 159);
            if (ortak)
            {
                AltiKisi("batur", 319, 479, 182);
                AltiKisi("kutalmis", 411, 484, 184);
            }
            else
            {
                AltiKisi("idris", 315, 480, 181);
                AltiKisi("kemal", 406, 478, 179);
            }
            AltiKisi(_altiOlayi("elif_olum") ? "idris" : "elif", 53, 456, 153);
            Masa(new Rect2(69, 477, 345, 53));
            AltiBelge(new Vector2(194, 443), AltiAkcay);
            if (ortak)
            {
                Balmumu(new Vector2(226, 480 - 10 * Akis(11, 14)), AltiKarasu);
                Balmumu(new Vector2(204, 478 - 9 * Akis(14, 18)), AltiDemirhan);
            }
            return;
        }

        AltiCinar();
        Sancak(63, 338, AltiAkcay);
        if (ortak)
        {
            Sancak(110, 319, AltiKarasu);
            Sancak(164, 325, AltiDemirhan);
        }
        AltiKisi("aras", 299, 473, 176);
        AltiKisi("togan", 360, 469, 167);
        AltiKisi("selcen", 414, 482, 163);
        Cocuk(new Vector2(108 + 63 * Akis(29, 38), 491), AltiKarasu, 1.55f);
    }

    private void DemirTaht(Vector2 kok, float oran)
    {
        if (Zaman < 28)
        {
            Dekor("saray_onu");
            Sancak(237, 249, AltiAkcay);
            for (int i = 0; i < 6; i++)
                Nobetci(new Vector2(55 + i * 69, 461 - 7 * (i % 2)), new Color("6d6268"));
            AltiKisi("aras", 166, 483, 202);
            AltiKisi("alper", 305 - 43 * Akis(9, 14), 478, 187);
            AltiKisi("suna", 416, 493, 174);
            Cocuk(new Vector2(414, 493), new Color("886456"), 1.15f);
            return;
        }
        Kamera(kok, oran, new Vector2(246, 400), 1 + .13f * Akis(28, 33));
        Dekor(Zaman < 49 ? "divan" : "oda");
        AltiKisi("aras", 239, 477, 222);
        if (Zaman < 49)
        {
            DrawRect(new Rect2(360, 258, 76, 106), new Color("795a51"));
            DrawRect(new Rect2(365, 263, 66, 96), new Color("493c47"));
            Doku("orhan", 370, 268, 56, 86, new Color("ac8b78"));
            if (_altiEtkin.Contains(7))
                AltiKisi(_altiCanli("togan") ? "togan" : "selcen", 437 - 112 * Akis(33, 37), 476, 192);
            else
            {
                DrawRect(new Rect2(323, 403, 48, 63), new Color("73554c"));
                DrawRect(new Rect2(329, 407, 36, 40), new Color("4f4144"));
                if (_altiOlayi("elif_olum")) BesKalem(new Vector2(319, 477));
            }
        }
        Masa(new Rect2(134, 470, 208, 50));
        AltiYuzuk(new Vector2(256, 473), 1.4f);
        Kandil(new Vector2(312, 471));
    }

    private void IkiSancak()
    {
        bool gecit = Zaman < 31;
        Dekor(gecit ? "sinir_kapisi" : "elcilik_odasi");
        AltiKisi("aras", 143, 481, 195);
        AltiKisi("batur", 340, 482, 195);
        if (gecit)
        {
            Sancak(65, 294, AltiAkcay);
            Sancak(384, 299, AltiKarasu);
            float aciklik = Akis(1, 6);
            DrawRect(new Rect2(169 - 48 * aciklik, 342, 69, 99), new Color("514340"));
            DrawRect(new Rect2(243 + 48 * aciklik, 342, 69, 99), new Color("554745"));
            Araba(new Vector2(241 - 12 * Mathf.Sin(OrtamZamani * .4f), 458 + 23 * Akis(4, 12)), OrtamZamani * 1.4f, false, .66f);
            Cocuk(new Vector2(174 + 56 * Akis(6, 12), 500), Kumas[0], 1.15f);
            Cocuk(new Vector2(298 - 49 * Akis(7, 13), 492), Kumas[1], 1.18f);
            return;
        }

        AltiKisi("suna", 210, 458, 159);
        AltiKisi("savci", 267, 457, 160);
        Masa(new Rect2(74, 472, 332, 52));
        AltiBelge(new Vector2(157, 446), AltiAkcay);
        AltiBelge(new Vector2(251, 445), AltiKarasu);
        if (_altiOlayi("kutalmis_uzlasti")) AltiBelge(new Vector2(337, 456), AltiDemirhan);
    }

    private void TahtinDevri(Vector2 kok, float oran)
    {
        bool gonullu = _sahneId == "ch06_s07f";
        float yol = gonullu ? 44 : 33;
        if (Zaman >= yol)
        {
            Dekor("akcay_ovasi");
            Kuslar();
            Atli("aras_yolcu", 93 + 177 * Akis(yol, yol + 7), 480, .75f, gonullu ? .85f : .43f, Krem);
            Otlar();
            return;
        }
        if (Zaman >= (gonullu ? 32 : 12))
        {
            Dekor(gonullu ? "avlu" : "koridor");
            AltiKisi(gonullu ? "aras_yolcu" : "aras", 123 + 52 * Akis(yol - 9, yol - 2), 487, 198);
            AltiKisi("togan", 326, 484, 195);
            if (gonullu && Zaman < 36) AltiKisi("narin", 409, 468, 160);
            if (!gonullu && _altiOlayi("kutalmis_galip")) AltiKisi("kutalmis", 404, 470, 175);
            DrawRect(new Rect2(203, 442, 28, 30), new Color("836052"));
            return;
        }

        Kamera(kok, oran, new Vector2(244, 408), 1.13f);
        Dekor("divan");
        AltiKisi("aras", 153, 481, 199);
        AltiKisi("togan", gonullu ? 322 : 244, gonullu ? 480 : 456, 201);
        if (!gonullu) AltiKisi("timur", 382, 473, 176);
        else if (Zaman >= 18) AltiKisi(_altiOlayi("elif_olum") ? "idris" : "elif", 395, 464, 169);
        Masa(new Rect2(110, 469, 265, 56));
        AltiBelge(new Vector2(254, 449), gonullu ? AltiAkcay : AltiTogan);
        float devir = gonullu ? Akis(17, 21) : 0;
        AltiYuzuk(new Vector2(199 + 79 * devir, 459 - 11 * devir), 1.25f);
        if (gonullu && Zaman >= 24) AltiKisi("narin", 75, 472, 160);
    }

    private void SonHan(Vector2 kok, float oran)
    {
        if (Zaman < 17)
        {
            Dekor("saray_onu");
            float inis = Akis(1, 10);
            Sancak(232, 266 + 158 * inis, new Color(AltiAkcay, 1 - .77f * inis));
            AltiKisi("narin", 222, 472, 190);
            AltiKisi("aras", 105, 482, 185);
            AltiKisi("togan", 338, 492, 187);
            AltiKisi("suna", 403, 474, 161);
            Cocuk(new Vector2(372 + 78 * Akis(12, 17), 503), Kumas[0], 1.5f);
            return;
        }
        if (Zaman < 30)
        {
            Kamera(kok, oran, new Vector2(245, 405), 1.18f);
            Dekor("divan");
            AltiKisi("aras", 224, 475, 190);
            AltiKisi(_altiOlayi("elif_olum") ? "idris" : "elif", 405 + 49 * Akis(17, 26), 478, 154);
            Masa(new Rect2(98, 474, 285, 48));
            AltiBelge(new Vector2(361 + 50 * Akis(17, 26), 441), AltiAkcay);
            AltiYuzuk(new Vector2(243, 455 + 21 * Akis(21, 26)));
            return;
        }
        AltiCinar();
        AvluAti(84 + 175 * Akis(30, 41), 483, .69f);
        AltiKisi("cemal", 67, 477, 142);
        AltiKisi("deniz", 394, 478, 159);
        Kopuz(new Vector2(385, 460), OrtamZamani);
    }

    private void AynadakiKisi(Vector2 kok, float oran)
    {
        bool iktidar = !_altiOlayi("kirik_tac") && !_altiOlayi("son_han") && !_altiOlayi("sessiz_veda");
        string aras = iktidar ? "aras" : "aras_yolcu";
        Dekor(iktidar ? "oda" : "safak_odasi_bes");
        float yakin = Zaman < 7 ? 1.22f : 1 + .06f * Akis(7, 13);
        Kamera(kok, oran, new Vector2(241, 376), yakin);
        DrawRect(new Rect2(261, 223, 122, 205), new Color("806354"));
        DrawRect(new Rect2(269, 231, 106, 184), new Color("4e5965"));
        AltiKisi(aras, 322, 410, 143, new Color("75818d"));
        AltiKisi(aras, 172, 487, 217);
        Masa(new Rect2(89, 477, 293, 51));
        if (iktidar) AltiYuzuk(new Vector2(213 + 64 * Akis(6, 12), 472));
        else if (_altiOlayi("kirik_tac"))
            DrawLine(new Vector2(211, 469), new Vector2(222, 473), new Color("ab7c69"), 2, true);
        else if (_altiOlayi("sessiz_veda"))
            DrawRect(new Rect2(207, 444 + 21 * Akis(5, 11), 83, 16), new Color("8d625a"));
        Kandil(new Vector2(357, 470));
    }

    private void BirlikteVeyaAyri()
    {
        bool ahu = _sahneId is "ch06_s09_03" or "ch06_s09_ahu";
        bool ayrilik = _sahneId == "ch06_s09_evlilik" && _altiEtkin.Contains(1);
        Dekor(_sahneId switch
        {
            "ch06_s09_03" => "gece_bahcesi",
            "ch06_s09_ahu" => "saray_bahcesi",
            _ => ayrilik ? "misafir_odasi" : "oda"
        });
        AltiKisi("aras", 134, 486, 201, _sahneId == "ch06_s09_03" ? SogukGece : null);
        AltiKisi(ahu ? "ahu" : "selcen", 319 + (ayrilik ? 63 : -31) * Akis(7, 14), 482, 195);
        Masa(new Rect2(135, 472, 219, 54));
        if (ahu) AltiTas(new Vector2(270 - 44 * Akis(5, 9), 477));
        else BesKolye(new Vector2(293 + (ayrilik ? 35 : -27) * Akis(5, 10), 460), .65f);
        if (ayrilik) AltiBelge(new Vector2(176, 448), AltiAkcay);
        Kandil(new Vector2(105, 465));
    }

    private void KisiselKapanis(Vector2 kok, float oran)
    {
        AltiEpilogCifti(kok, oran);
        switch (_sahneId)
        {
            case "ch06_s09g1":
                if (Zaman < 17) BesKolye(new Vector2(289 - 36 * Akis(5, 9), 459), .7f);
                else
                {
                    Cocuk(new Vector2(235 + 106 * Akis(20, 32), 490), Kumas[0], 1.48f);
                    Cocuk(new Vector2(259 - 96 * Akis(21, 33), 510), Kumas[1], 1.4f);
                    Araba(new Vector2(224, 503), .12f, false, .28f);
                }
                break;
            case "ch06_s09g2":
                if (Zaman < 25) AltiTas(new Vector2(176 + 67 * Akis(4, 10), 475));
                else Kuslar();
                break;
            case "ch06_s09g3":
                Kase(new Vector2(182, 476));
                if (Zaman >= 15 && _altiCanli("cemal")) Kase(new Vector2(280, 478));
                AltiBelge(new Vector2(218, 441));
                break;
            case "ch06_s09g4":
                BesKolye(new Vector2(315 + 95 * Akis(19, 26), 430), .63f);
                AltiBelge(new Vector2(155, 438), AltiAkcay);
                break;
            case "ch06_s09g5":
                if (Zaman < 19) AltiTas(new Vector2(280, 456));
                else
                {
                    Kuslar();
                    Sancak(403, 307, AltiKarasu);
                }
                break;
            case "ch06_s09g6":
                Kase(new Vector2(156, 479));
                Kase(new Vector2(313, 479));
                AltiBelge(new Vector2(202, 446));
                BesKolye(new Vector2(308 - 22 * Akis(14, 20), 453 + 30 * Akis(14, 21)), .64f);
                break;
        }
    }

    private void AltiEpilogCifti(Vector2 kok, float oran)
    {
        var (ortam, ikinci, kesim, acik) = _sahneId switch
        {
            "ch06_s09g1" => ("oda", "saray_bahcesi", 17f, "selcen"),
            "ch06_s09g2" => ("elcilik_odasi", "saray_onu", 25f, "ahu"),
            "ch06_s09g3" => ("safak_odasi_bes", "safak_odasi_bes", 15f, "cemal"),
            "ch06_s09g4" => ("oda", "koridor", 19f, "selcen"),
            "ch06_s09g5" => ("sinir_kapisi", "saray_onu", 19f, "ahu"),
            _ => ("sofra", "sofra", 14f, "selcen")
        };
        bool son = Zaman >= kesim;
        bool ayrilik = _sahneId is "ch06_s09g4" or "ch06_s09g5";
        bool disari = _sahneId == "ch06_s09g5" || son && (_sahneId is "ch06_s09g1" or "ch06_s09g2");
        Kamera(kok, oran, new Vector2(243, 399), disari ? 1 : 1.10f);
        Dekor(son ? ikinci : ortam);
        AltiKisi("aras", _sahneId == "ch06_s09g6" && son ? 136 - 105 * Akis(14, 22) : 143, 483, 195);
        if (_sahneId != "ch06_s09g3" || son)
            AltiKisi(acik, 326 + (ayrilik ? 112 : -42) * Akis(kesim, kesim + 8), 483, 194);
        if (!disari) Masa(new Rect2(113, 472, 257, 54));
        if (!disari) Kandil(new Vector2(367, 465));
    }

    private void AltiCinar()
    {
        Dekor("vadi");
        Doku("cinar", -172, -35, 560, 576, new Color("d0bc9d"));
        Kuslar();
        Otlar();
    }

    private void YillarSonra(Vector2 kok, float oran)
    {
        if (Zaman < 16)
        {
            AltiCinar();
            float mevsim = Akis(0, 3) - Akis(4, 7);
            if (Zaman < 8)
            {
                Kamera(kok, oran, new Vector2(172, 366), 1.3f);
                DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color("9a6561", mevsim * .27f));
                for (int i = 0; i < 3; i++)
                    DrawLine(new Vector2(99 + i * 6, 365 - i * 9), new Vector2(123 + i * 6, 369 - i * 9),
                        new Color("a98b6b"), 1.5f, true);
            }
            else
            {
                AltiKisi("deniz_yasli", 294, 485, 207);
                Kopuz(new Vector2(267, 453), Mathf.Sin(OrtamZamani * 4));
            }
            return;
        }
        if (Zaman < 31)
        {
            AltiCinar();
            AltiSiyasiYankiyiCiz();
            return;
        }
        if (Zaman < 38)
        {
            Dekor("arsiv");
            bool elifVar = _altiCanli("elif");
            AltiKisi(elifVar ? "elif" : "idris", 332, 475, 189);
            Masa(new Rect2(76, 472, 333, 56));
            var kayit = new Vector2(221 - 60 * Akis(31, 36), 438);
            AltiBelge(kayit, AltiAkcay);
            if (!elifVar)
                DrawString(_metin.GetThemeFont("font"), kayit + new Vector2(8, 25), "Elif",
                    HorizontalAlignment.Left, -1, 13, new Color("694740"));
            BesKalem(new Vector2(209, 472));
            Kandil(new Vector2(101, 460));
            return;
        }
        if (Zaman < 45)
        {
            Dekor("carsi_gun");
            AltiKisi("deniz_yasli", 217, 477, 185);
            if (_altiOlayi("cemal_dost")) AltiKisi("cemal", 325, 482, 187);
            Kopuz(new Vector2(190, 443), Mathf.Sin(OrtamZamani * 5));
            Cocuk(new Vector2(367 - 75 * Akis(38, 44), 501), Kumas[1], 1.5f);
            return;
        }
        if (Zaman < 52)
        {
            Dekor("oda");
            AltiKisi("narin", 331, 481, 190);
            Masa(new Rect2(90, 468, 292, 58));
            if (_altiOlayi("aile_birlik"))
            {
                DrawRect(new Rect2(200, 440, 80, 49), new Color("765b50"));
                DrawRect(new Rect2(200, 422 + 17 * Akis(46, 51), 80, 8), new Color("a8795c"));
            }
            else
            {
                AltiBelge(new Vector2(205 - 60 * Akis(45, 51), 442));
                AltiBelge(new Vector2(243, 447));
            }
            Kandil(new Vector2(126, 465));
            return;
        }

        AltiCinar();
        float karar = Akis(54, 57);
        DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color(Karanlik, .78f * karar));
        DrawString(_metin.GetThemeFont("font"), new Vector2(0, 343), "BUYRUK",
            HorizontalAlignment.Center, 480, 58, new Color(Krem, karar));
    }

    private void AltiSiyasiYankiyiCiz()
    {
        if (_altiOlayi("altin_cag_ideal") || _altiOlayi("altin_cag_mutevazi") && _altiOlayi("uclu_onayli"))
        {
            Sancak(76, 337, AltiAkcay);
            Sancak(132, 325, AltiKarasu);
            Sancak(181, 338, AltiDemirhan);
        }
        else if (_altiOlayi("iki_sancak"))
        {
            Sancak(82, 324, AltiAkcay);
            Sancak(362, 337, AltiKarasu);
        }
        else if (_altiOlayi("kirik_tac"))
        {
            Sancak(92, 324, AltiTogan);
            AvluAti(145 + 133 * Akis(19, 29), 470, .60f);
        }
        else if (_altiOlayi("demir_taht") || _altiOlayi("altin_cag_mutevazi"))
        {
            Sancak(101, 327, AltiAkcay);
            if (_altiOlayi("demir_taht"))
            {
                Nobetci(new Vector2(182, 479), new Color("775c65"));
                Nobetci(new Vector2(381, 469), new Color("775c65"));
            }
        }
        Cocuk(new Vector2(283 + 69 * Akis(17, 28), 498), Kumas[0], 1.65f);
        Cocuk(new Vector2(263 + 67 * Akis(18, 30), 509), Kumas[1], 1.31f);
    }

    private void EpilogAlbumu(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 387), 1.12f);
        Dekor("arsiv");
        if (_sozler.Length > 0)
            Kisi(_sozler[System.Math.Min(_siradakiSoz, _sozler.Length - 1)].KonusanId, 240, 497, 253);
        Masa(new Rect2(91, 486, 294, 45));
        AltiBelge(new Vector2(201, 446), AltiAkcay);
        Kandil(new Vector2(117, 477));
    }
}
