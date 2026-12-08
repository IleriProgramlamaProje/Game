using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Krallik;

public sealed record KararKaydi
{
    public required string OlayId { get; init; }
    public required bool Sag { get; init; }
    public required Dictionary<string, int> Etki { get; init; }
}

public sealed record OyunAnligi
{
    internal const string GemmaDesteSurumu = "gemma-1";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string DesteSurumu { get; init; }
    /// <summary>Eski kayıtlarda Bey ya da Hatun seçimi tutuluyordu. Oyunun tek hükümdarı Aras olduğundan
    /// alan yalnız okunur ve yok sayılır; yeni kayıtlara yazılmaz.</summary>
    [JsonPropertyName("hukumdar"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string EskiHukumdar { get; init; }
    public required Asama Asama { get; init; }
    public required int KararSayisi { get; init; }
    public required int Yil { get; init; }
    public required int YilOrani { get; init; }
    public required Dictionary<string, int> Gostergeler { get; init; }
    public required Kart AktifOlay { get; init; }
    public required int KaynakKonumu { get; init; }
    public required KararKaydi[] Kararlar { get; init; }
    /// <summary>Çarşı takasları; eski kayıtlarda yoktur.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TakasKaydi[] Takaslar { get; init; }

    internal OyunDurumu Dogrula(IReadOnlySet<string> roller)
    {
        if (DesteSurumu is not (null or GemmaDesteSurumu) ||
            EskiHukumdar is not (null or "Bey" or "Hatun") || Asama is not (Asama.Kart or Asama.Sonuc or Asama.Son) ||
            Kararlar == null || Kararlar.Length != KararSayisi || YilOrani <= 0 ||
            Yil != KararSayisi / YilOrani || KaynakKonumu < 0 || AktifOlay == null ||
            Gostergeler == null || Gostergeler.Count != Krallik.Gostergeler.Siralama.Count)
            throw new FormatException("Oturum kaydı eksik veya tutarsız.");

        AktifOlay.Dogrula(roller);
        var durum = new OyunDurumu(YilOrani);
        var takaslar = Takaslar ?? Array.Empty<TakasKaydi>();
        if (takaslar.Any(t => t == null || t.KararSirasi < 0 || t.KararSirasi > KararSayisi) ||
            takaslar.Zip(takaslar.Skip(1)).Any(c => c.First.KararSirasi > c.Second.KararSirasi))
            throw new FormatException("Takas geçmişi geçersiz.");
        var yapilanYillar = new HashSet<int>();
        void TakaslariOyna(int sira)
        {
            foreach (var t in takaslar.Where(t => t.KararSirasi == sira))
            {
                if (Takas.Engel(durum.Gostergeler.Degerler, t.Kaynak, t.Hedef, !yapilanYillar.Add(sira / YilOrani)) != null)
                    throw new FormatException("Takas geçmişi kurallara uymuyor.");
                durum.Gostergeler.Takasla(t.Kaynak, t.Hedef);
            }
        }
        for (int i = 0; i < Kararlar.Length; i++)
        {
            var karar = Kararlar[i];
            TakaslariOyna(i);
            if (karar == null || !Kart.GecerliKimlik(karar.OlayId) || durum.Gostergeler.Sinirda)
                throw new FormatException("Karar geçmişi geçersiz.");
            durum.Gostergeler.Uygula(karar.Etki);
            durum.Zaman.KarariSay();
        }
        TakaslariOyna(Kararlar.Length);
        if (durum.Gostergeler.Degerler.Any(p => !Gostergeler.TryGetValue(p.Key, out var deger) || p.Value != deger) ||
            (Asama == Asama.Kart && durum.Gostergeler.Sinirda) ||
            (Asama == Asama.Son && !durum.Gostergeler.Sinirda))
            throw new FormatException("Kayıttaki gösterge veya oyun aşaması geçmişle uyuşmuyor.");

        if (Asama is Asama.Sonuc or Asama.Son)
        {
            var son = Kararlar.LastOrDefault();
            var secenek = son?.Sag == true ? AktifOlay.Sag : AktifOlay.Sol;
            if (son == null || son.OlayId != AktifOlay.OlayKimligi || son.Etki.Count != secenek.Etki.Count ||
                son.Etki.Any(p => !secenek.Etki.TryGetValue(p.Key, out int etki) || p.Value != etki))
                throw new FormatException("Kayıttaki bekleyen sonuç son kararla uyuşmuyor.");
        }
        return durum;
    }
}
