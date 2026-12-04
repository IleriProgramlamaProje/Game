using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using static Krallik.Hikaye.HikayeAcilisSinematigi;

namespace Krallik.Hikaye;

internal readonly record struct HikayeKartMimigi(YuzIfadesi KartSahibi, YuzIfadesi Aras, bool Konusma);

internal static class HikayeKartMimikPlani
{
    private sealed record KartDuygulari(YuzIfadesi[] Replik, YuzIfadesi[] A, YuzIfadesi[] B,
        YuzIfadesi[] ReplikKosullu = null, YuzIfadesi[] BKosullu = null);

    private const string PlanYolu = "res://Veri/Hikaye/senaryo_kart_mimikleri.json";
    private static readonly Lazy<Dictionary<string, KartDuygulari>> Plan = new(Oku);

    internal static IEnumerable<string> Kartlar => Plan.Value.Keys;

    internal static HikayeKartMimigi? EtkinMimik(HikayeOturumu oturum)
    {
        string id = oturum.AktifOzelKartId ?? (oturum.Dugum.Tip == "story_card" ? oturum.Dugum.Id : null);
        if (id == null || !Plan.Value.TryGetValue(id, out var duygular)) return null;
        if (oturum.Asama == HikayeAsama.Kart)
        {
            bool ateskes = duygular.ReplikKosullu != null && oturum.OlayGerceklesti("sinir_ateskes");
            var replik = ateskes ? duygular.ReplikKosullu : duygular.Replik;
            return new(replik[0], replik[1], Konusma: true);
        }
        if (oturum.Asama != HikayeAsama.Sonuc || oturum.SonKarar is not { } karar || karar.KartId != id) return null;
        var sonuc = karar.KaynakYon == HikayeYon.Sol ? duygular.A :
            BSonucu(duygular, karar.Sonuc, oturum.Paket.OzelKartlar.GetValueOrDefault(id)?.Options[1].Etki.Sonuc);
        // Sonuç kartındaki olay anlatımı, görünür karakterin repliği değildir.
        return new(sonuc[0], sonuc[1], Konusma: false);
    }

    private static YuzIfadesi[] BSonucu(KartDuygulari duygular, string sonuc, string kaynak) =>
        duygular.BKosullu != null && !string.Equals(sonuc, kaynak, StringComparison.Ordinal)
            ? duygular.BKosullu : duygular.B;

    private static Dictionary<string, KartDuygulari> Oku()
    {
        var ayar = new JsonSerializerOptions
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter<YuzIfadesi>(allowIntegerValues: false) }
        };
        var plan = JsonSerializer.Deserialize<Dictionary<string, KartDuygulari>>(FileAccess.GetFileAsString(PlanYolu), ayar);
        foreach (var (id, duygu) in plan)
        {
            if (duygu is not { Replik.Length: 2, A.Length: 2, B.Length: 2 } ||
                duygu.ReplikKosullu is { Length: not 2 } || duygu.BKosullu is { Length: not 2 })
                throw new InvalidOperationException($"Mimik planında {id} için iki yüz ifadesi gerekli.");
        }
        return plan;
    }
}
