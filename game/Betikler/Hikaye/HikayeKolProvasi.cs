using System;
using System.Collections.Generic;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    internal enum KolProvaSahnesi { Mektup, Yamac }

    private KolProvaSahnesi? _kolProvasi;
    private static readonly Vector2 MektupSolTutamak = new(-14, 4);
    private static readonly Vector2 MektupSagTutamak = new(14, -3);
    private const float MektupDevirAni = 3.8f;

    private readonly record struct KolProvaKaresi(KolluOyuncuPozu Aras, KolluOyuncuPozu Karsi,
        Vector2 MektupMerkezi = default, float MektupEgimi = 0);

    internal void KolProvasiniKur(KolProvaSahnesi prova, Action duraklat)
    {
        _kolProvasi = prova;
        _sahneId = "kol_provasi";
        _duraklatMenu = duraklat;
        _sozler = [];
        _altyaziMetinleri = [];
        _bolumPlani = prova == KolProvaSahnesi.Mektup
            ? Plan(8.1f, [], [], ["kabul", "aras_kol_govde", "selcen_kol_govde"], [], (3.05f, "kagit"))
            : Plan(8.5f, [], [], ["yamac_alti", "aras_kol_govde", "togan_kol_govde"], [], (1.5f, "tas"), (5f, "tas"));
        MimikleriKur(new Dictionary<string, MimikPlani>
        {
            ["aras"] = new(1, prova == KolProvaSahnesi.Mektup ? YuzIfadesi.Sakin : YuzIfadesi.Kararli),
            [prova == KolProvaSahnesi.Mektup ? "selcen" : "togan"] =
                new(-1, prova == KolProvaSahnesi.Mektup ? YuzIfadesi.Endiseli : YuzIfadesi.Saskin)
        });
    }

    internal void KolProvaAniniGoster(float an)
    {
        Zaman = Mathf.Clamp(an, 0, Sure - 1.25f);
        OrtamZamani = Zaman;
        _tamamlandi = false;
        SetProcess(true);
        Duraklat(true);
        QueueRedraw();
    }

    private void KolProvasiniCiz(Vector2 kok, float oran, KolProvaSahnesi prova)
    {
        bool mektup = prova == KolProvaSahnesi.Mektup;
        float yakinlik = 1.1f;
        var kokNoktasi = kok + (Kadraj / 2 - new Vector2(240, 365) * yakinlik) * oran;
        var kamera = new Transform2D(Vector2.Right * (oran * yakinlik), Vector2.Down * (oran * yakinlik), kokNoktasi);
        DrawSetTransformMatrix(kamera);
        Dekor(mektup ? "kabul" : "yamac_alti");
        if (!mektup)
        {
            Cokgen(new Color("51494b"), new(249, 510), new(266, 497), new(344, 486), new(480, 480),
                new(480, 612), new(392, 582), new(349, 587), new(282, 552));
            DrawPolyline([new(249, 510), new(266, 497), new(344, 486), new(480, 480)],
                new Color("a08d7d"), 1.8f, true);
        }
        var kare = mektup ? MektupKaresi(Zaman) : YamacKaresi(Zaman);

        KolKumasiniCiz(kare.Aras.Oyuncu, kare.Aras.DisKol);
        EliCiz(kare.Aras.Oyuncu, kare.Aras.DisKol);
        KolKumasiniCiz(kare.Karsi.Oyuncu, kare.Karsi.DisKol);
        EliCiz(kare.Karsi.Oyuncu, kare.Karsi.DisKol);
        GovdeyiCiz(kare.Aras.Oyuncu, kamera);
        GovdeyiCiz(kare.Karsi.Oyuncu, kamera);
        if (mektup)
        {
            Masa(new Rect2(70, 494, 341, 58));
            Kandil(new Vector2(377, 490));
        }
        else
        {
            Cokgen(new Color("50484a"), new(0, 499), new(151, 495), new(211, 500), new(235, 513),
                new(215, 543), new(185, 558), new(130, 552), new(0, 569));
            DrawPolyline([new(0, 499), new(151, 495), new(211, 500), new(235, 513)], new Color("a08d7d"), 2.2f, true);
        }

        KolKumasiniCiz(kare.Aras.Oyuncu, kare.Aras.IcKol);
        KolKumasiniCiz(kare.Karsi.Oyuncu, kare.Karsi.IcKol);
        if (mektup) MektubuCiz(kare.MektupMerkezi, kare.MektupEgimi);
        EliCiz(kare.Karsi.Oyuncu, kare.Karsi.IcKol);
        EliCiz(kare.Aras.Oyuncu, kare.Aras.IcKol);
    }

    private static float ProvaAkisi(float an, float baslangic, float bitis) => Yumusat((an - baslangic) / (bitis - baslangic));

    private static KolProvaKaresi MektupKaresi(float an)
    {
        float uzanma = ProvaAkisi(an, .9f, 2.95f);
        float alma = ProvaAkisi(an, 1.75f, 2.95f);
        float geriCekme = ProvaAkisi(an, MektupDevirAni, 5.35f);
        float birakma = ProvaAkisi(an, MektupDevirAni, 4.65f);
        var aras = new KolluOyuncu("aras", new(148 + 7 * uzanma - 6 * geriCekme, 501), 218,
            .035f * uzanma * (1 - birakma), new("d5b197"));
        float egim = Mathf.Lerp(-.28f, -.04f, uzanma) + .27f * geriCekme;
        var temasMerkezi = new Vector2(239, 395);
        var merkez = new Vector2(204, 440).Lerp(temasMerkezi, uzanma);
        var alan = SelcenMektubuAlirken(merkez, temasMerkezi, egim, alma, geriCekme);
        var sol = MektupSolTutamak.Rotated(egim);
        var sag = MektupSagTutamak.Rotated(egim);
        if (an >= MektupDevirAni) merkez = alan.IcKol.Avuc - sag;

        var arasHedef = new KolHedefi(merkez + sol, new Vector2(.97f, .24f).Rotated(egim), .78f)
            .Yaklas(SerbestEl(aras, 1), birakma);
        var gonderen = KollariKur(aras, 1, arasHedef);
        Vector2 eldekiMektup = an < MektupDevirAni ? gonderen.IcKol.Avuc - sol : merkez;
        return new(gonderen, alan, eldekiMektup, egim);
    }

    private static KolluOyuncu SelcenMektupDurusu(float alma, float geriCekme) =>
        new("selcen", new(330 - 10 * alma + 6 * geriCekme, 501), 218, -.055f * alma * (1 - geriCekme), new("ddbaa5"));

    private static KolluOyuncuPozu SelcenMektubuAlirken(Vector2 merkez, Vector2 temasMerkezi, float egim,
        float alma, float geriCekme)
    {
        const int kolTarafi = -1;
        var selcen = SelcenMektupDurusu(alma, geriCekme);
        KolHedefi Tutus(Vector2 yer, float belgeEgimi) =>
            new(yer + MektupSagTutamak.Rotated(belgeEgimi), new Vector2(-.52f, -.85f).Rotated(belgeEgimi).Normalized(), .79f);

        if (geriCekme <= 0)
            return KollariKur(selcen, kolTarafi, SerbestEl(selcen, kolTarafi).Yaklas(Tutus(merkez, egim), alma));

        var ilkKol = KoluCoz(SelcenMektupDurusu(1, 0), kolTarafi, Tutus(temasMerkezi, -.04f), -kolTarafi);
        var ustYon = (ilkKol.Dirsek - ilkKol.Omuz).Normalized()
            .Slerp(new Vector2(-.64f, .77f).Normalized(), geriCekme);
        var ilkOnKol = ilkKol.Bilek - ilkKol.Dirsek;
        // Önkol gövdenin dışından aşağı iner. Mektup bu hareketi avuçtan izler.
        var altYon = Vector2.FromAngle(Mathf.Lerp(ilkOnKol.Angle(), Mathf.DegToRad(-265), geriCekme));
        var elYonu = altYon.Rotated(Mathf.Lerp(ilkOnKol.AngleTo(ilkKol.ElYonu), 0, geriCekme));
        var omuz = OmuzKonumu(selcen, kolTarafi);
        var dirsek = omuz + ustYon * (UstKolBoyu * selcen.Olcek);
        var bilek = dirsek + altYon * (AltKolBoyu * selcen.Olcek);
        var icKol = new KolPozu(omuz, dirsek, bilek, bilek + elYonu * (AvucPayi * selcen.Olcek), elYonu, ilkKol.Kavrama);
        var disKol = KoluCoz(selcen, -kolTarafi, SerbestEl(selcen, -kolTarafi), -kolTarafi);
        return new(selcen, disKol, icKol);
    }

    private void MektubuCiz(Vector2 merkez, float egim)
    {
        Vector2 Yer(float x, float y) => merkez + new Vector2(x, y).Rotated(egim);
        Cokgen(new Color("9d7956"), Yer(-19, -12), Yer(18, -12), Yer(20, 12), Yer(-17, 13));
        Cokgen(new Color("dac7a1"), Yer(-18, -11), Yer(17, -11), Yer(19, 11), Yer(-16, 12));
        DrawPolyline([Yer(-18, -11), Yer(0, 2), Yer(17, -11)], new Color("a48660"), 1.2f, true);
        DrawCircle(Yer(0, 2), 3.05f, new Color("964a48"), true, -1, true);
        DrawCircle(Yer(0, 2), 1.25f, new Color("ad6558"), true, -1, true);
    }

    private static KolProvaKaresi YamacKaresi(float an)
    {
        float kayma = ProvaAkisi(an, 1.12f, 2.72f);
        float uzanma = ProvaAkisi(an, .88f, 2.72f);
        float cekis = ProvaAkisi(an, 3.17f, 5.06f);
        float birakma = ProvaAkisi(an, 5.1f, 6.22f);
        var aras = new KolluOyuncu("aras", new(147 + 38 * uzanma - 16 * cekis - 12 * birakma, 493 + 12 * uzanma - 7 * cekis),
            224, .23f * uzanma * (1 - birakma), new("b7a99b"));
        var togan = new KolluOyuncu("togan", new(343 - 41 * kayma - 32 * cekis + 25 * birakma, 501 + 58 * kayma - 57 * cekis),
            215, .27f * kayma * (1 - cekis), new("a4ada4"));
        var toganHedef = SerbestEl(togan, -1).Yaklas(
            new(new Vector2(234, 423).Lerp(new(228, 396), cekis), new Vector2(-.98f, -.19f), .14f),
            ProvaAkisi(an, 1.44f, 2.7f) * (1 - birakma));
        var tutulan = KollariKur(togan, -1, toganHedef);
        var arasHedef = SerbestEl(aras, 1).Yaklas(
            new(tutulan.IcKol.Bilek, new Vector2(.96f, .28f), ProvaAkisi(an, 2.39f, 2.72f)),
            uzanma * (1 - birakma));
        return new(KollariKur(aras, 1, arasHedef), tutulan);
    }

    internal static (KolPozu Aras, KolPozu Karsi, Vector2 ArasTutamagi, Vector2 KarsiTutamagi) KolProvasindaTemas(
        KolProvaSahnesi prova, float an)
    {
        var kare = prova == KolProvaSahnesi.Mektup ? MektupKaresi(an) : YamacKaresi(an);
        if (prova == KolProvaSahnesi.Yamac)
            return (kare.Aras.IcKol, kare.Karsi.IcKol, kare.Karsi.IcKol.Bilek, kare.Karsi.IcKol.Bilek);
        return (kare.Aras.IcKol, kare.Karsi.IcKol, kare.MektupMerkezi + MektupSolTutamak.Rotated(kare.MektupEgimi),
            kare.MektupMerkezi + MektupSagTutamak.Rotated(kare.MektupEgimi));
    }
}
