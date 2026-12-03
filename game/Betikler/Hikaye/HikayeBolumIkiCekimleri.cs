using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Color KarasuOrtusu = new("4a7c78");
    private static readonly Color AkcayOrtusu = new("944e52");

    private static readonly Dictionary<string, string> BolumIkiPortreleri = new()
    {
        ["aras_cocuk"] = "aras_cocuk", ["ahu_cocuk"] = "ahu_cocuk", ["togan_cocuk"] = "togan_cocuk",
        ["aras_genc"] = "aras_genc", ["ahu_genc"] = "ahu_genc", ["togan_genc"] = "togan_genc",
        ["selcen_genc"] = "selcen_genc"
    };

    private static readonly Dictionary<string, CekimPlani> BolumIkiPlanlari = new()
    {
        ["ch02_s01"] = Plan(48, [], [12.2f, 33], ["akcay_ovasi", "at_govde"], ["aras_genc", "togan"],
            (.9f, "nal"), (1.2f, "nal"), (2.3f, "nal"), (2.7f, "nal"), (5.1f, "nal"), (10.9f, "nal"))
            with { Sozler = [new(4, 6.2f, 0), new(7, 9, 1), new(10, 12, 2), new(15, 18, 3), new(19, 22, 3, 1),
                new(23, 25.5f, 4), new(27, 30, 5), new(36, 38.5f, 6), new(40, 42, 7), new(44, 46, 8)] },
        ["ch02_s01_04"] = Plan(9, [], [], ["akcay_ovasi", "at_govde"], ["aras_genc", "togan"],
            (1f, "nal"), (1.3f, "nal"), (3.5f, "nal"), (4f, "nal"), (6f, "nal")),
        ["ch02_s02"] = Plan(47, [], [12.2f, 27.5f], ["carsi_gun", "saray_onu"], ["deniz", "cemal", "aras", "alper"],
            (1.3f, "metal"), (2.1f, "kopuz"), (2.8f, "kopuz"), (8.5f, "kopuz"))
            with { Sozler = [new(4, 6, 0), new(7, 9, 1), new(10, 12, 2), new(15, 18, 3), new(19, 21, 4),
                new(23, 25, 5), new(30, 32.5f, 6), new(33.2f, 36, 6, 1), new(38, 40, 7), new(42, 44.5f, 8)] },
        ["ch02_s02_07"] = Plan(38, [], [21], ["carsi_gun", "akcay_ovasi"], ["deniz", "cemal", "aras"],
            (1.2f, "kopuz"), (4.5f, "kopuz"), (8.5f, "kopuz"), (12.5f, "kopuz"))
            with { Sozler = [new(3, 5.5f, 0), new(7, 9.5f, 0, 1), new(11, 13.5f, 0, 2), new(15, 17.5f, 0, 3),
                new(23, 25.5f, 1), new(27, 29.5f, 2), new(31, 33.5f, 3), new(34.5f, 37, 4)] },
        ["ch02_s03"] = Plan(36, [6, 10, 13, 20, 24, 27, 31], [16.5f], ["saray_onu", "kabul"],
            ["ahu", "aras", "selcen", "suna", "alper"], (2f, "kapi"), (2.6f, "nal")),
        ["ch02_s04"] = Plan(122, [23, 27, 32, 50, 55, 61, 66, 72, 97, 108, 113], [12, 41, 80, 91],
            ["saray_bahcesi", "saray_onu", "at_govde"], ["aras", "ahu", "aras_cocuk", "ahu_cocuk", "togan_cocuk",
                "aras_genc", "ahu_genc", "togan_genc", "alper"], (19f, "nal"), (78f, "nal"), (79f, "nal")),
        ["ch02_s05"] = Plan(72, [4, 8, 13, 23, 27, 31, 35, 63], [19, 41, 47, 53, 56, 59],
            ["sofra", "dugun", "kabul", "misafir_odasi"], ["aras", "selcen", "aras_genc", "selcen_genc", "orhan", "kutalmis"],
            (2.3f, "metal"), (33f, "metal"), (60.5f, "metal")),
        ["ch02_s05_04"] = Plan(30, [4, 8, 17, 21, 25], [13], ["sofra", "arsiv"], ["aras", "selcen", "selim"]),
        ["ch02_s06"] = Plan(62, [5, 10, 19, 23, 27, 38, 42, 47, 51, 56], [15, 31, 45, 58.8f],
            ["kabul", "misafir_odasi"], ["aras", "selcen", "selim", "kutalmis"],
            (15.8f, "tas"), (34.2f, "tas"), (55.2f, "tas"), (59.6f, "kapi")),
        ["ch02_s07"] = Plan(34, [5, 10, 14, 19, 24], [13, 28], ["elcilik_odasi"],
            ["aras", "ahu", "suna", "alper", "savci", "sungur", "elif"]),
        ["ch02_s08"] = Plan(36, [5, 10, 14, 24, 27], [18, 29.4f], ["elcilik_odasi"],
            ["aras", "ahu", "suna", "elif", "selcen"], (32.5f, "kapi")),
    };

    internal static HikayeSatir[] SahneReplikleri(HikayeSahne sahne)
    {
        if (sahne.Id != "ch02_s05_04")
            return sahne.Satirlar.Where(satir => satir.KonusanId != null || satir.KonusanBasligi != null).ToArray();

        return sahne.Satirlar.SelectMany(satir => Regex.Matches(satir.Metin, @"(ARAS|SELCEN|SELİM): ([^—]+)")
            .Select(eslesme => satir with
            {
                KonusanId = eslesme.Groups[1].Value == "SELİM" ? "selim" : eslesme.Groups[1].Value.ToLowerInvariant(),
                Metin = eslesme.Groups[2].Value.Trim()
            })).ToArray();
    }

    private void BolumIkisiniCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "ch02_s01": OvadaAtlar(kok, oran); break;
            case "ch02_s01_04": YokusAsagi(); break;
            case "ch02_s02": CarsidaKahkaha(kok, oran); break;
            case "ch02_s02_07": EskiTurku(); break;
            case "ch02_s03": KarasuHeyeti(kok, oran); break;
            case "ch02_s04": BahcedekiSoz(kok, oran); break;
            case "ch02_s05": DugunHatirasi(kok, oran); break;
            case "ch02_s05_04": CicekVeHarita(); break;
            case "ch02_s06": Satranc(kok, oran); break;
            case "ch02_s07": ElcilikMasasi(kok, oran); break;
            case "ch02_s08": KizilGecitTalebi(kok, oran); break;
        }
    }

    private void OvadaAtlar(Vector2 kok, float oran)
    {
        Dekor("akcay_ovasi");
        Yapraklar();
        if (Zaman < 12.2f)
        {
            float akis = Akis(0, 11.8f);
            Atli("aras_genc", 11 + 113 * akis, 525 - 8 * akis, .67f, .70f, new Color("b6b59c"));
            Atli("togan", 134 + 138 * akis, 480 + 14 * akis, .62f, .89f - .7f * akis, new Color("d0b293"));
            return;
        }

        if (Zaman >= 33)
        {
            Kamera(kok, oran, new Vector2(240, 393), 1.14f);
            Dekor("akcay_ovasi");
        }
        Atli("aras_genc", 68, 546, .73f, 0, new Color("b6b59c"));
        Atli("togan", 260, 528, .73f, 0, new Color("d0b293"));
        if (Zaman < 30)
        {
            var omuz = new Vector2(331, 436);
            DrawLine(omuz, omuz + new Vector2(47 * Akis(13, 17), -16 * Akis(13, 17)), new Color("846950"), 5, true);
        }
        Kuslar();
    }

    private void YokusAsagi()
    {
        Dekor("akcay_ovasi");
        float yol = Akis(.4f, 8);
        Atli("aras_genc", 7 + 177 * yol, 465 + 35 * yol, .60f, .7f, new Color("b6b59c"));
        Atli("togan", 123 + 237 * yol, 450 + 45 * yol, .60f, 1, new Color("d0b293"));
        var dizgin = new Vector2(170 + 237 * yol, 382 + 45 * yol);
        DrawLine(dizgin, dizgin + new Vector2(14, 9 * Akis(3, 4.8f)), new Color("d8b789"), 2, true);
        Otlar();
    }

    private void Atli(string id, float x, float zemin, float olcek, float gidis, Color binici)
    {
        float faz = OrtamZamani * 15;
        float sekme = Mathf.Sin(faz * 2) * 3f * gidis;
        float y = zemin - 169 * olcek + sekme;
        for (int i = 0; i < 4; i++)
        {
            float adim = Mathf.Sin(faz + (i % 2 == 0 ? 0 : Mathf.Pi) + i * .28f) * 30 * gidis;
            float bag = (i < 2 ? 51 : 143) + i % 2 * 13;
            Vector2 ust = new(x + bag * olcek, y + 100 * olcek);
            Vector2 diz = ust + new Vector2(adim * .45f, 27) * olcek;
            Vector2 nal = ust + new Vector2(adim, 63 - Mathf.Max(0, Mathf.Cos(faz + i * 1.6f)) * 21 * gidis) * olcek;
            Color tuy = i % 2 == 0 ? new("644638") : new("493631");
            DrawLine(ust, diz, tuy, 11 * olcek, true);
            DrawLine(diz, nal, tuy, 8 * olcek, true);
            DrawLine(nal, nal + new Vector2(8, 0) * olcek, new Color("2e292d"), 6 * olcek, true);
        }

        Doku("at_govde", x, y, 213 * olcek, 169 * olcek);
        Texture2D portre = _dokular[id];
        var portreAlani = new Rect2(0, 0, portre.GetWidth(), portre.GetHeight() * .56f);
        DrawTextureRectRegion(portre, new Rect2(x + 63 * olcek, y - 47 * olcek, 61 * olcek, 89 * olcek),
            portreAlani, binici);
        Vector2 el = new(x + 105 * olcek, y + 31 * olcek);
        var uzengi = new Vector2(x + 94 * olcek, y + 96 * olcek);
        DrawLine(el, new Vector2(x + 184 * olcek, y + 44 * olcek), new Color("d4ae85"), 1.5f, true);
        DrawLine(new Vector2(x + 99 * olcek, y + 58 * olcek), uzengi, new Color("3c3337"), 8 * olcek, true);
    }

    private void CarsidaKahkaha(Vector2 kok, float oran)
    {
        bool avluda = Zaman >= 12.2f;
        Kamera(kok, oran, new Vector2(240, Zaman >= 27.5f ? 389 : 360), Zaman >= 27.5f ? 1.08f : 1);
        Dekor(avluda ? "saray_onu" : "carsi_gun");
        Kisi("deniz", 101, 524, 158);
        float egil = Akis(13.5f, 15) * (1 - Akis(15.3f, 17));
        Kisi("cemal", 245, 536, 170 - 21 * egil);
        if (avluda) Kisi("aras", 452 - 76 * Akis(12.2f, 16), 529, 169);
        if (avluda && Zaman < 28) Kisi("alper", 445, 438, 93, new Color("a69680"));
        Kopuz(new Vector2(123, 457), Akis(0, 3) * (1 - Akis(11.5f, 14)));
        if (!avluda)
        {
            for (int i = 0; i < 3; i++)
            {
                var yer = new Vector2(321 + i * 39, 453 + i % 2 * 20);
                DrawCircle(yer, 15, new Color("9b6854"));
                float parlak = .3f + .18f * Mathf.Sin(OrtamZamani * 2 + i);
                DrawArc(yer, 12, 3.3f, 5.1f, 16, new Color("ffe9a7", parlak), 2, true);
            }
        }
    }

    private void EskiTurku()
    {
        Dekor(Zaman < 21 ? "carsi_gun" : "akcay_ovasi");
        Kisi("deniz", 108, 526, 169);
        Kisi("cemal", 254, 539, 163);
        Kisi("aras", 395, 534, 174);
        Kopuz(new Vector2(129, 454), 1 - Akis(19, 23));
    }

    private void Kopuz(Vector2 yer, float calis)
    {
        DrawCircle(yer, 16, new Color("bb8255"));
        DrawCircle(yer + new Vector2(-1, -1), 9, new Color("714c42"));
        DrawLine(yer, yer + new Vector2(39, -35), new Color("a4704d"), 9, true);
        DrawLine(yer, yer + new Vector2(39, -35), new Color("ecd0a0"), 1, true);
        float tel = Mathf.Sin(OrtamZamani * 24) * 3 * calis;
        DrawLine(yer + new Vector2(-4, -9), yer + new Vector2(12 + tel, -4), new Color("ccaa89"), 4, true);
    }

    private void KarasuHeyeti(Vector2 kok, float oran)
    {
        bool iceri = Zaman >= 16.5f;
        Kamera(kok, oran, new Vector2(240, iceri ? 392 : 360), iceri ? 1.06f : 1);
        Dekor(iceri ? "kabul" : "saray_onu");
        if (!iceri)
        {
            Sancak(71 + 51 * Akis(0, 5), 345, KarasuOrtusu);
            Kisi("alper", 423, 431, 96);
            Kisi("suna", 57, 454, 115);
        }
        float adim = Akis(0, 6);
        Kisi("ahu", 190 - 71 * adim, 540, 174);
        Kisi("aras", 262, 526, 173);
        float selam = Akis(19, 21.1f) * (1 - Akis(23, 24.5f));
        Kisi("selcen", 388, 535, 174);
        if (iceri)
            DrawLine(new Vector2(137, 454), new Vector2(140 + 12 * selam, 485 - 22 * selam), new Color("b48b77"), 5, true);
    }

    private void BahcedekiSoz(Vector2 kok, float oran)
    {
        if (Zaman < 12)
        {
            float odak = Akis(3, 9);
            Kamera(kok, oran, new Vector2(240 + 49 * odak, 360 + 46 * odak), 1 + .38f * odak);
            Dekor("saray_bahcesi");
            Kisi("aras", 196, 535, 158);
            Kisi("ahu", 382 - 35 * Akis(.5f, 5.6f), 530, 157);
            DrawLine(new Vector2(352 - 16 * odak, 454), new Vector2(347 - 36 * odak, 478), new Color("cfa28e"), 6, true);
        }
        else if (Zaman < 41)
        {
            Dekor("saray_bahcesi");
            DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color("e7ba71", .12f));
            float tirman = Akis(13, 23);
            float ahuX = 115 + 45 * Akis(27, 38);
            float ahuY = 521 - 136 * tirman + 136 * Akis(28, 37);
            Kisi("ahu_cocuk", ahuX, ahuY, 104);
            if (Zaman is >= 14 and < 33)
                DrawLine(new Vector2(ahuX - 12, ahuY - 63), new Vector2(97, ahuY - 80), new Color("a47862"), 5, true);
            Kisi("aras_cocuk", 227 - 52 * Akis(13, 17), 528, 115);
            Kisi("togan_cocuk", 394 - 56 * Akis(14, 22), 537, 102);
            var oyuncak = new Vector2(387 - 58 * Akis(13.5f, 21), 505);
            Cokgen(new Color("9a6d4e"), oyuncak + new Vector2(-19, 5), oyuncak + new Vector2(-5, 0),
                oyuncak + new Vector2(8, -13), oyuncak + new Vector2(16, -8), oyuncak + new Vector2(14, 8),
                oyuncak + new Vector2(2, 9), oyuncak + new Vector2(-2, 16), oyuncak + new Vector2(-17, 15));
            if (Zaman > 34)
            {
                var yer = new Vector2(245, 516);
                for (int i = -1; i <= 1; i++)
                    DrawLine(yer, yer + new Vector2(i * 30, i == 0 ? 32 : -12), new Color("594c46"), 2, true);
                HatiraTasi(yer, 8);
            }
        }
        else if (Zaman < 80)
        {
            Kamera(kok, oran, new Vector2(240, 383), 1.08f);
            Dekor("saray_onu");
            Kisi("aras_genc", 137, 532, 163);
            Kisi("ahu_genc", 314, 534, 157);
            Kisi("alper", 405, 458, 99);
            float ver = Akis(43, 51);
            Vector2 bulusma = new(190 + 54 * ver, 459);
            DrawLine(new Vector2(176, 453), bulusma, new Color("b29a76"), 7, true);
            DrawLine(new Vector2(271, 446), bulusma + new Vector2(4, 1), new Color("88776d"), 7, true);
            HatiraTasi(bulusma + new Vector2(0, 14), 9);
        }
        else if (Zaman < 91)
        {
            Dekor("saray_onu");
            float uzaklas = Akis(80, 90.2f);
            Atli("alper", 235 + 167 * uzaklas, 448 - 36 * uzaklas, .45f - .19f * uzaklas, .9f, new Color("aa9284"));
            Kisi("aras_genc", 121, 531, 162);
            Kisi("togan_genc", 268, 530, 139);
            Vector2 armut = new(223 - 35 * Akis(85, 89), 465);
            DrawCircle(armut, 8, new Color("b3a661"));
            DrawCircle(armut - new Vector2(0, 6), 5, new Color("b3a661"));
            DrawLine(armut - new Vector2(1, 10), armut + new Vector2(1, -13), new Color("604937"), 2, true);
        }
        else
        {
            Kamera(kok, oran, new Vector2(240, 408), 1.13f);
            Dekor("saray_bahcesi");
            Kisi("aras", 130, 534, 175);
            Kisi("ahu", 341, 533, 174);
            float aktar = Akis(101, 107);
            Vector2 yer = new(282 - 71 * aktar, 453 + 14 * aktar);
            DrawLine(new Vector2(315, 431), yer, new Color("a27869"), 6, true);
            DrawLine(new Vector2(167, 442), new Vector2(190 + 20 * aktar, 470), new Color("ae7d63"), 6, true);
            HatiraTasi(yer + new Vector2(0, 11), 10);
            DrawArc(new Vector2(184, 471), 4.5f, 0, Mathf.Tau, 14, new Color("edbb73"), 1.7f, true);
        }
        Yapraklar();
    }

    private void HatiraTasi(Vector2 yer, float boy)
    {
        DrawLine(yer + new Vector2(-2, -boy * 2.5f), yer + new Vector2(2, -boy / 2), new Color("64443a"), 2, true);
        DrawCircle(yer, boy, new Color("b1a699"));
        for (int i = -1; i <= 1; i++)
            DrawLine(yer + new Vector2(i * boy * .34f, -boy * .36f), yer + new Vector2(i * boy * .34f + 1.2f, boy * .28f),
                new Color("63575a"), 1.4f, true);
    }

    private void DugunHatirasi(Vector2 kok, float oran)
    {
        if (Zaman < 19 || Zaman >= 59)
        {
            Dekor("sofra");
            Kisi("aras", 120, 506, 164);
            Kisi("selcen", 332, 503, 171);
            Masa(new Rect2(141, 477, 178, 49));
            DrawRect(new Rect2(239, 471, 42, 18), new Color("684b50"));
            DrawRect(new Rect2(245, 473, 30, 10), new Color("9f7662"));
            Kolye(Zaman < 19 ? new Vector2(260, 470) : new Vector2(332, 409));
            Kandil(new Vector2(161, 475));
            return;
        }
        if (Zaman < 41)
        {
            Kamera(kok, oran, new Vector2(240, 391), 1.08f);
            Dekor("dugun");
            Kisi("orhan", 62, 434, 109);
            Kisi("kutalmis", 405, 435, 112);
            float yaklas = Akis(21, 27);
            Kisi("aras_genc", 140 + 64 * yaklas, 530, 174);
            Kisi("selcen_genc", 329, 529, 175);
            Kolye(new Vector2(328, 425));
            DrawLine(new Vector2(171 + 64 * yaklas, 445), new Vector2(183 + 116 * yaklas, 450 - 29 * yaklas),
                new Color("c5a081"), 5, true);
            Cicek(new Vector2(67, 545), new Color("dab3a6"));
            Cicek(new Vector2(403, 543), new Color("dec19f"));
            return;
        }

        string dekor = Zaman < 47 ? "sofra" : Zaman < 53 ? "misafir_odasi" : "kabul";
        Kamera(kok, oran, new Vector2(240, 397), 1.08f);
        Dekor(dekor);
        Kisi("aras_genc", 124, 500, Zaman is >= 47 and < 53 ? 136 : 164);
        Kisi("selcen_genc", 326, 503, Zaman is >= 53 and < 56 ? 169 + Mathf.Sin(OrtamZamani * 10) * 3 : 169);
        Masa(new Rect2(91, 481, 298, 67));
        if (Zaman < 47)
        {
            Kase(new Vector2(123, 492)); Kase(new Vector2(339, 492));
            for (int i = 0; i < 16; i++)
                DrawCircle(new Vector2(315 + (i * 41 % 112), 224 + Mathf.PosMod(i * 37 + OrtamZamani * 23, 156)),
                    1.2f, new Color("e6decb", .8f));
        }
        else if (Zaman < 53) { Kase(new Vector2(199 - 46 * Akis(47, 51), 488)); Kandil(new Vector2(274, 477)); }
        else if (Zaman < 56) Kase(new Vector2(242, 492));
        else
        {
            Defter(new Vector2(181, 472), 112, 43);
            HaritaCizgileri(new Vector2(188, 477), .31f);
        }
    }

    private void Kolye(Vector2 yer)
    {
        DrawArc(yer, 16, .08f, 3.06f, 20, new Color("e3b079"), 2, true);
        DrawCircle(yer + new Vector2(0, 17), 4.5f, new Color("ae6670"));
    }

    private void Cicek(Vector2 yer, Color renk)
    {
        DrawLine(yer, yer + new Vector2(4, -19), new Color("70825b"), 2, true);
        for (int i = 0; i < 5; i++)
        {
            float aci = i * Mathf.Tau / 5;
            DrawCircle(yer + new Vector2(4, -20) + new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)) * 4, 3, renk);
        }
    }

    private void CicekVeHarita()
    {
        bool cicek = Zaman < 13;
        Dekor(cicek ? "sofra" : "arsiv");
        Kisi("aras", 140, 520, 158);
        Kisi(cicek ? "selcen" : "selim", 340, 516, 166);
        Masa(new Rect2(110, 474, 252, 64));
        var kagit = new Vector2(188, 464);
        Defter(kagit, 112, 39);
        if (cicek) Cicek(kagit + new Vector2(47, 19), new Color("b27869"));
        else HaritaCizgileri(kagit + new Vector2(6, 1), .35f);
    }

    private void Satranc(Vector2 kok, float oran)
    {
        if (Zaman < 15)
        {
            Dekor("kabul");
            Kisi("kutalmis", 298 - 34 * Akis(1, 5), 519, 184);
            Kisi("selcen", 145 + 25 * Akis(1, 4.5f), 535, 176);
            float eslik = Akis(1.8f, 4.3f) * (1 - Akis(5.7f, 7.5f));
            DrawLine(new Vector2(266 - 34 * Akis(1, 5), 434), new Vector2(258 - 61 * eslik, 455),
                new Color("856b53"), 6, true);
            Kolye(new Vector2(165 + 25 * Akis(1, 4.5f), 435));
            return;
        }
        if (Zaman is >= 31 and < 45)
        {
            Dekor("misafir_odasi");
            DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color(Karanlik, .55f));
            SatrancTahtasi(new Vector2(106, 221), new Vector2(34, 34));
            return;
        }

        Kamera(kok, oran, new Vector2(240, 389), 1.08f);
        Dekor("misafir_odasi");
        Kisi("aras", 113, 515, 171);
        Kisi("kutalmis", 344, 507, 174);
        if (Zaman > 58.8f) Kisi("selim", 438 - 17 * Akis(58.8f, 61.2f), 440, 108);
        Masa(new Rect2(109, 463, 262, 79));
        SatrancTahtasi(new Vector2(202, 466), new Vector2(10, 3.3f));
        Kandil(new Vector2(158, 474));
    }

    private void SatrancTahtasi(Vector2 sol, Vector2 kare)
    {
        float cerceve = Mathf.Min(5, kare.Y / 2);
        float tasBoyu = Mathf.Min(kare.X, kare.Y * 2.2f);
        DrawRect(new Rect2(sol - Vector2.One * cerceve, kare * 8 + Vector2.One * (2 * cerceve)), new Color("4a3234"));
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                DrawRect(new Rect2(sol + new Vector2(x, y) * kare, kare),
                    (x + y) % 2 == 0 ? new Color("d9bd8f") : new Color("876353"));
        for (int i = 0; i < 4; i++)
        {
            Tas(sol + new Vector2(i + 2.5f, 1.5f) * kare, tasBoyu, new Color("453438"));
            if (i != 2) Tas(sol + new Vector2(i + 2.5f, 6.5f) * kare, tasBoyu, Krem);
        }
        Tas(sol + new Vector2(4.5f, 6.5f - 2 * Akis(33.1f, 35f)) * kare, tasBoyu, Krem);
        Tas(sol + new Vector2(3.5f, 4.5f - Akis(53, 55.5f)) * kare, tasBoyu, new Color("453438"));
    }

    private void Tas(Vector2 yer, float kare, Color renk)
    {
        DrawRect(new Rect2(yer + new Vector2(-.24f, .13f) * kare, new Vector2(.48f, .12f) * kare), renk);
        DrawCircle(yer, kare * .18f, renk);
        DrawCircle(yer - new Vector2(0, kare * .16f), kare * .12f, renk);
    }

    private void ElcilikMasasi(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, Zaman is >= 13 and < 28 ? 403 : 366), Zaman is >= 13 and < 28 ? 1.12f : 1);
        Dekor("elcilik_odasi");
        if (Zaman < 13)
        {
            Kisi("suna", 103, 495, 145);
            Kisi("ahu", 381, 492, 157);
            Kisi("aras", 242, 470, 140);
        }
        else if (Zaman < 28)
        {
            Kisi("savci", 91, 492, 138);
            Kisi("sungur", 199, 478, 135);
            Kisi("alper", 305, 487, 136);
            Kisi("ahu", 406, 497, 151);
        }
        else
        {
            Kisi("aras", 156, 506, 170);
            Kisi("elif", 348, 502, 167);
        }
        Masa(new Rect2(78, 486, 324, 58));
        DrawRect(new Rect2(86, 481, 150, 29), AkcayOrtusu);
        DrawRect(new Rect2(243, 481, 150, 29), KarasuOrtusu);
        Defter(new Vector2(118, 480), 72, 26);
        Defter(new Vector2(277, 479), 66, 26);
        DrawCircle(new Vector2(318, 495), 5, new Color("9b5258"));
    }

    private void KizilGecitTalebi(Vector2 kok, float oran)
    {
        if (Zaman >= 29.4f)
        {
            Dekor("elcilik_odasi");
            DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color(Karanlik, .5f));
            Masa(new Rect2(56, 252, 370, 273));
            Defter(new Vector2(80, 266), 315, 201);
            HaritaCizgileri(new Vector2(87, 281), 1);
            Vector2 gecit = new(232, 379);
            DrawArc(gecit + new Vector2(7, 11), 20, .18f, Mathf.Tau - .2f, 24, new Color("4d3534", .7f), 5, true);
            DrawArc(gecit, 17, .18f, Mathf.Tau - .2f, 24, new Color("dfaf6d"), 4, true);
            var font = _metin.GetThemeFont("font");
            DrawString(font, new Vector2(166, 425), "Kızıl Geçit", HorizontalAlignment.Center, 142, 20, new Color("523837"));
            return;
        }

        Kamera(kok, oran, new Vector2(240, Zaman >= 18 ? 402 : 366), Zaman >= 18 ? 1.12f : 1);
        Dekor("elcilik_odasi");
        Kisi("suna", 77, 492, 149);
        Kisi("aras", 189, 499, 169);
        Kisi("elif", 289, 481, 140);
        Kisi("ahu", 403, 509, 157);
        Masa(new Rect2(65, 476, 338, 60));
        Defter(new Vector2(127, 472), 73, 30);
        Defter(new Vector2(249, 471), 73, 30);
        DrawCircle(new Vector2(181, 489), 7, new Color("984b4f"));
        DrawCircle(new Vector2(307, 488), 7, new Color("487477"));
        if (Zaman >= 18)
        {
            DrawLine(new Vector2(148, 479), new Vector2(173, 479), KoyuYazi, 1.3f, true);
            DrawLine(new Vector2(270, 479), new Vector2(295, 479), KoyuYazi, 1.3f, true);
        }
        if (Zaman >= 27.5f)
            DrawLine(new Vector2(433, 456), new Vector2(389, 481), new Color("c3977e"), 6, true);
    }

    private void HaritaCizgileri(Vector2 yer, float olcek)
    {
        Vector2 N(float x, float y) => yer + new Vector2(x, y) * olcek;
        Cokgen(new Color("b08b6c"), N(0, 0), N(142, 6), N(159, 75), N(127, 140), N(9, 159));
        Cokgen(new Color("7f9284"), N(145, 8), N(300, 0), N(303, 160), N(127, 140), N(159, 75));
        DrawPolyline([N(5, 28), N(90, 57), N(146, 95), N(207, 91), N(284, 133)], new Color("596f74"), 3 * olcek, true);
        DrawPolyline([N(90, 155), N(104, 114), N(146, 95), N(181, 63), N(245, 32)], new Color("865a48"), 2 * olcek, true);
        DrawCircle(N(52, 62), 6 * olcek, new Color("854d4b"));
        DrawCircle(N(235, 108), 6 * olcek, new Color("405e59"));
    }
}
