using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private sealed record GovdeKaydi(int Index, string Kumas, string Manset, string Ten,
        float GozY, float AgizY, float PortreY, float PortreOlcegi);

    private sealed record SahnePortresi(Rect2 Bolge, KolKiyafeti Kiyafet, YuzParcalari Yuz, float OmuzX);
    private sealed record SahneDuygusu(string Oyuncu, int Bakis, params YuzIfadesi[] Replikler);
    private readonly record struct KolIstegi(Vector2 Hedef, float Oran = 1, Vector2? Yon = null,
        float Kavrama = .65f);
    private readonly record struct SahneOyuncusu(KolluOyuncu Govde, KolPozu Sol, KolPozu Sag);

    private const string GovdeDosyasi = "res://Assets/hikaye/acilis/oyuncu_govdeleri.svg";
    private static Dictionary<string, SahnePortresi> _sahnePortreleri;
    private Texture2D _govdeDokusu;
    private bool _erenRahatladi;

    private void OyunculuguKur()
    {
        bool yeniCekimler = BolumUcDortMimikleri.TryGetValue(_sahneId, out var isaretler);
        bool sonCekimler = BolumBesAltiMimikleri.TryGetValue(_sahneId, out var sonIsaretler);
        if (!KurulusSahnesi && !BosEyerSahnesi && !BolumBirPlanlari.ContainsKey(_sahneId)
            && !BolumIkiPlanlari.ContainsKey(_sahneId) && !yeniCekimler && !sonCekimler) return;

        _govdeDokusu = GD.Load<Texture2D>(GovdeDosyasi);
        _sahnePortreleri ??= SahnePortreleriniOku(_govdeDokusu.GetWidth() / 6);
        string[] kisiler = KurulusSahnesi ? ["kardes_bir", "kardes_iki", "kardes_uc"]
            : BosEyerSahnesi ? ["aras_genc", "togan_genc", "selcen_genc", "narin"]
            : _bolumPlani.Kisiler;

        var plan = kisiler.ToDictionary(id => id, id => new MimikPlani(0, YuzIfadesi.Sakin));
        if (sonCekimler) CekimMimikleriniEkle(plan, sonIsaretler, SonCekimIfadesi);
        else if (yeniCekimler) CekimMimikleriniEkle(plan, isaretler, KosulluCekimIfadesi);
        else
            foreach (var duygu in OyunculukPlanlari[_sahneId])
                plan[duygu.Oyuncu] = new MimikPlani(duygu.Bakis, duygu.Replikler);
        if (_erenRahatladi && !sonCekimler) plan["eren_yoksul"] = new MimikPlani(1, Gulumse);
        MimikleriKur(plan, _mimikYakinPlani);
    }

    private static Dictionary<string, SahnePortresi> SahnePortreleriniOku(float karoEni)
    {
        float karoBoyu = karoEni * 112 / 80;
        var kayitlar = JsonSerializer.Deserialize<Dictionary<string, GovdeKaydi>>(
            FileAccess.GetFileAsString("res://Veri/Hikaye/oyuncu_govdeleri.json"));
        return kayitlar.ToDictionary(girdi => girdi.Key, girdi =>
        {
            string id = girdi.Key;
            var k = girdi.Value;
            bool profil = id == "kardes";
            var ten = new Color(k.Ten);
            float omuz = profil ? 36 : id is "selcen" or "selcen_genc" ? 58 : id == "narin" ? 56 : 55;
            var kiyafet = new KolKiyafeti(null, new(k.Kumas), new(k.Manset), ten, k.PortreY + omuz * k.PortreOlcegi);
            var dudak = new Color(id switch
            {
                "selcen" or "selcen_genc" => "a03747",
                "togan" or "orhan" or "kutalmis" or "timur" or "batur" or "turgut" or "kemal" or "savci" or "demir" => "ad8066",
                "selim" or "selim_sanik" or "idris" or "mahmud" or "sungur" => "5e514b",
                _ => "754337"
            });
            Vector2 agizOlcegi = id switch
            {
                "aras" or "aras_yolcu" => new(.54f, .48f),
                "selcen" => Vector2.One,
                "kardes" => new(.45f, .53f),
                _ => new(.89f, .80f)
            };
            var yuz = new YuzParcalari(k.GozY, k.AgizY, ten, dudak, AgizOlcegi: agizOlcegi, PortreY: k.PortreY,
                PortreOlcegi: k.PortreOlcegi, TemizGovde: true, Profil: profil);
            var bolge = new Rect2(k.Index % 6 * karoEni, k.Index / 6 * karoBoyu, karoEni, karoBoyu);
            return new SahnePortresi(bolge, kiyafet, yuz, profil ? 13 : 17 * k.PortreOlcegi);
        });
    }

    private static string GovdeId(string oyuncu) => oyuncu is "kardes_bir" or "kardes_iki" or "kardes_uc" ? "kardes" : oyuncu;

    internal static (Rect2 Bolge, YuzParcalari Yuz) KartPortresi(string id, float karoEni)
    {
        _sahnePortreleri ??= SahnePortreleriniOku(karoEni);
        var portre = _sahnePortreleri[id];
        return (portre.Bolge, portre.Yuz);
    }

    private YuzParcalari YuzParcalariniBul(string id) => _govdeDokusu == null
        ? Yuzler.GetValueOrDefault(id) : _sahnePortreleri.GetValueOrDefault(GovdeId(id))?.Yuz;

    private string KonusanOyuncu(HikayeSatir satir)
    {
        if (KurulusSahnesi) return satir.KonusanBasligi switch
        {
            "Birinci kardeş" => "kardes_bir",
            "İkinci kardeş" => "kardes_iki",
            "Üçüncü kardeş" => "kardes_uc",
            _ => null
        };
        if (BosEyerSahnesi && satir.KonusanId is "aras" or "togan" or "selcen") return satir.KonusanId + "_genc";
        if (_sahneId == "ch02_s01" && satir.KonusanId == "aras") return "aras_genc";
        if (_sahneId is "ch04_s03" or "ch04_s03_04" && satir.KonusanId == "aras") return "aras_yolcu";
        if (_sahneId == "ch06_s07f" && satir.KonusanId == "aras" && Zaman >= 32) return "aras_yolcu";
        if (_sahneId == "ch06_s10" && satir.KonusanId == "deniz") return "deniz_yasli";
        if (_sahneId is "ch01_s08" or "ch01_s08_03" && satir.KonusanId == "eren") return "eren_yoksul";
        if (_sahneId is "ch06_s03" or "ch06_s03_03" && satir.KonusanId == "selim") return "selim_sanik";
        return satir.Portre ?? satir.KonusanId;
    }

    internal IEnumerable<string> HareketliPortreler => _mimikler?.Keys.AsEnumerable() ?? [];

    internal string AktifOyuncu() => _aktifReplik != null && _siradakiSoz < ZamanlananSozler.Length
        ? KonusanOyuncu(_sozler[ZamanlananSozler[_siradakiSoz].Satir]) : null;

    private SahneOyuncusu OyuncuPozu(string id, float x, float zemin, float boy, Color ton,
        KolIstegi? sol = null, KolIstegi? sag = null, float egim = 0, bool sabit = false)
    {
        var portre = _sahnePortreleri[GovdeId(id)];
        float nefes = sabit ? 0 : Mathf.Sin(OrtamZamani * 1.8f + x * .028f) * (boy * .0055f);
        var renk = id == AktifOyuncu() ? ton.Lerp(Colors.White, .16f) : ton;
        float kolOrani = portre.Yuz.Profil ? 1.22f : portre.Yuz.PortreOlcegi;
        var govde = new KolluOyuncu(id, new(x, zemin + nefes), boy, egim, renk, portre.Kiyafet, kolOrani, portre.OmuzX);
        return new(govde, SahneKolunuCoz(govde, -1, sol), SahneKolunuCoz(govde, 1, sag));
    }

    private KolPozu SahneKolunuCoz(KolluOyuncu govde, int taraf, KolIstegi? istek)
    {
        float salinim = Mathf.Sin(OrtamZamani * 1.64f + govde.Taban.X * .021f + taraf) * .036f;
        var ustYon = Vector2.Down.Rotated(govde.Egim - taraf * (.31f + salinim));
        var altYon = Vector2.Down.Rotated(govde.Egim + taraf * (.13f - salinim));
        var omuz = OmuzKonumu(govde, taraf);
        var dirsek = omuz + ustYon * (UstKolBoyu * govde.KolOlcegi);
        var bilek = dirsek + altYon * (AltKolBoyu * govde.KolOlcegi);
        var dinlenme = new KolPozu(omuz, dirsek, bilek, bilek + altYon * (AvucPayi * govde.KolOlcegi), altYon, .18f);
        if (istek is not { Oran: > 0 } jest) return dinlenme;

        var yon = jest.Yon ?? (jest.Hedef - omuz).Normalized();
        if (yon.LengthSquared() < .01f) yon = Vector2.Down;
        int dirsekTarafi = yon.X * taraf > .5f || yon.Y < -.55f ? -taraf : taraf;
        var kol = KoluCoz(govde, taraf, new(jest.Hedef, yon, jest.Kavrama), dirsekTarafi);
        if (jest.Oran >= 1) return kol;
        // Interpolate both joints from the resting silhouette before the hand reaches its mark.
        var ust = ustYon.Slerp((kol.Dirsek - omuz).Normalized(), jest.Oran);
        var alt = altYon.Slerp((kol.Bilek - kol.Dirsek).Normalized(), jest.Oran);
        var elYonu = altYon.Slerp(yon, jest.Oran).Normalized();
        dirsek = omuz + ust * (UstKolBoyu * govde.KolOlcegi);
        bilek = dirsek + alt * (AltKolBoyu * govde.KolOlcegi);
        return new KolPozu(omuz, dirsek, bilek, bilek + elYonu * (AvucPayi * govde.KolOlcegi),
            elYonu, Mathf.Lerp(dinlenme.Kavrama, jest.Kavrama, jest.Oran));
    }

    private void OyuncuGovdesiniCiz(SahneOyuncusu poz, float gorunenOran = 1)
    {
        var oyuncu = poz.Govde;
        bool donuk = Mathf.Abs(oyuncu.Egim) > .001f;
        if (donuk) DrawSetTransformMatrix(_sahneKamerasi * oyuncu.Durus);
        var solUst = donuk ? -oyuncu.GovdeBoyut / 2
            : oyuncu.Taban - new Vector2(oyuncu.GovdeBoyut.X * .5f, oyuncu.Boy);
        Rect2 alan = new(solUst, oyuncu.GovdeBoyut);
        string atlasId = GovdeId(oyuncu.Id);
        if (atlasId == "selcen" && _sahneId is "ch05_s02_03" or "ch05_s04" or "ch06_s09" or "ch06_s09_evlilik"
            or "ch06_s09g1" or "ch06_s09g4" or "ch06_s09g6")
            atlasId = "selcen_kolyesiz";
        var kaynak = _sahnePortreleri[atlasId].Bolge;
        var hedef = new Rect2(alan.Position, new Vector2(alan.Size.X, alan.Size.Y * gorunenOran));
        kaynak.Size = new Vector2(kaynak.Size.X, kaynak.Size.Y * gorunenOran);
        DrawTextureRectRegion(_govdeDokusu, hedef, kaynak, oyuncu.Ton);
        MimikCiz(oyuncu.Id, alan, oyuncu.Ton);
        if (donuk) DrawSetTransformMatrix(_sahneKamerasi);
    }

    private void OyuncuKolunuCiz(KolluOyuncu govde, KolPozu kol, bool sargi = false)
    {
        KolKumasiniCiz(govde, kol);
        if (sargi)
        {
            Vector2 onkol = (kol.Bilek - kol.Dirsek).Normalized();
            Vector2 kenar = onkol.Orthogonal() * govde.KolOlcegi;
            for (int i = 0; i < 6; i++)
            {
                var yer = kol.Dirsek.Lerp(kol.Bilek, .18f + i * .115f);
                DrawLine(yer - kenar * 3.25f, yer + kenar * 3.25f + onkol * govde.KolOlcegi,
                    new Color(i % 2 == 0 ? "d6c8a9" : "b7ac94") * govde.Ton, govde.KolOlcegi * 2.3f, true);
            }
        }
        EliCiz(govde, kol);
    }

    private void OyuncuyuCiz(SahneOyuncusu poz, bool solOnde = false, bool sagOnde = false, bool sargi = false)
    {
        if (Mathf.Abs(poz.Govde.Egim) < .001f) TemasGolgesi(poz.Govde.Taban, poz.Govde.Boy);
        if (!solOnde) OyuncuKolunuCiz(poz.Govde, poz.Sol);
        if (!sagOnde) OyuncuKolunuCiz(poz.Govde, poz.Sag, sargi);
        OyuncuGovdesiniCiz(poz);
        if (solOnde) OyuncuKolunuCiz(poz.Govde, poz.Sol);
        if (sagOnde) OyuncuKolunuCiz(poz.Govde, poz.Sag, sargi);
    }

    private SahneOyuncusu Oyuncu(string id, float x, float zemin, float boy, KolIstegi? sol = null,
        KolIstegi? sag = null, Color? ton = null, bool sagSargi = false)
    {
        var poz = OyuncuPozu(id, x, zemin, boy, ton ?? SahneTonu, sol, sag);
        OyuncuyuCiz(poz, sol?.Oran > .02f, sag?.Oran > .02f || sagSargi, sagSargi);
        return poz;
    }

    private float Jest(float bas, float temas, float tut, float son) => Akis(bas, temas) * (1 - Akis(tut, son));

    private Vector2 AvuctanAvuca(KolPozu veren, KolPozu alan, float an) =>
        veren.Avuc.Lerp(alan.Avuc, Akis(an - .12f, an + .12f));

    private void YakinPlandaEl(string id, Vector2 avuc, Vector2 elYonu, float olcek, float kolBoyu, float kavrama)
    {
        var kiyafet = _sahnePortreleri[id].Kiyafet;
        var oyuncu = new KolluOyuncu(id, Vector2.Zero, 112 * olcek, 0, Colors.White, kiyafet);
        var bilek = avuc - elYonu * (AvucPayi * olcek);
        var dirsek = bilek - elYonu * (kolBoyu * .46f);
        var omuz = dirsek - elYonu.Rotated(.10f) * (kolBoyu * .54f);
        OyuncuKolunuCiz(oyuncu, new KolPozu(omuz, dirsek, bilek, avuc, elYonu, kavrama));
    }

    private KolIstegi SelamJesti(float x, float zemin, float boy, float oran, int taraf) =>
        new(new Vector2(x - taraf * boy * .035f, zemin - boy * .405f), oran, new Vector2(-taraf, -.35f).Normalized(), .24f);

    private static readonly Dictionary<string, SahneDuygusu[]> OyunculukPlanlari = new()
    {
        ["ch01_s01"] = [
            new("kardes_bir", 1, Keder, Karar, Sakin, Kaygi),
            new("kardes_iki", 1, Sakin, Kaygi, Karar, Sakin),
            new("kardes_uc", -1, Keder, Kaygi, Kaygi, Sefkat)],
        ["ch01_s02"] = [
            new("aras_genc", 1, Kaygi, Saska, Karar, Saska, Kaygi, Keder, Keder),
            new("togan_genc", -1, Keder, Keder, Kaygi, Karar, Keder, Keder, Kaygi),
            new("selcen_genc", -1, Kaygi, Kaygi, Kaygi, Kaygi, Karar, Kaygi, Keder),
            new("narin", -1, Keder, Keder, Keder, Keder, Keder, Keder, Sefkat)],
        ["ch01_s03"] = [
            new("narin", 1, Keder, Keder, Sefkat, Kaygi, Karar, Sefkat, Keder, Sefkat),
            new("aras", -1, Kaygi, Saska, Keder, Kaygi, Keder, Keder, Sakin, Karar),
            new("togan", -1, Sakin, Sakin, Sakin, Sakin, Sakin, Kaygi, Karar, Keder),
            new("deniz", 1, Keder), new("timur", 1, Karar), new("alper", -1, Keder)],
        ["ch01_s03_03"] = [
            new("aras", 1, Kaygi, Keder, Kaygi, Keder, Sakin, Kaygi, Sefkat),
            new("selim", -1, Kaygi, Sefkat, Karar), new("selcen", -1, Sakin, Sakin, Sakin, Kaygi, Sefkat, Kaygi, Sefkat)],
        ["ch01_s04"] = [
            new("aras", 1, Kaygi, Karar, Kaygi, Gulumse, Sakin, Karar, Gulumse),
            new("elif", -1, Karar, Sakin, Sakin, Gulumse, Sakin, Kaygi, Karar),
            new("selim", 1, Sakin, Kaygi, Kaygi, Sakin, Sefkat),
            new("cemal", -1, Sakin, Sakin, Saska, Gulumse), new("kemal", 1, Sakin, Kaygi, Karar, Kaygi),
            new("idris", 1, Karar), new("timur", -1, Karar), new("togan", -1, Sakin, Karar)],
        ["ch01_s04_07"] = [new("aras", 1, Kaygi), new("togan", 1, Karar), new("timur", -1, Gulumse)],
        ["ch01_s05"] = [
            new("aras", 1, Sakin, Saska, Gulumse, Sakin, Kaygi, Sefkat, Kaygi, Gulumse),
            new("selcen", -1, Kaygi, Gulumse, Gulumse, Karar, Sefkat, Sefkat, Kaygi, Gulumse)],
        ["ch01_s06"] = [
            new("aras", 1, Sakin, Karar, Saska, Kaygi, Kaygi, Sefkat),
            new("selcen", -1, Sakin, Sakin, Sakin, Karar, Kaygi, Sefkat),
            new("selim", 1, Karar, Kaygi, Sefkat, Sakin)],
        ["ch01_s07"] = [
            new("aras", -1, Sakin), new("gokce", 1, Kaygi), new("demir", 1, Karar),
            new("cemal", -1, Gulumse), new("kaya", 1, Sakin), new("cicek", -1, Gulumse)],
        ["ch01_s08"] = [
            new("eren_yoksul", 1, Kaygi, Kaygi, Saska, Karar), new("aylin", 1, Karar), new("umay", -1, Kaygi),
            new("cemal", -1, Keder), new("aras", -1, Kaygi, Kaygi, Karar, Sefkat)],
        ["ch01_s08_03"] = [new("eren_yoksul", 1, Sefkat), new("aras", -1, Sefkat), new("selim", -1, Sakin)],
        ["ch01_s09"] = [
            new("elif", 1, Karar, Kaygi, Karar, Kaygi, Karar, Kaygi, Karar, Kaygi),
            new("aras", -1, Kaygi, Saska, Kaygi, Saska, Kaygi, Karar, Kaygi, Karar)],
        ["ch02_s01"] = [
            new("aras_genc", 1, Gulumse, Gulumse, Gulumse, Karar, Gulumse, Sakin, Kaygi, Keder, Keder),
            new("togan", -1, Gulumse, Saska, Gulumse, Karar, Kaygi, Gulumse, Kaygi, Keder, Keder)],
        ["ch02_s01_04"] = [new("aras_genc", 1, Kaygi), new("togan", 1, Karar)],
        ["ch02_s02"] = [
            new("cemal", -1, Kaygi, Saska, Gulumse, Saska, Sakin, Gulumse, Kaygi, Sakin, Sefkat),
            new("deniz", 1, Sakin, Gulumse, Gulumse, Saska, Gulumse, Gulumse, Karar),
            new("aras", -1, Sakin, Sakin, Sakin, Saska, Gulumse, Gulumse, Kaygi, Kaygi, Sakin),
            new("alper", -1, Sakin, Sakin, Sakin, Karar, Karar, Gulumse)],
        ["ch02_s02_07"] = [
            new("deniz", 1, Karar, Saska, Gulumse, Sakin, Sefkat),
            new("cemal", -1, Sakin, Gulumse, Saska, Sakin, Kaygi),
            new("aras", -1, Sakin, Gulumse, Sakin, Kaygi, Saska)],
        ["ch02_s03"] = [
            new("ahu", 1, Gulumse, Sefkat, Kaygi, Karar, Sakin, Sefkat, Gulumse),
            new("aras", -1, Karar, Saska, Gulumse, Kaygi, Sakin, Gulumse, Sakin),
            new("selcen", -1, Sakin, Saska, Kaygi, Sakin, Sefkat, Sakin, Gulumse),
            new("suna", 1, Karar)],
        ["ch02_s04"] = [
            new("ahu_cocuk", 1, Karar, Gulumse, Saska), new("aras_cocuk", -1, Saska, Kaygi, Gulumse),
            new("togan_cocuk", -1, Gulumse, Kaygi, Karar),
            new("aras_genc", 1, Kaygi, Kaygi, Kaygi, Sefkat, Kaygi, Karar, Saska, Sefkat),
            new("ahu_genc", -1, Kaygi, Kaygi, Kaygi, Keder, Kaygi, Keder, Gulumse, Sefkat),
            new("togan_genc", -1, Sefkat),
            new("ahu", -1, Sakin, Sakin, Sakin, Sakin, Sakin, Sakin, Sakin, Sakin, Sefkat, Gulumse, Gulumse),
            new("aras", 1, Gulumse, Sakin, Sakin, Sakin, Sakin, Sakin, Sakin, Sakin, Saska, Gulumse, Gulumse)],
        ["ch02_s05"] = [
            new("selcen", -1, Sakin, Kaygi, Gulumse, Sakin, Sakin, Sakin, Sakin, Sefkat),
            new("aras", 1, Kaygi, Saska, Sefkat, Sakin, Sakin, Sakin, Sakin, Sefkat),
            new("selcen_genc", -1, Sakin, Sakin, Sakin, Kaygi, Sefkat, Keder, Sefkat),
            new("aras_genc", 1, Sakin, Sakin, Sakin, Kaygi, Sefkat, Kaygi, Sefkat),
            new("orhan", 1, Karar), new("kutalmis", -1, Gulumse)],
        ["ch02_s05_04"] = [
            new("aras", 1, Saska, Gulumse, Sakin, Saska, Sefkat), new("selcen", -1, Gulumse, Sefkat),
            new("selim", -1, Sakin, Sakin, Sefkat, Sakin, Gulumse)],
        ["ch02_s06"] = [
            new("selcen", 1, Sefkat, Karar),
            new("kutalmis", -1, Sefkat, Gulumse, Karar, Sakin, Gulumse, Sakin, Karar, Kaygi, Karar, Gulumse),
            new("aras", 1, Sakin, Sakin, Sakin, Kaygi, Saska, Kaygi, Saska, Karar, Kaygi, Gulumse),
            new("selim", -1, Sefkat)],
        ["ch02_s07"] = [
            new("suna", 1, Karar, Kaygi, Sakin, Sakin, Karar), new("ahu", -1, Karar, Kaygi, Sakin, Kaygi, Karar),
            new("aras", 1, Kaygi, Karar), new("elif", -1, Kaygi), new("savci", 1, Karar), new("sungur", 1, Karar),
            new("alper", -1, Karar, Kaygi)],
        ["ch02_s08"] = [
            new("suna", 1, Karar), new("aras", 1, Kaygi, Karar, Saska, Karar, Saska),
            new("elif", -1, Kaygi, Kaygi, Kaygi, Karar, Saska), new("ahu", -1, Sakin, Karar, Karar, Kaygi, Karar),
            new("selcen", -1, Kaygi)]
    };

    private const YuzIfadesi Sakin = YuzIfadesi.Sakin, Gulumse = YuzIfadesi.HafifGulumseme,
        Saska = YuzIfadesi.Saskin, Kaygi = YuzIfadesi.Endiseli, Keder = YuzIfadesi.Kederli,
        Karar = YuzIfadesi.Kararli, Sefkat = YuzIfadesi.Sefkatli;
}
