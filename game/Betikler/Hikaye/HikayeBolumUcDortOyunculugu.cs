using System;
using System.Collections.Generic;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private sealed record CekimDuygusu(string Oyuncu, int Bakis, YuzIfadesi Ilk,
        params (float An, YuzIfadesi Ifade)[] Isaretler)
    {
        public YuzIfadesi Anlik(float an)
        {
            for (int i = Isaretler.Length - 1; i >= 0; i--)
                if (an >= Isaretler[i].An) return Isaretler[i].Ifade;
            return Ilk;
        }
    }

    private static void CekimMimikleriniEkle(Dictionary<string, MimikPlani> plan, CekimDuygusu[] isaretler,
        Func<CekimDuygusu, YuzIfadesi> ifade)
    {
        foreach (var oyuncu in isaretler)
            plan[oyuncu.Oyuncu] = new MimikPlani(oyuncu.Bakis, oyuncu.Ilk)
            {
                CekimIfadesi = () => ifade(oyuncu)
            };
    }

    private YuzIfadesi KosulluCekimIfadesi(CekimDuygusu oyuncu) => (_sahneId, oyuncu.Oyuncu) switch
    {
        ("ch03_s03", "gokce") => _hasat ? Gulumse : Kaygi,
        ("ch03_s06_03", "selcen") when Zaman < 19 => _selcenYakin ? Sefkat : Zaman < 6 ? Sakin : Kaygi,
        ("ch03_s06_06", "ahu") when !_ahuKarsilikli => Zaman < 10 ? Sakin : Sefkat,
        ("ch04_s01d_07", "kemal") => _kemalTutumu switch { 0 => Karar, 1 => Sakin, _ => Kaygi },
        ("ch04_s02d", "eren") when !_iadeBasladi => Zaman < 22 ? Kaygi : Karar,
        ("ch04_s02k", "suna") when _ateskes => Zaman < 16 ? Karar : Sakin,
        ("ch04_s02b", "savci") when !_gecitHazir => Zaman < 11 ? Sakin : Kaygi,
        ("ch04_s03", "gokce") => _ekineYardim ? Gulumse : Kaygi,
        ("ch04_s05", "ahu") when _ahuDortYakin && Zaman is >= 17 and < 26 => Kaygi,
        ("ch04_s06", "selcen") when !_selcenErken && Zaman >= 22 => _selcenGec ? Kaygi : Karar,
        ("ch04_s07_04", "selim") when !_selimErken && !_selimIma => Sakin,
        ("ch04_s07_04", "aras") when _ahuErken && Zaman is >= 35 and < 42 => _ahuDortYakin ? Sefkat : Karar,
        _ => oyuncu.Anlik(Zaman)
    };

    private static readonly Dictionary<string, CekimDuygusu[]> BolumUcDortMimikleri = new()
    {
        ["ch03_s01"] = [
            new("elif", 1, Karar, (9, Kaygi), (40, Karar)),
            new("aras", -1, Sakin, (9, Saska), (18, Kaygi), (29, Karar), (39, Keder), (46, Saska)),
            new("selim", -1, Sakin, (18, Saska), (22, Karar), (29, Kaygi), (39, Keder)),
            new("suna", -1, Karar, (29, Kaygi))],
        ["ch03_s02"] = [
            new("turgut", 1, Sakin, (6, Kaygi), (11, Karar)),
            new("savci", 1, Sakin, (10, Karar), (15, Kaygi)),
            new("sungur", -1, Karar), new("suna", 1, Karar, (39, Sakin)),
            new("aras", 1, Kaygi, (24, Saska), (30, Karar), (43, Kaygi), (51.4f, YuzIfadesi.GozlerKapali), (53.1f, Keder)),
            new("batur", -1, Karar, (24, Keder), (31, Kaygi), (34, Karar), (39, Sakin)),
            new("ahu", -1, Sakin, (30, Kaygi), (39, Karar)),
            new("togan", -1, Kaygi, (46, Keder))],
        ["ch03_s03"] = [
            new("aras", -1, Sakin, (8, Kaygi), (18, Karar), (23, Saska), (43, Karar)),
            new("elif", 1, Karar, (19, Kaygi), (42, Sefkat), (47, Karar)),
            new("kemal", -1, Kaygi, (4, Karar), (8, Kaygi), (12, Sakin), (23, Karar)),
            new("gokce", 1, Sakin)],
        ["ch03_s04"] = [
            new("eren", 1, Kaygi, (8, Keder), (15, Karar), (22, Keder)),
            new("aras", -1, Sakin, (12, Karar), (17, Kaygi), (24, Keder)),
            new("elif", 1, Karar, (23, Kaygi)), new("cicek", -1, Sefkat), new("savci", -1, Karar)],
        ["ch03_s05"] = [
            new("aras", -1, Kaygi, (9, Keder), (41, Kaygi), (49, Keder)),
            new("narin", 1, Keder, (8, Sefkat), (13, Karar), (41, Sefkat)),
            new("aras_genc", 1, Sakin, (20, Saska), (24, Kaygi), (27, Gulumse), (35, Keder)),
            new("togan_genc", -1, Sakin, (21, Karar), (27, Gulumse), (34, Kaygi)),
            new("orhan", -1, Kaygi, (35, Karar), (38, Sefkat))],
        ["ch03_s05_03"] = [new("aras", 1, Kaygi, (9, Karar), (14, Saska), (17, Gulumse)),
            new("kutalmis", -1, Sakin, (4, Sefkat), (9, Kaygi), (14, Gulumse))],
        ["ch03_s06"] = [new("selcen", -1, Sefkat, (4, Gulumse), (8, Saska), (12, Gulumse)),
            new("aras", 1, Kaygi, (5, Gulumse), (12, Sefkat))],
        ["ch03_s06_03"] = [new("selcen", -1, Sefkat), new("aras", 1, Kaygi, (4, Sefkat), (19, Sakin), (26, Karar), (35, Kaygi), (40, Saska)),
            new("ahu", -1, Sakin, (22, Keder), (29, Karar), (36, Kaygi), (40, Sefkat))],
        ["ch03_s06_06"] = [new("ahu", -1, Kaygi, (7, Sefkat), (11, Keder), (16, Sakin)),
            new("aras", 1, Sakin, (7, Keder), (10, Sefkat), (15, Kaygi))],
        ["ch03_s06_aciklik"] = [new("selcen", -1, Sakin, (4, Saska), (6, Kaygi), (11, Karar)),
            new("aras", 1, Kaygi, (5, Karar), (11, Kaygi), (15, Sefkat))],
        ["ch03_s07"] = [new("aras", 0, Kaygi, (6, Sakin), (11, Kaygi), (16, Saska), (20, Karar)),
            new("selim", 1, Karar, (11, Kaygi)), new("timur", -1, Kaygi, (11, Karar), (16, Sakin)),
            new("suna", -1, Sakin, (11, Kaygi), (16, Karar)), new("kemal", 1, Kaygi),
            new("elif", 1, Karar), new("sungur", 1, Karar), new("batur", -1, Sakin)],
        ["ch03_s07_05"] = [new("aras", 0, Kaygi, (2.6f, Karar), (5.2f, Sakin))],
        ["ch03_s07_rota_divan_kilic_ilk_gorusme"] = IkiHeyetinIfadeleri("selim", "timur"),
        ["ch03_s07_rota_divan_baris_gorusme"] = IkiHeyetinIfadeleri("selim", "suna"),
        ["ch03_s07_rota_kilic_baris_gorusme"] = IkiHeyetinIfadeleri("timur", "suna"),
        ["ch03_s07_rota_divan_kilic_gorusme"] = IkiHeyetinIfadeleri("selim", "timur"),
        ["rota_divan"] = [new("elif", 1, Karar, (4, Gulumse)), new("selim", -1, Sakin, (5, Karar))],
        ["rota_kilic"] = [new("sungur", 1, Karar), new("timur", -1, Sakin, (5, Karar))],
        ["rota_baris"] = [new("suna", 0, Kaygi, (3, Karar), (8, Sakin))],
        ["ch04_s01d"] = [new("aras", 0, Sakin, (12, Kaygi), (17, Karar)), new("elif", 1, Karar, (15, Kaygi), (18, Sefkat)),
            new("selim", 1, Sakin, (7, Karar), (15, Kaygi)), new("kemal", -1, Kaygi, (15, Karar)),
            new("idris", 1, Karar), new("mahmud", -1, Karar), new("leyla", -1, Kaygi), new("gokce", 1, Kaygi, (4, Sakin))],
        ["ch04_s01d_07"] = [new("aras", 1, Sakin, (5, Kaygi)), new("elif", -1, Karar), new("kemal", -1, Kaygi)],
        ["ch04_s02d"] = [new("eren", 1, Kaygi, (18, Saska), (22, Sefkat)), new("elif", 1, Karar, (24, Kaygi)),
            new("aras", -1, Karar, (22, Sefkat), (33, Kaygi), (39, Karar)), new("selim", 1, Kaygi, (35, Karar), (42, Keder)),
            new("gokce", -1, Sakin), new("kemal", 1, Karar)],
        ["ch04_s01k"] = [new("alper", 1, Karar, (9, Kaygi)), new("sungur", -1, Kaygi, (9, Karar)),
            new("timur", 0, Karar, (21, Kaygi)), new("aras", -1, Sakin, (18, Kaygi), (21, Karar)),
            new("togan", 1, Kaygi, (25, Karar), (29, Keder))],
        ["ch04_s02k"] = [new("alper", 1, Karar, (18, Keder), (23, Kaygi)), new("sungur", -1, Karar, (19, Kaygi), (26, Karar)),
            new("umay", 1, Kaygi, (28, Karar)), new("togan", -1, Keder), new("aras", -1, Kaygi), new("suna", -1, Kaygi)],
        ["ch04_s02k_05"] = [new("togan", 1, Sakin, (4, Sefkat)), new("aras", -1, Kaygi, (7, Sefkat)), new("savci", -1, Kaygi)],
        ["ch04_s01b"] = [new("suna", 1, Sakin, (5, Karar)), new("savci", 1, Sakin, (9, Gulumse), (13, Karar)),
            new("batur", -1, Karar, (21, Kaygi), (28, Sakin)), new("aras", 1, Kaygi, (22, Karar), (28, Sakin))],
        ["ch04_s02b"] = [new("savci", 1, Sakin, (10, Gulumse)), new("sungur", -1, Karar), new("suna", -1, Kaygi),
            new("batur", -1, Karar, (25, Sakin)), new("aras", 1, Kaygi, (25, Karar))],
        ["ch04_s02b_04"] = [new("aras", 1, Sakin, (4, Saska), (8, Sefkat)), new("batur", -1, Karar, (5, Saska), (8, Sefkat))],
        ["ch04_s03"] = [new("aras_yolcu", 1, Sakin, (12, Gulumse), (21, Kaygi)), new("cemal", 1, Gulumse),
            new("cicek", -1, Sefkat, (16, Gulumse)), new("gokce", -1, Kaygi), new("alper", -1, Keder),
            new("mahmud", -1, Karar), new("demir", -1, Gulumse)],
        ["ch04_s03_04"] = [new("cemal", -1, Gulumse, (11, Sefkat)), new("aras_yolcu", 1, Sakin, (8, Kaygi), (13, Gulumse)),
            new("mahmud", 1, Gulumse), new("deniz", -1, Gulumse), new("demir", 1, Saska)],
        ["ch04_s04"] = [new("aras", 1, Sakin, (7, Kaygi), (14, Karar), (21, Kaygi), (23, Karar), (33, Kaygi), (39, Karar)),
            new("kutalmis", -1, Karar, (14, Saska), (19, Karar), (28, Kaygi), (33, Sefkat), (39, Karar), (42, Sakin))],
        ["ch04_s05"] = [new("selcen", 1, Sakin, (6, Karar), (10, Kaygi), (19, Karar), (25, Kaygi), (29, Sefkat)),
            new("ahu", -1, Kaygi, (10, Sakin), (14, Saska), (18, Karar), (26, Kaygi), (32, Sefkat)),
            new("narin", -1, Sefkat)],
        ["ch04_s06"] = [new("selcen", 1, Sakin, (5, Saska), (10, Kaygi), (17, Keder), (25, Karar), (35, Kaygi)),
            new("aras", -1, Saska, (29, Kaygi), (34, Karar), (39, Sefkat))],
        ["ch04_s07"] = [new("elif", 0, Karar, (4, Saska), (6, Kaygi), (10, Karar))],
        ["ch04_s07_04"] = [new("selim", -1, Kaygi, (5, Karar), (11, Keder), (17, Kaygi)),
            new("aras", 1, Sakin, (7, Saska), (12, Kaygi), (19, Karar), (25, Saska), (32, Kaygi), (41, Karar)),
            new("ahu", -1, Kaygi, (25, Karar), (32, Kaygi), (38, Sefkat)),
            new("elif", 1, Kaygi, (47, Karar)), new("alper", -1, Karar)]
    };

    private static CekimDuygusu[] IkiHeyetinIfadeleri(string sol, string sag) =>
        [new("aras", 0, Sakin, (4, Karar), (9, Kaygi), (13, Karar)),
            new(sol, 1, Sakin, (4, Karar), (9, Kaygi)), new(sag, -1, Sakin, (4, Kaygi), (9, Karar))];

    private void TutulanBelge(SahneOyuncusu poz, KolPozu kol, Vector2 boyut, Color? muhur = null)
    {
        var yer = kol.Avuc - new Vector2(boyut.X * .38f, boyut.Y * .54f);
        Defter(yer, boyut.X, boyut.Y);
        if (muhur is { } renk)
            EsyaAlanda("muhur", new Rect2(kol.Avuc + new Vector2(boyut.X * .31f - 4.5f, -3.5f), new Vector2(9, 9)),
                EsyaTonu * renk.Lightened(.12f));
        EliCiz(poz.Govde, kol);
    }

    private void Yazarken(SahneOyuncusu poz, KolPozu kol, Color renk)
    {
        var avuc = kol.Avuc;
        CizgiBoyunca("kalem", avuc + new Vector2(5, -13), avuc + new Vector2(-4, 8), 3.4f, EsyaTonu * renk.Lightened(.62f));
        EliCiz(poz.Govde, kol);
    }
}
