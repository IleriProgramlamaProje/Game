using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private sealed record CekimPlani(float Sure, Replik[] Sozler, float[] Kesimler,
        string[] Dekorlar, string[] Kisiler, (float, string)[] Sesler);

    private static readonly Dictionary<string, CekimPlani> BolumBirPlanlari = new()
    {
        ["ch01_s03"] = Plan(42, [7, 11, 14, 21, 24, 33, 36, 38], [5.5f, 19, 29],
            ["cenaze", "yas_odasi"], ["aras", "narin", "togan", "deniz", "timur", "alper"],
            (5.1f, "metal"), (29.3f, "kapi")),
        ["ch01_s03_03"] = Plan(29, [2.5f, 5, 7, 14, 18, 21, 23], [11],
            ["koridor"], ["aras", "selim", "selcen"], (27f, "kapi")),
        ["ch01_s04"] = Plan(32, [6, 9, 12, 15, 22, 25, 28], [4.2f, 19],
            ["divan"], ["aras", "selim", "elif", "kemal", "timur", "idris", "cemal", "togan"], (1.1f, "kapi"), (19.6f, "metal")),
        ["ch01_s04_07"] = Plan(7, [], [], ["koridor"], ["aras", "timur", "togan"]),
        ["ch01_s05"] = Plan(29, [3, 5, 7, 12, 16, 18, 22, 25], [10],
            ["sofra"], ["aras", "selcen"], (1.5f, "metal")),
        ["ch01_s06"] = Plan(27, [4, 7, 9, 16, 20, 23], [12],
            ["kabul"], ["aras", "selim", "selcen"]),
        ["ch01_s07"] = Plan(12, [], [6.5f], ["carsi_gun", "divan"],
            ["gokce", "kaya", "demir", "cicek", "cemal", "alper", "aras"], (3f, "metal"), (3.7f, "metal")),
        ["ch01_s08"] = Plan(23, [4, 8, 15, 19], [12], ["saray_onu"],
            ["eren", "aylin", "aras", "umay", "cemal", "alper", "timur"], (13.2f, "metal")),
        ["ch01_s08_03"] = Plan(13, [2], [], ["saray_onu"], ["eren", "aras", "selim"]),
        ["ch01_s09"] = Plan(38, [4, 7, 10, 16, 18, 21, 23, 28], [12.5f, 26], ["arsiv"],
            ["elif", "aras"], (33.5f, "metal")),
    };

    private static CekimPlani Plan(float sure, float[] baslar, float[] kesimler, string[] dekorlar,
        string[] kisiler, params (float, string)[] sesler)
    {
        var sozler = baslar.Select((an, sira) => new Replik(an,
            Mathf.Min(an + 2.4f, sira + 1 < baslar.Length ? baslar[sira + 1] - .08f : sure - 1.3f), sira)).ToArray();
        return new CekimPlani(sure, sozler, kesimler, dekorlar, kisiler, sesler);
    }

    private void BolumBirSahnesiniCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "ch01_s03": Yas(kok, oran); break;
            case "ch01_s03_03": Kapi(kok, oran); break;
            case "ch01_s04": IlkBuyruk(kok, oran); break;
            case "ch01_s04_07": Selam(); break;
            case "ch01_s05": Sofra(kok, oran); break;
            case "ch01_s06": Taziye(kok, oran); break;
            case "ch01_s07": Dilekceler(); break;
            case "ch01_s08": Ekmek(kok, oran); break;
            case "ch01_s08_03": Ugurlama(); break;
            case "ch01_s09": Arsiv(kok, oran); break;
        }
    }

    private void Dekor(string id) => Doku(id, 0, 0, 480, 720);

    private void Kisi(string id, float x, float zemin, float boy, Color? ton = null)
    {
        if (_govdeDokusu != null && _mimikler.ContainsKey(id))
        {
            Oyuncu(id, x, zemin, boy, ton: ton);
            return;
        }

        float nefes = Mathf.Sin(OrtamZamani * 1.8f + x * .028f) * (boy * .009f);
        float genislik = boy * .71f;
        var renk = ton ?? new Color("cbbba9");
        if (_aktifReplik != null && _siradakiSoz < _bolumPlani.Sozler.Length)
        {
            var satir = _sozler[_bolumPlani.Sozler[_siradakiSoz].Satir];
            if ((satir.Portre ?? satir.KonusanId) == id)
            {
                renk = renk.Lerp(Colors.White, .28f);
                nefes -= Mathf.Sin(OrtamZamani * 4f) * 1.2f;
            }
        }
        var konum = new Rect2(x - genislik / 2, zemin - boy + nefes, genislik, boy);
        Doku(id, konum.Position.X, konum.Position.Y, konum.Size.X, konum.Size.Y, renk);
        if (_mimikler != null) MimikCiz(id, konum, renk);
    }

    private void Yas(Vector2 kok, float oran)
    {
        if (Zaman < 5.5f)
        {
            Dekor("cenaze");
            for (int i = 0; i < 2; i++)
                Sancak(20 + i * 437, 372 + 34 * Akis(.55f, 3), new Color("77505c"));
            Kisi("deniz", 60, 497, 127, new Color("ab9993"));
            Kisi("narin", 423, 503, 158);
            float tabut = Mathf.Lerp(-95, 186, Akis(.4f, 5.4f));
            var timur = Oyuncu("timur", tabut + 17, 527, 138, sag: new(new Vector2(tabut + 49, 490), Yon: Vector2.Right));
            var alper = Oyuncu("alper", tabut + 187, 527, 138, sol: new(new Vector2(tabut + 153, 490), Yon: Vector2.Left));
            DrawLine(new Vector2(tabut - 2, 491), new Vector2(tabut + 214, 491), new Color("44312c"), 6, true);
            Cokgen(new Color("34323a"), new(tabut + 8, 464), new(tabut + 199, 464), new(tabut + 186, 500), new(tabut + 16, 500));
            DrawLine(new Vector2(tabut + 14, 471), new Vector2(tabut + 194, 471), new Color("8b7764"), 1.6f, true);
            EliCiz(timur.Govde, timur.Sag);
            EliCiz(alper.Govde, alper.Sol);
            return;
        }

        float yakin = Zaman is >= 19 and < 29 ? 1.20f : 1.01f;
        if (_mimikYakinPlani && Zaman >= 29) Kamera(kok, oran, new Vector2(260, 404), 1.35f);
        else if (_mimikYakinPlani) Kamera(kok, oran, new Vector2(219, 406), 1.85f);
        else Kamera(kok, oran, new Vector2(240, yakin > 1.1f ? 412 : 362), yakin);
        Dekor("yas_odasi");
        float kat = Akis(6, 9) * (1 - Akis(11, 14)) + Akis(19, 23);
        float katla = Jest(5.6f, 8, 12, 14.5f) + Jest(18.5f, 21, 25, 28.5f);
        var narin = Oyuncu("narin", 150, 494, 181, sag: new(new Vector2(216, 479), katla, Vector2.Right));
        var aras = Oyuncu("aras", 271, 512, 175, sol: new(new Vector2(240, 473), Jest(18, 21, 25, 28), Vector2.Left),
            sag: new(new Vector2(337, 461), Jest(35, 37, 39, 41), Vector2.Right, .2f));
        if (Zaman >= 29)
        {
            float x = 420 - 48 * Akis(29, 36);
            Oyuncu("togan", x, 502, 154, sol: SelamJesti(x, 502, 154, Jest(33, 35, 36.8f, 38), -1));
        }
        var kasa = new Vector2(197, 492);
        Masa(new Rect2(kasa, new Vector2(118, 40)));
        Cokgen(new Color("75534f"), new(236, 470), new(259, 469), new(280, 478), new(293, 495 - kat * 5),
            new(278, 502), new(271, 491), new(269, 514), new(232, 514 - kat * 12),
            new(231, 491), new(219, 504 - kat * 7), new(205, 497), new(217, 479));
        DrawLine(new Vector2(243, 472), new Vector2(247, 507 - kat * 3), new Color("c28968"), 2, true);
        if (Zaman is >= 19 and < 29)
            DrawLine(new Vector2(240, 494), new Vector2(260, 494), new Color("eab393"), 2, true);
        if (katla > .35f) EliCiz(narin.Govde, narin.Sag);
        if (Zaman is >= 19 and < 28) EliCiz(aras.Govde, aras.Sol);
        if (Zaman > 39) DrawRect(new Rect2(327, 488, 23, 33), new Color("9c7770"));
    }

    private void Kapi(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240 + 24 * Akis(11, 15), 365), 1.02f);
        Dekor("koridor");
        if (Zaman < 11)
        {
            Oyuncu("aras", 172, 522, 184, sag: SelamJesti(172, 522, 184, Jest(5, 5.8f, 7, 8.8f), 1));
            var selim = Oyuncu("selim", 301, 516, 179, sol: new(new Vector2(262, 451), .68f, Vector2.Left));
            Vector2 kutu = selim.Sol.Avuc + new Vector2(-10, -11);
            DrawRect(new Rect2(kutu, new Vector2(26, 14)), new Color("614338"));
            DrawLine(kutu, kutu + new Vector2(26, 0), new Color("d5a65c"), 2, true);
            EliCiz(selim.Govde, selim.Sol);
        }
        else
        {
            var aras = Oyuncu("aras", 172, 522, 184, sag: new(new Vector2(203, 446), Jest(12, 14, 22, 25), Vector2.Up));
            Oyuncu("selcen", 260, 519, 170, sol: new(OmuzKonumu(aras.Govde, 1) + new Vector2(-4, 3),
                Jest(23.5f, 25.4f, 26.4f, 28), Vector2.Left, .4f));
            Vector2 ayna = new(364, 319);
            DrawCircle(ayna, 56, new Color("967255"));
            DrawCircle(ayna, 50, new Color("c3926e"));
            DrawCircle(ayna + new Vector2(-3, -12), 17, new Color("86654e"));
            Cokgen(new Color("89614d"), new(341, 347), new(349, 325), new(380, 325), new(389, 346));
            DrawArc(ayna, 44, 3.7f, 4.9f, 16, new Color("f4bc8b"), 2, true);
            DrawArc(aras.Sag.Avuc + new Vector2(0, -2), 4, 0, Mathf.Tau, 16, new Color("f4c283"), 1.8f, true);
        }
        float acil = Akis(27, 29);
        if (acil > 0)
            Cokgen(new Color("d8a26b", acil * .55f), new(244, 141), new(244 + 28 * acil, 154),
                new(287 + 38 * acil, 571), new(215, 571));
    }

    private void IlkBuyruk(Vector2 kok, float oran)
    {
        float yakin = Zaman is >= 4.2f and < 19 ? 1.13f : 1.02f;
        Kamera(kok, oran, new Vector2(240, yakin > 1.1f ? 391 : 366), yakin);
        Dekor("divan");
        Vector2 basamak = new(213, 478);
        DrawLine(basamak, basamak + new Vector2(16, -3), new Color("5e3d36"), 2, true);
        if (Zaman < 4.2f)
        {
            float acil = 1 - Akis(.3f, 3.2f);
            DrawRect(new Rect2(0, 0, 227 * acil, 645), new Color("492f31"));
            DrawRect(new Rect2(480 - 227 * acil, 0, 227 * acil, 645), new Color("492f31"));
            return;
        }
        Oyuncu("idris", 62, 441, 104, sag: new(new Vector2(86, 398), Jest(5.8f, 7, 8.2f, 9), Vector2.Up, .25f));
        Oyuncu("selim", 148, 444, 118, sag: SelamJesti(148, 444, 118, Jest(21, 22.4f, 24, 25), 1));
        Kisi("togan", 321, 446, 109);
        Kisi("timur", 408, 439, 112);
        float otur = Akis(17.5f, 20.3f);
        var aras = Oyuncu("aras", 238, 537 - 56 * otur, 151,
            sag: new(new Vector2(264, 470 - 56 * otur), Jest(17, 20, 24, 26), Vector2.Up, .42f));
        Oyuncu("kemal", 79, 552, 116, sag: new(new Vector2(117, 492), Jest(11.4f, 12.7f, 13.7f, 14.8f), Vector2.Right));
        var elif = Oyuncu("elif", 325, 533, 114, sol: new(new Vector2(314, 478), .88f, Vector2.Up));
        if (Zaman > 11) Kisi("cemal", 413, 560, 102);
        Defter(elif.Sol.Avuc + new Vector2(-8, -10), 26, 17);
        EliCiz(elif.Govde, elif.Sol);
        DrawArc(aras.Sag.Avuc, 4, 0, Mathf.Tau, 16, new Color("efbc76"), 1.7f, true);
    }

    private void Selam()
    {
        Dekor("koridor");
        Kisi("aras", 110, 514, 152, new Color("998b80"));
        float selam = Akis(.8f, 2.1f) * (1 - Akis(3.8f, 5.4f));
        Oyuncu("togan", 239, 518, 169, sag: SelamJesti(239, 518, 169, selam, 1));
        float timur = 382 - 45 * Akis(0, 2.2f) + 78 * Akis(4.8f, 7);
        Oyuncu("timur", timur, 520, 168, sol: SelamJesti(timur, 520, 168, .72f * Jest(2.4f, 3.5f, 4f, 5f), -1));
    }

    private void Sofra(Vector2 kok, float oran)
    {
        if (_mimikYakinPlani) Kamera(kok, oran, new Vector2(240, 403), 1.69f);
        else Kamera(kok, oran, new Vector2(240, Zaman >= 10 ? 403 : 364), Zaman >= 10 ? 1.17f : 1);
        Dekor("sofra");
        var aras = Oyuncu("aras", 146, 480, 169,
            sag: new(new Vector2(181, 431), Jest(4.4f, 6.4f, 8.7f, 10.4f), Vector2.Up), ton: new Color("d0a990"));
        float kaydir = Akis(0, 2.8f);
        Vector2 kagit = new(221 + 22 * kaydir, 465);
        Vector2 kase = new(315 + 15 * Akis(.7f, 2.2f), 477);
        var selcen = Oyuncu("selcen", 333, 481, 171, sol: new(kagit, Jest(.1f, .8f, 2.5f, 3.4f), Vector2.Left),
            sag: new(kase + new Vector2(10, -4), Jest(.3f, 1.1f, 2.15f, 3.2f), Vector2.Left), ton: new Color("d4b198"));
        Masa(new Rect2(71, 467, 339, 78));
        Defter(kagit - new Vector2(22, 1), 52, 20);
        Kase(new Vector2(117, 481));
        Kase(kase);
        if (Zaman is > .65f and < 2.7f) EliCiz(selcen.Govde, selcen.Sag);
        Kandil(new Vector2(274, 483));
        if (Zaman > 9)
            DrawArc(aras.Sag.Avuc, 3.1f, 0, Mathf.Tau, 16, new Color("eec58b"), 1.7f, true);
    }

    private void Taziye(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, Zaman >= 12 ? 393 : 364), Zaman >= 12 ? 1.10f : 1);
        Dekor("kabul");
        if (Zaman < 12)
        {
            var selim = Oyuncu("selim", 95, 516, 173, sag: new(new Vector2(142, 431), .9f, Vector2.Right),
                sol: new(new Vector2(104, 440), .65f, Vector2.Right));
            Oyuncu("aras", 222, 522, 195, sol: new(new Vector2(179, 450), Jest(9.6f, 11.2f, 11.8f, 12), Vector2.Left));
            MektubuCiz(selim.Sag.Avuc + new Vector2(14, -4), -.17f);
            EliCiz(selim.Govde, selim.Sag);
            Masa(new Rect2(241, 491, 165, 58));
            Kandil(new Vector2(370, 484));
            return;
        }

        var kare = MektupKaresi(Mathf.Min(Zaman - 12, 5.6f));
        var aras = new SahneOyuncusu(kare.Aras.Oyuncu, kare.Aras.DisKol, kare.Aras.IcKol);
        var selcen = new SahneOyuncusu(kare.Karsi.Oyuncu, kare.Karsi.IcKol, kare.Karsi.DisKol);
        OyuncuKolunuCiz(aras.Govde, aras.Sol);
        OyuncuKolunuCiz(selcen.Govde, selcen.Sag);
        OyuncuGovdesiniCiz(aras);
        OyuncuGovdesiniCiz(selcen);
        Masa(new Rect2(70, 494, 341, 58));
        Kandil(new Vector2(377, 490));
        KolKumasiniCiz(aras.Govde, aras.Sag);
        KolKumasiniCiz(selcen.Govde, selcen.Sol);
        MektubuCiz(kare.MektupMerkezi, kare.MektupEgimi);
        EliCiz(selcen.Govde, selcen.Sol);
        EliCiz(aras.Govde, aras.Sag);
    }

    private void Dilekceler()
    {
        if (Zaman < 6.5f)
        {
            Dekor("carsi_gun");
            var gokce = Oyuncu("gokce", 71, 516, 138, sol: new(new Vector2(54, 486), .9f, Vector2.Up));
            var kaya = Oyuncu("kaya", 181, 522, 154, sol: new(new Vector2(147, 478), Yon: Vector2.Up));
            float vurus = Mathf.Sin(OrtamZamani * 5);
            var demir = Oyuncu("demir", 281, 518, 148,
                sag: new(new Vector2(313, 476 - vurus * 13), Yon: new Vector2(.78f, -.62f), Kavrama: .94f));
            var cicek = Oyuncu("cicek", 413, 527, 140, sol: new(new Vector2(399, 483), .9f, Vector2.Up));
            for (int i = 0; i < 4; i++)
                DrawLine(gokce.Sol.Avuc, gokce.Sol.Avuc + new Vector2(-15 + i * 7, -18 - i), new Color("e7b868"), 2, true);
            DrawPolyline([kaya.Sol.Avuc + new Vector2(0, 61), kaya.Sol.Avuc - new Vector2(0, 18),
                kaya.Sol.Avuc + new Vector2(10, -21)], new Color("86634a"), 3, true);
            var tokmak = demir.Sag.Avuc + new Vector2(11, -8);
            DrawLine(demir.Sag.Avuc, tokmak, new Color("665145"), 4, true);
            DrawRect(new Rect2(tokmak - new Vector2(5, 2), new Vector2(16, 8)), new Color("b5a290"));
            DrawRect(new Rect2(306, 494, 39, 8), new Color("564648"));
            for (int i = 0; i < 7; i++)
            {
                float faz = Mathf.PosMod(OrtamZamani * 2 + .14f * i, 1);
                DrawCircle(new Vector2(319 + faz * (i * 8 - 24), 494 - faz * (12 + i * 3)), 1, new Color("f7bc74", 1 - faz));
            }
            DrawCircle(new Vector2(196, 533), 16, new Color("c8b392"));
            DrawCircle(new Vector2(215, 530), 7, new Color("786659"));
            DrawLine(new Vector2(190, 542), new Vector2(187, 551), new Color("786659"), 3, true);
            DrawLine(new Vector2(201, 542), new Vector2(203, 551), new Color("786659"), 3, true);
            DrawRect(new Rect2(406, 506, 40, 17), new Color("78584a"));
            DrawCircle(cicek.Sol.Avuc + new Vector2(-4, -4), 6, new Color("c48b61"));
            for (int i = 0; i < 3; i++)
                DrawRect(new Rect2(409 + i * 11, 509, 9, 8), new Color("bd916e"));
            return;
        }
        Dekor("divan");
        Kisi("aras", 246, 464, 150);
        Kisi("alper", 329, 450, 107);
        Oyuncu("cemal", 384, 513, 149, sol: new(new Vector2(332, 454), Jest(7, 8.1f, 9.4f, 10.5f), Vector2.Left, .22f));
        Oyuncu("gokce", 85, 548, 133, sag: SelamJesti(85, 548, 133, Jest(8.2f, 9.1f, 10, 10.9f), 1));
        Kisi("kaya", 162, 549, 138);
        DrawRect(new Rect2(0, 0, 480, 720), new Color("b45f56", .17f * Akis(8, 12)));
    }

    private void Ekmek(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, Zaman < 12 ? 364 : 394), Zaman < 12 ? 1 : 1.11f);
        Dekor("saray_onu");
        Kisi("alper", 39, 478, 119, new Color("aa9690"));
        Kisi("timur", 436, 478, 123, new Color("aa9690"));
        Kisi("aylin", 114, 507, 143);
        float ekmegiUzat = Jest(7.5f, 9.7f, 11.3f, 13.7f);
        var eren = Oyuncu("eren", 226, 530, 167, sag: new(new Vector2(279, 468), .44f + .54f * ekmegiUzat, Vector2.Right));
        if (Zaman < 12)
            Oyuncu("umay", 324, 524, 171, sol: new(eren.Sag.Bilek, Jest(1.8f, 3.8f, 6.7f, 8), Vector2.Left));
        else
        {
            float arasX = 352 - 25 * Akis(12, 17);
            var aras = Oyuncu("aras", arasX, 524, 171, sag: new(new Vector2(arasX + 27, 473), Jest(12, 13.8f, 15, 17), Vector2.Up));
            if (Zaman < 17) DrawCircle(aras.Sag.Avuc + new Vector2(2, -3), 3.7f, new Color("e5b36a"));
        }
        if (Zaman > 13) Kisi("cemal", 420, 526, 100, new Color("a89891"));
        Vector2 ekmek = eren.Sag.Avuc + new Vector2(6, -6);
        DrawCircle(ekmek, 10, new Color("b78351"), true, -1, true);
        DrawArc(ekmek + new Vector2(-2, -2), 7, 3.7f, 5.95f, 14, new Color("e5b774"), 2, true);
        EliCiz(eren.Govde, eren.Sag);
    }

    private void Ugurlama()
    {
        Dekor("saray_onu");
        Kisi("selim", 409, 502, 132, new Color("ac9a8b"));
        Oyuncu("aras", 319, 522, 169, sol: new(new Vector2(265, 463), Jest(4.1f, 5.2f, 6.1f, 7.6f), Vector2.Left, .25f));
        float ayril = Akis(8, 12.8f);
        float x = 190 - 142 * ayril, y = 520 - 24 * ayril, boy = 156 - 38 * ayril;
        float selam = _erenRahatladi ? Jest(1.15f, 2.12f, 3.3f, 4.8f) : Jest(1.3f, 2.35f, 4, 5.3f);
        Oyuncu("eren", x, y, boy, sag: SelamJesti(x, y, boy, selam, 1));
    }

    private void Arsiv(Vector2 kok, float oran)
    {
        if (Zaman is >= 12.5f and < 26)
        {
            Dekor("arsiv");
            DrawRect(new Rect2(37, 258, 406, 293), new Color("604139"));
            Defter(new Vector2(70, 296), 341, 193);
            DrawRect(new Rect2(83, 331, 303, 53), new Color("dbc392"));
            Font font = _metin.GetThemeFont("font");
            DrawString(font, new Vector2(92, 356), "Evvelce üstlendiğimiz sözün", HorizontalAlignment.Left, -1, 20, new Color("4c3733"));
            DrawString(font, new Vector2(92, 380), "vakti dolmadan…", HorizontalAlignment.Left, -1, 20, new Color("4c3733"));
            DrawLine(new Vector2(105, 420), new Vector2(362, 425), new Color("705042"), 3, true);
            return;
        }
        Kamera(kok, oran, new Vector2(240, 377), 1.06f);
        Dekor("arsiv");
        var kagit = new Vector2(144 + 30 * Akis(0, 2), 471 + 20 * Akis(31, 33));
        var elif = Oyuncu("elif", 148, 489, 171,
            sag: new(new Vector2(211, 467), Jest(.5f, 2, 27.4f, 33), Vector2.Right), ton: new Color("b29175"));
        SahneOyuncusu? aras = Zaman > 2 ? Oyuncu("aras", 333 - 55 * Akis(2, 5), 495, 168,
            sol: new(new Vector2(224, 464), Jest(25.8f, 27.4f, 29.5f, 31.2f), Vector2.Left),
            sag: new(new Vector2(308, 475), Jest(31.3f, 33.4f, 33.8f, 34.6f), Vector2.Down),
            ton: new Color("b7987d")) : null;
        Masa(new Rect2(76, 476, 333, 62));
        DrawRect(new Rect2(319, 451, 68, 39), new Color("3a3438"));
        DrawRect(new Rect2(347, 471, 11, 13), new Color("b48862"));
        Defter(kagit, 77, 30);
        Kandil(new Vector2(94, 473));
        if (Zaman > 2 && Zaman < 33) EliCiz(elif.Govde, elif.Sag);
        if (aras is { } oyuncu && Zaman > 26)
        {
            Vector2 degir = Zaman < 28 ? oyuncu.Sol.Avuc : elif.Sag.Avuc;
            if (Zaman < 31.6f)
            {
                Defter(degir + new Vector2(-13, -11), 29, 14);
                EliCiz(oyuncu.Govde, oyuncu.Sol);
                EliCiz(elif.Govde, elif.Sag);
            }
            Vector2 yuzuk = Zaman < 33.55f ? oyuncu.Sag.Avuc : new(308, 478);
            DrawArc(yuzuk, 4, 0, Mathf.Tau, 16, new Color("e7b56f"), 1.8f, true);
        }
        float baslik = Akis(33.6f, 35);
        if (baslik > 0)
        {
            Kamera(kok, oran, new Vector2(240, 360), 1);
            DrawRect(new Rect2(Vector2.Zero, Kadraj), new Color(Karanlik, .82f * baslik));
            Font font = _metin.GetThemeFont("font");
            DrawString(font, new Vector2(0, 293), "BÖLÜM II", HorizontalAlignment.Center, 480, 20, new Color("cba66b", baslik));
            DrawString(font, new Vector2(0, 340), "Tahtın Gölgesinde", HorizontalAlignment.Center, 480, 35, new Color(Krem, baslik));
            DrawLine(new Vector2(199, 365), new Vector2(281, 365), new Color("cba66b", baslik), 2, true);
        }
    }

    private void Masa(Rect2 alan)
    {
        float ayak = Mathf.Min(68, alan.Size.Y);
        DrawRect(new Rect2(alan.Position.X + 12, alan.End.Y - 4, 11, ayak), new Color("4b3833"));
        DrawRect(new Rect2(alan.End.X - 24, alan.End.Y - 4, 11, ayak), new Color("4b3833"));
        DrawRect(alan, new Color("523a33"));
        DrawRect(new Rect2(alan.Position, new Vector2(alan.Size.X, 27)), new Color("92705a"));
        DrawLine(alan.Position + new Vector2(0, 27), new Vector2(alan.End.X, alan.Position.Y + 27), new Color("c09a72"), 2, true);
    }

    private void Defter(Vector2 yer, float genislik, float boy)
    {
        Cokgen(new Color("d0b485"), yer + new Vector2(5, 0), yer + new Vector2(genislik, 3),
            yer + new Vector2(genislik - 4, boy), yer + new Vector2(0, boy - 2));
        for (int i = 1; i <= 4; i++)
            DrawLine(yer + new Vector2(9, boy * (.18f + i * .14f)),
                yer + new Vector2(genislik - 13 - (i % 3) * genislik * .12f, boy * (.19f + i * .14f)),
                new Color("77564a", .72f), boy > 100 ? 2 : 1, true);
    }

    private void Kase(Vector2 yer)
    {
        DrawCircle(yer, 15, new Color("553b3c"));
        DrawCircle(yer - new Vector2(0, 3), 11, new Color("bf966c"));
        float buhar = Mathf.Sin(OrtamZamani * 2.1f) * 5;
        DrawLine(yer + new Vector2(0, -10), yer + new Vector2(buhar, -39), new Color("ead1af", .35f), 1.5f, true);
    }

    private void Kandil(Vector2 yer)
    {
        DrawCircle(yer - new Vector2(0, 18), 24 + Mathf.Sin(OrtamZamani * 5) * 3, new Color("e4a565", .15f));
        DrawRect(new Rect2(yer - new Vector2(5, 13), new Vector2(10, 15)), new Color("a0754f"));
        Cokgen(new Color("ffcd86"), yer + new Vector2(-3, -11), yer + new Vector2(5, -13),
            yer + new Vector2(Mathf.Sin(OrtamZamani * 7) * 2, -27));
    }
}
