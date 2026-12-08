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
    private static readonly Color KaraTas = new("453438");

    private static readonly Dictionary<string, string> BolumIkiPortreleri = new()
    {
        ["aras_cocuk"] = "aras_cocuk", ["ahu_cocuk"] = "ahu_cocuk", ["togan_cocuk"] = "togan_cocuk",
        ["aras_genc"] = "aras_genc", ["ahu_genc"] = "ahu_genc", ["togan_genc"] = "togan_genc",
        ["selcen_genc"] = "selcen_genc", ["deniz_yasli"] = "deniz_yasli"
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
        Atli("togan", 260, 528, .73f, 0, new Color("d0b293"), Jest(13, 15, 24, 28));
        Kuslar();
    }

    private void YokusAsagi()
    {
        Dekor("akcay_ovasi");
        float yol = Akis(.4f, 8);
        Atli("aras_genc", 7 + 177 * yol, 465 + 35 * yol, .60f, .7f, new Color("b6b59c"));
        Atli("togan", 123 + 237 * yol, 450 + 45 * yol, .60f, 1, new Color("d0b293"), dizginVurusu: Jest(2.8f, 3.45f, 3.65f, 4.5f));
        Otlar();
    }

    private void Atli(string id, float x, float zemin, float olcek, float gidis, Color binici,
        float isaret = 0, float dizginVurusu = 0)
    {
        float faz = OrtamZamani * 15;
        float sekme = Mathf.Sin(faz * 2) * 3f * gidis;
        float y = zemin - 169 * olcek + sekme;
        ZeminGolgesi(new Vector2(x + 106 * olcek, zemin - 4 * olcek), 205 * olcek, 26 * olcek);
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
        if (id == null) return;
        if (_govdeDokusu != null)
        {
            var poz = OyuncuPozu(id, x + 93 * olcek, y + 85 * olcek, 134 * olcek, binici,
                sol: new(new Vector2(x + (109 + 8 * dizginVurusu) * olcek, y + (22 + 10 * dizginVurusu) * olcek),
                    Yon: new Vector2(.85f, .53f), Kavrama: .92f),
                sag: new(new Vector2(x + 160 * olcek, y - 4 * olcek), isaret, Vector2.Right, .18f), sabit: true);
            OyuncuGovdesiniCiz(poz, .64f);
            DrawLine(poz.Sol.Avuc, new Vector2(x + 184 * olcek, y + 44 * olcek), new Color("d4ae85"), 1.5f, true);
            DrawLine(new Vector2(x + 93 * olcek, y + 45 * olcek), new Vector2(x + 94 * olcek, y + 96 * olcek),
                new Color("3c3337"), 8 * olcek, true);
            OyuncuKolunuCiz(poz.Govde, poz.Sol);
            OyuncuKolunuCiz(poz.Govde, poz.Sag);
            return;
        }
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
        if (!avluda) KopuzluDeniz(101, 524, 158, 1);
        else Oyuncu("deniz", 101, 524, 158, sag: SelamJesti(101, 524, 158, Jest(23, 24, 27.4f, 29), 1));
        float egil = Akis(13.5f, 15) * (1 - Akis(15.3f, 17));
        Oyuncu("cemal", 245, 536, 170 - 21 * egil,
            sol: new(new Vector2(196, 457), Jest(2.9f, 4.2f, 5.8f, 7), Vector2.Left, .35f),
            sag: SelamJesti(245, 536, 170 - 21 * egil, Mathf.Max(egil, Jest(28.3f, 31f, 37, 41)), 1));
        if (avluda) Kisi("aras", 452 - 76 * Akis(12.2f, 16), 529, 169);
        if (avluda && Zaman < 28) Kisi("alper", 445, 438, 93, new Color("a69680"));
        if (!avluda)
        {
            ZeminGolgesi(new Vector2(360, 494), 136, 14);
            EsyaAlanda("bakir_tezgahi", new Rect2(296, 430, 128, 66), EsyaTonu);
            for (int i = 0; i < 3; i++)
            {
                var yer = new Vector2(321 + i * 39, 453 + i % 2 * 20);
                float parlak = .3f + .18f * Mathf.Sin(OrtamZamani * 2 + i);
                DrawArc(yer, 12, 3.3f, 5.1f, 16, new Color("ffe9a7", parlak), 2, true);
            }
        }
    }

    private void EskiTurku()
    {
        Dekor(Zaman < 21 ? "carsi_gun" : "akcay_ovasi");
        if (Zaman < 21) KopuzluDeniz(108, 526, 169, 1 - Akis(17.5f, 20.8f));
        else Oyuncu("deniz", 108, 526, 169,
            sag: new(new Vector2(161, 460), Jest(25, 27.2f, 29.4f, 30.5f), Vector2.Right, .22f));
        Oyuncu("cemal", 254, 539, 163, sol: new(new Vector2(199, 470), Jest(21.8f, 23.3f, 24.9f, 26), Vector2.Left, .22f),
            sag: new(new Vector2(307, 470), Jest(21.8f, 23.3f, 24.9f, 26), Vector2.Right, .22f));
        Oyuncu("aras", 395, 534, 174,
            sol: SelamJesti(395, 534, 174, Jest(30.3f, 31.3f, 32.4f, 34.2f) * .72f, -1));
    }

    private void KopuzluDeniz(float x, float zemin, float boy, float calis, string id = "deniz")
    {
        var govde = new Vector2(x + 7, zemin - boy * .34f + 9 * (1 - calis));
        var sap = govde + new Vector2(36, -32);
        var tel = govde + new Vector2(1, -5 + Mathf.Sin(OrtamZamani * 23) * 4 * calis);
        var deniz = Oyuncu(id, x, zemin, boy, sol: new(tel, Yon: Vector2.Right), sag: new(sap, Yon: Vector2.Up));
        Kopuz(govde, calis, avucta: true);
        EliCiz(deniz.Govde, deniz.Sol);
        EliCiz(deniz.Govde, deniz.Sag);
    }

    private void Kopuz(Vector2 yer, float calis, bool avucta = false)
    {
        // Gövdenin ortası yer'de, sap (39, -35) yönünde.
        Esya("kopuz", yer + new Vector2(0, 21), 34, EsyaTonu, .84f, yer);
        float tel = Mathf.Sin(OrtamZamani * 24) * 3 * calis;
        if (!avucta) DrawLine(yer + new Vector2(-4, -9), yer + new Vector2(12 + tel, -4), new Color("ccaa89"), 4, true);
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
        float ahuX = 190 - 71 * adim;
        float selam = Akis(19, 21.1f) * (1 - Akis(23, 24.5f));
        Oyuncu("ahu", ahuX, 540, 174, sag: SelamJesti(ahuX, 540, 174, selam, 1));
        Oyuncu("aras", 262, 526, 173, sag: new(new Vector2(327, 463), Jest(32, 33.2f, 34.1f, 35.6f), Vector2.Right, .22f));
        Kisi("selcen", 388, 535, 174);
    }

    private void BahcedekiSoz(Vector2 kok, float oran)
    {
        if (Zaman < 12)
        {
            float odak = Akis(3, 9);
            Kamera(kok, oran, new Vector2(240 + 49 * odak, 360 + 46 * odak), 1 + .38f * odak);
            Dekor("saray_bahcesi");
            Kisi("aras", 196, 535, 158);
            float ahuX = 382 - 35 * Akis(.5f, 5.6f);
            var oyuk = new Vector2(314, 433);
            float kazi = Jest(4.9f, 6.5f, 8, 9.8f);
            for (int i = 0; i < 5 && kazi > .5f; i++)
            {
                float dus = Mathf.PosMod(OrtamZamani * 1.3f + i * .21f, 1);
                DrawCircle(oyuk + new Vector2(-4 + i * 2.2f, 3 + dus * 14), 1.1f, new Color("6e5a44", 1 - dus));
            }
            var temizle = oyuk + new Vector2(4 * Mathf.Sin(OrtamZamani * 5), -2);
            Oyuncu("ahu", ahuX, 530, 157, sol: new(temizle, kazi, Vector2.Left, .18f));
        }
        else if (Zaman < 41)
        {
            Dekor("saray_bahcesi");
            DrawRect(GorunenDekorAlani(), new Color("e7ba71", .12f));
            float tirman = Akis(13, 23);
            float ahuX = 115 + 45 * Akis(27, 38);
            float ahuY = 521 - 136 * tirman + 136 * Akis(28, 37);
            var solTutamak = new Vector2(ahuX - 24, ahuY - 46);
            var sagTutamak = new Vector2(ahuX + 19, ahuY - 54);
            float tirmanis = Jest(13, 15, 27.5f, 32);
            Oyuncu("ahu_cocuk", ahuX, ahuY, 104, sol: new(solTutamak, tirmanis, Vector2.Up, .85f),
                sag: new(sagTutamak, tirmanis, Vector2.Up, .9f));
            float arasX = 227 - 52 * Akis(13, 17);
            var aras = Oyuncu("aras_cocuk", arasX, 528, 115,
                sol: new(new Vector2(arasX - 32, 464), Jest(13, 16, 18, 20), Vector2.Up, .16f),
                sag: new(new Vector2(arasX + 33, 491), Jest(32, 35, 36.3f, 39), Vector2.Right));
            float toganX = 394 - 56 * Akis(14, 22);
            var togan = Oyuncu("togan_cocuk", toganX, 537, 102,
                sol: new(new Vector2(toganX - 22, 508), .9f, Vector2.Left));
            Esya("oyuncak_at", togan.Sol.Avuc + new Vector2(-4, 21), 37, EsyaTonu);
            EliCiz(togan.Govde, togan.Sol);
            if (Zaman > 34)
            {
                // Toprağa çizilen üç ülkenin sınırı: üç oluk aynı noktada birleşir.
                var yer = new Vector2(245, 516);
                float ciz = Akis(34, 35.4f);
                for (int i = -1; i <= 1; i++)
                {
                    var uc = yer + new Vector2(i * 44, i == 0 ? 15 : -4 - 2 * i) * ciz;
                    var orta = yer.Lerp(uc, .5f) + new Vector2(0, i == 0 ? 0 : 2.5f);
                    DrawPolyline([yer, orta, uc], new Color("70543e", .9f), 3.2f, true);
                    DrawPolyline([yer + new Vector2(0, 1.8f), orta + new Vector2(0, 1.8f), uc + new Vector2(0, 1.8f)],
                        new Color("f2dcb4", .55f), 1.2f, true);
                }
                HatiraTasi(aras.Sag.Avuc.Lerp(yer, Akis(36.1f, 36.7f)), 8, yerde: Zaman >= 36.7f);
                if (Zaman < 36.7f) EliCiz(aras.Govde, aras.Sag);
            }
        }
        else if (Zaman < 80)
        {
            Kamera(kok, oran, new Vector2(240, 383), 1.08f);
            Dekor("saray_onu");
            float yaklas = Akis(41.8f, 46);
            var bulusma = new Vector2(238, 462);
            var aras = Oyuncu("aras_genc", 152 + 33 * yaklas, 532, 163,
                sag: new(bulusma - new Vector2(2, 0), Jest(43, 49.2f, 73.5f, 78), Vector2.Right));
            var ahu = Oyuncu("ahu_genc", 318 - 35 * yaklas, 534, 157,
                sol: new(bulusma + new Vector2(3, -1), Jest(46, 50, 73.5f, 77), Vector2.Left));
            Kisi("alper", 414, 516, 99, new Color("a49783"));
            HatirayiTut(aras, aras.Sag, ahu, ahu.Sol, 49.8f, 9);
        }
        else if (Zaman < 91)
        {
            Dekor("saray_onu");
            float uzaklas = Akis(80, 90.2f);
            Atli("alper", 235 + 167 * uzaklas, 448 - 36 * uzaklas, .45f - .19f * uzaklas, .9f, new Color("aa9284"));
            var aras = Oyuncu("aras_genc", 157 + 14 * Akis(83, 85), 531, 162,
                sag: new(new Vector2(220, 461), Jest(84, 86.5f, 87.1f, 90), Vector2.Right));
            var togan = Oyuncu("togan_genc", 266, 530, 139,
                sol: new(new Vector2(225, 460), Jest(83.4f, 86.5f, 87.2f, 89), Vector2.Left));
            Vector2 armut = AvuctanAvuca(togan.Sol, aras.Sag, 86.65f) - new Vector2(1, 4);
            Esya("armut", armut + new Vector2(0, 10), 17, EsyaTonu);
            EliCiz(togan.Govde, togan.Sol);
            EliCiz(aras.Govde, aras.Sag);
        }
        else
        {
            Kamera(kok, oran, new Vector2(240, 408), 1.13f);
            Dekor("saray_bahcesi");
            float yaklas = Akis(96, 100);
            var aras = Oyuncu("aras", 146 + 29 * yaklas, 534, 175,
                sag: new(new Vector2(234, 461), Jest(101, 104.2f, 107.4f, 110.5f), new Vector2(.94f, -.34f)),
                sol: new(new Vector2(173, 468), Jest(112, 114.4f, 116, 118), Vector2.Up));
            var ahu = Oyuncu("ahu", 327 - 27 * yaklas, 533, 174,
                sol: new(new Vector2(238, 458), Jest(94, 103.5f, 106, 108), Vector2.Left));
            HatirayiTut(ahu, ahu.Sol, aras, aras.Sag, 105, 10);
            if (Zaman > 113) Esya("yuzuk", aras.Sol.Avuc + new Vector2(0, 4), 11, EsyaTonu);
        }
        Yapraklar();
    }

    private void HatirayiTut(SahneOyuncusu veren, KolPozu verenKol, SahneOyuncusu alan, KolPozu alanKol,
        float aktarimAni, float boy)
    {
        Vector2 ip = AvuctanAvuca(verenKol, alanKol, aktarimAni);
        DrawLine(ip, ip + new Vector2(0, 10), new Color("9e7755"), 1.6f, true);
        HatiraTasi(ip + new Vector2(0, 10), boy);
        EliCiz(veren.Govde, verenKol);
        EliCiz(alan.Govde, alanKol);
    }

    private void HatiraTasi(Vector2 yer, float boy, bool yerde = false)
    {
        var delik = yer + new Vector2(0, -boy / 2);
        if (yerde)
        {
            ZeminGolgesi(yer + new Vector2(0, boy * .9f), boy * 2.6f, boy * .7f, .8f);
            DrawPolyline([delik, delik + new Vector2(boy * 1.4f, boy * .5f), delik + new Vector2(boy * 2.6f, boy * .2f)],
                new Color("64443a"), 1.6f, true);
        }
        else DrawLine(yer + new Vector2(-2, -boy * 2.5f), delik + new Vector2(2, 0), new Color("64443a"), 2, true);
        Esya("hatira_tasi", yer + new Vector2(0, boy), boy * 2.2f, EsyaTonu);
    }

    private void DugunHatirasi(Vector2 kok, float oran)
    {
        if (Zaman < 19 || Zaman >= 59)
        {
            Dekor("sofra");
            Oyuncu("aras", 120, 506, 164, sag: new(new Vector2(176, 463), Jest(7.7f, 8.8f, 10.4f, 12), Vector2.Right, .22f));
            Vector2 kutu = new(260, 470);
            float tak = Akis(60, 62);
            float birak = Akis(.5f, 2.3f);
            float tut = Zaman < 19 ? Jest(0, .6f, 2.4f, 4.2f) : Jest(59, 60.1f, 62, 63);
            var bugunkuSelcen = Oyuncu("selcen", 332, 503, 171, sol: new(Zaman < 19
                ? new Vector2(316, 422).Lerp(kutu, birak) : kutu.Lerp(new Vector2(330, 420), tak), tut, Vector2.Up));
            Masa(new Rect2(141, 477, 178, 49));
            ZeminGolgesi(new Vector2(260, 488), 50, 7, .7f);
            EsyaAlanda("kolye_kutusu", new Rect2(238, 461, 44, 30), EsyaTonu);
            Vector2 boyun = new(332, 409);
            Vector2 kolye = Zaman < 19 ? Zaman < 2.3f ? bugunkuSelcen.Sol.Avuc + new Vector2(0, 3) : kutu
                : Zaman is > 60.1f and < 62 ? bugunkuSelcen.Sol.Avuc + new Vector2(0, 3) : Zaman <= 60.1f ? kutu : boyun;
            Kolye(kolye, kolye == kutu ? .72f : 1);
            if (tut > .35f) EliCiz(bugunkuSelcen.Govde, bugunkuSelcen.Sol);
            Kandil(new Vector2(161, 475));
            return;
        }
        if (Zaman < 41)
        {
            Kamera(kok, oran, new Vector2(240, 391), 1.08f);
            Dekor("dugun");
            Kisi("orhan", 62, 434, 109);
            Kisi("kutalmis", 405, 435, 112);
            Esya("sofra_sinisi", new Vector2(66, 440), 104, EsyaTonu);
            Esya("sofra_sinisi", new Vector2(408, 440), 104, EsyaTonu, ayna: true);
            float yaklas = Akis(21, 27);
            float arasX = 141 + 119 * yaklas;
            var kopca = new Vector2(303, 436);
            var damat = Oyuncu("aras_genc", arasX, 530, 174,
                sag: new(kopca, Jest(25, 29, 32.6f, 35.5f), Vector2.Right, .87f));
            Oyuncu("selcen_genc", 329, 529, 175, sol: new(new Vector2(324, 452), Jest(26, 29, 33.5f, 36), Vector2.Up));
            Kolye(new Vector2(328, 430));
            if (Zaman is >= 28 and < 35) EliCiz(damat.Govde, damat.Sag);
            foreach (var vazo in new Vector2[] { new(60, 547), new(412, 545) })
            {
                ZeminGolgesi(vazo, 40, 8, .8f);
                Esya("cicek_vazosu", vazo + new Vector2(0, 2), 36, EsyaTonu);
            }
            return;
        }

        string dekor = Zaman < 47 ? "sofra" : Zaman < 53 ? "misafir_odasi" : "kabul";
        Kamera(kok, oran, new Vector2(240, 397), 1.08f);
        Dekor(dekor);
        bool hasta = Zaman is >= 47 and < 53;
        float selcenX = hasta ? 238 - 17 * Akis(47.1f, 50.3f) : 326;
        var aras = Oyuncu("aras_genc", 124, 500, hasta ? 136 : 164,
            sag: new(hasta ? new Vector2(169, 452) : new Vector2(162, 470),
                hasta ? Jest(48.6f, 50.4f, 51.2f, 52.8f) : Jest(41, 42.1f, 44f, 47), Vector2.Right));
        var selcen = Oyuncu("selcen_genc", selcenX, 503, Zaman is >= 53 and < 56 ? 169 + Mathf.Sin(OrtamZamani * 10) * 3 : 169,
            sol: new(hasta ? new Vector2(173, 450) : new Vector2(281, 468),
                hasta ? Jest(47, 50.3f, 51.4f, 53) : Jest(56, 57.2f, 58.2f, 59), Vector2.Left));
        Masa(new Rect2(91, 481, 298, 67));
        if (Zaman < 47)
        {
            Kase(new Vector2(123, 492)); Kase(new Vector2(339, 492));
            for (int i = 0; i < 16; i++)
                DrawCircle(new Vector2(315 + (i * 41 % 112), 224 + Mathf.PosMod(i * 37 + OrtamZamani * 23, 156)),
                    1.2f, new Color("e6decb", .8f));
        }
        else if (hasta)
        {
            Vector2 bardak = AvuctanAvuca(selcen.Sol, aras.Sag, 50.5f) + new Vector2(1, -7);
            Esya("bardak", bardak + new Vector2(6.5f, 13), 14, EsyaTonu);
            EliCiz(selcen.Govde, selcen.Sol);
            EliCiz(aras.Govde, aras.Sag);
            Kandil(new Vector2(274, 477));
        }
        else if (Zaman < 56) Kase(new Vector2(242, 492));
        else
        {
            Defter(new Vector2(181, 472), 112, 43);
            HaritaCizgileri(new Vector2(188, 477), .31f);
        }
    }

    private void Kolye(Vector2 yer, float olcek = 1)
    {
        EsyaAlanda("kolye", new Rect2(yer + new Vector2(-20, -2) * olcek, new Vector2(40, 30) * olcek), EsyaTonu);
    }

    private void Cicek(Vector2 yer, Color renk)
    {
        Esya("cicek", yer + new Vector2(2, 2), 16, EsyaTonu * Colors.White.Lerp(renk.Lightened(.35f), .45f));
    }

    private void CicekVeHarita()
    {
        bool cicek = Zaman < 13;
        Dekor(cicek ? "sofra" : "arsiv");
        var aras = Oyuncu("aras", 164, 520, 158,
            sag: new(new Vector2(224, 469), cicek ? Jest(8.3f, 9.8f, 10.5f, 12.6f) : Jest(20, 21.1f, 22.8f, 24), Vector2.Right));
        var konuk = Oyuncu(cicek ? "selcen" : "selim", 315, 516, 166,
            sol: new(new Vector2(252, 468), cicek ? Jest(1.5f, 4.5f, 6, 7.8f) : Jest(15, 17.5f, 19, 21), Vector2.Left));
        Masa(new Rect2(110, 474, 252, 64));
        var kagit = new Vector2(188, 464);
        Defter(kagit, 112, 39);
        if (cicek)
        {
            Vector2 kok = Zaman < 5.3f ? konuk.Sol.Avuc : Zaman is > 9.8f and < 10.6f ? aras.Sag.Avuc : kagit + new Vector2(47, 12);
            Cicek(kok, new Color("b27869"));
            if (Zaman < 5.3f) EliCiz(konuk.Govde, konuk.Sol);
            if (Zaman is > 9.8f and < 10.6f) EliCiz(aras.Govde, aras.Sag);
        }
        else HaritaCizgileri(kagit + new Vector2(6, 1), .35f);
    }

    private void Satranc(Vector2 kok, float oran)
    {
        if (Zaman < 15)
        {
            Dekor("kabul");
            float kutalmis = 298 - 36 * Akis(1, 4.3f) + 24 * Akis(4.9f, 6.7f);
            float selcen = 145 + 66 * Akis(1, 4.3f) - 28 * Akis(4.9f, 6.7f);
            float saril = Jest(1.8f, 4.05f, 4.95f, 6.8f);
            Oyuncu("kutalmis", kutalmis, 519, 184,
                sol: new(new Vector2(selcen + 15, 453), saril, Vector2.Left, .20f));
            Oyuncu("selcen", selcen, 535, 176,
                sag: new(new Vector2(kutalmis - 7, 447), saril, Vector2.Right, .20f));
            Kolye(new Vector2(selcen, 437));
            return;
        }
        if (Zaman is >= 31 and < 45)
        {
            Dekor("misafir_odasi");
            DrawRect(GorunenDekorAlani(), new Color(Karanlik, .55f));
            SatrancTahtasi(new Vector2(106, 221), new Vector2(34, 34), yakindan: true);
            return;
        }

        Kamera(kok, oran, new Vector2(240, 389), 1.08f);
        Dekor("misafir_odasi");
        var tahta = new Vector2(202, 466);
        var olcu = new Vector2(10, 3.3f);
        var arasTasi = tahta + ArasSatrancHamlesi() * olcu;
        var kutalmisTasi = tahta + IlkSatrancHamlesi() * olcu;
        var aras = Oyuncu("aras", 170, 536, 173, sag: new(arasTasi - new Vector2(2, 2),
            Jest(50.9f, 53f, 55.6f, 57), Vector2.Right, .83f));
        var kutalmisOyuncu = Oyuncu("kutalmis", 306, 532, 174, sol: new(kutalmisTasi - new Vector2(0, 2),
            Jest(15, 16.1f, 17.4f, 18.8f), Vector2.Left, .8f));
        if (Zaman > 58.8f)
        {
            float x = 438 - 17 * Akis(58.8f, 61.2f);
            Oyuncu("selim", x, 440, 108, sol: SelamJesti(x, 440, 108, Akis(59.1f, 60.4f), -1));
        }
        Masa(new Rect2(109, 463, 262, 79));
        SatrancTahtasi(tahta, olcu);
        if (Zaman is > 15.9f and < 18.2f) OyuncuKolunuCiz(kutalmisOyuncu.Govde, kutalmisOyuncu.Sol);
        if (Zaman is > 52.4f and < 56.6f) OyuncuKolunuCiz(aras.Govde, aras.Sag);
        Kandil(new Vector2(158, 474));
    }

    private Vector2 IlkSatrancHamlesi() => new(5.5f, 1.5f + Akis(16.15f, 17.35f));

    private Vector2 ArasSatrancHamlesi() => new(3.5f, 6.5f - Akis(53, 55.5f));

    private void SatrancTahtasi(Vector2 sol, Vector2 kare, bool yakindan = false)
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
            if (i is not (2 or 3)) Tas(sol + new Vector2(i + 2.5f, 1.5f) * kare, tasBoyu, KaraTas);
            if (i != 1) Tas(sol + new Vector2(i + 2.5f, 6.5f) * kare, tasBoyu, Krem);
        }
        var er = sol + new Vector2(4.5f, 1.5f + 2 * Akis(33.1f, 35f)) * kare;
        Tas(er, tasBoyu, KaraTas);
        Tas(sol + IlkSatrancHamlesi() * kare, tasBoyu, KaraTas);
        Tas(sol + ArasSatrancHamlesi() * kare, tasBoyu, Krem);
        if (yakindan && Zaman is > 32 and < 36)
        {
            float temas = Jest(32, 33.05f, 35, 36);
            var avuc = new Vector2(497, 626).Lerp(er + new Vector2(2, 1), temas);
            YakinPlandaEl("kutalmis", avuc, new Vector2(-.62f, -.78f).Normalized(), 2.6f, 380, .91f);
        }
    }

    private void Tas(Vector2 yer, float kare, Color renk)
    {
        if (renk == Krem || renk == KaraTas)
        {
            Esya(renk == Krem ? "satranc_ak" : "satranc_kara", yer + new Vector2(0, kare * .27f), kare * .52f, EsyaTonu);
            return;
        }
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
            var suna = Oyuncu("suna", 139, 495, 162,
                sag: new(new Vector2(181, 478), Jest(.35f, 2, 3, 4.1f), Vector2.Right),
                sol: new(new Vector2(102, 478), Jest(3.4f, 4.8f, 6.6f, 7.8f), Vector2.Left));
            Kisi("ahu", 381, 492, 157);
            Kisi("aras", 242, 470, 140);
            Oyuncu("alper", 317, 457, 125, sag: SelamJesti(317, 457, 125, Jest(9.6f, 10.5f, 11.4f, 12.8f), 1));
            ElcilikBelgeleri(suna);
            return;
        }
        else if (Zaman < 28)
        {
            Oyuncu("savci", 91, 492, 138, sag: new(new Vector2(141, 448), Jest(13, 14.8f, 16, 17.6f), Vector2.Right, .21f));
            Oyuncu("sungur", 199, 478, 135,
                sag: new(new Vector2(244, 445), Jest(18.3f, 20.4f, 21.4f, 22.9f), Vector2.Right, .25f));
            Oyuncu("alper", 305, 487, 136,
                sol: new(new Vector2(258, 447), Jest(12.9f, 13.8f, 14.4f, 15.7f), Vector2.Left, .24f));
            Oyuncu("ahu", 406, 497, 151,
                sol: SelamJesti(406, 497, 151, Jest(23.2f, 24.9f, 26.4f, 27.7f), -1));
        }
        else
        {
            Kisi("aras", 156, 506, 170);
            Kisi("elif", 348, 502, 167);
        }
        ElcilikBelgeleri();
    }

    private void ElcilikBelgeleri(SahneOyuncusu? suna = null)
    {
        Masa(new Rect2(78, 486, 324, 58));
        EsyaAlanda("masa_ortusu", new Rect2(86, 481, 150, 34), EsyaTonu * AkcayOrtusu.Lightened(.12f));
        EsyaAlanda("masa_ortusu", new Rect2(243, 481, 150, 34), EsyaTonu * KarasuOrtusu.Lightened(.12f));
        Defter(new Vector2(118, 480), 72, 26);
        Defter(new Vector2(277, 479), 66, 26);
        EsyaAlanda("muhur", new Rect2(312, 489, 12, 12), EsyaTonu * new Color("9b5258"));
        if (suna is { } elci)
        {
            if (Zaman < 3.4f)
            {
                Defter(elci.Sag.Avuc + new Vector2(-14, -9), 31, 16);
                EliCiz(elci.Govde, elci.Sag);
            }
            if (Zaman is >= 3.4f and < 7.2f)
            {
                Defter(elci.Sol.Avuc + new Vector2(-14, -9), 31, 16);
                EliCiz(elci.Govde, elci.Sol);
            }
        }
    }

    private void KizilGecitTalebi(Vector2 kok, float oran)
    {
        if (Zaman >= 29.4f)
        {
            Dekor("elcilik_odasi");
            DrawRect(GorunenDekorAlani(), new Color(Karanlik, .5f));
            Masa(new Rect2(56, 252, 370, 273));
            Defter(new Vector2(80, 266), 315, 201);
            HaritaCizgileri(new Vector2(87, 281), 1);
            Vector2 gecit = new(232, 379);
            DrawArc(gecit + new Vector2(7, 11), 20, .18f, Mathf.Tau - .2f, 24, new Color("4d3534", .7f), 5, true);
            DrawArc(gecit, 17, .18f, Mathf.Tau - .2f, 24, new Color("dfaf6d"), 4, true);
            float el = Akis(29.5f, 31.4f);
            var arasEli = new Vector2(324 - el * 36, 462 - el * 61);
            YakinPlandaEl("aras", arasEli, new Vector2(-.45f, -.89f).Normalized(), 3.4f, 365, .18f);
            DrawCircle(arasEli + new Vector2(-2, -2), 4, new Color("b8984f"), false, 1.6f, true);
            YakinPlandaEl("selcen", new(371, 472), new Vector2(-.94f, -.34f).Normalized(), 2.7f, 186, .22f);
            var font = _metin.GetThemeFont("font");
            DrawString(font, new Vector2(166, 425), "Kızıl Geçit", HorizontalAlignment.Center, 142, 20, new Color("523837"));
            return;
        }

        Kamera(kok, oran, new Vector2(240, Zaman >= 18 ? 402 : 366), Zaman >= 18 ? 1.12f : 1);
        Dekor("elcilik_odasi");
        var arasBelgesi = new Vector2(148, 458);
        var elifBelgesi = new Vector2(248, 448);
        var suna = Oyuncu("suna", 193, 496, 149,
            sol: new(arasBelgesi, Jest(.2f, 2.6f, 3.5f, 4.7f), Vector2.Left),
            sag: new(elifBelgesi, Jest(3.8f, 5.7f, 6.25f, 7.7f) + Jest(15.4f, 18.8f, 20.2f, 22.9f), Vector2.Right));
        var aras = Oyuncu("aras", 100, 499, 169,
            sag: new(arasBelgesi, Jest(1.3f, 3.3f, 4.45f, 6f) + Jest(21.5f, 24f, 25.7f, 27), Vector2.Right));
        var elif = Oyuncu("elif", 292, 489, 146,
            sol: new(elifBelgesi, Jest(4.8f, 5.85f, 7f, 8.5f) + Jest(17f, 19.4f, 22.4f, 25), Vector2.Left));
        Oyuncu("ahu", 403, 509, 157, sol: new(new Vector2(350, 461), Jest(25.4f, 27.4f, 28.7f, 29.4f), Vector2.Left, .20f));
        Masa(new Rect2(65, 476, 338, 60));
        var solKagit = Zaman < 6 ? AvuctanAvuca(suna.Sol, aras.Sag, 3.58f).Lerp(new Vector2(154, 476), Akis(4.45f, 6))
            : new Vector2(154, 476);
        var sagKagit = Zaman < 8.5f ? AvuctanAvuca(suna.Sag, elif.Sol, 6.02f).Lerp(new Vector2(276, 476), Akis(7, 8.5f))
            : new Vector2(276, 476);
        MuhurluSuret(solKagit, new Color("984b4f"));
        MuhurluSuret(sagKagit, new Color("487477"));
        if (Zaman >= 18)
        {
            DrawLine(new Vector2(148, 479), new Vector2(173, 479), KoyuYazi, 1.3f, true);
            DrawLine(new Vector2(270, 479), new Vector2(295, 479), KoyuYazi, 1.3f, true);
        }
        if (Zaman < 6)
        {
            EliCiz(suna.Govde, suna.Sol);
            EliCiz(aras.Govde, aras.Sag);
        }
        if (Zaman < 8.5f)
        {
            EliCiz(suna.Govde, suna.Sag);
            if (Zaman > 4.8f) EliCiz(elif.Govde, elif.Sol);
        }
    }

    private void MuhurluSuret(Vector2 avuc, Color muhur)
    {
        EsyaAlanda("suret", new Rect2(avuc + new Vector2(-13, -10), new Vector2(42, 22)), EsyaTonu);
        EsyaAlanda("muhur", new Rect2(avuc + new Vector2(13, -2), new Vector2(10, 10)), EsyaTonu * muhur.Lightened(.1f));
    }

    private void HaritaCizgileri(Vector2 yer, float olcek)
    {
        // Geçit (146, 95), Akçay kenti (52, 62), Karasu kenti (235, 108): çizimdeki yerleri koddakiyle aynıdır.
        EsyaAlanda("harita", new Rect2(yer, new Vector2(303, 160) * olcek), EsyaTonu);
    }
}
