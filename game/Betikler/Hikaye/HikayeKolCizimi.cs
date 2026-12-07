using System.Collections.Generic;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private const float UstKolBoyu = 19;
    private const float AltKolBoyu = 18;
    private const float AvucPayi = 3.1f;

    private sealed record KolKiyafeti(string Govde, Color Kumas, Color Manset, Color Ten, float OmuzY);

    private static readonly Dictionary<string, KolKiyafeti> KolKiyafetleri = new()
    {
        ["aras"] = new("aras_kol_govde", new("8e2433"), new("c49651"), new("e8b98c"), 54),
        ["selcen"] = new("selcen_kol_govde", new("1e6b52"), new("d9a94a"), new("f0c9a4"), 61),
        ["togan"] = new("togan_kol_govde", new("6a6b4c"), new("55563c"), new("d9a77c"), 54)
    };

    private readonly record struct KolHedefi(Vector2 Avuc, Vector2 Yon, float Kavrama = 0)
    {
        public KolHedefi Yaklas(KolHedefi hedef, float oran) =>
            new(Avuc.Lerp(hedef.Avuc, oran), Yon.Lerp(hedef.Yon, oran).Normalized(),
                Mathf.Lerp(Kavrama, hedef.Kavrama, oran));
    }

    internal readonly record struct KolPozu(Vector2 Omuz, Vector2 Dirsek, Vector2 Bilek, Vector2 Avuc,
        Vector2 ElYonu, float Kavrama);

    private readonly record struct KolluOyuncu(string Id, Vector2 Taban, float Boy, float Egim, Color Ton,
        KolKiyafeti SahneKiyafeti = null, float UzuvOrani = 1, float OmuzX = 17)
    {
        public float Olcek => Boy / 112;
        public float KolOlcegi => Olcek * UzuvOrani;
        public KolKiyafeti Kiyafet => SahneKiyafeti ?? KolKiyafetleri[Id];
        public Vector2 GovdeBoyut => new(Boy * .71f, Boy);
        public Transform2D Durus => new(Egim, Taban - new Vector2(0, Boy / 2));
        public Vector2 Nokta(float x, float y) => Durus * new Vector2(x * GovdeBoyut.X / 80, (y - 56) * Olcek);
    }

    private readonly record struct KolluOyuncuPozu(KolluOyuncu Oyuncu, KolPozu DisKol, KolPozu IcKol);

    private static KolHedefi SerbestEl(KolluOyuncu oyuncu, int taraf) =>
        new(oyuncu.Nokta(taraf * 24, 94), Vector2.Down.Rotated(oyuncu.Egim - taraf * .23f), .26f);

    private static KolluOyuncuPozu KollariKur(KolluOyuncu oyuncu, int icTaraf, KolHedefi icHedef) =>
        new(oyuncu, KoluCoz(oyuncu, -icTaraf, SerbestEl(oyuncu, -icTaraf), -icTaraf),
            KoluCoz(oyuncu, icTaraf, icHedef, -icTaraf));

    private static KolPozu KoluCoz(KolluOyuncu oyuncu, int taraf, KolHedefi hedef, int dirsekTarafi)
    {
        float olcek = oyuncu.KolOlcegi;
        return KolEklemleriniHesapla(OmuzKonumu(oyuncu, taraf), hedef.Avuc, hedef.Yon,
            UstKolBoyu * olcek, AltKolBoyu * olcek, AvucPayi * olcek, dirsekTarafi, hedef.Kavrama);
    }

    private static Vector2 OmuzKonumu(KolluOyuncu oyuncu, int taraf) =>
        oyuncu.Nokta(taraf * oyuncu.OmuzX, oyuncu.Kiyafet.OmuzY);

    internal static KolPozu KolEklemleriniHesapla(Vector2 omuz, Vector2 avucHedefi, Vector2 elYonu, float ustKol,
        float altKol, float elPayi, int taraf, float kavrama)
    {
        Vector2 fark = avucHedefi - elYonu * elPayi - omuz;
        float uzaklik = fark.Length();
        Vector2 yon = uzaklik > .001f ? fark / uzaklik : Vector2.Down;
        // Uzunluklar sabit, ulaşılabilir hedef en fazla iki kol parçasının boyu kadar uzakta.
        float mesafe = Mathf.Clamp(uzaklik, Mathf.Abs(ustKol - altKol) + .01f, ustKol + altKol - .01f);
        float omuzdanIz = (ustKol * ustKol - altKol * altKol + mesafe * mesafe) / (2 * mesafe);
        float dirsekPayi = Mathf.Sqrt(Mathf.Max(0, ustKol * ustKol - omuzdanIz * omuzdanIz));
        Vector2 dirsek = omuz + yon * omuzdanIz + yon.Orthogonal() * (taraf * dirsekPayi);
        Vector2 bilek = omuz + yon * mesafe;
        return new(omuz, dirsek, bilek, bilek + elYonu * elPayi, elYonu, kavrama);
    }

    private void GovdeyiCiz(KolluOyuncu oyuncu, Transform2D kamera)
    {
        DrawSetTransformMatrix(kamera * oyuncu.Durus);
        var konum = new Rect2(-oyuncu.GovdeBoyut / 2, oyuncu.GovdeBoyut);
        DrawTextureRect(_dokular[KolKiyafetleri[oyuncu.Id].Govde], konum, false, oyuncu.Ton);
        if (_mimikler != null) MimikCiz(oyuncu.Id, konum, oyuncu.Ton);
        DrawSetTransformMatrix(kamera);
    }

    private void KolKumasiniCiz(KolluOyuncu oyuncu, KolPozu kol)
    {
        var kiyafet = oyuncu.Kiyafet;
        var kumas = (oyuncu.Id == "cemal" && kol.Omuz.X > oyuncu.Taban.X ? new Color("d4a14c") : kiyafet.Kumas)
            * oyuncu.Ton;
        var olcek = oyuncu.KolOlcegi;
        var altYon = (kol.Bilek - kol.Dirsek).Normalized();
        var kenar = altYon.Orthogonal();
        float dirsekKalinligi = 3.95f * olcek;
        float bilekKalinligi = 2.85f * olcek;
        var ucu = kol.Bilek + altYon * (.3f * olcek);

        DrawLine(kol.Omuz, kol.Dirsek, kumas, olcek * 9.4f, true);
        DrawCircle(kol.Omuz, olcek * 4.7f, kumas, true, -1, true);
        DrawCircle(kol.Dirsek, dirsekKalinligi, kumas, true, -1, true);
        Cokgen(kumas, kol.Dirsek - kenar * dirsekKalinligi, kol.Dirsek + kenar * dirsekKalinligi,
            ucu + kenar * bilekKalinligi, ucu - kenar * bilekKalinligi);
        DrawLine(kol.Dirsek + kenar * (dirsekKalinligi * .69f), ucu + kenar * (bilekKalinligi * .74f),
            kumas.Darkened(.17f), 1.2f * olcek, true);
        var manset = ucu - altYon * (1.15f * olcek);
        DrawLine(manset - kenar * bilekKalinligi, manset + kenar * bilekKalinligi,
            kiyafet.Manset * oyuncu.Ton, 1.65f * olcek, true);
    }

    private void EliCiz(KolluOyuncu oyuncu, KolPozu kol)
    {
        float olcek = oyuncu.KolOlcegi;
        var yon = kol.ElYonu;
        var kenar = yon.Orthogonal();
        float uzunluk = Mathf.Lerp(7.1f, 5.5f, kol.Kavrama);
        Vector2 ElNoktasi(float x, float y) => kol.Bilek + (yon * x + kenar * y) * olcek;
        var ten = oyuncu.Kiyafet.Ten * oyuncu.Ton;
        Cokgen(ten, ElNoktasi(-.55f, -1.75f), ElNoktasi(2, -2.45f), ElNoktasi(4.2f, -2.65f),
            ElNoktasi(uzunluk - .65f, -1.95f), ElNoktasi(uzunluk, -.2f), ElNoktasi(uzunluk - .9f, 1.6f),
            ElNoktasi(4.35f, 2.35f), ElNoktasi(2.9f, 3.15f), ElNoktasi(.9f, 2.1f), ElNoktasi(-.55f, 1.6f));
        DrawLine(ElNoktasi(2.25f, 2), ElNoktasi(4.1f + .35f * kol.Kavrama, 1.1f - .8f * kol.Kavrama),
            ten.Darkened(.21f), .55f * olcek, true);
    }
}
