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
        ["ch06_s03"] = Plan(29, [], [7], ["mahkeme_alti"], ["aras", "selim_sanik", "idris", "elif"], (6f, "kapi")),
        ["ch06_s03_03"] = Plan(17, [], [], ["mahkeme_alti"], ["aras", "selim_sanik", "idris"], (11f, "tas")),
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
        ["ch06_s08"] = Plan(19, [], [7], ["oda", "misafir_odasi", "safak_odasi_bes", "aras_yolcu"], ["aras", "aras_yolcu"], (1.7f, "nefes")),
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

    private void AltiKisi(string id, float x, float y, float boy, Color? ton = null,
        KolIstegi? sol = null, KolIstegi? sag = null)
    {
        if (!_altiCanli(id)) return;
        if (sol.HasValue || sag.HasValue) Oyuncu(id, x, y, boy, sol, sag, ton);
        else Kisi(id, x, y, boy, ton);
    }

    private void AltiBelge(Vector2 yer, Color? muhur = null)
    {
        Defter(yer, 79, 42);
        if (muhur is { } renk) Balmumu(yer + new Vector2(55, 27), renk);
    }

    private void AltiYuzuk(Vector2 yer, float boy = 1) =>
        EsyaAlanda("yuzuk", new Rect2(yer - new Vector2(7, 6.4f) * boy, new Vector2(14, 12) * boy), EsyaTonu);

    /// <summary>Ahu'nun eski taşı elde: deri ipi avuçtan sarkar, taş ipin ucunda durur.</summary>
    private void AltiTas(Vector2 el) => HatiraTasi(el + new Vector2(0, 19), 7.4f);

    /// <summary>Ahu'nun eski taşı masada ya da yerde yatar; ipi yanına kıvrılır. Taşın dibi <paramref name="taban"/>'dadır.</summary>
    private void AltiTasYerde(Vector2 taban) => HatiraTasi(taban - new Vector2(0, 7.4f), 7.4f, yerde: true);

    private void FirtinadanSonra(Vector2 kok, float oran)
    {
        if (Zaman < 12)
        {
            Dekor("carsi_gun");
            Kuslar();
            bool kavga = _altiEtkin.Contains(3);
            bool hasar = _altiEtkin.Contains(2) || kavga;
            float gokceX = 145 + 14 * Akis(2, 6);
            var gokce = Oyuncu("gokce", gokceX, 479, 177,
                sag: new(new Vector2(gokceX + 31, 443 - 10 * Akis(3, 6)), 1, Vector2.Right, .72f));
            Cocuk(new Vector2(208, 469), new Color("786747"), 1.3f);
            EldeNesne(gokce, gokce.Sag, el => Kase(el + new Vector2(3, -5)));
            if (!kavga)
            {
                float vurus = Mathf.Abs(Mathf.Sin(OrtamZamani * 3.7f));
                var demir = Oyuncu("demir", 359, 475, 180,
                    sol: new(new Vector2(324, 434 - 28 * vurus), 1, new Vector2(-.65f, -.76f), .94f));
                ZeminGolgesi(new Vector2(318, 477), 44, 7);
                Esya("ors", new Vector2(316, 478), 38, EsyaTonu);
                var sap = demir.Sol.Avuc;
                var yon = new Vector2(-11, -15 + (1 - vurus) * 32).Normalized();
                EsyaAlanda("cekic", new Rect2(sap + yon * 9 - new Vector2(7.5f, 14), new Vector2(15, 28)), EsyaTonu,
                    Mathf.Atan2(yon.Y, yon.X) + Mathf.Pi / 2, sap + yon * 9);
                EliCiz(demir.Govde, demir.Sol);
            }
            if (hasar) Araba(new Vector2(307, 491), .28f, true, .78f);
            return;
        }
        if (Zaman < 39)
        {
            Kamera(kok, oran, new Vector2(239, 374), 1 + .10f * Akis(14, 18));
            Dekor("arsiv");
            bool kayip = _altiOlayi("elif_olum");
            var hedef = new Vector2(233, 435);
            var aras = Oyuncu("aras", 165, 482, 194, sag: new(hedef,
                kayip ? 0 : Jest(23, 26, 29.1f, 31.5f), Vector2.Right, .85f));
            bool devir = !kayip && Zaman < 34;
            string yazar = kayip ? "idris" : "elif";
            float x = kayip ? 325 : 292;
            // Elif yoksa masada onun sandalyesi boş kalır.
            if (kayip) EsyaAlanda("sandalye", new Rect2(218, 396, 56, 88), EsyaTonu);
            float yaz = kayip ? Jest(23, 26, 35, 38) : Akis(28, 30);
            var sag = Oyuncu(yazar, x, 479, 188,
                sol: new(devir ? hedef : new Vector2(x - 38, 446), devir ? Jest(26, 28.8f, 32, 35) : yaz, Vector2.Left, .88f));
            Masa(new Rect2(67, 467, 353, 59));
            AltiBelge(new Vector2(x - 65, 436), Kumas[0]);
            if (!kayip && Zaman is >= 25.8f and < 32.5f)
            {
                var alan = Zaman >= 28.8f;
                Yazarken(alan ? sag : aras, alan ? sag.Sol : aras.Sag, new Color("795844"));
            }
            else if (yaz > .4f) Yazarken(sag, sag.Sol, new Color("795844"));
            else BesKalem(new Vector2(196, 473));
            Kandil(new Vector2(387, 469));
            return;
        }
        Dekor("divan");
        Oyuncu("aras", 199, 483, 199, sag: SonJest(199, 483, 199, 1, Jest(40, 42, 44, 46) * .78f));
        Oyuncu("suna", 336, 482, 185, sol: SonJest(336, 482, 185, -1, Jest(42, 44, 45, 47) * .59f));
        AltiKisi("deniz", 92, 469, 165);
        if (_altiOlayi("c111_a")) AltiKisi("cemal", 407, 459, 158);
        Masa(new Rect2(64, 468, 352, 55));
        AltiBelge(new Vector2(207, 442), Kumas[1]);
        AltiBelge(new Vector2(304, 447), Kumas[0]);
    }

    private void BorcunAdi()
    {
        bool disarida = Zaman < 12;
        if (disarida) KoyMeydani();
        else Dekor("divan");
        float erenX = 333 - 28 * Akis(3, 10);
        float uzan = disarida ? Jest(3, 5.5f, 8.4f, 11.5f) : Jest(15, 17.5f, 23, 25.5f);
        var eren = Oyuncu("eren", erenX, 484, 194,
            sol: new(new Vector2(disarida ? 266 : 249, disarida ? 429 : 442), uzan, Vector2.Left, disarida ? .18f : .72f));
        Oyuncu("aras", 139, 484, 201,
            sag: SonJest(139, 484, 201, 1, Jest(24, 27, 29, 32) * .55f));
        if (disarida)
        {
            // Eren'in babasının arazisindeki eski sınır taşı: adı kazınmış, yüzünde çizikler kalmış.
            ZeminGolgesi(new Vector2(243, 474), 62, 8);
            Esya("arazi_tasi", new Vector2(243, 475), 56, EsyaTonu);
            if (uzan > .4f) EliCiz(eren.Govde, eren.Sol);
            Kuslar();
            return;
        }
        AltiKisi(_altiCanli("elif") ? "elif" : "idris", 230, 453, 161);
        Masa(new Rect2(72, 470, 336, 60));
        if (Zaman is >= 17.5f and < 23.8f) TutulanBelge(eren, eren.Sol, new Vector2(79, 41), Kumas[0]);
        else AltiBelge(new Vector2(_altiOlayi("eren_muttefik") ? 211 : 263, 442), Kumas[0]);
        if (_altiOlayi("eren_rakip")) AltiKisi("gokce", 393, 460, 161);
    }

    private void OgretmeninHukmu(Vector2 kok, float oran)
    {
        bool sonuc = _sahneId == "ch06_s03_03";
        bool yargi = _altiOlayi("selim_yargi");
        bool telafi = _altiOlayi("selim_telafi");
        if (Zaman >= 7) Kamera(kok, oran, new Vector2(242, 376), 1.09f);
        Dekor("mahkeme_alti");
        Oyuncu("aras", 153, 477, 186,
            sag: SonJest(153, 477, 186, 1, Jest(13, 15, 18, 20) * .56f));
        var idris = Oyuncu("idris", 240, 453, 169, sol: new(new Vector2(213, 431), Jest(1, 3, 6, 8), Vector2.Down, .82f));
        var selimTonu = new Color("b2a8a5");
        float x = 439 - 116 * Akis(1, 7) + (sonuc && !telafi ? 130 * Akis(11, 16) : 0);
        var selim = Oyuncu("selim_sanik", x, 478, 183,
            sol: telafi && sonuc ? new(new Vector2(x - 44, 446), Jest(6, 9, 12, 15), Vector2.Left)
                : SonJest(x, 478, 183, -1, Jest(8, 10.5f, 13, 15.5f) * .65f), ton: selimTonu);
        if (sonuc && yargi) Nobetci(new Vector2(390, 464), new Color("635766"));
        Masa(new Rect2(68, 471, 332, 56));
        AltiBelge(new Vector2(193, 441), Kumas[0]);
        BesKalem(new Vector2(145, 478));
        if (Zaman is >= 3 and < 7.2f) EliCiz(idris.Govde, idris.Sol);
        if (sonuc && telafi)
        {
            if (Zaman is >= 8.6f and < 13) TutulanBelge(selim, selim.Sol, new Vector2(79, 42), Kumas[1]);
            else AltiBelge(new Vector2(Zaman >= 13 ? 248 : 287, 449), Kumas[1]);
        }
    }

    private void KiminHayati(Vector2 kok, float oran)
    {
        if (Zaman < 7) Kamera(kok, oran, new Vector2(240, 405), 1.22f);
        Dekor("yas_odasi");
        float kapanis = Akis(3, 6);
        var narin = Oyuncu("narin", 307, 478, 192,
            sol: new(new Vector2(270, 421 + 28 * kapanis), Jest(1.4f, 3, 6, 7.5f), Vector2.Down, .85f));
        float arasX = 65 + 78 * Akis(5, 10);
        Oyuncu("aras", arasX, 483, 201, sag: SonJest(arasX, 483, 201, 1, Jest(13, 15, 18, 20) * .68f), ton: SogukGece);
        // Narin'in sandığı: içinde iki oğlunun çocukluk kılıçları ve Aras'ın babasının kaftanı; kapak arkaya
        // kalkmıştır ve kapanırken alçalır.
        ZeminGolgesi(new Vector2(235, 506), 116, 9);
        float kapakUstu = 420 + 31 * kapanis;
        EsyaAlanda("sandik_kapagi", new Rect2(185, kapakUstu, 100, 456 - kapakUstu), EsyaTonu);
        if (kapanis < .55f)
        {
            EsyaAlanda("katli_kaftan", new Rect2(222, 436, 54, 26), EsyaTonu);
            // Kabzaları sandığın ağzından taşar, namluları içeride kalır.
            foreach (var (kabza, uc) in new[] { (new Vector2(246, 430), new Vector2(200, 466)), (new Vector2(266, 436), new Vector2(222, 470)) })
            {
                var yon = uc - kabza;
                EsyaAlanda("cocuk_kilici", new Rect2(kabza - new Vector2(7, 4.5f), new Vector2(yon.Length() + 7, 9)), EsyaTonu,
                    yon.Angle(), kabza);
            }
        }
        EsyaAlanda("sandik_govde", new Rect2(187, 453, 96, 52), EsyaTonu);
        if (Zaman is >= 2.8f and < 6.9f) EliCiz(narin.Govde, narin.Sol);
        Kandil(new Vector2(368, 462));
    }

    private void BirDahaDusme(Vector2 kok, float oran)
    {
        bool ani = Zaman is >= 16 and < 27;
        bool yakin = Zaman is >= 9 and < 27 || Zaman >= 44;
        if (yakin) Kamera(kok, oran, new Vector2(243, 423), 1.30f);
        Dekor(ani ? "akcay_ovasi" : "yamac_alti");
        if (ani) DrawRect(GorunenDekorAlani(), new Color("ab8c65", .18f));
        if (Zaman < 9)
        {
            if (_altiEtkin.Contains(0))
            {
                for (int i = 0; i < 3; i++) Cocuk(new Vector2(323 + 33 * i + 36 * Akis(1, 8), 451 - 7 * i),
                    new Color("7a625f"), 1.35f);
                Atli(null, 380 + 66 * Akis(0, 9), 472, .6f, 1, Kumas[0]);
            }
            else if (_altiEtkin.Contains(1)) Araba(new Vector2(345, 472), .25f, false);
            else
            {
                ZeminGolgesi(new Vector2(354, 474), 42, 6);
                Esya("yol_tasi", new Vector2(354, 475), 38, EsyaTonu);
            }
            AltiKisi("aras", 103 + 53 * Akis(1, 8), 482, 188);
            AltiKisi("togan", 236, 482, 204);
            return;
        }

        var (tutan, tutulan, _) = AltiYamacPozlari();
        OyuncuyuCiz(tutulan, solOnde: true, sagOnde: true);
        OyuncuyuCiz(tutan, solOnde: true, sagOnde: true);
        if (ani)
        {
            // Taşın üstünde sürünen dizgin: dikişli deri kayış.
            DrawArc(new Vector2(327, 477), 48, 1.75f, 3.7f, 24, new Color("5a3e2c"), 4.4f, true);
            DrawArc(new Vector2(327, 476.4f), 48, 1.8f, 3.6f, 24, new Color("a98258"), 1.2f, true);
        }
        if (!ani && Zaman >= 33)
            Nobetci(new Vector2(430 - 54 * Akis(33, 42), 459), new Color("70646d"));
    }

    private (SahneOyuncusu Tutan, SahneOyuncusu Tutulan, float Temas) AltiYamacPozlari()
    {
        bool ani = Zaman is >= 16 and < 27;
        float kayma = ani ? Akis(16, 18.4f) : Akis(9, 11.4f);
        float cekis = ani ? Akis(20, 25.5f) * .49f : Akis(27, 37);
        float tut = ani ? Akis(17.2f, 19.5f) : Jest(9.8f, 12.8f, 35.5f, 39.5f);
        var hedef = new Vector2(226 + 8 * cekis, 445 - 19 * cekis);
        var hatira = new Color("d1b299");
        float tutulanX = 280 + 7 * kayma - 14 * cekis;
        float tutulanY = 482 + 42 * kayma - 40 * cekis;
        var tutulan = OyuncuPozu(ani ? "aras_genc" : "togan", tutulanX, tutulanY, ani ? 184 : 188,
            ani ? hatira : SogukGece, sol: new(hedef, tut, new Vector2(-.95f, -.32f), .55f),
            sag: SonJest(tutulanX, tutulanY, 188, 1, Jest(44, 45.5f, 47, 50) * .66f, .44f),
            egim: .17f * kayma * (1 - cekis));
        float tutanX = 173 + 13 * cekis;
        var tutan = OyuncuPozu(ani ? "togan_genc" : "aras", tutanX, 483 - 10 * cekis, ani ? 192 : 198,
            ani ? hatira : new Color("cbbba9"), sag: new(tutulan.Sol.Bilek, tut, new Vector2(.96f, .28f), .92f),
            sol: SonJest(tutanX, 483 - 10 * cekis, 198, -1, Jest(44, 45.5f, 47, 50) * .64f, .46f),
            egim: .11f * tut * (1 - cekis));
        return (tutan, tutulan, tut);
    }

    internal float AltiYamacTutusAraligi()
    {
        var (tutan, tutulan, _) = AltiYamacPozlari();
        return tutan.Sag.Avuc.DistanceTo(tutulan.Sol.Bilek);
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
        float uzan = devir ? Jest(3, 5.4f, 9.2f, 12) : Jest(3.3f, 5.6f, 8, 10);
        var aras = Oyuncu("aras", 134, 483, 195, sag: new(new Vector2(193, 443), uzan, Vector2.Right, .9f));
        var karsi = Oyuncu(devir ? "togan" : "batur", 320, 481, 201,
            sol: new(new Vector2(274, 448), devir ? Jest(6, 8, 11, 13) : Jest(10, 13, 17, 21), Vector2.Left, .84f));
        SahneOyuncusu? ucuncu = null;
        if (devir)
        {
            if (zorunlu) AltiKisi("timur", 395, 463, 163);
        }
        else if (onay && Zaman >= 8 && _altiEtkin.Contains(1))
        {
            AltiKisi("idris", 214, 454, 171, sag: new(new Vector2(248, 430), Jest(8, 9, 12, 14), Vector2.Right, .8f));
            AltiKisi("kemal", 410, 455, 162, sol: SonJest(410, 455, 162, -1, Jest(8, 10, 13, 15)));
        }
        else
        {
            AltiKisi("suna", 230, 454, 171);
            float kutX = 409 - (_altiOlayi("uclu_kabul_hazir") ? 40 : -34) * Akis(30, 39);
            float kutJest = onay ? Jest(10, 12.5f, 14, 16) : Jest(30, 33, 36.4f, 39.5f);
            if (_altiCanli("kutalmis"))
                ucuncu = Oyuncu("kutalmis", kutX, 470, 176,
                    sol: new(new Vector2(kutX - 48, 443), kutJest, Vector2.Down, .92f));
            if (_sahneId == "ch06_s06" && Zaman < 9)
            {
                AltiKisi("togan", 69, 443, 147);
                AltiKisi("timur", 360, 439, 147);
            }
            if (_altiOlayi("savunma_rapor_hazir") && Zaman >= 40) AltiKisi("alper", 405, 484, 187);
        }
        Masa(new Rect2(51, 467, 378, 60));
        Color? muhur = _altiOlayi("gecit_kabul_hazir") ? Kumas[1] : null;
        if (Zaman is >= 5.5f and < 9.1f) TutulanBelge(aras, aras.Sag, new Vector2(79, 42), muhur);
        else AltiBelge(new Vector2(zorunlu ? 148 : 181, 439), muhur);
        if (Zaman is >= 12.6f and < 17.5f && !devir)
            TutulanBelge(karsi, karsi.Sol, new Vector2(75, 38), onay ? Kumas[0] : null);
        else AltiBelge(new Vector2(257, 446), onay && _altiEtkin.Contains(1) && Zaman >= 8 ? Kumas[0] : null);
        float muhurAni = onay ? 13 : 34;
        if (_altiOlayi("uclu_kabul_hazir"))
        {
            if (Zaman >= muhurAni - 1 && Zaman < muhurAni + 1 && ucuncu is { } poz)
                EldeNesne(poz, poz.Sol, el => Balmumu(el + new Vector2(0, 6), Kumas[2]));
            else if (Zaman >= muhurAni + 1) Balmumu(new Vector2(346, 465), Kumas[2]);
        }
    }
}
