using System.Collections.Generic;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi
{
    private YuzIfadesi SonCekimIfadesi(CekimDuygusu oyuncu) => (_sahneId, oyuncu.Oyuncu) switch
    {
        ("ch05_s01", "ahu") when Zaman is >= 17 and < 41 && _besOlayi("ahu_erken") => Kaygi,
        ("ch05_s02_03", "selcen") when Zaman >= 25 && _besEtkinSatirlar.Contains(2) => Sefkat,
        ("ch05_s04", "kutalmis") when Zaman >= 75 && _besEtkinSatirlar.Contains(17) => Sakin,
        ("ch05_s06", "togan") when Zaman >= 12 && _besOlayi("togan_ret") => Karar,
        ("ch05_s06", "timur") when Zaman >= 20 && _besOlayi("timur_togan") => Karar,
        ("ch05_s07", "aras") when _besOlayi("elif_olum") => Zaman >= 32 ? Keder : Kaygi,
        ("ch05_s07", "elif") when _besOlayi("elif_olum") => Zaman >= 38 ? YuzIfadesi.GozlerKapali : Kaygi,
        ("ch05_s07", "elif") when _besOlayi("elif_guvende") => Zaman >= 32 ? Sefkat : Karar,
        ("ch05_s08", _) when _besEtkinSatirlar.Contains(4) && Zaman >= 10 => Karar,
        ("ch05_s09", "cemal") when !_besEtkinSatirlar.Contains(5) => Kaygi,
        ("ch06_s01", "aras") when _altiOlayi("elif_olum") && Zaman is >= 12 and < 39 => Keder,
        ("ch06_s02", "eren") => _altiOlayi("eren_muttefik") ? Sefkat : Karar,
        ("ch06_s03_03", "selim_sanik") when _altiOlayi("selim_telafi") => Karar,
        ("ch06_s09_evlilik", _) when _altiEtkin.Contains(1) => Zaman < 7 ? Karar : Keder,
        _ => oyuncu.Anlik(Zaman)
    };

    private static readonly Dictionary<string, CekimDuygusu[]> BolumBesAltiMimikleri = new()
    {
        ["ch05_s01"] = [new("elif", 1, Karar), new("aras", 1, Kaygi, (14, Karar), (33, Keder), (53, Kaygi)),
            new("ahu", -1, Karar, (25, Kaygi), (41, Keder), (55, Sefkat))],
        ["ch05_s02"] = [new("aras", 1, Kaygi), new("selcen", -1, Keder, (8, Kaygi))],
        ["ch05_s02_03"] = [new("aras", 1, Kaygi, (27, Sefkat)), new("selcen", -1, Kaygi, (10, Keder), (19, Karar), (30, Sakin))],
        ["ch05_s03"] = [new("idris", -1, Karar), new("elif", 1, Karar, (12, Kaygi)), new("aras", 1, Karar, (28, Kaygi), (48, Keder)),
            new("selim", -1, Kaygi, (18, Sefkat), (24, Kaygi), (48, Keder)), new("aras_cocuk", 1, Saska, (21, Gulumse))],
        ["ch05_s03_04"] = [new("elif", -1, Sefkat), new("aras", 1, Keder, (6, Sefkat))],
        ["ch05_s04"] = [new("selcen", 1, Karar, (28, Kaygi), (35, Karar)), new("kutalmis", -1, Karar, (28, Keder), (47, Kaygi), (67, Karar)),
            new("aras", 1, Kaygi, (50, Karar), (77, Sakin))],
        ["ch05_s05"] = [new("togan", -1, Kaygi, (17, Keder), (29, Sefkat)),
            new("aras", 1, Karar, (15, Kaygi), (28, Sefkat)), new("narin", -1, Sefkat, (38, Kaygi), (43, Sefkat))],
        ["ch05_s06"] = [new("aras", 1, Kaygi, (24, Karar)), new("togan", -1, Kaygi, (14, Karar), (30, Sakin)),
            new("timur", -1, Karar, (24, Kaygi)), new("kutalmis", -1, Karar), new("idris", -1, Sakin)],
        ["ch05_s07"] = [new("elif", 1, Karar, (19, Kaygi), (38, Karar)), new("aras", 1, Kaygi, (22, Sefkat)),
            new("umay", -1, Kaygi, (30, Keder)), new("idris", -1, Karar), new("sungur", -1, Karar), new("timur", -1, Karar)],
        ["ch05_s08"] = [new("selcen", 1, Karar, (5, Kaygi), (13, Karar)), new("ahu", -1, Karar, (8, Kaygi), (13, Karar)),
            new("narin", -1, Kaygi), new("suna", 1, Karar)],
        ["ch05_s08_guvenlik"] = [new("cemal", 1, Kaygi), new("sungur", -1, Karar), new("aras", 1, Karar)],
        ["ch05_s09"] = [new("aras", 1, Keder, (17, Kaygi), (20, Sefkat)), new("cemal", -1, Kaygi, (20, Sefkat))],
        ["ch05_s09_03"] = [new("aras", 0, Kaygi, (6, Karar), (12, Sakin))],
        ["ch06_s01"] = [new("aras", 1, Kaygi, (15, Karar), (23, Sefkat)), new("gokce", 1, Sefkat), new("demir", -1, Karar),
            new("elif", -1, Karar, (23, Gulumse)), new("idris", -1, Keder, (28, Karar))],
        ["ch06_s02"] = [new("eren", -1, Karar), new("aras", 1, Kaygi, (18, Karar), (28, Sakin)), new("gokce", -1, Karar)],
        ["ch06_s03"] = [new("idris", 1, Karar), new("selim_sanik", -1, Keder, (16, Kaygi)), new("aras", 1, Karar, (14, Sefkat), (24, Karar))],
        ["ch06_s03_03"] = [new("aras", 1, Karar), new("selim_sanik", -1, Keder, (9, Sakin)), new("idris", 1, Karar)],
        ["ch06_s04"] = [new("narin", -1, Keder, (7, Sefkat), (19, Karar)), new("aras", 1, Kaygi, (14, Keder), (21, Sefkat))],
        ["ch06_s05"] = [new("aras", 1, Karar, (9, Kaygi), (31, Gulumse), (40, Sefkat), (46, Kaygi)),
            new("togan", -1, Sakin, (9, Saska), (12, Kaygi), (30, Gulumse), (38, Keder)),
            new("aras_genc", -1, Saska, (20, Kaygi)), new("togan_genc", 1, Kaygi, (19, Karar))],
        ["ch06_s06"] = [new("aras", 1, Karar), new("batur", -1, Kaygi, (8, Karar)), new("kutalmis", -1, Kaygi), new("suna", 1, Karar)],
        ["ch06_s06_04"] = [new("aras", 1, Karar), new("batur", -1, Karar, (28, Sakin)), new("kutalmis", -1, Kaygi, (30, Karar), (40, Sakin)),
            new("suna", 1, Karar), new("selcen", -1, Kaygi, (35, Sefkat)), new("alper", -1, Karar)],
        ["ch06_s06_son_meclis"] = [new("aras", 1, Karar), new("batur", -1, Karar), new("kutalmis", -1, Kaygi, (13, Karar)),
            new("idris", 1, Karar), new("kemal", -1, Karar)],
        ["ch06_s06_devir_zorunlu"] = [new("aras", 1, Keder, (9, Karar)), new("togan", -1, Karar), new("timur", -1, Kaygi)],
        ["ch06_s06_devir_gonullu"] = [new("aras", 1, Sakin, (8, Sefkat)), new("togan", -1, Kaygi, (10, Sefkat))],
        ["ch06_s07a"] = [new("aras", 1, Karar, (17, Sefkat), (31, Gulumse)), new("suna", -1, Karar, (16, Gulumse)),
            new("kutalmis", -1, Karar, (13, Sakin)), new("batur", -1, Karar), new("kemal", -1, Kaygi), new("elif", 1, Gulumse)],
        ["ch06_s07b"] = [new("aras", 1, Karar, (17, Kaygi), (31, Keder)), new("alper", -1, Karar, (18, Keder)),
            new("suna", -1, Keder), new("togan", -1, Kaygi), new("selcen", -1, Sefkat)],
        ["ch06_s07c"] = [new("aras", 1, Karar, (24, Gulumse)), new("batur", -1, Karar, (24, Sefkat)),
            new("suna", 1, Gulumse), new("savci", -1, Gulumse)],
        ["ch06_s07d"] = [new("aras", 1, Keder, (10, Karar), (26, Sakin)), new("togan", -1, Karar, (14, Kaygi)), new("timur", -1, Karar)],
        ["ch06_s07e"] = [new("aras", 1, Keder, (23, Karar)), new("narin", -1, Sefkat), new("togan", -1, Keder), new("deniz", -1, Keder)],
        ["ch06_s07f"] = [new("aras", 1, Sakin, (12, Sefkat)), new("togan", -1, Kaygi, (18, Saska), (25, Gulumse)),
            new("narin", 1, Sefkat), new("aras_yolcu", 1, Gulumse)],
        ["ch06_s08"] = [new("aras", 1, Kaygi, (7, Karar)), new("aras_yolcu", 1, Keder, (8, Sakin))],
        ["ch06_s09"] = [new("aras", 1, Kaygi), new("selcen", -1, Kaygi, (9, Sefkat))],
        ["ch06_s09_evlilik"] = [new("aras", 1, Sefkat), new("selcen", -1, Kaygi, (8, Sefkat))],
        ["ch06_s09_03"] = [new("aras", 1, Kaygi, (10, Sakin)), new("ahu", -1, Karar, (11, Kaygi), (16, Sefkat))],
        ["ch06_s09_ahu"] = [new("aras", 1, Sefkat, (8, Gulumse)), new("ahu", -1, Sefkat, (7, Gulumse))],
        ["ch06_s09g1"] = [new("aras", 1, Sefkat, (7, Gulumse)), new("selcen", -1, Sefkat, (10, Gulumse))],
        ["ch06_s09g2"] = [new("aras", 1, Kaygi, (10, Sefkat), (23, Gulumse)), new("ahu", -1, Karar, (12, Sefkat))],
        ["ch06_s09g3"] = [new("aras", 1, Keder, (16, Sefkat)), new("cemal", -1, Sefkat), new("deniz", 0, Keder)],
        ["ch06_s09g4"] = [new("aras", 1, Keder, (17, Sefkat)), new("selcen", -1, Karar, (9, Keder), (20, Sakin))],
        ["ch06_s09g5"] = [new("aras", 1, Keder), new("ahu", -1, Sefkat, (16, Keder), (20, Karar))],
        ["ch06_s09g6"] = [new("aras", 1, Sakin, (6, Karar)), new("selcen", -1, Karar, (14, Sakin))],
        ["ch06_s10"] = [new("deniz_yasli", 0, Sefkat, (18, Keder), (37, Gulumse)), new("narin", -1, Sefkat),
            new("elif", -1, Sakin), new("idris", -1, Keder), new("cemal", -1, Gulumse)],
        ["karakter_albumu"] = []
    };

    private KolIstegi SonJest(float x, float zemin, float boy, int taraf, float oran, float yukseklik = .37f) =>
        new(new Vector2(x + taraf * boy * .28f, zemin - boy * yukseklik), oran,
            new Vector2(taraf, -.16f).Normalized(), .22f);

    private void EldeNesne(SahneOyuncusu poz, KolPozu kol, System.Action<Vector2> ciz)
    {
        ciz(kol.Avuc);
        EliCiz(poz.Govde, kol);
    }
}
