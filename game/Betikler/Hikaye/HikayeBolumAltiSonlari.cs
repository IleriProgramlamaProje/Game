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
            var aras = Oyuncu("aras", 145, 488, 194, sag: new(new Vector2(191 + 17 * Akis(17, 21), 447),
                Jest(15.6f, 17, 22, 24), Vector2.Right, .91f));
            Oyuncu("suna", 247, 453, 159, sag: SonJest(247, 453, 159, 1, Jest(15, 17, 19, 22) * .67f));
            if (ortak)
            {
                AltinCagMuhurunuBas("batur", 304, 479, 182, AltiKarasu, 10.7f, 14.1f);
                AltinCagMuhurunuBas("kutalmis", 399 - 22 * Akis(11, 17), 484, 184, AltiDemirhan, 14.3f, 18);
            }
            else
            {
                AltiKisi("idris", 315, 480, 181, sol: SonJest(315, 480, 181, -1, Jest(10, 12, 15, 18) * .7f));
                AltiKisi("kemal", 406, 478, 179, sol: SonJest(406, 478, 179, -1, Jest(16, 19, 21, 23)));
            }
            if (_altiCanli("elif") || ortak)
                AltiKisi(_altiCanli("elif") ? "elif" : "idris", 71, 456, 153,
                    sag: SonJest(71, 456, 153, 1, Jest(20, 22, 25, 28) * .69f));
            Masa(new Rect2(69, 477, 345, 53));
            AltiBelge(new Vector2(187, 441), AltiAkcay);
            if (Zaman is >= 17 and < 23.4f) Yazarken(aras, aras.Sag, new Color("72503d"));
            if (ortak && Zaman >= 14.1f) Balmumu(new Vector2(264, 466), AltiKarasu);
            if (ortak && Zaman >= 18) Balmumu(new Vector2(326, 464), AltiDemirhan);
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

    private void AltinCagMuhurunuBas(string id, float x, float zemin, float boy, Color renk, float bas, float bitis)
    {
        if (!_altiCanli(id)) return;
        float jest = Jest(bas - 1, bas, bitis, bitis + 1.8f);
        var oyuncu = Oyuncu(id, x, zemin, boy, sol: new(new Vector2(x - 43, 432 + 21 * Akis(bas, bitis)),
            jest, Vector2.Down, .91f));
        if (Zaman >= bas && Zaman < bitis) EldeNesne(oyuncu, oyuncu.Sol, el => Balmumu(el + new Vector2(0, 9), renk));
    }

    private void DemirTaht(Vector2 kok, float oran)
    {
        if (Zaman < 28)
        {
            Dekor("saray_onu");
            Sancak(237, 249, AltiAkcay);
            for (int i = 0; i < 6; i++)
                Nobetci(new Vector2(55 + i * 69, 461 - 7 * (i % 2)), new Color("6d6268"));
            Oyuncu("aras", 166, 483, 202, sag: SonJest(166, 483, 202, 1, Jest(17, 19, 22, 25) * .76f));
            float x = 305 - 43 * Akis(9, 14);
            AltiKisi("alper", x, 478, 187, sol: SelamJesti(x, 478, 187, Jest(10, 13, 16, 19), -1));
            AltiKisi("suna", 392, 493, 174, sol: SonJest(392, 493, 174, -1, Jest(3, 4.8f, 7, 9) * .65f));
            Cocuk(new Vector2(448, 503), new Color("886456"), 1.15f);
            return;
        }
        Kamera(kok, oran, new Vector2(246, 400), 1 + .13f * Akis(28, 33));
        Dekor(Zaman < 49 ? "divan" : "oda");
        var aras = Oyuncu("aras", 239, 477, 222, sag: new(new Vector2(263, 423 - 16 * Akis(48, 52)),
            Jest(31, 34, 43, 48) + Akis(49, 51), Vector2.Up, .68f));
        if (Zaman < 49)
        {
            // Duvarda Orhan'ın eski portresi; Aras'ın duruşu ona benzemeye başlamıştır.
            MasadakiPortre(new Rect2(360, 252, 78, 112), duvarda: true);
            if (_altiEtkin.Contains(7))
                AltiKisi(_altiCanli("togan") ? "togan" : "selcen", 437 - 112 * Akis(33, 37), 476, 192);
            else
            {
                // Aras'ın yanındaki boş sandalye; Elif öldüyse masada kalemi durur.
                EsyaAlanda("sandalye", new Rect2(320, 396, 54, 85), EsyaTonu);
                if (_altiOlayi("elif_olum")) BesKalem(new Vector2(319, 477));
            }
        }
        Masa(new Rect2(134, 470, 208, 50));
        if (Zaman is >= 34 and < 46 || Zaman >= 50)
            EldeNesne(aras, aras.Sag, el => AltiYuzuk(el + new Vector2(0, -3), .64f));
        else AltiYuzuk(new Vector2(256, 473), 1.1f);
        Kandil(new Vector2(312, 471));
    }

    private void IkiSancak()
    {
        bool gecit = Zaman < 31;
        Dekor(gecit ? "sinir_kapisi" : "elcilik_odasi");
        if (gecit)
        {
            // Kapının kanatları kemere oturur ve menteşelerine doğru açılır; Aras ile Batur kapının önünde durur.
            Sancak(65, 294, AltiAkcay);
            Sancak(384, 299, AltiKarasu);
            KapiKanatlari(1 - Akis(1, 6));
            Araba(new Vector2(241 - 12 * Mathf.Sin(OrtamZamani * .4f), 458 + 23 * Akis(4, 12)), OrtamZamani * 1.4f, false, .66f);
        }
        Oyuncu("aras", 143, 481, 195, sag: SonJest(143, 481, 195, 1, Jest(5, 8, 10, 12) * .76f));
        Oyuncu("batur", 340, 482, 195, sol: SonJest(340, 482, 195, -1, Jest(14, 17, 25, 30) * .76f));
        if (gecit)
        {
            Cocuk(new Vector2(174 + 56 * Akis(6, 12), 500), Kumas[0], 1.15f);
            Cocuk(new Vector2(298 - 49 * Akis(7, 13), 492), Kumas[1], 1.18f);
            return;
        }

        float yaz = Jest(31, 33.3f, 42, 46);
        var suna = Oyuncu("suna", 209, 468, 163, sag: new(new Vector2(234 + 23 * Akis(34, 38), 446),
            yaz, Vector2.Right, .88f));
        AltiKisi("savci", 285, 457, 160, sag: SonJest(285, 457, 160, 1, Jest(34, 36, 40, 44) * .65f));
        Masa(new Rect2(74, 472, 332, 52));
        AltiBelge(new Vector2(157, 446), AltiAkcay);
        AltiBelge(new Vector2(251, 445), AltiKarasu);
        if (yaz > .55f) Yazarken(suna, suna.Sag, new Color("7b553f"));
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
            float x = 123 + 52 * Akis(yol - 9, yol - 2);
            var oyuncu = Oyuncu(gonullu ? "aras_yolcu" : "aras", x, 487, 198,
                sag: new(new Vector2(x + 33, 449), 1, Vector2.Down, .89f));
            AltiKisi("togan", 326, 484, 195,
                sol: SonJest(326, 484, 195, -1, Jest(yol - 8, yol - 6, yol - 4, yol - 2) * .62f));
            if (gonullu && Zaman < 36) AltiKisi("narin", 409, 468, 160);
            if (!gonullu && _altiOlayi("kutalmis_galip")) AltiKisi("kutalmis", 404, 470, 175);
            // Aras kılıcı değil, kendi eşyalarını alır: düğümünden tuttuğu bohça.
            EldeNesne(oyuncu, oyuncu.Sag, el => Esya("bohca", el + new Vector2(2, 22), 38, EsyaTonu));
            return;
        }

        Kamera(kok, oran, new Vector2(244, 408), 1.13f);
        Dekor("divan");
        float yakinlas = gonullu ? Jest(14, 17.2f, 21.6f, 24.4f) : 0;
        float arasX = 153 + 28 * yakinlas;
        float toganX = gonullu ? 322 - 35 * yakinlas : 249;
        var hedef = new Vector2(235, 428);
        var aras = Oyuncu("aras", arasX, 481, 199,
            sag: gonullu ? new(hedef, yakinlas, Vector2.Right, .86f) : SonJest(arasX, 481, 199, 1, Jest(4, 6, 8.4f, 10.7f) * .57f));
        var togan = Oyuncu("togan", toganX, gonullu ? 480 : 456, 201,
            sol: gonullu ? new(hedef, yakinlas, Vector2.Left, .86f) : SonJest(toganX, 456, 201, -1, Jest(3, 5, 7, 10) * .66f));
        if (!gonullu) AltiKisi("timur", 382, 473, 176);
        else if (Zaman >= 18) AltiKisi(_altiOlayi("elif_olum") ? "idris" : "elif", 395, 464, 169);
        Masa(new Rect2(110, 469, 265, 56));
        AltiBelge(new Vector2(254, 449), gonullu ? AltiAkcay : AltiTogan);
        if (gonullu && Zaman is >= 16.5f and < 23.5f)
        {
            var halka = AvuctanAvuca(aras.Sag, togan.Sol, 19.4f);
            AltiYuzuk(halka + new Vector2(0, -2), .68f);
            EliCiz(aras.Govde, aras.Sag);
            EliCiz(togan.Govde, togan.Sol);
        }
        else if (gonullu && Zaman >= 23.5f) EldeNesne(togan, togan.Sol, el => AltiYuzuk(el + new Vector2(0, -2), .63f));
        else AltiYuzuk(new Vector2(199, 459), .95f);
        if (gonullu && Zaman >= 24) AltiKisi("narin", 75, 472, 160,
            sag: SonJest(75, 472, 160, 1, Jest(24, 25, 27, 31) * .73f));
    }

    private void SonHan(Vector2 kok, float oran)
    {
        if (Zaman < 17)
        {
            Dekor("saray_onu");
            float inis = Akis(1, 10);
            Sancak(232, 266 + 158 * inis, new Color(AltiAkcay, 1 - .77f * inis));
            AltiKisi("narin", 222, 472, 190,
                sol: SonJest(222, 472, 190, -1, Jest(6, 8, 10, 12) * .7f),
                sag: SonJest(222, 472, 190, 1, Jest(8, 10, 12, 14) * .83f));
            AltiKisi("aras", 105, 482, 185, sag: SonJest(105, 482, 185, 1, Jest(8, 10, 12, 14) * .54f));
            AltiKisi("togan", 338, 492, 187);
            AltiKisi("suna", 403, 474, 161);
            Cocuk(new Vector2(372 + 78 * Akis(12, 17), 503), Kumas[0], 1.5f);
            return;
        }
        if (Zaman < 30)
        {
            Kamera(kok, oran, new Vector2(245, 405), 1.18f);
            Dekor("divan");
            var aras = Oyuncu("aras", 224, 475, 190, sag: new(new Vector2(246, 425 + 30 * Akis(23, 26)),
                Jest(19, 21, 26, 28.7f), Vector2.Down, .84f));
            string katip = _altiOlayi("elif_olum") ? "idris" : "elif";
            float x = 390 + 49 * Akis(17, 26);
            var cikis = Oyuncu(katip, x, 478, 154, sol: new(new Vector2(x - 26, 421), 1, Vector2.Left));
            Masa(new Rect2(98, 474, 285, 48));
            TutulanBelge(cikis, cikis.Sol, new Vector2(66, 38), AltiAkcay);
            if (Zaman is >= 21 and < 26.3f) EldeNesne(aras, aras.Sag, el => AltiYuzuk(el + new Vector2(0, -2), .63f));
            else if (Zaman >= 26.3f) AltiYuzuk(new Vector2(246, 460));
            return;
        }
        AltiCinar();
        AvluAti(84 + 175 * Akis(30, 41), 483, .69f);
        AltiKisi("cemal", 67, 477, 142);
        if (_altiCanli("deniz")) KopuzluDeniz(382, 478, 159, .77f);
    }

    private void AynadakiKisi(Vector2 kok, float oran)
    {
        bool iktidar = !_altiOlayi("kirik_tac") && !_altiOlayi("son_han") && !_altiOlayi("sessiz_veda");
        string aras = iktidar ? "aras" : "aras_yolcu";
        Dekor(iktidar ? "oda" : "safak_odasi_bes");
        // Eski boy aynası pencerenin yanında, yerde durur: odada sancağın, şafak odasında duvar örtüsünün önünde.
        // Aras aynanın solunda durur; pencere ikisinin arasında açık kalır.
        var ayna = iktidar ? new Rect2(166, 218, 110, 257) : new Rect2(372, 243, 98, 229);
        float anaX = iktidar ? 96 : 140;
        float yakin = Zaman < 7 ? 1.22f : 1 + .06f * Akis(7, 13);
        Kamera(kok, oran, new Vector2(iktidar ? 200 : 280, 376), yakin);
        bool iz = _altiOlayi("kirik_tac");
        bool katla = _altiOlayi("sessiz_veda");
        float hareket = Jest(1.2f, 3.6f, 9.2f, 13);
        var avuc = new Vector2(anaX + 32, katla ? 435 + 16 * Akis(7, 10) : iz ? 413 : iktidar ? 425 : 381);
        const float anaZemin = 487, anaBoy = 217;
        float aynaX = ayna.GetCenter().X;
        float aynaZemin = ayna.Position.Y + ayna.Size.Y * 110 / 140 - 3, aynaBoy = ayna.Size.Y * .52f;
        Vector2 Yansit(Vector2 yer) => new(aynaX - (yer.X - anaX) * aynaBoy / anaBoy,
            aynaZemin + (yer.Y - anaZemin) * aynaBoy / anaBoy);
        ZeminGolgesi(new Vector2(aynaX, ayna.End.Y - 1), ayna.Size.X * 1.05f, 9);
        EsyaAlanda("boy_aynasi_cam", ayna, EsyaTonu);
        var yansima = Oyuncu(aras, aynaX, aynaZemin, aynaBoy,
            sol: new(Yansit(avuc), hareket, Vector2.Up, .66f), ton: new Color("75818d"));
        if (iktidar && hareket > .3f) EldeNesne(yansima, yansima.Sol, el => AltiYuzuk(el + new Vector2(0, -2), .42f));
        EsyaAlanda("boy_aynasi", ayna, EsyaTonu);
        var gercek = Oyuncu(aras, anaX, anaZemin, anaBoy, sag: new(avuc, hareket, Vector2.Up, .66f));
        Masa(new Rect2(anaX - 70, 477, 150, 51));
        if (iktidar && hareket > .3f) EldeNesne(gercek, gercek.Sag, el => AltiYuzuk(el + new Vector2(0, -3), .65f));
        else if (iz && hareket > .5f)
            DrawLine(gercek.Sag.Avuc + new Vector2(-2, -2), gercek.Sag.Avuc + new Vector2(3, 2), new Color("ab7c69"), 1.8f, true);
        else if (katla)
        {
            // Eski kaftanını katlar; katlanan kaftan elinden masaya iner.
            var yer = Zaman is >= 3.6f and < 9.9f ? gercek.Sag.Avuc + new Vector2(-17, 3) : new Vector2(anaX + 12, 461);
            EsyaAlanda("katli_kaftan", new Rect2(yer + new Vector2(0, -12), new Vector2(60, 30)), EsyaTonu);
            if (hareket > .42f) EliCiz(gercek.Govde, gercek.Sag);
        }
        Kandil(new Vector2(anaX - 46, 470));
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
        float x = 319 + (ayrilik ? 63 : -31) * Akis(7, 14);
        float goster = Jest(3, 5.8f, 9.2f, 12.5f);
        var aras = Oyuncu("aras", 149, 486, 201,
            sag: SonJest(149, 486, 201, 1, Jest(8.4f, 10, 12, 14) * .7f),
            ton: _sahneId == "ch06_s09_03" ? SogukGece : null);
        var karsi = Oyuncu(ahu ? "ahu" : "selcen", x, 482, 195,
            sol: new(new Vector2(x - 43, 423 + (ayrilik ? -8 : 24) * Akis(6, 9)), goster, Vector2.Left, .85f));
        Masa(new Rect2(135, 472, 219, 54));
        if (ahu)
        {
            if (goster > .55f && Zaman < 9.1f) EldeNesne(karsi, karsi.Sol, AltiTas);
            else AltiTasYerde(new Vector2(Zaman < 6 ? 285 : 255, 476));
        }
        else if (goster > .55f) EldeNesne(karsi, karsi.Sol, el => BesKolye(el + new Vector2(1, 4), .72f));
        else BesKolye(karsi.Govde.Nokta(0, 56), .72f);
        if (!ayrilik && Zaman is >= 11 and < 13) EliCiz(aras.Govde, aras.Sag);
        if (ayrilik) AltiBelge(new Vector2(176, 448), AltiAkcay);
        Kandil(new Vector2(105, 465));
    }

    private void KisiselKapanis(Vector2 kok, float oran)
    {
        var (aras, diger) = AltiEpilogCifti(kok, oran);
        switch (_sahneId)
        {
            case "ch06_s09g1":
                if (Zaman < 17 && diger is { } selcen)
                {
                    if (Zaman is >= 4 and < 11.7f)
                    {
                        BesKolye(AvuctanAvuca(selcen.Sol, aras.Sag, 7.6f) + new Vector2(0, 3), .76f);
                        EliCiz(selcen.Govde, selcen.Sol);
                        EliCiz(aras.Govde, aras.Sag);
                    }
                    else BesKolye(Zaman < 4 ? selcen.Govde.Nokta(0, 56) : new Vector2(215, 460), .76f);
                }
                else
                {
                    Cocuk(new Vector2(235 + 106 * Akis(20, 32), 490), Kumas[0], 1.48f);
                    Cocuk(new Vector2(259 - 96 * Akis(21, 33), 510), Kumas[1], 1.4f);
                    Araba(new Vector2(224, 503), .12f, false, .28f);
                }
                break;
            case "ch06_s09g2":
                if (Zaman < 25)
                {
                    if (Zaman is >= 17 and < 22 && diger is { } ahu) EldeNesne(ahu, ahu.Sol, AltiTas);
                    else AltiTasYerde(new Vector2(Zaman < 17 ? 292 : 252, 478));
                }
                else Kuslar();
                break;
            case "ch06_s09g3":
                if (Zaman is >= 6 and < 12 || Zaman >= 20)
                    EldeNesne(aras, aras.Sag, el => Kase(el + new Vector2(4, -5)));
                else Kase(new Vector2(182, 468));
                if (diger is { } cemal)
                {
                    if (Zaman >= 20) EldeNesne(cemal, cemal.Sol, el => Kase(el + new Vector2(-3, -5)));
                    else Kase(new Vector2(280, 468));
                }
                AltiBelge(new Vector2(218, 441));
                break;
            case "ch06_s09g4":
                if (diger is { } giden)
                {
                    if (Zaman is >= 1.6f and < 5.4f) EldeNesne(giden, giden.Sol, el => BesKolye(el, .7f));
                    else BesKolye(giden.Govde.Nokta(0, 55), .7f);
                }
                if (Zaman < 19) AltiBelge(new Vector2(155, 438), AltiAkcay);
                break;
            case "ch06_s09g5":
                if (Zaman < 19 && diger is { } elci)
                {
                    bool birak = _altiOlayi("evlilik_bitti");
                    if (birak && Zaman >= 14) EldeNesne(aras, aras.Sag, AltiTas);
                    else if (Zaman < 16.5f)
                    {
                        var tas = elci.Sol.Avuc.Lerp(elci.Govde.Nokta(-22, 84), Akis(14, 16.5f) * (birak ? 0 : 1));
                        AltiTas(tas);
                        EliCiz(elci.Govde, elci.Sol);
                    }
                    if (!birak && Zaman >= 14)
                    {
                        // Ahu taşı kuşağındaki deri kesesine koyar.
                        var yer = elci.Govde.Nokta(-22, 84);
                        EsyaAlanda("kese", new Rect2(yer + new Vector2(-9, -6), new Vector2(18, 25)), EsyaTonu);
                    }
                }
                else if (Zaman >= 19)
                {
                    Kuslar();
                    Sancak(403, 307, AltiKarasu);
                }
                break;
            case "ch06_s09g6":
                Kase(new Vector2(156, 474));
                Kase(new Vector2(313, 474));
                AltiBelge(new Vector2(202, 446));
                if (diger is { } esit)
                {
                    if (Zaman >= 14)
                    {
                        // Selcen'in kolye kutusu: kolye içine konunca arkaya kalkmış kapak kapanır.
                        var kutu = new Rect2(281, 461, 36, 15);
                        float kapak = 11 * (1 - Akis(19.4f, 22)) + 1.6f;
                        ZeminGolgesi(new Vector2(kutu.GetCenter().X, kutu.End.Y), 42, 5);
                        EsyaAlanda("kolye_kutusu_kapagi", new Rect2(kutu.Position.X, kutu.Position.Y - kapak, kutu.Size.X, kapak), EsyaTonu);
                        EsyaAlanda("kolye_kutusu_govde", kutu, EsyaTonu);
                    }
                    if (Zaman is >= 14.8f and < 19.4f) EldeNesne(esit, esit.Sol, el => BesKolye(el, .67f));
                    else if (Zaman < 14.8f) BesKolye(esit.Govde.Nokta(0, 55), .67f);
                }
                break;
        }
    }

    private (SahneOyuncusu Aras, SahneOyuncusu? Diger) AltiEpilogCifti(Vector2 kok, float oran)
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
        bool evimiz = _sahneId == "ch06_s09g1";
        bool sabah = _sahneId == "ch06_s09g3";
        bool tas = _sahneId == "ch06_s09g5";
        float yakin = evimiz ? Jest(3, 5.5f, 9.5f, 12) : tas ? Jest(10, 12, 15, 17) : 0;
        float arasX = _sahneId == "ch06_s09g6" && son ? 136 - 105 * Akis(14, 22) : 143 + 27 * yakin;
        float x = 326 + (ayrilik ? 112 : -42) * Akis(kesim, kesim + 8) - 53 * yakin;
        if (sabah && son) x = 304;
        var temas = new Vector2(221, 433);
        KolIstegi sag = yakin > 0 ? new(temas, yakin, Vector2.Right, .77f)
            : sabah ? new(new Vector2(arasX + 42, 436 - 14 * Akis(20, 23)), Jest(4, 6, 10, 12) + Akis(18, 20), Vector2.Right)
            : SonJest(arasX, 483, 195, 1, Jest(6, 8, 11, 14) * .68f);
        var aras = Oyuncu("aras", arasX, 483, 195, sag: sag);
        SahneOyuncusu? diger = null;
        if ((!sabah || son) && _altiCanli(acik))
        {
            KolIstegi sol = _sahneId switch
            {
                "ch06_s09g1" when !son => new(temas, yakin, Vector2.Left, .83f),
                "ch06_s09g2" when !son => new(new Vector2(x - 52, 421 + 28 * Akis(19, 22)), Jest(16, 17, 22, 24), Vector2.Left),
                "ch06_s09g3" => new(new Vector2(x - 46, 426), Akis(18, 20), Vector2.Left),
                "ch06_s09g4" when !son => new(new Vector2(x - 19, 388), Jest(1, 2, 5, 6.5f), Vector2.Up),
                "ch06_s09g5" when !son => new((yakin > 0 ? temas : new Vector2(x - 33, 416))
                    .Lerp(new Vector2(x - 40, 444), _altiOlayi("evlilik_bitti") ? 0 : Akis(14, 16.5f)), 1, Vector2.Left, .79f),
                "ch06_s09g6" when son => new(new Vector2(x - 21, 401 + 46 * Akis(16, 20)), Jest(13.8f, 15, 20, 23), Vector2.Down),
                _ => SonJest(x, 483, 194, -1, Jest(7, 9, 11, 14) * .8f)
            };
            diger = Oyuncu(acik, x, 483, 194, sol: sol);
        }
        if (!disari) Masa(new Rect2(113, 472, 257, 54));
        if (!disari) Kandil(new Vector2(367, 465));
        return (aras, diger);
    }

    /// <summary>Ulu Çınar, IV.04'teki gibi vadinin üstünde rüzgârda salınır. Dönen değer çınarın o anki kaymasıdır.</summary>
    private Vector2 AltiCinar()
    {
        Dekor("vadi");
        var cinar = new Vector2(-9 + Mathf.Sin(OrtamZamani * .65f) * 2, -2);
        Dekor("cinar", cinar);
        Yapraklar();
        Kuslar();
        Otlar();
        return cinar;
    }

    private void YillarSonra(Vector2 kok, float oran)
    {
        if (Zaman < 16)
        {
            float mevsim = Akis(0, 3) - Akis(4, 7);
            if (Zaman < 8) Kamera(kok, oran, new Vector2(238, 404), 1.3f);
            var cinar = AltiCinar();
            if (Zaman < 8)
            {
                // Ağaç kabuğundaki çizgiler: I.01'de oyulan üç çentik; mevsim değişirken ışık kızarıp söner.
                CinarCentikleri(cinar);
                DrawRect(GorunenDekorAlani(), new Color("9a6561", mevsim * .27f));
            }
            else
            {
                KopuzluDeniz(294, 485, 207, .83f, "deniz_yasli");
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
            var katip = Oyuncu(elifVar ? "elif" : "idris", 302, 475, 189,
                sol: new(new Vector2(255 - 12 * Akis(31, 36), 441), Jest(31, 32, 36, 38), Vector2.Left, .91f));
            Masa(new Rect2(76, 472, 333, 56));
            var kayit = new Vector2(205, 438);
            AltiBelge(kayit, AltiAkcay);
            if (!elifVar)
                DrawString(_metin.GetThemeFont("font"), kayit + new Vector2(8, 25), "Elif",
                    HorizontalAlignment.Left, -1, 13, new Color("694740"));
            if (Zaman is >= 32 and < 36.6f) Yazarken(katip, katip.Sol, new Color("7c543f"));
            else BesKalem(new Vector2(209, 472));
            Kandil(new Vector2(101, 460));
            return;
        }
        if (Zaman < 45)
        {
            Dekor("carsi_gun");
            KopuzluDeniz(216, 477, 185, .87f, "deniz_yasli");
            if (_altiOlayi("cemal_dost")) AltiKisi("cemal", 346, 482, 187,
                sol: SonJest(346, 482, 187, -1, Jest(39, 41, 42, 44) * .76f));
            Cocuk(new Vector2(367 - 75 * Akis(38, 44), 501), Kumas[1], 1.5f);
            return;
        }
        if (Zaman < 52)
        {
            Dekor("oda");
            bool sandik = _altiOlayi("aile_birlik");
            float kapanis = Akis(46, 51);
            var narin = Oyuncu("narin", 311, 481, 190,
                sol: new(new Vector2(sandik ? 274 : 256, sandik ? 423 + 17 * kapanis : 445),
                    Jest(45, 46.5f, 50.6f, 52), Vector2.Left, .81f));
            Masa(new Rect2(90, 468, 292, 58));
            if (sandik)
            {
                float kapakUstu = 410 + 33 * kapanis;
                EsyaAlanda("sandik_kapagi", new Rect2(198, kapakUstu, 84, 445 - kapakUstu), EsyaTonu);
                EsyaAlanda("sandik_govde", new Rect2(200, 442, 80, 44), EsyaTonu);
                if (Zaman is >= 46.5f and < 51.2f) EliCiz(narin.Govde, narin.Sol);
            }
            else
            {
                if (Zaman is >= 46.5f and < 50.8f) TutulanBelge(narin, narin.Sol, new Vector2(79, 41));
                else AltiBelge(new Vector2(207, 442));
                AltiBelge(new Vector2(243, 447));
            }
            Kandil(new Vector2(126, 465));
            return;
        }

        AltiCinar();
        float karar = Akis(54, 57);
        DrawRect(GorunenDekorAlani(), new Color(Karanlik, .78f * karar));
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
        var id = _sozler.Length > 0 ? _sozler[System.Math.Min(_siradakiSoz, _sozler.Length - 1)].KonusanId : null;
        SahneOyuncusu? poz = null;
        if (id != null)
        {
            float hareket = AktifOyuncu() == id ? .52f + .13f * Mathf.Sin(OrtamZamani * 2.3f) : 0;
            poz = Oyuncu(id, 240, 497, 253, sag: new(new Vector2(281, 454), hareket, Vector2.Down, .21f));
        }
        Masa(new Rect2(91, 486, 294, 45));
        AltiBelge(new Vector2(201, 446), AltiAkcay);
        if (poz is { } oyuncu && AktifOyuncu() == id) EliCiz(oyuncu.Govde, oyuncu.Sag);
        Kandil(new Vector2(117, 477));
    }
}
