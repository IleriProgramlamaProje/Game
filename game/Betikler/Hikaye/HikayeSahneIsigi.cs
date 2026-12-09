using System.Collections.Generic;
using Godot;

namespace Krallik.Hikaye;

/// <summary>
/// Karakterleri ve eşyaları dekorun içine oturtan ortak çizim: dekorun ışık rengi, ayak altındaki temas gölgesi ve
/// <c>Assets/hikaye/esya/</c> altındaki eşya çizimleri.
/// </summary>
public partial class HikayeAcilisSinematigi
{
    /// <summary>Dekorun karakterlere ve eşyalara verdiği ışık rengi ve zemine düşen gölgenin koyuluğu.</summary>
    private readonly record struct DekorIsigi(Color Ton, float Golge);

    /// <summary>
    /// Yenilenen dekorların ışığı. Listede olmayan dekorlarda karakterler eski ortak tonla (cbbba9) çizilir ve gölge
    /// düşmez; sahneler yenilendikçe buraya eklenir. Dekorlar bölümler arasında paylaşıldığı için ışık yalnız
    /// sahneleri tek tek denetlenmiş bölümlerde (<see cref="YenilenenBolumler"/>) yanar.
    /// </summary>
    private static readonly Dictionary<string, DekorIsigi> DekorIsiklari = new()
    {
        ["yas_odasi"] = new(new Color("c9b6a5"), .5f),
        ["cenaze"] = new(new Color("cdc8c6"), .34f),
        ["cinar"] = new(new Color("e8cba6"), .42f),
        ["vadi"] = new(new Color("e8cba6"), .42f),
        ["koy"] = new(new Color("c9b3a2"), .5f),
        ["gecit"] = new(new Color("d9b8a0"), .38f),
        ["oda"] = new(new Color("d6bea3"), .45f),
        ["avlu"] = new(new Color("aab3bb"), .48f),
        ["koridor"] = new(new Color("d4bea8"), .45f),
        ["divan"] = new(new Color("dcc4a8"), .42f),
        ["sofra"] = new(new Color("dcbfa0"), .48f),
        ["kabul"] = new(new Color("e4d0b8"), .38f),
        ["carsi_gun"] = new(new Color("efdcc2"), .38f),
        ["saray_onu"] = new(new Color("e8cfae"), .4f),
        ["arsiv"] = new(new Color("cdb8a6"), .5f),
        ["akcay_ovasi"] = new(new Color("efe0c4"), .36f),
        ["saray_bahcesi"] = new(new Color("e6d4b6"), .4f),
        ["misafir_odasi"] = new(new Color("dabb98"), .5f),
        ["elcilik_odasi"] = new(new Color("ddd3c2"), .42f),
        ["dugun"] = new(new Color("ecd2ae"), .38f),
        ["sinir_kapisi"] = new(new Color("e6cdb0"), .4f),
        ["yamac_alti"] = new(new Color("c9c2b4"), .42f),
        ["orhan_odasi"] = new(new Color("d6b496"), .5f),
        ["gece_bahcesi"] = new(new Color("9fb0bc"), .46f),
        ["kale_meclisi"] = new(new Color("dccab2"), .46f),
        ["kervan_hani"] = new(new Color("e4c7a0"), .46f),
        ["sinir_karakolu"] = new(new Color("d8d0c0"), .4f),
        ["ust_avlu_bes"] = new(new Color("ecc9a6"), .4f),
        ["kriz_avlusu_bes"] = new(new Color("b9b9cd"), .48f),
        ["safak_odasi_bes"] = new(new Color("e8c6a6"), .44f),
    };

    /// <summary>Sahneleri yeni dekor ışığı ve gölgeyle denetlenmiş bölümlerin sahne kimliği önekleri.</summary>
    private static readonly string[] YenilenenBolumler = ["ch01_", "ch02_", "ch03_", "rota_", "ch04_", "ch05_"];

    private static readonly Color EskiTon = new("cbbba9");
    private static readonly Dictionary<string, Texture2D> EsyaDokulari = new();
    private static GradientTexture2D _golgeDokusu;
    private string _isikDekoru;

    private DekorIsigi? Isik => _isikDekoru != null && _sahneId != null &&
        System.Array.Exists(YenilenenBolumler, onek => _sahneId.StartsWith(onek, System.StringComparison.Ordinal)) &&
        DekorIsiklari.TryGetValue(_isikDekoru, out var isik) ? isik : null;

    /// <summary>Çağıran ton vermediyse karakterin ve eşyanın alacağı renk: dekorun ışığı ya da eski ortak ton.</summary>
    private Color SahneTonu => Isik?.Ton ?? EskiTon;

    /// <summary>
    /// Eşya çizimlerinin tonu: yenilenen dekorda ışığın yarısını alır, ötekilerde çizimin kendi renginde kalır.
    /// </summary>
    private Color EsyaTonu => Isik is { } isik ? Colors.White.Lerp(isik.Ton, .55f) : Colors.White;

