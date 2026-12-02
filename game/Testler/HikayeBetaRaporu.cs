using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Krallik.Hikaye;

internal sealed class HikayeBetaRaporu
{
    internal sealed record FinalOncesi(string Dugum, int KararSayisi,
        Dictionary<string, int> Devlet, Dictionary<string, int> Iliskiler,
        Dictionary<string, string> Yasam, string[] Olaylar, string[] GunlukKayitlari);

    private readonly HikayePaketi _paket;
    private readonly string _yol;
    private readonly string _mobilDizin;
    private readonly List<object> _oynanislar = [];
    private readonly Dictionary<string, object> _izler = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Kart, string Secenek), int> _ozelSecimler = new();
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    internal HikayeBetaRaporu(HikayePaketi paket)
    {
        _paket = paket;
        _yol = Arguman("--beta-raporu=");
        _mobilDizin = Arguman("--beta-mobil-kayit=");
        if (_mobilDizin != null) Directory.CreateDirectory(_mobilDizin);
    }

    internal FinalOncesi FinalAdayi(HikayeOturumu oyun) =>
        _yol != null && oyun.SiyasiSon == null && oyun.Dugum.SourceRef == "VI.06"
            ? new(oyun.Dugum.Id, oyun.Kararlar.Count, oyun.Devlet.ToDictionary(), oyun.Iliskiler.ToDictionary(),
                oyun.Yasam.ToDictionary(),
                HikayeOturumu.AnlatiOlaylari.Where(oyun.OlayGerceklesti).Order(StringComparer.Ordinal).ToArray(),
                oyun.Gunluk.Select(kayit => kayit.Id).ToArray())
            : null;

    internal void KartAcildi(HikayeOturumu oyun)
    {
        if (_mobilDizin == null || oyun.Seed != 0) return;
        if (oyun.Kararlar.Count is 0 or 190)
            File.WriteAllText(Path.Combine(_mobilDizin, $"karar-{oyun.Kararlar.Count:D3}.json"), oyun.KaydiAl());
    }

    internal void SiyasiSonAcildi(HikayeOturumu oyun)
    {
        if (_mobilDizin != null && oyun.Seed == 0 && oyun.Asama == HikayeAsama.SiyasiSon)
            File.WriteAllText(Path.Combine(_mobilDizin, "siyasi-son.json"), oyun.KaydiAl());
    }

    internal void OturumBitti(HikayeOturumu oyun, FinalOncesi finalOncesi, string kisisel, string elif)
    {
        if (_yol == null) return;
        bool Kriz(HikayeKarar k) => _paket.OzelKartlar.TryGetValue(k.KartId, out var kart) && kart.Kind == "crisis";
        var kararlar = oyun.Kararlar;
        foreach (var karar in kararlar.Where(k => _paket.OzelKartlar.ContainsKey(k.KartId)))
        {
            var anahtar = (karar.KartId, karar.SourceOption);
            _ozelSecimler[anahtar] = _ozelSecimler.GetValueOrDefault(anahtar) + 1;
        }
        _oynanislar.Add(new
        {
            Tohum = oyun.Seed, oyun.Rota, oyun.SiyasiSon, KisiselSon = kisisel, Elif = elif,
            KararSayisi = kararlar.Count,
            KrizSayisi = kararlar.Count(Kriz),
            SolSecim = kararlar.Count(k => k.GosterilenYon == HikayeYon.Sol),
            NormalKartTers = kararlar.Count(k => k.KaynakSurum.Contains("/kart-v", StringComparison.Ordinal) &&
                k.KaynakYon != k.GosterilenYon),
            NormalKartSayisi = kararlar.Count(k => k.KaynakSurum.Contains("/kart-v", StringComparison.Ordinal)),
            Bolumler = kararlar.GroupBy(k => _paket.Dugumler[k.DugumId].Chapter)
                .ToDictionary(g => g.Key, g => new { KararSayisi = g.Count(), KrizSayisi = g.Count(Kriz) })
        });
        if (_izler.ContainsKey(oyun.SiyasiSon)) return;
        if (finalOncesi == null) throw new InvalidOperationException("Beta izi için VI.06 final öncesi durumu yok.");
        _izler.Add(oyun.SiyasiSon, new
        {
            Tohum = oyun.Seed, oyun.Rota, KisiselSon = kisisel, FinalOncesi = finalOncesi,
            Kararlar = kararlar.Select(k => new
            {
                k.Sira, k.DugumId, k.KartId, KaynakSecenek = k.SourceOption, k.GosterilenYon,
                k.DevletFarki, k.IliskiFarki
            })
        });
    }

    internal void Yaz(IReadOnlyDictionary<string, ulong> dalTohumlari)
    {
        if (_yol == null) return;
        string yol = Path.GetFullPath(_yol);
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        File.WriteAllText(yol, JsonSerializer.Serialize(new
        {
            _paket.Manifest.ContentVersion, _paket.ContentHash,
            OzelSecimKapsami = _paket.OzelKartlar.Values.OrderBy(kart => kart.Id, StringComparer.Ordinal)
                .ToDictionary(kart => kart.Id, kart => kart.Options.ToDictionary(secim => secim.Id,
                    secim => _ozelSecimler.GetValueOrDefault((kart.Id, secim.Id)))),
            OzelDalTohumlari = dalTohumlari,
            Oynanislar = _oynanislar, FinalIzleri = new SortedDictionary<string, object>(_izler, StringComparer.Ordinal)
        }, Json));
    }

    private static string Arguman(string onek) => OS.GetCmdlineUserArgs()
        .FirstOrDefault(a => a.StartsWith(onek, StringComparison.Ordinal))?[onek.Length..];
}
