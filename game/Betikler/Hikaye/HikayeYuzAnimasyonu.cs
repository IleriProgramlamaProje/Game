using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    internal enum YuzIfadesi { Sakin, HafifGulumseme, Saskin, Endiseli, Kederli, Kararli, Sefkatli, GozlerKapali }

    internal sealed record MimikPlani(int BakisYonu, params YuzIfadesi[] Ifadeler)
    {
        internal Func<YuzIfadesi> CekimIfadesi { get; init; }
    }

    internal sealed record YuzParcalari(float GozY, float AgizY, Color Ten, Color Dudak, Color? Sakal = null,
        Rect2? EskiAgiz = null, Vector2? AgizOlcegi = null, string AltYuz = null,
        float PortreY = 0, float PortreOlcegi = 1, bool TemizGovde = false, bool Profil = false);

    private static readonly Dictionary<string, YuzParcalari> Yuzler = new()
    {
        ["aras"] = new(35, 43.75f, new("e8b98c"), new("835444"),
            AgizOlcegi: new(.54f, .48f), AltYuz: "aras_mimik_alt_yuz"),
        ["selcen"] = new(38, 45.7f, new("ebc09a"), new("b0394f"), EskiAgiz: new(-7.4f, 43.9f, 14.8f, 4.9f)),
        ["narin"] = new(38, 45.6f, new("cfa581"), new("783f34"), EskiAgiz: new(-5.2f, 44, 10.4f, 3.9f)),
        ["togan"] = new(38, 45.8f, new("d9a77c"), new("ac7861"), new("44362b"), new(-5.2f, 44.2f, 10.4f, 4.1f))
    };

    internal readonly record struct YuzPozu(float KasYuksekligi, float IcKas, float GozAcikligi, float AgizKivrimi)
    {
        public static YuzPozu Olustur(YuzIfadesi ifade) => ifade switch
        {
            YuzIfadesi.HafifGulumseme => new(-.1f, .15f, .76f, 1.15f),
            YuzIfadesi.Saskin => new(1.05f, .15f, 1.18f, .08f),
            YuzIfadesi.Endiseli => new(.18f, .95f, .92f, -.65f),
            YuzIfadesi.Kederli => new(-.28f, .94f, .66f, -.94f),
            YuzIfadesi.Kararli => new(-.35f, -.82f, .79f, -.20f),
            YuzIfadesi.Sefkatli => new(.05f, .54f, .83f, .61f),
            YuzIfadesi.GozlerKapali => new(-.18f, .86f, .08f, -.73f),
            _ => new(0, 0, .94f, 0)
        };

        public YuzPozu Gec(YuzPozu hedef, float oran) => new(
            Mathf.Lerp(KasYuksekligi, hedef.KasYuksekligi, oran),
            Mathf.Lerp(IcKas, hedef.IcKas, oran),
            Mathf.Lerp(GozAcikligi, hedef.GozAcikligi, oran),
            Mathf.Lerp(AgizKivrimi, hedef.AgizKivrimi, oran));
    }

    private sealed class MimikDurumu(MimikPlani plan)
    {
        private YuzPozu _onceki;
        private YuzIfadesi _ifade;
        private float _gecisAni;

        public int BakisYonu => plan.BakisYonu;

        public YuzPozu Poz(float an) =>
            _onceki.Gec(YuzPozu.Olustur(_ifade), Yumusat((an - _gecisAni) / .28f));

        public void Guncelle(int satir, float an, bool bastan)
        {
            var yeni = plan.CekimIfadesi?.Invoke() ?? plan.Ifadeler[Mathf.Min(plan.Ifadeler.Length - 1, satir)];
            if (!bastan && yeni == _ifade) return;
            _onceki = bastan ? YuzPozu.Olustur(yeni) : Poz(an);
            _ifade = yeni;
            _gecisAni = an;
        }
    }

    internal readonly record struct AgizPozu(float YariEn, float Aciklik, float Dis = 0)
    {
        public AgizPozu Olcekle(Vector2 olcek) => new(YariEn * olcek.X, Aciklik * olcek.Y, Dis);

        public AgizPozu Gec(AgizPozu hedef, float oran) => new(
            Mathf.Lerp(YariEn, hedef.YariEn, oran),
            Mathf.Lerp(Aciklik, hedef.Aciklik, oran),
            Mathf.Lerp(Dis, hedef.Dis, oran));
    }

    private static readonly AgizPozu KapaliAgiz = new(4, 0);
    private Dictionary<string, MimikDurumu> _mimikler;
    private bool _mimikYakinPlani;
    private bool _zamanaBagliMimikler;

    internal void MimikleriKur(IReadOnlyDictionary<string, MimikPlani> plan, bool yakinPlan = false)
    {
        _mimikler = plan.Where(girdi => YuzParcalariniBul(girdi.Key) != null && girdi.Value.Ifadeler.Length > 0)
            .ToDictionary(girdi => girdi.Key, girdi => new MimikDurumu(girdi.Value));
        foreach (string id in _mimikler.Keys)
            if (YuzParcalariniBul(id).AltYuz is { } altYuz)
                _dokular[altYuz] = GD.Load<Texture2D>($"res://Assets/hikaye/acilis/{altYuz}.svg");
        _mimikYakinPlani = yakinPlan;
        _zamanaBagliMimikler = plan.Values.Any(mimik => mimik.CekimIfadesi != null);
    }

    private void MimikleriGuncelle(int satir, bool bastan = false)
    {
        if (_mimikler == null) return;
        foreach (var mimik in _mimikler.Values) mimik.Guncelle(satir, OrtamZamani, bastan);
    }

    internal YuzPozu MimikPozu(string id) => _mimikler[id].Poz(OrtamZamani);

    internal AgizPozu DudakPozu(string id)
    {
        var olcek = YuzParcalariniBul(id).AgizOlcegi ?? Vector2.One;
        if (_aktifReplik == null || _metin.VisibleCharacters <= 0 || _siradakiSoz >= ZamanlananSozler.Length)
            return KapaliAgiz.Olcekle(olcek);
        var satir = _sozler[ZamanlananSozler[_siradakiSoz].Satir];
        if (KonusanOyuncu(satir) != id) return KapaliAgiz.Olcekle(olcek);
        return HarfAgzi(_aktifReplik, _metin.VisibleCharacters, _harfKonumu, olcek);
    }

    internal static AgizPozu HarfAgzi(string metin, int gorunen, float harfKonumu, Vector2 olcek)
    {
        if (string.IsNullOrEmpty(metin) || gorunen <= 0) return KapaliAgiz.Olcekle(olcek);
        int harf = Mathf.Min(gorunen - 1, metin.Length - 1);
        var poz = HarfinAgzi(metin, harf);
        if (harf + 1 < metin.Length)
            poz = poz.Gec(HarfinAgzi(metin, harf + 1), .65f * Yumusat(harfKonumu - harf - 1));
        return poz.Olcekle(olcek);
    }

    private static AgizPozu HarfinAgzi(string metin, int sira)
    {
        char harf = KucukHarf(metin[sira]);
        if (harf == 'ğ' && sira > 0) harf = KucukHarf(metin[sira - 1]);
        return harf switch
        {
            'a' or 'â' => new(4.4f, 4.2f),
            'e' or 'i' or 'î' => new(5.1f, 2.2f, .62f),
            'ı' => new(4.2f, 1.6f),
            'o' or 'ö' => new(2.75f, 3.55f),
            'u' or 'ü' or 'û' => new(2.4f, 2.6f),
            'p' or 'b' or 'm' => KapaliAgiz,
            'f' or 'v' => new(4.35f, 1.15f, .87f),
            _ when char.IsLetter(harf) => new(3.85f, 1.6f, .24f),
            _ => KapaliAgiz
        };
    }

    private static char KucukHarf(char harf) => harf switch
    {
        'I' => 'ı',
        'İ' => 'i',
        _ => char.ToLowerInvariant(harf)
    };

    private void MimikCiz(string id, Rect2 konum, Color ton)
    {
        if (!_mimikler.TryGetValue(id, out var mimik)) return;

        var yuz = YuzParcalariniBul(id);
        if (yuz.AltYuz is { } altYuz)
            DrawTextureRect(_dokular[altYuz], konum, false, ton);
        YuzuCiz(this, id, konum, ton, yuz, mimik.Poz(OrtamZamani), DudakPozu(id), OrtamZamani, mimik.BakisYonu);
    }

    internal static void YuzuCiz(CanvasItem cizim, string id, Rect2 konum, Color ton, YuzParcalari yuz,
        YuzPozu poz, AgizPozu agiz, float ortam, int bakisYonu)
    {
        var olcek = konum.Size / new Vector2(80, 112);
        var portreOlcegi = olcek;
        Vector2 Yer(float x, float y) => konum.Position
            + new Vector2(x * yuz.PortreOlcegi + 40, yuz.PortreY + y * yuz.PortreOlcegi) * portreOlcegi;
        olcek *= yuz.PortreOlcegi;
        var cizgi = new Color("634639") * ton;
        var koyu = new Color("352921") * ton;
        float goz = yuz.GozY;

        // SVG portresindeki sabit gözler aynı ten rengiyle örtülür.
        if (!yuz.TemizGovde)
            cizim.DrawRect(new Rect2(Yer(-7.2f, goz - 2), new Vector2(14.4f, 4) * olcek), yuz.Ten * ton);
        float kirpmaFazi = (ortam + bakisYonu * .77f + 4.4f) % 4.4f;
        float kirpma = Yumusat(1 - Mathf.Abs(kirpmaFazi - 3.45f) / .12f);
        float gozAcikligi = poz.GozAcikligi * (1 - .98f * kirpma);
        for (int yon = -1; yon <= 1; yon += 2)
        {
            if (yuz.Profil && yon == -1) continue;
            float x = yuz.Profil ? 12.7f : yon * 5.1f;
            bool aras = id is "aras" or "aras_yolcu";
            float sinir = aras ? 32.15f : goz - 5;
            float kas = goz - (aras ? 2.2f : 3.05f) - poz.KasYuksekligi;
            cizim.DrawPolyline([Yer(x + yon * 2.55f, Mathf.Max(sinir, kas + .25f)), Yer(x, Mathf.Max(sinir, kas - .26f)),
                Yer(x - yon * 2.55f, Mathf.Max(sinir, kas - poz.IcKas))], cizgi, 1.10f * olcek.Y, true);
            if (gozAcikligi < .28f)
            {
                cizim.DrawLine(Yer(x - 1.65f, goz), Yer(x + 1.65f, goz + .16f), koyu, .88f * olcek.Y, true);
                continue;
            }

            float bakis = bakisYonu * .40f;
            float yukariAsagi = Mathf.Max(0, -poz.AgizKivrimi) * .37f;
            var merkez = Yer(x + bakis, goz + yukariAsagi);
            var gozBoyutu = new Vector2(1.9f, 1.5f * gozAcikligi) * olcek;
            GozuCiz(cizim, merkez, gozBoyutu, id == "aylin" ? new Color("e6d7c8") * ton : koyu);
        }

        if (yuz.EskiAgiz is { } eski)
            cizim.DrawRect(new Rect2(Yer(eski.Position.X, eski.Position.Y), eski.Size * olcek), (yuz.Sakal ?? yuz.Ten) * ton);
        float agizX = yuz.Profil ? 13.35f : 0;
        Vector2 DudakYeri(float x, float y) => Yer(agizX + x, y);
        float orta = yuz.AgizY;
        float en = agiz.YariEn;
        float aciklikOlcegi = yuz.AgizOlcegi?.Y ?? 1;
        float kenar = orta - poz.AgizKivrimi * aciklikOlcegi * (agiz.Aciklik > .4f ? .50f : 1);
        float dudakKalinligi = olcek.Y * Mathf.Sqrt(aciklikOlcegi);
        var dudak = yuz.Dudak * ton;
        if (agiz.Aciklik < .35f)
        {
            cizim.DrawPolyline([DudakYeri(-en, kenar), DudakYeri(-en * .5f, Mathf.Lerp(kenar, orta, .8f)), DudakYeri(0, orta),
                DudakYeri(en * .5f, Mathf.Lerp(kenar, orta, .8f)), DudakYeri(en, kenar)], dudak, 1.04f * dudakKalinligi, true);
            return;
        }

        float acik = agiz.Aciklik;
        Vector2[] disHat = [DudakYeri(-en, kenar), DudakYeri(-en * .55f, orta - acik * .53f), DudakYeri(0, orta - acik * .59f),
            DudakYeri(en * .55f, orta - acik * .53f), DudakYeri(en, kenar), DudakYeri(en * .61f, orta + acik * .52f),
            DudakYeri(0, orta + acik * .71f), DudakYeri(-en * .61f, orta + acik * .52f)];
        cizim.DrawColoredPolygon(disHat, new Color("4a2526") * ton);
        if (agiz.Dis > .42f && id != "aylin")
            cizim.DrawLine(DudakYeri(-en * .40f, orta - acik * .29f), DudakYeri(en * .40f, orta - acik * .29f),
                new Color("ead9bf") * ton, Mathf.Min(.62f, acik * .35f) * olcek.Y, true);
        cizim.DrawPolyline([disHat[4], disHat[5], disHat[6], disHat[7], disHat[0]], dudak, .82f * dudakKalinligi, true);
    }

    private static void GozuCiz(CanvasItem cizim, Vector2 merkez, Vector2 yaricap, Color renk)
    {
        const int adet = 16;
        var noktalar = new Vector2[adet];
        for (int i = 0; i < adet; i++) noktalar[i] = merkez + Vector2.FromAngle(i * Mathf.Tau / adet) * yaricap;
        cizim.DrawColoredPolygon(noktalar, renk);
    }
}