    private static GradientTexture2D GolgeDokusu => _golgeDokusu ??= new GradientTexture2D
    {
        Width = 64,
        Height = 64,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(.5f, .5f),
        FillTo = new Vector2(1, .5f),
        Gradient = new Gradient
        {
            Offsets = [0, .45f, 1],
            Colors = [new Color(0, 0, 0, 1), new Color(0, 0, 0, .62f), new Color(0, 0, 0, 0)],
        },
    };

    /// <summary>
    /// Ayakların zemine bastığı yerde yumuşak bir gölge: karakter havada durmaz, dekorun zeminine oturur.
    /// Yalnız ışığı tanımlı (yenilenmiş) dekorlarda düşer.
    /// </summary>
    private void TemasGolgesi(Vector2 taban, float boy, float genislikOrani = .52f)
    {
        if (Isik is not { } isik) return;
        float en = boy * genislikOrani, yukseklik = boy * .085f;
        DrawTextureRect(GolgeDokusu, new Rect2(taban.X - en / 2, taban.Y - boy * .035f - yukseklik / 2, en, yukseklik),
            false, new Color(1, 1, 1, isik.Golge));
    }

    /// <summary>Taşınan ya da yere konan bir eşyanın zemine düşen yumuşak gölgesi.</summary>
    private void ZeminGolgesi(Vector2 merkez, float en, float boy, float koyuluk = 1)
    {
        if (Isik is not { } isik) return;
        DrawTextureRect(GolgeDokusu, new Rect2(merkez.X - en / 2, merkez.Y - boy / 2, en, boy), false,
            new Color(1, 1, 1, isik.Golge * koyuluk));
    }

    private static Texture2D EsyaDokusu(string ad)
    {
        if (!EsyaDokulari.TryGetValue(ad, out var doku))
            EsyaDokulari[ad] = doku = GD.Load<Texture2D>($"res://Assets/hikaye/esya/{ad}.svg");
        return doku;
    }

    /// <summary>
    /// Eşya çizimini tabanının ortası <paramref name="taban"/>'a, verilen genişlikte oturtur; boy çizimin oranından
    /// gelir. <paramref name="aci"/> verilirse çizim <paramref name="eksen"/> çevresinde döner.
    /// </summary>
    private Rect2 Esya(string ad, Vector2 taban, float genislik, Color? ton = null, float aci = 0, Vector2? eksen = null,
        bool ayna = false, float yukseklikOrani = 1)
    {
        var doku = EsyaDokusu(ad);
        float boy = genislik * doku.GetHeight() / doku.GetWidth() * yukseklikOrani;
        var alan = new Rect2(taban.X - genislik / 2, taban.Y - boy, genislik, boy);
        EsyaAlaninaCiz(doku, alan, ton ?? SahneTonu, aci, eksen ?? taban, ayna);
        return alan;
    }

    /// <summary>Eşya çizimini doğrudan verilen alana çizer (oranı çağıran belirler).</summary>
    private void EsyaAlanda(string ad, Rect2 alan, Color? ton = null, float aci = 0, Vector2? eksen = null, bool ayna = false)
        => EsyaAlaninaCiz(EsyaDokusu(ad), alan, ton ?? SahneTonu, aci, eksen ?? alan.GetCenter(), ayna);

    /// <summary>
    /// Dik çizilmiş uzun bir eşyayı (mızrak, dal) <paramref name="bas"/>'tan <paramref name="son"/>'a uzanacak biçimde
    /// döndürerek çizer: çizimin üst kenarı baştadır.
    /// </summary>
    private void CizgiBoyunca(string ad, Vector2 bas, Vector2 son, float kalinlik, Color? ton = null)
    {
        var fark = son - bas;
        float boy = fark.Length();
        if (boy < .01f) return;
        var orta = (bas + son) * .5f;
        EsyaAlanda(ad, new Rect2(orta - new Vector2(kalinlik, boy) * .5f, new Vector2(kalinlik, boy)), ton,
            Mathf.Atan2(fark.Y, fark.X) - Mathf.Pi / 2, orta);
    }

    private void EsyaAlaninaCiz(Texture2D doku, Rect2 alan, Color ton, float aci, Vector2 eksen, bool ayna)
    {
        bool donuk = Mathf.Abs(aci) > .0001f || ayna;
        if (donuk)
        {
            var donus = new Transform2D(aci, eksen) * new Transform2D(0, -eksen);
            if (ayna) donus *= new Transform2D(new Vector2(-1, 0), new Vector2(0, 1), new Vector2(2 * alan.GetCenter().X, 0));
            DrawSetTransformMatrix(_sahneKamerasi * donus);
        }
        DrawTextureRect(doku, alan, false, ton);
        if (donuk) DrawSetTransformMatrix(_sahneKamerasi);
    }
}
