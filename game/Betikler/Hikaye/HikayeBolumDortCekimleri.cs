using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private static readonly Dictionary<string, CekimPlani> BolumDortPlanlari = new()
    {
        ["rota_divan"] = Plan(12, [], [], ["divan"], ["elif", "selim"], (2f, "tas")),
        ["rota_kilic"] = Plan(12, [], [], ["kale_meclisi"], ["sungur", "timur"], (2f, "metal")),
        ["rota_baris"] = Plan(12, [], [], ["elcilik_odasi"], ["suna"], (2f, "tas"), (3f, "tas")),
        ["ch04_s01d"] = Plan(28, [], [6, 22], ["saray_onu", "divan"],
            ["aras", "elif", "selim", "kemal", "idris", "mahmud", "leyla", "gokce"], (3f, "kapi")),
        ["ch04_s01d_07"] = Plan(12, [], [], ["divan"], ["kemal", "aras", "elif"], (4f, "tas")),
        ["ch04_s02d"] = Plan(48, [], [8, 15, 33], ["saray_onu", "koy", "arsiv"],
            ["eren", "elif", "aras", "kemal", "selim", "gokce", "leyla"], (9.8f, "tas"), (19f, "tas")),
        ["ch04_s01k"] = Plan(33, [], [19], ["kale_meclisi"],
            ["timur", "alper", "sungur", "aras", "togan"], (2f, "metal"), (20f, "tas")),
        ["ch04_s02k"] = Plan(38, [], [9, 18], ["sinir_karakolu", "sinir_kapisi", "koy", "at_govde"],
            ["aras", "alper", "sungur", "umay", "togan", "suna", "savci"], (2f, "metal"), (5.5f, "nal"), (6f, "nal")),
        ["ch04_s02k_05"] = Plan(13, [], [], ["sinir_karakolu"], ["togan", "aras", "savci"]),
        ["ch04_s01b"] = Plan(35, [], [15], ["elcilik_odasi"],
            ["suna", "savci", "batur", "aras", "sungur"], (3f, "tas")),
        ["ch04_s02b"] = Plan(33, [], [17], ["sinir_kapisi", "at_govde"],
            ["savci", "sungur", "batur", "aras", "suna"], (5.3f, "nal"), (6f, "nal"), (8f, "tas")),
        ["ch04_s02b_04"] = Plan(14, [], [], ["sinir_kapisi"], ["aras", "batur"], (5f, "tas")),
        ["ch04_s03"] = Plan(36, [], [6, 21, 28], ["carsi_gun", "kervan_hani", "aras_yolcu"],
            ["cemal", "cicek", "demir", "gokce", "kaya", "mahmud", "alper"], (22f, "metal")),
        ["ch04_s03_04"] = Plan(27, [], [16], ["carsi_gun", "aras_yolcu"], ["cemal", "mahmud", "demir", "gokce", "deniz"],
            (18f, "kopuz"), (18.4f, "kopuz"), (19.3f, "kopuz"), (22f, "kopuz")),
        ["ch04_s04"] = Plan(48, [], [17, 28], ["vadi", "cinar"],
            ["aras", "kutalmis", "alper", "sungur"], (5f, "metal")),
        ["ch04_s05"] = Plan(39, [], [17, 32], ["misafir_odasi"], ["selcen", "ahu", "narin"], (1.5f, "kapi"), (33f, "kapi")),
        ["ch04_s06"] = Plan(42, [], [5, 22], ["misafir_odasi", "oda"], ["selcen", "aras"], (2f, "tas")),
        ["ch04_s07"] = Plan(13, [], [6], ["arsiv"], ["elif"], (5f, "tas")),
        ["ch04_s07_04"] = Plan(57, [], [22, 42], ["oda", "gece_bahcesi", "arsiv"], ["aras", "selim", "ahu", "elif", "alper"],
            (2.5f, "kapi"), (32f, "tas"), (51f, "kapi"))
    };

    private bool _iadeBasladi, _ateskes, _gecitHazir, _gecitAnlasmasi, _ekineYardim;
    private bool _selcenErken, _selcenGec, _selimErken, _selimIma, _ahuErken, _ahuDortYakin;
    private int _kemalTutumu;
    private string _rotaDort;

    private bool DorduncuBolumDisMekan => _sahneId is "ch04_s02d" or "ch04_s02k" or "ch04_s02k_05" or
        "ch04_s02b" or "ch04_s02b_04" or "ch04_s03" or "ch04_s03_04" or "ch04_s04" or "ch04_s07_04";

    private void BolumDortSozleriniKur(HikayeSahne etkin, HikayeSahne kaynak, Func<string, bool> oldu)
    {
        _iadeBasladi = oldu("iade_basladi");
        _ateskes = oldu("sinir_ateskes");
        _gecitHazir = oldu("gecit_hazir");
        _gecitAnlasmasi = _gecitHazir && oldu("c084_a");
        _ekineYardim = oldu("c010_a");
        _selcenErken = oldu("selcen_erken");
        _selcenGec = oldu("selcen_gec");
        _selimErken = oldu("selim_erken");
        _selimIma = oldu("selim_ima");
        _ahuErken = oldu("ahu_erken");
        _ahuDortYakin = oldu("ahu_karsilikli");
        _rotaDort = oldu("rota_divan") ? "divan" : oldu("rota_kilic") ? "kilic" : "baris";
        if (etkin.Id == "ch04_s01d_07")
            _kemalTutumu = Array.IndexOf(kaynak.Satirlar, etkin.Satirlar.FirstOrDefault());

        var sozler = new List<HikayeSatir>();
        var plan = new List<Replik>();

        void Ekle(HikayeSatir satir, float an)
        {
            foreach (string parca in AltyaziParcalari(satir.Metin))
            {
                plan.Add(new Replik(an, an + 1.65f, sozler.Count));
                sozler.Add(satir with { Metin = parca });
                an += 2.25f;
            }
        }

        void Soz(int sira, float an)
        {
            var satir = kaynak.Satirlar[sira];
            if (etkin.Satirlar.Contains(satir)) Ekle(satir, an);
        }

        void Sirali(int ilk, params float[] anlar)
        {
            for (int i = 0; i < anlar.Length; i++) Soz(ilk + i, anlar[i]);
        }

        void Gomme(int sira, float an, string sondaKes = null)
        {
            var satir = kaynak.Satirlar[sira];
            if (!etkin.Satirlar.Contains(satir)) return;
            string metin = sondaKes == null ? satir.Metin : satir.Metin.Split(sondaKes, 2)[0].Trim();
            string[] parcalar = Regex.Split(metin, @"\s*\b(ARAS|Aras|EREN|SELCEN(?: \(MEKTUP\))?|SELİM|AHU):\s*");
            if (satir.KonusanId != null)
            {
                Ekle(satir with { Metin = parcalar[0].Trim() }, an);
                an += 4.5f;
            }
            for (int i = 1; i < parcalar.Length; i += 2)
            {
                string id = parcalar[i] switch { "SELİM" => "selim", "SELCEN (MEKTUP)" => "selcen", _ => parcalar[i].ToLowerInvariant() };
                Ekle(satir with { KonusanId = id, Metin = parcalar[i + 1].Trim() }, an);
                an += 4.5f;
            }
        }

        void Mektup(float an, string text) => Ekle(kaynak.Satirlar[0] with
        {
            KonusanBasligi = "Kutalmış’ın mektubu", Metin = text
        }, an);

        switch (etkin.Id)
        {
            case "rota_divan":
            case "rota_kilic":
            case "rota_baris": Soz(1, 5); break;
            case "ch04_s01d": Sirali(1, 8, 12, 15, 18); break;
            case "ch04_s02d":
                Soz(1, 18);
                Gomme(2, 22, " Eren kâğıdı");
                Soz(3, 18);
                Gomme(4, 22);
                Sirali(7, 35, 39, 42);
                break;
            case "ch04_s01k": Sirali(1, 5, 9, 13, 21, 25); break;
            case "ch04_s02k":
                // Geri çekilme dalında kırık sancak ve yaralı listesi bu karşılaşmaya ait değildir.
                if (!_ateskes) Soz(3, 20);
                Soz(4, 26);
                if (!_ateskes) Soz(5, 30);
                break;
            case "ch04_s01b": Sirali(1, 5, 10, 17, 22, 28); break;
            case "ch04_s02b":
                Sirali(1, 12, 12, 19, 25);
                break;
            case "ch04_s03": Sirali(1, 8, 13, 16); break;
            case "ch04_s03_04": Sirali(0, 4, 8, 11); break;
            case "ch04_s04":
                Sirali(1, 7, 14, 19, 23);
                Sirali(6, 33, 39, 42);
                break;
            case "ch04_s05":
                Sirali(1, 6, 10, 14);
                Gomme(4, 19);
                Gomme(5, 19);
                Sirali(6, 26, 29);
                break;
            case "ch04_s06":
                Mektup(7, "Bazı Akçay beyleri düzenin yeniden kurulmasını istiyor. Togan’ı destekleyen bir teklif hazırlıyorlar.");
                Mektup(12, "Bir kriz çıkarsa Demirhan heyetiyle saraydan ayrıl. Güvenliğin için hazırlık yaptım.");
                Soz(1, 18);
                Gomme(2, 25);
                Sirali(3, 31, 35);
                Gomme(6, 29);
                break;
            case "ch04_s07_04":
                Gomme(0, 5);
                if (_selimIma)
                    Ekle(kaynak.Satirlar[2] with
                    {
                        KonusanId = "selim", Metin = kaynak.Satirlar[2].Metin.Split('“', '”')[1]
                    }, 7);
                Gomme(4, 25);
                break;
        }
        _sozler = sozler.ToArray();
        _bolumPlani = _bolumPlani with
        {
            Sozler = plan.Select((replik, i) => i + 1 < plan.Count
                ? replik with { Son = Mathf.Min(replik.Son, plan[i + 1].Bas) } : replik).ToArray()
        };
    }

    private static IEnumerable<string> AltyaziParcalari(string metin)
    {
        // Uzun konuşmalarda önce cümle ve yan cümle sınırını, sonra en yakın kelime sonunu kullan.
        const int ustSinir = 115;
        while (metin.Length > ustSinir)
        {
            int kesim = metin.LastIndexOfAny(['.', '?', '!', ';', ','], ustSinir - 1, 62);
            if (kesim >= 0) kesim++;
            else kesim = metin.LastIndexOf(' ', ustSinir);
            if (kesim <= 0) kesim = ustSinir;
            yield return metin[..kesim].Trim();
            metin = metin[kesim..].TrimStart();
        }
        if (metin.Length != 0) yield return metin;
    }

    private void BolumDordunuCiz(Vector2 kok, float oran)
    {
        Kamera(kok, oran, new Vector2(240, 360), 1);
        switch (_sahneId)
        {
            case "rota_divan":
            case "rota_kilic":
            case "rota_baris": RotaDosyasiAciliyor(); break;
            case "ch04_s01d":
            case "ch04_s01d_07":
            case "ch04_s02d": AcikDivan(kok, oran); break;
            case "ch04_s01k":
            case "ch04_s02k":
            case "ch04_s02k_05": KaleVeKoy(); break;
            case "ch04_s01b":
            case "ch04_s02b":
            case "ch04_s02b_04": IkiTarafinKapisi(kok, oran); break;
            case "ch04_s03":
            case "ch04_s03_04": IsimsizZiyaret(); break;
            case "ch04_s04": CinardaKutalmis(kok, oran); break;
            case "ch04_s05":
            case "ch04_s06": SelceninMektubu(kok, oran); break;
            case "ch04_s07":
            case "ch04_s07_04": Itiraflar(kok, oran); break;
        }
    }

    private void RotaDosyasiAciliyor()
    {
        string dekor = _bolumPlani.Dekorlar[0];
        Dekor(dekor);
        Kisi(_bolumPlani.Kisiler[0], 160, 484, 184);
        if (_bolumPlani.Kisiler.Length > 1) Kisi(_bolumPlani.Kisiler[1], 335, 485, 181);
        Masa(new Rect2(66, 468, 348, 54));
        if (dekor == "divan")
        {
            for (int i = 0; i < 3; i++) Defter(new Vector2(153 + i * (36 - 21 * Akis(1, 4)), 444 + i * 4), 93, 45);
        }
        else if (dekor == "kale_meclisi")
            HaritaVeTaslar(new Vector2(160 + 36 * Akis(1, 4), 441));
        else
        {
            Defter(new Vector2(176, 441), 126, 48);
            Balmumu(new Vector2(195, 471), AkcayOrtusu);
            Balmumu(new Vector2(286, 470), KarasuOrtusu);
        }
        Kandil(new Vector2(95, 477));
    }

    private void AcikDivan(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s01d" && Zaman < 6 || _sahneId == "ch04_s02d" && Zaman < 8)
        {
            Dekor("saray_onu");
            Yapraklar();
            float akis = Akis(.4f, 6);
            Kisi("gokce", 52 + 86 * akis, 494, 155);
            Kisi(_sahneId == "ch04_s01d" ? "mahmud" : "eren", 144 + 73 * akis, 484, 166);
            Kisi("elif", 318, 479, 170);
            Masa(new Rect2(274, 474, 125, 45));
            Defter(new Vector2(286, 456), 63, 32);
            return;
        }
        if (_sahneId == "ch04_s02d" && Zaman is >= 8 and < 15)
        {
            Dekor("koy");
            Yapraklar();
            Kisi("kemal", 127, 484, 164);
            Kisi("gokce", 331, 491, 167);
            float pay = Akis(8.5f, 12.5f);
            Vector2 sol = new(121, 471), sag = new(200 + 130 * pay, 477);
            DrawLine(sol, sag, new Color("cfb78f"), 3, true);
            Tas(sol, 15, new Color("756555"));
            Tas(sag, 15, new Color("756555"));
            Masa(new Rect2(186, 491, 101, 32));
            Defter(new Vector2(203, 468), 66, 36);
            if (_iadeBasladi) Basaklar(new Vector2(312, 451));
            return;
        }
        if (_sahneId == "ch04_s02d")
        {
            if (Zaman < 33) Kamera(kok, oran, new Vector2(241, 391), 1.13f);
            Dekor("arsiv");
            Kisi("aras", 328, 488, 188);
            Kisi("elif", 97, 480, 157);
            Kisi(Zaman < 33 ? "eren" : "selim", 209, 485, 180);
            Masa(new Rect2(72, 474, 334, 51));
            Defter(new Vector2(121 + 82 * Akis(15, 19), 449), 94, 44);
            if (!_iadeBasladi || Zaman >= 33) Defter(new Vector2(280, 450), 59, 41);
            Kandil(new Vector2(361, 483));
            return;
        }
        Dekor("divan");
        if (_sahneId == "ch04_s01d_07")
        {
            Kisi("aras", 117, 480, 171);
            Kisi("kemal", 362 - (_kemalTutumu == 2 ? -30 : 107) * Akis(2, 7), 489, 182);
            Kisi("elif", 397, 475, 150);
            Masa(new Rect2(68, 474, 340, 56));
            Defter(new Vector2(119 + (_kemalTutumu == 0 ? 111 : 60) * Akis(1.8f, 7), 451), 98, 48);
            if (_kemalTutumu != 0) Defter(new Vector2(285, 453), 67, 44);
        }
        else
        {
            Kisi("aras", 240, 424, 144);
            Kisi("elif", 107, 483, 172);
            Kisi("selim", 217, 485, 178);
            Kisi("kemal", 361, 485, 180);
            if (Zaman >= 22)
            {
                Kisi("idris", 47, 468, 131);
                Kisi("mahmud", 426, 477, 147);
                Kisi("leyla", 477 - 43 * Akis(22, 26), 437, 124);
            }
            Masa(new Rect2(66, 476, 352, 55));
            for (int i = 0; i < 3; i++) Defter(new Vector2(95 + i * 102, 453), 77, 42);
        }
        Kandil(new Vector2(78, 483));
    }

    private void HaritaVeTaslar(Vector2 yer)
    {
        Defter(yer, 133, 57);
        HaritaCizgileri(yer + new Vector2(11, 7), .42f);
        Tas(yer + new Vector2(35, 23), 12, AkcayOrtusu);
        Tas(yer + new Vector2(93, 31), 12, KarasuOrtusu);
    }

    private void KaleVeKoy()
    {
        if (_sahneId == "ch04_s01k")
        {
            Dekor("kale_meclisi");
            Kisi("timur", 246, 445, 167);
            Kisi("alper", 78, 476, 162);
            Kisi("sungur", 382, 474, 161);
            Kisi(Zaman < 19 ? "aras" : "togan", 172 + 92 * Akis(19, 25), 493, 182);
            Masa(new Rect2(56, 473, 360, 57));
            HaritaVeTaslar(new Vector2(152, 443));
            if (Zaman >= 19) Defter(new Vector2(316, 456), 72, 36);
            Kandil(new Vector2(79, 478));
            return;
        }
        if (_sahneId == "ch04_s02k_05")
        {
            Dekor("sinir_karakolu");
            Otlar();
            Kisi("togan", 180 + 24 * Akis(1, 6), 499, 180);
            Kisi("aras", 326, 483, 154);
            Kisi("savci", 412, 437, 104);
            Cocuk(new Vector2(271, 491), new Color("638d88"), .82f);
            Kase(new Vector2(200 + 67 * Akis(3, 7), 453));
            return;
        }
        if (Zaman < 9)
        {
            Dekor("sinir_karakolu");
            Sancak(58, 385, AkcayOrtusu);
            Sancak(427, 410, KarasuOrtusu);
            Atli("alper", 35 + 86 * Akis(1, 8), 488, .61f, .62f, new Color("cbbba9"));
            Kisi("sungur", 354, 496, 173);
            if (!_ateskes) KapiKanatlari(Akis(4, 8));
        }
        else if (Zaman < 18)
        {
            Dekor("sinir_kapisi");
            float mesafe = _ateskes ? 110 * Akis(12, 17.5f) : 0;
            Kisi("alper", 156 - mesafe, 484, 159);
            Kisi("sungur", 102 - mesafe, 466, 130);
            Nobetci(new Vector2(340 + mesafe, 476), KarasuOrtusu);
            Nobetci(new Vector2(389 + mesafe, 464), KarasuOrtusu);
            if (_ateskes)
            {
                Kisi("suna", 243, 494, 172);
                Defter(new Vector2(225, 414), 35, 30);
            }
            else
            {
                KapiKanatlari(1);
                Araba(new Vector2(299, 491), 0, true);
            }
        }
        else
        {
            Dekor("koy");
            Yapraklar();
            Kisi("aras", 241, 485, 163);
            Kisi("togan", 427, 501, 151);
            Kisi("sungur", 323, 482, 161);
            if (!_ateskes)
            {
                Kisi("umay", 61, 480, 151);
                Kisi("alper", 50 + 87 * Akis(18, 22), 490, 176);
                Defter(new Vector2(77, 435), 46, 40);
                Cokgen(AkcayOrtusu, new(143, 409), new(175, 421), new(174, 455), new(153, 437), new(142, 451));
            }
            else Kisi("suna", 132, 487, 160);
        }
    }

    private void IkiTarafinKapisi(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s01b")
        {
            if (Zaman >= 15) Kamera(kok, oran, new Vector2(239, 386), 1.12f);
            Dekor("elcilik_odasi");
            Kisi("suna", 245, 437, 155);
            Kisi("savci", 70, 483, 155);
            Kisi("aras", 167, 490, 180);
            Kisi("batur", 362, 488, 188);
            Masa(new Rect2(51, 475, 376, 54));
            Defter(new Vector2(124, 449), 71, 43);
            Defter(new Vector2(297, 449), 71, 43);
            for (int i = 0; i < 3; i++)
                DrawCircle(new Vector2(218 + 22 * i, 476 - 19 * Akis(1.1f + i * .4f, 3.5f + i * .6f)), 9,
                    new Color(i == 2 ? "927e60" : "c3ac88"));
            Kandil(new Vector2(404, 483));
            return;
        }
        Dekor("sinir_kapisi");
        Kuslar();
        if (_sahneId == "ch04_s02b_04")
        {
            Kisi("aras", 147, 490, 183);
            Kisi("batur", 329, 486, 186);
            Tas(new Vector2(238, 455), 59, new Color("807471"));
            for (int i = -1; i <= 1; i++)
                DrawLine(new Vector2(238 + i * 9, 445), new Vector2(238 + i * 9, 469), new Color("d7b991", Akis(3, 8)), 2, true);
            if (_gecitAnlasmasi) Defter(new Vector2(307, 419), 54, 34);
            return;
        }
        float gelis = Akis(1, 10), donus = Akis(11, 17);
        float x = 70 + 143 * gelis + (_gecitHazir ? 112 : -103) * donus;
        KapiKanatlari(1 - (_gecitHazir ? Akis(8, 14) : .1f));
        if (Zaman < 17)
        {
            Araba(new Vector2(x, 473 - 45 * gelis), Zaman * 3, false);
            Kisi("savci", x - 36, 480 - 23 * gelis, 133);
            Kisi("sungur", 313, 462, 141);
            Kisi("suna", 404, 465, 147);
            Nobetci(new Vector2(351, 462), KarasuOrtusu);
            if (Zaman is >= 5 and < 13) Defter(new Vector2(314, 403), 43, 23);
            Cocuk(new Vector2(104, 452), KarasuOrtusu, .74f);
            Cocuk(new Vector2(400, 463), AkcayOrtusu, .77f);
        }
        else
        {
            Kisi("aras", 156, 496, 185);
            Kisi("batur", 338, 496, 188);
            if (_gecitHazir) Araba(new Vector2(224 + 86 * Akis(17, 27), 393 - 19 * Akis(17, 27)), Zaman * 3, false, .6f);
        }
    }

    private void KapiKanatlari(float kapalilik)
    {
        if (kapalilik <= 0) return;
        var renk = new Color("51413d");
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 196 : 284 - 44 * kapalilik;
            DrawRect(new Rect2(x, 352, 44 * kapalilik, 67), renk);
            DrawLine(new Vector2(x, 375), new Vector2(x + 44 * kapalilik, 375), new Color("9a745d"), 2, true);
        }
    }

    private void Araba(Vector2 yer, float donus, bool kirik, float boy = 1)
    {
        DrawRect(new Rect2(yer + new Vector2(-33, -29) * boy, new Vector2(68, 19) * boy), new Color("77543f"));
        for (int i = 0; i < 3; i++)
            DrawCircle(yer + new Vector2(-21 + i * 19, -31) * boy, 10 * boy, new Color("ba966d"));
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 merkez = yer + new Vector2(i * 25, kirik && i == 1 ? 8 : 0) * boy;
            DrawArc(merkez, 13 * boy, 0, kirik && i == 1 ? 4.9f : Mathf.Tau, 22, new Color("51403a"), 3 * boy, true);
            for (int j = 0; j < 6; j++)
                DrawLine(merkez, merkez + Vector2.FromAngle(j * Mathf.Tau / 6 + donus) * (11 * boy), new Color("60463c"), 1, true);
        }
    }

    private void Nobetci(Vector2 yer, Color kumas)
    {
        var ust = yer + new Vector2(0, -54 + Mathf.Sin(OrtamZamani * 1.7f) * 1.1f);
        DrawLine(yer, ust + new Vector2(-4, 20), new Color("483d3e"), 13, true);
        Cokgen(kumas, ust + new Vector2(-14, 35), ust + new Vector2(14, 35),
            ust + new Vector2(10, 6), ust + new Vector2(-10, 6));
        DrawCircle(ust, 8, new Color("c2957d"));
        DrawArc(ust - new Vector2(0, 2), 8, Mathf.Pi, Mathf.Tau, 15, new Color("626d71"), 4, true);
        DrawLine(ust + new Vector2(14, -18), ust + new Vector2(14, 44), new Color("665348"), 2, true);
    }

    private void Cocuk(Vector2 yer, Color kumas, float boy)
    {
        var kok = yer + new Vector2(Mathf.Sin(OrtamZamani * 2) * 1.2f, 0);
        DrawLine(kok - new Vector2(4, 2) * boy, kok - new Vector2(5, 15) * boy, new Color("473b42"), 4 * boy, true);
        DrawLine(kok + new Vector2(4, -2) * boy, kok + new Vector2(5, -15) * boy, new Color("473b42"), 4 * boy, true);
        Cokgen(kumas, kok + new Vector2(-10, -13) * boy, kok + new Vector2(11, -13) * boy,
            kok + new Vector2(6, -33) * boy, kok + new Vector2(-6, -33) * boy);
        DrawCircle(kok + new Vector2(0, -40) * boy, 7 * boy, new Color("c38c6d"));
        DrawArc(kok + new Vector2(0, -41) * boy, 6 * boy, Mathf.Pi, Mathf.Tau, 10, new Color("4c3a38"), 3 * boy, true);
    }

    private void IsimsizZiyaret()
    {
        bool senlik = _sahneId == "ch04_s03_04";
        bool han = !senlik && Zaman is >= 6 and < 21;
        Dekor(han ? "kervan_hani" : "carsi_gun");
        Yapraklar();
        float aras = 93 + 45 * Akis(.3f, 5);
        Doku("aras_yolcu", aras - 62, 315 + Mathf.Sin(OrtamZamani * 1.8f) * 1.8f, 124, 175);
        Kisi("cemal", 219, 492, 164);
        if (han)
        {
            Kisi("cicek", 334, 486, 176);
            Masa(new Rect2(78, 477, 335, 53));
            Kase(new Vector2(143, 474));
            Kase(new Vector2(266, 479));
            Kandil(new Vector2(361, 485));
        }
        else if (senlik && Zaman >= 16)
        {
            Kisi("deniz", 383, 491, 175);
            Kisi("mahmud", 280, 473, 146);
            Kisi("demir", 63, 470, 138);
            Kase(new Vector2(279, 435));
            Cocuk(new Vector2(316 + 16 * Akis(17, 24), 504), KarasuOrtusu, .86f);
            Cocuk(new Vector2(389 - 19 * Akis(17, 24), 504), AkcayOrtusu, .87f);
            DrawLine(new Vector2(354, 470), new Vector2(368, 471 + Mathf.Sin(OrtamZamani * 4) * 2), KarasuOrtusu, 3, true);
        }
        else if (Zaman >= 21)
        {
            Kisi("gokce", 360, 488, 159);
            if (Zaman < 28)
            {
                Kisi("demir", 432, 483, 151);
                Kisi("kaya", 272, 464, 145);
                if (_ekineYardim) Basaklar(new Vector2(366, 449));
            }
            else if (_rotaDort == "divan")
            {
                Kisi("mahmud", 408, 480, 159);
                Defter(new Vector2(393, 427), 35, 27);
            }
            else if (_rotaDort == "kilic")
            {
                Kisi("alper", 420, 476, 154);
                DrawRect(new Rect2(317, 456, 43, 21), AkcayOrtusu.Darkened(.25f));
            }
            else
            {
                Kisi("cicek", 419, 479, 168);
                if (_gecitHazir) Araba(new Vector2(360, 498), Zaman * .5f, false, .7f);
                else Masa(new Rect2(308, 469, 89, 26));
            }
        }
    }

    private void CinardaKutalmis(Vector2 kok, float oran)
    {
        if (Zaman >= 17) Kamera(kok, oran, new Vector2(245, 380), 1.15f);
        Dekor("vadi");
        float ruzgar = Mathf.Sin(OrtamZamani * .65f);
        Doku("cinar", -9 + ruzgar * 2, -2, 480, 720);
        Yapraklar();
        Kisi("alper", 68, 440, 107);
        Kisi("sungur", 431, 437, 100);
        Kisi("aras", 180, 489, 185);
        Kisi("kutalmis", 326, 491, 187);
        if (Zaman < 17)
            Cokgen(new Color("bdada1"), new(301, 419), new(331, 418), new(338, 427), new(309, 435));
        if (Zaman >= 28)
        {
            var yer = new Vector2(297, 421 + 34 * Akis(35, 39));
            DrawPolyline([yer, yer + new Vector2(19, 7), yer + new Vector2(28, 5 + 2 * ruzgar)],
                new Color("a17b60"), 3, true);
        }
        for (int i = 0; i < 3; i++)
            DrawLine(new Vector2(218 + i * 9, 406), new Vector2(216 + i * 9, 424), new Color("9e7a5d"), 2, true);
    }

    private void SelceninMektubu(Vector2 kok, float oran)
    {
        bool mektup = _sahneId == "ch04_s06";
        bool aras = mektup && _selcenErken && Zaman >= 22;
        if (mektup && Zaman is >= 5 and < 22) Kamera(kok, oran, new Vector2(233, 420), 1.20f);
        Dekor(aras ? "oda" : "misafir_odasi");
        Kisi("selcen", mektup ? 160 : 137, 490, 188);
        if (!mektup && Zaman < 34) Kisi("ahu", Mathf.Lerp(468, 317, Akis(0, 5)), 488, 183);
        if (!mektup && Zaman >= 32) Kisi("narin", 483 - 113 * Akis(32, 38), 487, 163);
        if (aras) Kisi("aras", 327, 485, 183, new Color("c1b0a8"));
        Masa(new Rect2(69, 476, 344, 58));
        Kandil(new Vector2(102, 483));
        if (!mektup)
        {
            Kase(new Vector2(177, 468));
            Kase(new Vector2(283, 469 - 19 * Akis(29, 33)));
            if (Zaman >= 32) Balmumu(new Vector2(347, 473), new Color("986846"));
            return;
        }
        float x = aras ? 188 + 76 * Akis(24, 34) : 182;
        Defter(new Vector2(x, 441), 108, 55);
        if (Zaman < 5) Balmumu(new Vector2(x + 86, 470), new Color("986846"));
        else Defter(new Vector2(320, 453), 57, 39);
        if (Zaman >= 22 && !aras)
        {
            Defter(new Vector2(214, 451), 88, 47);
            float ilerleme = Akis(24, 38);
            DrawLine(new Vector2(244 + ilerleme * 31, 461), new Vector2(231 + ilerleme * 31, 491),
                new Color(_selcenGec ? "755a4b" : "6a5753"), 2, true);
        }
    }

    private void Itiraflar(Vector2 kok, float oran)
    {
        if (_sahneId == "ch04_s07")
        {
            if (Zaman >= 6) Kamera(kok, oran, new Vector2(243, 417), 1.22f);
            Dekor("arsiv");
            Kisi("elif", 228, 486, 192);
            Masa(new Rect2(70, 473, 346, 56));
            Defter(new Vector2(139, 445), 82, 46);
            Defter(new Vector2(240 + 62 * Akis(6, 11), 451), 94, 42);
            Balmumu(new Vector2(199, 476), new Color("9b6555"));
            Kandil(new Vector2(372, 482));
            return;
        }
        if (Zaman < 22)
        {
            Dekor("oda");
            Kisi("aras", 144, 490, 189);
            float giris = Akis(1.5f, 5), cikis = _selimErken ? 0 : Akis(16, 21);
            Kisi("selim", 455 - 130 * giris + 124 * cikis, 492, 187);
            Masa(new Rect2(78, 478, 321, 54));
            if (_selimErken || Zaman < 17)
            {
                Defter(new Vector2(275 - (_selimErken ? 68 * Akis(11, 19) : 0), 449), 93, 47);
                if (_selimErken) Balmumu(new Vector2(281, 477), new Color("986846"));
            }
            Kandil(new Vector2(103, 484));
        }
        else if (Zaman < 42 && _ahuErken)
        {
            Dekor("gece_bahcesi");
            float yaklasma = _ahuDortYakin ? 39 * Akis(34, 39) : 0;
            Kisi("aras", 167 + yaklasma, 486, 182, SogukGece);
            Kisi("ahu", 429 - 106 * Akis(22, 25), 478, 180, SogukGece);
            Defter(new Vector2(272, 440), 52, 30);
            if (Zaman >= 34) Tas(new Vector2(225, 462), 16, new Color("9b9f97"));
            for (int i = 0; i < 4; i++)
                DrawCircle(new Vector2(78 + i * 94 + Mathf.Sin(OrtamZamani + i) * 6, 410 - i * 6), 1.3f, new Color("cdd0a8", .48f));
        }
        else if (Zaman < 42 || !_selimErken && !_ahuErken)
        {
            Dekor("arsiv");
            Kisi("elif", 211, 487, 187);
            Kisi("alper", 478 - 60 * Akis(43, 53), 454, 131, SogukGece);
            Masa(new Rect2(96, 479, 291, 48));
            Defter(new Vector2(172, 446), 113, 48);
            Kandil(new Vector2(322, 484));
        }
        else
        {
            Dekor("oda");
            Kisi("aras", 245, 489, 190);
            Kisi("alper", 475 - 75 * Akis(44, 54), 444, 124, SogukGece);
            Masa(new Rect2(83, 479, 315, 52));
            if (_selimErken) Defter(new Vector2(154, 449), 90, 45);
            if (_ahuErken) Defter(new Vector2(251, 445), 82, 47);
            Kandil(new Vector2(363, 485));
        }
    }
}
