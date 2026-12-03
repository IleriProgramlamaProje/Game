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
        ["ch03_s05"] = Plan(59, [4, 9, 13, 24, 28, 36, 45, 49, 53], [18, 41],
            ["orhan_odasi", "akcay_ovasi", "at_govde"], ["aras", "narin", "aras_genc", "togan_genc", "orhan"],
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
        Kisi("elif", 125, 481, 170);
        Kisi("aras", 267, 492, 188);
        if (Zaman >= 17)
        {
            Kisi("suna", 449, 432, 131);
            Kisi("selim", 480 - 103 * Akis(17, 21.3f), 483, 182);
        }
        Masa(new Rect2(62, 473, 347, 56));
        Vector2 sol = new(143, 448);
        Vector2 sag = new(270 + 23 * (1 - Akis(1.5f, 4)), 446);
        Defter(sol, 94, 42);
        Defter(sag, 96, 44);
        Balmumu(sol + new Vector2(72, 30), new Color("9e4a43"));
        Balmumu(sag + new Vector2(73, 30), new Color("9e4a43"));
        if (Zaman >= 37) Defter(new Vector2(226, 439), 50, 53);
        Kandil(new Vector2(91, 479));
    }

    private void GecidinIkiYuzu(Vector2 kok, float oran)
    {
        if (Zaman < 20)
        {
            Kamera(kok, oran, new Vector2(222 + 37 * Akis(1, 18), 375), 1.105f);
            Dekor("sinir_kapisi");
            Kuslar();
            Kisi("sungur", 298, 329, 67);
            Atli("savci", 39 + 86 * Akis(0, 10), 449, .55f, .45f * (1 - Akis(8, 11)), new Color("cbbca5"));
            Kisi("turgut", 115, 498, 153);
            Kisi("aras", 238, 505, 172);
            for (int i = 0; i < 3; i++)
            {
                float y = 415 + Mathf.PosMod(OrtamZamani * 13 + i * 6, 12);
                DrawLine(new Vector2(372, y), new Vector2(370, y + 3), new Color("a9d0c3", .7f), 1.5f, true);
            }
            Kase(new Vector2(366, 447));
            Kase(new Vector2(394, 451));
            return;
        }
        if (Zaman >= 43) Kamera(kok, oran, new Vector2(271, 381), 1.14f);
        Dekor("elcilik_odasi");
        Kisi("suna", 54, 459, 135);
        Kisi("aras", 152, 490, 190);
        Kisi("batur", 322, 491, 192);
        Kisi("ahu", 409, 469, 158);
        if (Zaman >= 43) Kisi("togan", 254, 474, 174);
        Masa(new Rect2(57, 475, 364, 58));
        Vector2 belge = new(265 - 60 * Akis(21, 25), 453);
        Defter(belge, 85, 39);
        Balmumu(belge + new Vector2(64, 28), new Color("9e4a43"));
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
            Dekor("koy");
            Yapraklar();
            Kisi("gokce", 261, 480, 193);
            if (_hasat) Basaklar(new Vector2(302, 434));
            else
                DrawPolyline([new(302, 445), new(311, 450), new(319, 442), new(325, 447), new(336, 446)],
                    new Color("d4ae87"), 2, true);
            return;
        }
        if (Zaman is >= 16 and < 29) Kamera(kok, oran, new Vector2(243, 400), 1.15f);
        Dekor("arsiv");
        Kisi("elif", 105, 479, 178);
        Kisi("aras", 244, 488, 186);
        Kisi("kemal", 402 - 30 * Akis(0, 4), 485, 182);
        Masa(new Rect2(67, 472, 341, 60));
        Defter(new Vector2(175, 445), 110, 56);
        DrawRect(new Rect2(196, 471, 68, 8), new Color("cdb58e"));
        for (int i = 0; i < 6; i++)
            DrawLine(new Vector2(199 + i * 10, 474), new Vector2(205 + i * 10, 477), new Color("9c805d"), 1, true);
        if (Zaman >= 29)
        {
            Defter(new Vector2(303, 462), 64, 32);
            if (_hasat) Basaklar(new Vector2(364, 483));
        }
        Kandil(new Vector2(112, 477));
    }

    private void Basaklar(Vector2 yer)
    {
        for (int i = -2; i <= 2; i++)
        {
            Vector2 uc = yer + new Vector2(i * 7 + Mathf.Sin(OrtamZamani * 1.9f + i), -30 - (2 - Math.Abs(i)) * 4);
            DrawLine(yer, uc, new Color("bd9660"), 2, true);
            DrawLine(uc + new Vector2(-1, 8), uc, new Color("e0b979"), 4, true);
        }
    }

    private void EreninTanikligi(Vector2 kok, float oran)
    {
        if (Zaman < 4)
        {
            Dekor(_erenHanda ? "carsi_gun" : "gecit");
            Yapraklar();
            float yuruyus = Akis(.4f, 3.7f);
            Kisi("eren", 186 + 49 * yuruyus, 485, 157);
            if (_erenHanda)
            {
                Kisi("cicek", 327, 482, 155);
                DrawRect(new Rect2(207 + 49 * yuruyus, 403, 32, 23), new Color("8d6647"));
            }
            else Atli("savci", 268 + 62 * yuruyus, 479, .54f, .65f, new Color("cbbca5"));
            return;
        }
        if (Zaman >= 15) Kamera(kok, oran, new Vector2(242, 385), 1.19f);
        Dekor("arsiv");
        Kisi("elif", 83, 475, 150);
        Kisi("aras", 312, 487, 187);
        Kisi("eren", 36 + 142 * Akis(4.3f, 7.7f), 485, 175);
        Masa(new Rect2(139, 474, 221, 57));
        Defter(new Vector2(200, 449), 93, 43);
        DrawLine(new Vector2(215, 472), new Vector2(257, 472), new Color("9a543d"), 2, true);
        Kandil(new Vector2(332, 478));
    }

    private void IkiOgul(Vector2 kok, float oran)
    {
        if (Zaman is >= 18 and < 41)
        {
            Dekor("akcay_ovasi");
            Yapraklar();
            if (Zaman < 30)
            {
                Atli("aras_genc", 53 + 74 * Akis(19, 25), 470 + 12 * Akis(21, 24), .66f, .61f * (1 - Akis(22, 25)), new Color("d0bca8"));
                Atli("togan_genc", 183 + 46 * Akis(18, 24), 486, .65f, .52f * (1 - Akis(22, 25)), new Color("d0bca8"));
                DrawLine(new Vector2(173, 414), new Vector2(232, 413), new Color("c49878"), 4, true);
            }
            else
            {
                Kisi("aras_genc", 135, 503, 164);
                Kisi("togan_genc", 269, 493, 146);
                Kisi("orhan", 457 - 112 * Akis(30, 34), 490, 181);
            }
            return;
        }
        Dekor("orhan_odasi");
        Kisi("narin", 143, 507, 182);
        Kisi("aras", 318, 507, 203);
        Masa(new Rect2(116, 492, 249, 48));
        Kandil(new Vector2(135, 495));
        Vector2 kabza = new(204 - 19 * Akis(1, 5), 486 - 20 * Akis(1, 5));
        DrawLine(kabza, kabza + new Vector2(83, 3), new Color("8a634d"), 7, true);
        DrawLine(kabza + new Vector2(20, -8), kabza + new Vector2(20, 9), new Color("b68d64"), 4, true);
        DrawArc(kabza + new Vector2(45, 1), 3, 0, Mathf.Tau, 12, new Color("493638"), 1.6f, true);
    }

    private void KutalmisinZiyareti()
    {
        Dekor("arsiv");
        Kisi("aras", 163, 488, 183);
        Kisi("kutalmis", 483 - 163 * Akis(.2f, 3.5f), 488, 182);
        Masa(new Rect2(81, 482, 325, 55));
        Defter(new Vector2(154, 455), 98, 47);
        Kandil(new Vector2(369, 486));
    }

    private void SelceninOdasi()
    {
        Dekor("misafir_odasi");
        bool aciklik = _sahneId == "ch03_s06_aciklik";
        float aras = aciklik ? 113 + 44 * Akis(0, 3.5f) : 165;
        float selcen = _sahneId == "ch03_s06_03" && _selcenYakin ? 325 - 40 * Akis(0, 7) : 325;
        Kisi("aras", aras, 485, 183);
        Kisi("selcen", selcen, 484, 181);
        Masa(new Rect2(100, 480, 284, 57));
        Kandil(new Vector2(114, 484));
        Defter(new Vector2(256, 456), 76, 43);
        if (_sahneId == "ch03_s06")
        {
            var yer = new Vector2(195, 457);
            Defter(yer, 60, 41);
            DrawRect(new Rect2(204, 470, 37, 12), new Color("d0b485"));
            DrawPolyline([new(205, 470), new(212, 482), new(233, 482), new(240, 470), new(205, 470)],
                new Color("845f52"), 1, true);
            DrawArc(new Vector2(222, 479), 15, .65f, 2.49f, 15, new Color("845f52"), 1, true);
        }
        if (_sahneId == "ch03_s06_03" && _selcenYakin && Zaman >= 8)
        {
            DrawRect(new Rect2(203, 460, 44, 20), new Color("775044"));
            DrawLine(new Vector2(214, 475), new Vector2(233, 462), new Color("a99870"), 1, true);
            DrawCircle(new Vector2(234, 464), 4, new Color("a75f74"));
        }
    }

    private void GeceBahcesi(bool ayrilik)
    {
        Dekor("gece_bahcesi");
        float yaklasma = ayrilik ? 1 : Akis(19, 22);
        float uzaklasma = ayrilik ? Akis(_ahuKarsilikli ? 13 : 10, 18) : 0;
        Kisi("aras", 69 + 83 * yaklasma - 21 * uzaklasma, 482, 183, SogukGece);
        Kisi("ahu", 304 + 131 * uzaklasma, 470 - 22 * uzaklasma, 174 - 21 * uzaklasma, SogukGece);
        if (!ayrilik)
        {
            float kat = Akis(20, 22);
            DrawRect(new Rect2(270, 412, Mathf.Lerp(25, 13, kat), 15), new Color("c5b6a1"));
        }
        if (ayrilik && _ahuKarsilikli && Zaman is >= 10 and < 15)
        {
            float akis = Akis(10, 12) * (1 - Akis(13, 15));
            DrawLine(new Vector2(202, 414), new Vector2(202 + 27 * akis, 418), SogukGece, 5, true);
            DrawLine(new Vector2(254, 415), new Vector2(254 - 26 * akis, 418), SogukGece, 5, true);
        }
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
                Kisi(heyet[0], x, 488, 155);
            }
        Kisi("aras", 242, kapanis ? 482 : 398, kapanis ? 191 : 131);
        Masa(new Rect2(40, 482, 400, 60));
        for (int i = 0; i < 3; i++)
            RotaDosyasi(new Vector2(85 + i * 120, 461), heyetler[i][0]);
        if (kapanis) Balmumu(new Vector2(241, 420 + 47 * Akis(2.5f, 5.1f)), new Color("9e4a43"));
        Kandil(new Vector2(54, 495));
        Kandil(new Vector2(426, 495));
    }

    private void IkiHeyet()
    {
        Dekor("divan");
        string sol = _bolumPlani.Kisiler[1];
        string sag = _bolumPlani.Kisiler[2];
        Kisi("aras", 244, 421, 146);
        Kisi(sol, 128, 489, 182);
        Kisi(sag, 353, 489, 182);
        Masa(new Rect2(58, 480, 362, 54));
        RotaDosyasi(new Vector2(104, 460), sol);
        RotaDosyasi(new Vector2(289, 460), sag);
        Kandil(new Vector2(240, 483));
    }

    private void RotaDosyasi(Vector2 yer, string temsilci)
    {
        Defter(yer, 64, 35);
        Color renk = temsilci switch
        {
            "selim" => new Color("596478"),
            "timur" => AkcayOrtusu,
            _ => KarasuOrtusu
        };
        DrawRect(new Rect2(yer + new Vector2(14, 4), new Vector2(34, 24)), renk);
        Balmumu(yer + new Vector2(46, 25), renk.Darkened(.1f));
    }

    private void Balmumu(Vector2 yer, Color renk)
    {
        DrawCircle(yer, 8, renk.Darkened(.35f));
        DrawCircle(yer - new Vector2(0, 1), 6, renk);
        DrawPolyline([yer + new Vector2(-3, 1), yer + new Vector2(0, -4), yer + new Vector2(3, 1)],
            renk.Lightened(.49f), 1, true);
    }
}
