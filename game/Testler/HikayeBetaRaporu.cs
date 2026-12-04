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
    private readonly Dictionary<int, BolumSunumu> _bolumSunumu = new();
    private const int DakikadaKelime = 180;
    private const int SaniyedeHarf = 55;
    private static readonly int[] KararBeklemeSaniyeleri = [0, 30, 60, 90];

    private sealed class BolumSunumu
    {
        internal double CekimSaniye;
        internal double SahneOkumaEki;
        internal double KartVeSonucOkuma;
    }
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

    internal void SunumuSay(HikayeOturumu oyun)
    {
        if (_yol == null) return;
        if (!_bolumSunumu.TryGetValue(oyun.Chapter.Id, out var sure))
            _bolumSunumu.Add(oyun.Chapter.Id, sure = new BolumSunumu());

        var sahne = oyun.Sahne;
        if (oyun.Asama == HikayeAsama.Kart)
        {
            var kart = oyun.Kart;
            sure.KartVeSonucOkuma += OkumaSuresi(HikayeEkrani.KartMetni(oyun, kart.Metin)) +
                OkumaSuresi(kart.Sol) + OkumaSuresi(kart.Sag);
            sahne = HikayeEkrani.DevirGorusmesi(oyun.AktifOzelKartId);
        }
        else if (oyun.Asama == HikayeAsama.Sonuc)
        {
            sure.KartVeSonucOkuma += OkumaSuresi(oyun.SonKarar.Sonuc);
            sahne = HikayeEkrani.SessizGuvenlikCekimi(oyun);
        }

        if (sahne == null) return;
        if (!HikayeAcilisSinematigi.Destekler(sahne.Id))
        {
            sure.SahneOkumaEki += sahne.Satirlar.Sum(satir => OkumaSuresi(satir.Metin));
            return;
        }

        var sinematik = new HikayeAcilisSinematigi();
        try
        {
            sinematik.Kur(sahne, null, null, null, () => SaniyedeHarf, _paket.Sahneler.GetValueOrDefault(sahne.Id) ?? sahne,
                oyun.OlayGerceklesti, id => oyun.Yasam.GetValueOrDefault(id, "canli") == "canli");
            var (cekim, bekleme) = sinematik.OynatmaSuresi(OkumaSuresi);
            sure.CekimSaniye += cekim;
            sure.SahneOkumaEki += bekleme;
        }
        finally { sinematik.Free(); }
    }

    private static double OkumaSuresi(string metin) => string.IsNullOrWhiteSpace(metin) ? 0 :
        Math.Max((double)metin.Length / SaniyedeHarf,
            metin.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length * 60d / DakikadaKelime);

    internal void OturumBitti(HikayeOturumu oyun, FinalOncesi finalOncesi, string kisisel, string elif)
    {
        if (_yol == null) return;
        bool Kriz(HikayeKarar k) => _paket.OzelKartlar.TryGetValue(k.KartId, out var kart) && kart.Kind == "crisis";
        var kararlar = oyun.Kararlar;
        var bolumler = kararlar.GroupBy(k => _paket.Dugumler[k.DugumId].Chapter).ToDictionary(g => g.Key, g =>
        {
            var sure = _bolumSunumu[g.Key];
            double okumaIle = sure.CekimSaniye + sure.SahneOkumaEki + sure.KartVeSonucOkuma;
            int kararSayisi = g.Count();
            return new { KararSayisi = kararSayisi, KrizSayisi = g.Count(Kriz),
                CekimSaniye = Math.Round(sure.CekimSaniye), SahneOkumaEki = Math.Round(sure.SahneOkumaEki),
                KartVeSonucOkuma = Math.Round(sure.KartVeSonucOkuma),
                AktifSureTahmini = KararBeklemeSaniyeleri.ToDictionary(saniye => saniye,
                    saniye => Math.Round(okumaIle + kararSayisi * saniye)) };
        });
        _bolumSunumu.Clear();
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
            AktifKrizGuvencesi = oyun.OlayGerceklesti("darbe_aktif") ? new
            {
                AskeriRapor = oyun.OlayGerceklesti("savunma_zaferi"),
                DisCekilme = oyun.OlayGerceklesti("dis_mudahale_bitti"),
                IctekiSavunma = oyun.OlayGerceklesti("v08_savunma"),
                MeclisGuvencesi = oyun.OlayGerceklesti("iktidar_guvende")
            } : null,
            SolSecim = kararlar.Count(k => k.GosterilenYon == HikayeYon.Sol),
            NormalKartTers = kararlar.Count(k => k.KaynakSurum.Contains("/kart-v", StringComparison.Ordinal) &&
                k.KaynakYon != k.GosterilenYon),
            NormalKartSayisi = kararlar.Count(k => k.KaynakSurum.Contains("/kart-v", StringComparison.Ordinal)),
            Bolumler = bolumler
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
            TempoVarsayimi = new { DakikadaKelime, SaniyedeHarf, KararBeklemeSaniyeleri },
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
