using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Dictionary<string, CekimPlani> BolumAltiPlanlari = new()
    {
        ["ch06_s01"] = Plan(47, [], [12, 39], ["carsi_gun", "arsiv", "divan"],
            ["aras", "elif", "idris", "suna", "gokce", "demir", "deniz", "cemal"], (4f, "metal"), (40f, "tas")),
        ["ch06_s02"] = Plan(35, [], [12], ["koy", "divan"], ["aras", "eren", "elif", "idris", "gokce"], (3f, "tas")),
        ["ch06_s03"] = Plan(29, [], [7], ["mahkeme_alti"], ["aras", "selim", "idris", "elif"], (6f, "kapi")),
        ["ch06_s03_03"] = Plan(17, [], [], ["mahkeme_alti"], ["aras", "selim", "idris"], (11f, "tas")),
        ["ch06_s04"] = Plan(29, [], [7], ["yas_odasi"], ["aras", "narin"], (5.6f, "kapi")),
        ["ch06_s05"] = Plan(51, [], [9, 16, 27, 44], ["yamac_alti", "akcay_ovasi", "at_govde"],
            ["aras", "togan", "aras_genc", "togan_genc", "umay"], (3f, "nal"), (9.4f, "tas"), (24f, "nefes")),
        ["ch06_s06"] = Plan(17, [], [9], ["divan", "elcilik_odasi"], ["aras", "batur", "kutalmis", "suna", "idris", "togan", "timur", "selim"], (7.8f, "tas")),
        ["ch06_s06_04"] = Plan(53, [], [10, 40], ["divan", "elcilik_odasi"], ["aras", "suna", "batur", "kutalmis", "selcen", "alper", "sungur"],
            (33f, "tas")),
        ["ch06_s06_son_meclis"] = Plan(27, [], [8, 16], ["divan", "elcilik_odasi", "kriz_avlusu_bes"],
            ["aras", "suna", "batur", "kutalmis", "idris", "kemal", "alper", "sungur", "timur"], (5f, "tas"), (13f, "tas")),
        ["ch06_s06_devir_zorunlu"] = Plan(20, [], [], ["divan"], ["aras", "togan", "timur"], (5f, "tas")),
        ["ch06_s06_devir_gonullu"] = Plan(16, [], [], ["divan"], ["aras", "togan"], (4f, "tas")),
        ["ch06_s07a"] = Plan(39, [], [9, 29], ["divan", "vadi", "cinar"],
            ["aras", "togan", "kutalmis", "batur", "suna", "idris", "elif", "kemal", "selcen"], (9.7f, "tas"), (31f, "kopuz"), (33f, "kopuz")),
        ["ch06_s07b"] = Plan(55, [], [9, 28, 49], ["saray_onu", "divan", "oda"],
            ["aras", "suna", "alper", "timur", "togan", "orhan", "selcen"], (12f, "metal"), (27.8f, "kapi")),
        ["ch06_s07c"] = Plan(47, [], [12, 31], ["sinir_kapisi", "elcilik_odasi"],
            ["aras", "batur", "suna", "savci", "kutalmis"], (4f, "kapi"), (8f, "nal"), (32f, "tas")),
        ["ch06_s07d"] = Plan(43, [], [12, 33], ["divan", "koridor", "akcay_ovasi", "at_govde", "aras_yolcu"], ["aras", "togan", "timur", "kutalmis"],
            (8f, "tas"), (35f, "nal")),
        ["ch06_s07e"] = Plan(42, [], [17, 30], ["saray_onu", "divan", "vadi", "cinar"],
            ["aras", "togan", "narin", "suna", "cemal", "deniz", "elif", "idris", "eren"], (4f, "kapi"), (32f, "nal")),
        ["ch06_s07f"] = Plan(51, [], [18, 32, 44], ["divan", "avlu", "akcay_ovasi", "aras_yolcu", "at_govde"],
            ["aras", "togan", "narin", "elif", "idris"], (20f, "metal"), (45f, "kopuz"), (47f, "nal")),
        ["ch06_s08"] = Plan(19, [], [7], ["oda", "misafir_odasi", "safak_odasi_bes", "aras_yolcu"], ["aras"], (1.7f, "nefes")),
        ["ch06_s09"] = Plan(20, [], [], ["oda", "misafir_odasi"], ["aras", "selcen"], (4f, "metal")),
        ["ch06_s09_evlilik"] = Plan(16, [], [], ["oda", "misafir_odasi"], ["aras", "selcen"], (9f, "tas")),
        ["ch06_s09_03"] = Plan(28, [], [], ["gece_bahcesi"], ["aras", "ahu"]),
        ["ch06_s09_ahu"] = Plan(15, [], [], ["saray_bahcesi"], ["aras", "ahu"]),
        ["ch06_s09g1"] = Plan(37, [], [17], ["oda", "saray_bahcesi"], ["aras", "selcen"], (6f, "metal")),
        ["ch06_s09g2"] = Plan(36, [], [25], ["elcilik_odasi", "saray_onu"], ["aras", "ahu"], (24f, "tas")),
        ["ch06_s09g3"] = Plan(26, [], [15], ["safak_odasi_bes"], ["aras", "cemal", "deniz"], (16f, "kapi")),
        ["ch06_s09g4"] = Plan(28, [], [19], ["oda", "koridor"], ["aras", "selcen"], (21f, "kapi")),
        ["ch06_s09g5"] = Plan(30, [], [19], ["sinir_kapisi", "saray_onu"], ["aras", "ahu"], (21f, "nal")),
        ["ch06_s09g6"] = Plan(24, [], [14], ["sofra"], ["aras", "selcen"], (15f, "metal")),
        ["ch06_s10"] = Plan(62, [], [8, 16, 31, 38, 45, 52], ["vadi", "cinar", "koy", "oda", "arsiv", "saray_bahcesi", "carsi_gun", "at_govde"],
            ["deniz_yasli", "aras", "togan", "narin", "elif", "cemal", "selcen", "ahu", "idris", "deniz"],
            (8f, "kopuz"), (10f, "kopuz"), (53f, "kopuz")),
        ["karakter_albumu"] = Plan(10, [], [], ["arsiv"], [])
    };

    private static readonly Regex AltiReplikIsareti = new(
        @"(?<!\p{L})(ARAS|ELİF|İDRİS|EREN|TOGAN|KUTALMIŞ|AHU|SELİM|SELCEN|SUNA|NARİN|BATUR):\s*(?=\S)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> AltiKonusanlar = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ARAS"] = "aras", ["ELİF"] = "elif", ["İDRİS"] = "idris", ["EREN"] = "eren",
        ["TOGAN"] = "togan", ["KUTALMIŞ"] = "kutalmis", ["AHU"] = "ahu", ["SELİM"] = "selim",
        ["SELCEN"] = "selcen", ["SUNA"] = "suna", ["NARİN"] = "narin", ["BATUR"] = "batur"
    };

    private Func<string, bool> _altiOlayi, _altiCanli;
    private HashSet<int> _altiEtkin;
    private bool AltiDisMekan => _sahneId is "ch06_s01" or "ch06_s02" or "ch06_s05" or "ch06_s07a" or
        "ch06_s07b" or "ch06_s07c" or "ch06_s07d" or "ch06_s07e" or "ch06_s07f" or "ch06_s09g5" or "ch06_s10";

    private void BolumAltiSozleriniKur(HikayeSahne etkin, HikayeSahne kaynak, Func<string, bool> oldu, Func<string, bool> canli)
    {
        _altiOlayi = oldu;
        _altiCanli = canli;
        _altiEtkin = Enumerable.Range(0, kaynak.Satirlar.Length)
            .Where(i => etkin.Satirlar.Contains(kaynak.Satirlar[i])).ToHashSet();
        var satirlar = new List<HikayeSatir>();
        var zamanlar = new List<Replik>();
        float an = 0;

        void Ekle(HikayeSatir satir, string kimlik, string metin)
        {
            if (kimlik == null || !satir.Ani && !canli(kimlik)) return;
            foreach (string parca in AltyaziParcalari(metin.Trim()))
            {
                zamanlar.Add(new(an, an + 1.75f, satirlar.Count));
                satirlar.Add(satir with { KonusanId = kimlik, Metin = parca });
                an += 2.5f;
            }
        }

        void Soz(float ilkAn, int ilk, int son)
        {
            an = Mathf.Max(an, ilkAn);
            for (int i = ilk; i <= son; i++)
            {
                if (!_altiEtkin.Contains(i)) continue;
                var satir = kaynak.Satirlar[i];
                var isaretler = AltiReplikIsareti.Matches(satir.Metin);
                if (satir.KonusanId is { } kimlik)
                    Ekle(satir, kimlik, isaretler.Count == 0 ? satir.Metin : satir.Metin[..isaretler[0].Index]);
                for (int j = 0; j < isaretler.Count; j++)
                {
                    int bas = isaretler[j].Index + isaretler[j].Length;
                    int bitis = j + 1 == isaretler.Count ? satir.Metin.Length : isaretler[j + 1].Index;
                    Ekle(satir, AltiKonusanlar[isaretler[j].Groups[1].Value], satir.Metin[bas..bitis]);
                }
            }
        }

        void Uyarlama(float bas, string kimlik, string metin)
        {
            an = Mathf.Max(an, bas);
            Ekle(kaynak.Satirlar[0], kimlik, metin);
        }

        switch (etkin.Id)
        {
            case "ch06_s01": Soz(17, 4, 6); break;
            case "ch06_s02": Soz(6, 1, 1); Soz(14, 2, 5); break;
            case "ch06_s03": Soz(9, 1, 4); break;
            case "ch06_s03_03": Soz(4, 0, 2); break;
            case "ch06_s04": Soz(8, 1, 3); break;
            case "ch06_s05": Soz(30, 4, 9); break;
            case "ch06_s06_04":
                Soz(12, 1, 9);
                if (oldu("savunma_rapor_hazir"))
                    Uyarlama(41, "alper", "Ortak koruma hattı ayakta. Geçitteki çatışma durdu.");
                Soz(43, 11, 11);
                break;
            case "ch06_s06_devir_zorunlu":
            case "ch06_s06_devir_gonullu": Soz(5, 0, kaynak.Satirlar.Length - 1); break;
            case "ch06_s07a":
                if (oldu("altin_cag_ideal") || oldu("uclu_onayli")) Soz(10, 1, 3);
                if (oldu("altin_cag_mutevazi"))
                {
                    Uyarlama(17, "kemal", "Giderleri karşılıyoruz, ama bütün reformlar için henüz yeterli kaynak yok.");
                    Soz(20, 5, 5);
                }
                break;
            case "ch06_s07b":
                Soz(4, 0, 0); Soz(15, 2, 3); Soz(36, 6, 6);
                break;
            case "ch06_s07c":
                Soz(16, 1, 3); Soz(34, 5, 6);
                break;
            case "ch06_s07d": Soz(5, 1, 2); Soz(15, 3, 6); break;
            case "ch06_s07e": Soz(7, 1, 3); Soz(23, 5, 5); break;
            case "ch06_s07f": Soz(5, 1, 4); Soz(24, 6, 7); Soz(35, 9, 11); break;
            case "ch06_s09": Soz(5, 1, 1); break;
            case "ch06_s09_evlilik":
                if (_altiEtkin.Contains(0))
                {
                    Uyarlama(4, "selcen", "İkimiz de denemek istiyorsak neyi değiştireceğimizi açıkça söyleyelim.");
                    Uyarlama(7, "aras", "Seni dinlemeye ve birlikte denemeye hazırım.");
                }
                else if (_altiEtkin.Contains(1))
                {
                    Uyarlama(4, "selcen", "Kendi evimi kurmak istiyorum. Bu kararı kendi adıma veriyorum.");
                    Uyarlama(7, "aras", "Kararını kabul ediyorum.");
                }
                break;
            case "ch06_s09_03": Soz(5, 0, 2); break;
            case "ch06_s09_ahu":
                Uyarlama(4, "ahu", "Artık ikimiz de kendi kararımızı verebiliyoruz. Birlikte bir hayat istiyorum.");
                Uyarlama(8, "aras", "Ben de istiyorum.");
                break;
            case "ch06_s09g1": Soz(5, 1, 3); Soz(23, 5, 6); break;
            case "ch06_s09g2": Soz(5, 1, 5); break;
            case "ch06_s09g3": Soz(5, 1, 1); break;
            case "ch06_s09g4": Soz(5, 1, 4); break;
            case "ch06_s09g5": Soz(5, 1, 3); break;
            case "ch06_s09g6": Soz(5, 1, 2); break;
            case "ch06_s10": Soz(18, 1, 13); break;
            case "karakter_albumu": Soz(2, 0, kaynak.Satirlar.Length - 1); break;
        }

        _sozler = satirlar.ToArray();
        _bolumPlani = _bolumPlani with
        {
            Sure = Mathf.Max(_bolumPlani.Sure, an + 3),
            Sozler = zamanlar.ToArray(),
            Kisiler = etkin.Id == "karakter_albumu" ? _sozler.Select(r => r.KonusanId).Distinct().ToArray() : _bolumPlani.Kisiler
        };
    }

    private void BolumAltisiniCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, Kadraj / 2, 1);
        switch (_sahneId)
        {
            case "ch06_s01": FirtinadanSonra(kok, oran); break;
            case "ch06_s02": BorcunAdi(); break;
            case "ch06_s03":
            case "ch06_s03_03": OgretmeninHukmu(kok, oran); break;
            case "ch06_s04": KiminHayati(kok, oran); break;
            case "ch06_s05": BirDahaDusme(kok, oran); break;
            case "ch06_s06":
            case "ch06_s06_04":
            case "ch06_s06_son_meclis":
            case "ch06_s06_devir_zorunlu":
            case "ch06_s06_devir_gonullu": UcSancaginHesabi(kok, oran); break;
            case "ch06_s07a": AltinCag(kok, oran); break;
            case "ch06_s07b": DemirTaht(kok, oran); break;
            case "ch06_s07c": IkiSancak(); break;
            case "ch06_s07d":
            case "ch06_s07f": TahtinDevri(kok, oran); break;
            case "ch06_s07e": SonHan(kok, oran); break;
            case "ch06_s08": AynadakiKisi(kok, oran); break;
            case "ch06_s09":
            case "ch06_s09_evlilik":
            case "ch06_s09_03":
            case "ch06_s09_ahu": BirlikteVeyaAyri(); break;
            case "ch06_s09g1":
            case "ch06_s09g2":
            case "ch06_s09g3":
            case "ch06_s09g4":
            case "ch06_s09g5":
            case "ch06_s09g6": KisiselKapanis(kok, oran); break;
            case "ch06_s10": YillarSonra(kok, oran); break;
            case "karakter_albumu": EpilogAlbumu(kok, oran); break;
        }
    }

    private void AltiKisi(string id, float x, float y, float boy, Color? ton = null)
    {
        if (_altiCanli(id)) Kisi(id, x, y, boy, ton);
    }

    private void AltiBelge(Vector2 yer, Color? muhur = null)
    {
        Defter(yer, 79, 42);
        if (muhur is { } renk) Balmumu(yer + new Vector2(55, 27), renk);
    }

    private void AltiYuzuk(Vector2 yer, float boy = 1) =>
        DrawArc(yer, 7 * boy, 0, Mathf.Tau, 22, new Color("e8ba71"), 2.3f * boy, true);

    private void AltiTas(Vector2 yer) =>
        Cokgen(new Color("918f85"), yer + new Vector2(-9, 1), yer + new Vector2(-2, -8),
            yer + new Vector2(8, -6), yer + new Vector2(11, 4), yer + new Vector2(-4, 8));

    private void FirtinadanSonra(Vector2 kok, float oran)
    {
        if (Zaman < 12)
        {
            Dekor("carsi_gun");
            Kuslar();
            bool kavga = _altiEtkin.Contains(3);
            bool hasar = _altiEtkin.Contains(2) || kavga;
            AltiKisi("gokce", 145 + 14 * Akis(2, 6), 479, 177);
            Cocuk(new Vector2(200, 469), new Color("786747"), 1.3f);
            Kase(new Vector2(171 + 22 * Akis(3, 6), 427));
            if (!kavga)
            {
                AltiKisi("demir", 359, 475, 180);
                float vurus = Mathf.Abs(Mathf.Sin(OrtamZamani * 3.7f));
                DrawLine(new Vector2(331, 399), new Vector2(309, 406 - 26 * vurus), new Color("81624d"), 5, true);
                DrawRect(new Rect2(297, 450, 36, 9), new Color("675d5b"));
            }
            if (hasar) Araba(new Vector2(307, 491), .28f, true, .78f);
            return;
        }
        if (Zaman < 39)
        {
            Kamera(kok, oran, new Vector2(239, 374), 1 + .10f * Akis(14, 18));
            Dekor("arsiv");
            AltiKisi("aras", 141, 482, 194);
            if (_altiOlayi("elif_olum"))
            {
                AltiKisi("idris", 355, 477, 184);
                DrawRect(new Rect2(232, 398, 53, 80), new Color("755747"));
                DrawRect(new Rect2(238, 404, 41, 47), new Color("4b3a38"));
            }
            else AltiKisi("elif", 302, 480, 188);
            Masa(new Rect2(67, 467, 353, 59));
            AltiBelge(new Vector2(257 - 25 * Akis(16, 25), 438), Kumas[0]);
            BesKalem(new Vector2(131 + 71 * Akis(24, 33), 473));
            Kandil(new Vector2(387, 469));
            return;
        }
        Dekor("divan");
        AltiKisi("aras", 199, 483, 199);
        AltiKisi("suna", 336, 482, 185);
        AltiKisi("deniz", 92, 469, 165);
        if (_altiOlayi("c111_a")) AltiKisi("cemal", 407, 459, 158);
        Masa(new Rect2(64, 468, 352, 55));
        AltiBelge(new Vector2(207, 442), Kumas[1]);
        AltiBelge(new Vector2(304, 447), Kumas[0]);
    }

    private void BorcunAdi()
    {
        bool disarida = Zaman < 12;
        Dekor(disarida ? "koy" : "divan");
        AltiKisi("eren", 333 - 28 * Akis(3, 10), 484, 194);
        AltiKisi("aras", 139, 484, 201);
        if (disarida)
        {
            Cokgen(new Color("757974"), new Vector2(223, 472), new Vector2(216, 432),
                new Vector2(231, 403), new Vector2(262, 413), new Vector2(269, 472));
            DrawLine(new Vector2(231, 434), new Vector2(255, 431), new Color("b5ada0"), 3, true);
            DrawLine(new Vector2(230, 440), new Vector2(250, 442), new Color("b5ada0"), 2, true);
            Kuslar();
            return;
        }
        AltiKisi(_altiCanli("elif") ? "elif" : "idris", 230, 453, 161);
        Masa(new Rect2(72, 470, 336, 60));
        AltiBelge(new Vector2(218 + (_altiOlayi("eren_muttefik") ? -39 : 43) * Akis(15, 23), 442), Kumas[0]);
        if (_altiOlayi("eren_rakip")) AltiKisi("gokce", 393, 460, 161);
    }

    private void OgretmeninHukmu(Vector2 kok, float oran)
    {
        bool sonuc = _sahneId == "ch06_s03_03";
        bool yargi = _altiOlayi("selim_yargi");
        bool telafi = _altiOlayi("selim_telafi");
        if (Zaman >= 7) Kamera(kok, oran, new Vector2(242, 376), 1.09f);
        Dekor("mahkeme_alti");
        AltiKisi("aras", 153, 477, 186);
        AltiKisi("idris", 240, 435, 157);
        var selimTonu = new Color("b2a8a5");
        float selim = 439 - 116 * Akis(1, 7) + (sonuc && !telafi ? 130 * Akis(11, 16) : 0);
        AltiKisi("selim", selim, 478, 183, selimTonu);
        if (sonuc && yargi) Nobetci(new Vector2(390, 464), new Color("635766"));
        Masa(new Rect2(68, 471, 332, 56));
        AltiBelge(new Vector2(193, 441), Kumas[0]);
        BesKalem(new Vector2(145, 478));
        if (sonuc && telafi) AltiBelge(new Vector2(292 - 45 * Akis(8, 12), 449), Kumas[1]);
    }

    private void KiminHayati(Vector2 kok, float oran)
    {
        if (Zaman < 7) Kamera(kok, oran, new Vector2(240, 405), 1.22f);
        Dekor("yas_odasi");
        AltiKisi("narin", 311, 478, 192);
        AltiKisi("aras", 65 + 78 * Akis(5, 10), 483, 201, SogukGece);
        DrawRect(new Rect2(187, 454, 96, 51), new Color("725148"));
        float kapanis = Akis(3, 6);
        Cokgen(new Color("9d765d"), new Vector2(185, 453), new Vector2(190, 421 + 28 * kapanis),
            new Vector2(280, 420 + 31 * kapanis), new Vector2(285, 454));
        if (kapanis < .87f)
        {
            DrawLine(new Vector2(202, 445), new Vector2(238, 431 + 12 * kapanis), Krem, 3, true);
            DrawLine(new Vector2(223, 449), new Vector2(260, 435 + 10 * kapanis), Krem, 3, true);
        }
        DrawRect(new Rect2(228, 466, 16, 11), new Color("c29764"));
        Kandil(new Vector2(368, 462));
    }

    private void BirDahaDusme(Vector2 kok, float oran)
    {
        bool ani = Zaman is >= 16 and < 27;
        bool yakin = Zaman is >= 9 and < 27 || Zaman >= 44;
        if (yakin) Kamera(kok, oran, new Vector2(243, 423), 1.30f);
        Dekor(ani ? "akcay_ovasi" : "yamac_alti");
        if (ani) DrawRect(new Rect2(0, 0, 480, 720), new Color("ab8c65", .18f));
        if (Zaman < 9)
        {
            if (_altiEtkin.Contains(0))
            {
                for (int i = 0; i < 3; i++) Cocuk(new Vector2(323 + 33 * i + 36 * Akis(1, 8), 451 - 7 * i),
                    new Color("7a625f"), 1.35f);
                Atli(null, 380 + 66 * Akis(0, 9), 472, .6f, 1, Kumas[0]);
            }
            else if (_altiEtkin.Contains(1)) Araba(new Vector2(345, 472), .25f, false);
            else AltiTas(new Vector2(354, 469));
            AltiKisi("aras", 103 + 53 * Akis(1, 8), 482, 188);
            AltiKisi("togan", 236, 482, 204);
            return;
        }

        float dusme = Akis(9, 14);
        float cikma = Akis(27, 38);
        float tutus = ani ? Akis(17, 20) : Akis(10, 13);
        float tutanBoy = 192 - 35 * (1 - cikma) * dusme;
        string tutan = ani ? "togan_genc" : "aras";
        string tutulan = ani ? "aras_genc" : "togan";
        AltiKisi(tutan, 173, 466, tutanBoy, ani ? new Color("d2b997") : null);
        AltiKisi(tutulan, 299 - 19 * cikma, 471 + (1 - cikma) * 52 * (ani ? 1 : dusme), 184,
            ani ? new Color("d2b997") : SogukGece);
        Vector2 el = new(234, 434 + (1 - cikma) * 13);
        Vector2 bilek = new Vector2(283, 473).Lerp(el + new Vector2(5, 3), tutus);
        DrawLine(new Vector2(193, 411), el, new Color(ani ? "b88f6c" : "a47359"), 12, true);
        DrawLine(new Vector2(295 - 14 * cikma, 456), bilek, new Color("8d7565"), 10, true);
        DrawCircle(el, 6, new Color("d3a37d"));
        DrawCircle(bilek, 5, new Color("bb8b69"));
        if (ani) DrawArc(new Vector2(327, 477), 48, 1.75f, 3.7f, 24, new Color("7d614c"), 3, true);
        if (!ani && Zaman >= 33)
            Nobetci(new Vector2(430 - 54 * Akis(33, 42), 459), new Color("70646d"));
    }

    private void UcSancaginHesabi(Vector2 kok, float oran)
    {
        bool onay = _sahneId == "ch06_s06_son_meclis";
        bool devir = _sahneId.StartsWith("ch06_s06_devir_", StringComparison.Ordinal);
        bool zorunlu = _sahneId == "ch06_s06_devir_zorunlu";
        bool kriz = _altiOlayi("darbe_aktif") && !_altiOlayi("v08_savunma");
        if (onay && Zaman >= 16 && _altiEtkin.Contains(5))
        {
            KrizAvlusu("darbe_aktif");
            return;
        }
        if (Zaman >= 8 && (onay || _sahneId == "ch06_s06")) Kamera(kok, oran, new Vector2(246, 405), 1.15f);
        Dekor(kriz || devir ? "divan" : "elcilik_odasi");
        AltiKisi("aras", 124, 483, 195);
        AltiKisi(devir ? "togan" : "batur", 323, 481, 201);
        if (devir)
        {
            if (zorunlu) AltiKisi("timur", 395, 463, 163);
        }
        else if (onay && Zaman >= 8 && _altiEtkin.Contains(1))
        {
            AltiKisi("idris", 214, 454, 171);
            AltiKisi("kemal", 410, 455, 162);
        }
        else
        {
            AltiKisi("suna", 230, 454, 171);
            AltiKisi("kutalmis", 409 - (_altiOlayi("uclu_kabul_hazir") ? 10 : -34) * Akis(30, 39), 458, 165);
            if (_sahneId == "ch06_s06" && Zaman < 9)
            {
                AltiKisi("togan", 69, 443, 147);
                AltiKisi("timur", 360, 439, 147);
            }
            if (_altiOlayi("savunma_rapor_hazir") && Zaman >= 40) AltiKisi("alper", 405, 484, 187);
        }
        Masa(new Rect2(51, 467, 378, 60));
        AltiBelge(new Vector2(156 + (zorunlu ? -32 : 32) * Akis(4, 8), 439),
            _altiOlayi("gecit_kabul_hazir") ? Kumas[1] : null);
        AltiBelge(new Vector2(257, 446), onay && _altiEtkin.Contains(1) && Zaman >= 8 ? Kumas[0] : null);
        if (_altiOlayi("uclu_kabul_hazir") && Zaman >= (onay ? 13 : 31))
            Balmumu(new Vector2(347 - 21 * Akis(33, 37), 472), Kumas[2]);
    }
}
