using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Krallik;

public sealed record Secenek
{
    [JsonPropertyName("etiket")] public string Etiket { get; init; }
    [JsonPropertyName("etki")] public Dictionary<string, int> Etki { get; init; }
    [JsonPropertyName("sonuc")] public string Sonuc { get; init; }
}

public sealed record Kart
{
    [JsonPropertyName("id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Id { get; init; }
    [JsonPropertyName("olay_grubu")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string OlayGrubu { get; init; }
    [JsonPropertyName("istedigi")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Istedigi { get; init; }
    [JsonIgnore] public bool BelirliTercih => Istedigi is "Sol" or "Sağ";

    public Kart TaraflariTersCevir() => this with
    {
        Sol = Sag with { Etki = new(Sag.Etki) },
        Sag = Sol with { Etki = new(Sol.Etki) },
        Istedigi = Istedigi switch { "Sol" => "Sağ", "Sağ" => "Sol", _ => Istedigi }
    };

    [JsonPropertyName("konusan")] public string Konusan { get; init; }
    [JsonPropertyName("konu")] public string Konu { get; init; }
    [JsonPropertyName("metin")] public string Metin { get; init; }
    [JsonPropertyName("sol")] public Secenek Sol { get; init; }
    [JsonPropertyName("sag")] public Secenek Sag { get; init; }
    [JsonPropertyName("kaynak")] public string Kaynak { get; init; }
    [JsonPropertyName("lisans")] public string Lisans { get; init; }

    [JsonIgnore]
    public string OlayKimligi => Id ?? "yerel:" + Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            Konusan, Konu, Metin,
            Sol = KimlikIcin(Sol), Sag = KimlikIcin(Sag)
        })));

    private static object KimlikIcin(Secenek secenek) => new
    {
        secenek.Etiket, secenek.Sonuc,
        Etki = secenek.Etki.OrderBy(p => p.Key, StringComparer.Ordinal).ToArray()
    };

    internal Kart Kopyala() => this with
    {
        Sol = Sol with { Etki = new(Sol.Etki) },
        Sag = Sag with { Etki = new(Sag.Etki) }
    };

    public void Dogrula(IReadOnlySet<string> roller)
    {
        if (Istedigi is not (null or "Sol" or "Sağ" or "Belirsiz"))
            throw new FormatException("Kart tercih etiketi Sol, Sağ, Belirsiz veya null olmalı.");
        if (Id != null && !GecerliKimlik(Id)) throw new FormatException("Kart kimliği geçersiz.");
        if (OlayGrubu != null && !GecerliKimlik(OlayGrubu)) throw new FormatException("Olay grubu geçersiz.");
        if (string.IsNullOrWhiteSpace(Konusan) || !roller.Contains(Konusan) ||
            string.IsNullOrWhiteSpace(Konu) || string.IsNullOrWhiteSpace(Metin) ||
            string.IsNullOrWhiteSpace(Lisans) || !new[] { "model", "altin_set", "ogretmen" }.Contains(Kaynak))
            throw new FormatException("Kartın rol, konu, metin, kaynak veya lisans alanı geçersiz.");
        int kelime = Metin.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (kelime < 20 || kelime > 50)
            throw new FormatException("Kart metni 20–50 kelime olmalı.");
        foreach (var secenek in new[] { Sol, Sag })
        {
            if (secenek == null || string.IsNullOrWhiteSpace(secenek.Etiket) || string.IsNullOrWhiteSpace(secenek.Sonuc))
                throw new FormatException("Kartın iki kararı ve sonuç cümleleri dolu olmalı.");
            int uzunluk = secenek.Etiket.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
            if (uzunluk < 2 || uzunluk > 5) throw new FormatException("Kararlar 2–5 kelime olmalı.");
            Gostergeler.EtkiyiDogrula(secenek.Etki);
        }
        if (string.Equals(Sol.Etiket.Trim(), Sag.Etiket.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new FormatException("İki seçenek ayrı kararlar olmalı.");
    }

    internal static bool GecerliKimlik(string kimlik) =>
        !string.IsNullOrWhiteSpace(kimlik) && kimlik.Length <= 128 &&
        kimlik == kimlik.Trim() && !kimlik.Any(char.IsControl);
}
