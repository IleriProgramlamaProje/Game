using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Krallik.Hikaye;

internal sealed record OrtamKatmani(string Ad, float Db, string[] Vakit);
internal sealed record OrtamOlayi(string Ad, float Db, float[] Aralik, string[] Vakit);
internal sealed record OrtamTarifi(bool Dis, OrtamKatmani[] Katmanlar, OrtamOlayi[] Olaylar);
internal sealed record SahneDonemi(float Bas, float? Son, string Vakit, string Hava, bool? Hatira, bool? Kargasa,
    string[] Kapat, Dictionary<string, float> Ayar);
internal sealed record SahneEki(string Ad, float Db, float? Bas, float? Son);
internal sealed record SahneSesi(string Vakit, string Hava, bool? Kargasa, Dictionary<string, float> Ayar,
    SahneDonemi[] Donemler, SahneEki[] Ek, JsonElement[][] Isaretler);
internal sealed record HatiraAyari(float Db, float KesimHz);
internal sealed record KartOrtamAyari(float Db, float AralikCarpani);
internal sealed record OrtamSesVerisi(float GecisSuresi, HatiraAyari Hatira,
    Dictionary<string, Dictionary<string, OrtamKatmani>> Hava, OrtamKatmani Kargasa,
    Dictionary<string, string> TakmaAdlar, Dictionary<string, string> Mekanlar, KartOrtamAyari KartOrtami,
    Dictionary<string, OrtamTarifi> Ortamlar, Dictionary<string, SahneSesi> Sahneler);

internal readonly record struct OrtamDurumu(string Vakit, string Hava, bool Hatira, bool Kargasa,
    HashSet<string> Kapali, Dictionary<string, float> Ayar);

/// <summary>
/// Sinematik ortam sesi: görünen dekorun katmanları çapraz geçişle çalar, vakit, hava ve hatıra planları
/// katmanları değiştirir, seyrek olaylar kendi aralıklarında tetiklenir. Ayrıntı: docs/ses_tasarimi.md.
/// </summary>
public partial class HikayeAcilisSinematigi
{
    internal const string KatmanKlasoru = "res://Assets/hikaye/ses/katman/";
    internal const string OlayKlasoru = "res://Assets/hikaye/ses/olay/";
    internal const string DekorKlasoru = "res://Assets/hikaye/acilis/";
    private const string OrtamBusAdi = "HikayeOrtam";
    internal static readonly string[] Vakitler = ["gun", "aksam", "gece", "safak"];
    private static readonly string[] DekorOlmayanlar = ["at_govde", "aras_yolcu", "at"];
    private static readonly Dictionary<string, float> IsaretDuzeyleri = new()
    {
        ["nefes"] = -12, ["kagit"] = -13, ["kalem"] = -14, ["kumas"] = -14, ["adim_tas"] = -12, ["ayak"] = -11,
        ["su_dok"] = -13, ["kase"] = -12, ["fincan"] = -13, ["alkis"] = -9, ["koyun"] = -13, ["at_horlama"] = -11,
        ["at_eseleme"] = -12, ["zirh"] = -13, ["muhur"] = -11, ["kepenk"] = -14, ["zincir"] = -11, ["tekerlek"] = -11,
        ["cekic"] = -13, ["kisneme"] = -12,
    };

    private static OrtamSesVerisi _ortamVerisi;
    private static readonly Dictionary<string, int> VaryantSayilari = new();

    private sealed class KatmanDurumu
    {
        public AudioStreamPlayer Oynatici;
        public float Kazanc;
    }

    private readonly Dictionary<string, KatmanDurumu> _ortamKatmanlari = new();
    private readonly Dictionary<string, AudioStreamPlayer> _olayOynaticilari = new();
    private readonly Dictionary<string, float> _siradakiOlay = new();
    private readonly RandomNumberGenerator _sesZari = new();
    private AudioStreamPlayer _yaziSesi;
    private string _gorunenDekor;
    private bool _dekorSecildi;
    private float _hatiraOrani;

    internal int CalanOlaySayisi { get; private set; }
    internal string GorunenDekor => _gorunenDekor ?? _bolumPlani?.Dekorlar.FirstOrDefault(d => !DekorOlmayanlar.Contains(d))
        ?? (KurulusSahnesi ? "vadi" : "oda");
    /// <summary>Çekim planının ortam sesi veren dekorları; müzik dengesi dökümü (Testler/OrtamDokumu.cs) kullanır.</summary>
    internal IEnumerable<string> OrtamDekorlari =>
        (_bolumPlani?.Dekorlar ?? [GorunenDekor]).Where(d => d != null && !DekorOlmayanlar.Contains(d));
    internal IReadOnlyDictionary<string, float> EtkinOrtamKatmanlari =>
        _ortamKatmanlari.Where(k => k.Value.Kazanc > 0).ToDictionary(k => k.Key, k => k.Value.Kazanc);
    internal IEnumerable<AudioStreamPlayer> SesOynaticilari =>
        _ortamKatmanlari.Values.Select(k => k.Oynatici).Concat(_olayOynaticilari.Values).Append(_yaziSesi).Where(o => o != null);

    internal static OrtamSesVerisi OrtamVerisi => _ortamVerisi ??= JsonSerializer.Deserialize<OrtamSesVerisi>(
        FileAccess.GetFileAsString("res://Veri/ortam_sesleri.json"),
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

    internal static OrtamTarifi Tarif(string dekor)
    {
        if (dekor == null) return null;
        var veri = OrtamVerisi;
        if (veri.TakmaAdlar.TryGetValue(dekor, out string asil)) dekor = asil;
        return veri.Ortamlar.GetValueOrDefault(dekor);
    }

    internal static OrtamDurumu SahneDurumu(string sahneId, float an)
    {
        var sahne = sahneId == null ? null : OrtamVerisi.Sahneler.GetValueOrDefault(sahneId);
        string vakit = sahne?.Vakit ?? "gun", hava = sahne?.Hava;
        bool hatira = false, kargasa = sahne?.Kargasa ?? false;
        var kapali = new HashSet<string>();
        var ayar = new Dictionary<string, float>(sahne?.Ayar ?? new Dictionary<string, float>());
        foreach (var donem in sahne?.Donemler ?? [])
        {
            if (an < donem.Bas || donem.Son is { } son && an >= son) continue;
            vakit = donem.Vakit ?? vakit;
            if (donem.Hava != null) hava = donem.Hava.Length == 0 ? null : donem.Hava;
            hatira |= donem.Hatira == true;
            kargasa = donem.Kargasa ?? kargasa;
            foreach (string ad in donem.Kapat ?? []) kapali.Add(ad);
            foreach (var (ad, db) in donem.Ayar ?? new Dictionary<string, float>())
                ayar[ad] = ayar.GetValueOrDefault(ad) + db;
        }
        return new OrtamDurumu(vakit, hava, hatira, kargasa, kapali, ayar);
    }

    /// <summary>
    /// Sahnenin son planındaki vakit, hava, kargaşa ve katman ayarları. Sinematiğin ardından açılan kart ekranı
    /// bunu sürdürür; hatıra şimdiki zamana taşınmaz.
    /// </summary>
    internal static OrtamDurumu SonDurum(string sahneId) => SahneDurumu(sahneId, float.MaxValue) with { Hatira = false };

    /// <summary>
    /// Kart ve mekân ekranlarında çizilen zeminin ortamı: sinematik dekoru kendi tarifini, mekân çizimi
    /// <c>mekanlar</c> eşlemesindeki tarifi kullanır. Başka çizimlerin ortamı yoktur.
    /// </summary>
    internal static string ZeminOrtami(Texture2D zemin)
    {
        string yol = (zemin as AtlasTexture)?.Atlas?.ResourcePath ?? zemin?.ResourcePath;
        if (string.IsNullOrEmpty(yol)) return null;
        string ad = yol.GetFile().GetBaseName();
        if (yol.StartsWith(DekorKlasoru, StringComparison.Ordinal)) return Tarif(ad) == null ? null : ad;
        if (yol.StartsWith(KarakterGorselleri.MekanKlasoru, StringComparison.Ordinal))
            return OrtamVerisi.Mekanlar.GetValueOrDefault(ad);
        return null;
    }

    /// <summary>Verilen sahne, dekor ve sahne saniyesinde çalması gereken katmanlar ve dB düzeyleri.</summary>
    internal static Dictionary<string, float> OrtamHedefleri(string sahneId, string dekor, float an)
    {
        var sahne = sahneId == null ? null : OrtamVerisi.Sahneler.GetValueOrDefault(sahneId);
        var ekler = (sahne?.Ek ?? []).Where(ek => an >= (ek.Bas ?? 0) && an < (ek.Son ?? float.MaxValue));
        return DurumHedefleri(dekor, SahneDurumu(sahneId, an), ekler);
    }

    /// <summary>Ayarlardaki rüzgâr düzeyinin ölçeklediği katmanlar.</summary>
    internal static bool RuzgarKatmani(string ad) => ad.StartsWith("ruzgar_", StringComparison.Ordinal);

    /// <summary>
    /// Dekorun verilen vakit, hava ve kargaşa durumunda çalan katmanları ve dB düzeyleri. Rüzgâr katmanları
    /// ayarlardaki rüzgâr düzeyi kadar kısılır, rüzgâr kapalıysa hiç çalmaz.
    /// </summary>
    internal static Dictionary<string, float> DurumHedefleri(string dekor, OrtamDurumu durum, IEnumerable<SahneEki> ekler = null)
    {
        var hedefler = new Dictionary<string, float>();
        var tarif = Tarif(dekor);
        if (tarif == null) return hedefler;
        var veri = OrtamVerisi;
        void Ekle(string ad, float db)
        {
            if (durum.Kapali.Contains(ad)) return;
            if (RuzgarKatmani(ad))
            {
                if (OyunAyarlari.RuzgarKazanciDb is not { } ruzgar) return;
                db += ruzgar;
            }
            db += durum.Ayar.GetValueOrDefault(ad) + (durum.Hatira ? veri.Hatira.Db : 0);
            hedefler[ad] = Mathf.Max(hedefler.GetValueOrDefault(ad, -80), db);
        }
        foreach (var katman in tarif.Katmanlar)
            if (katman.Vakit == null || katman.Vakit.Contains(durum.Vakit)) Ekle(katman.Ad, katman.Db);
        if (durum.Hava != null && veri.Hava.TryGetValue(durum.Hava, out var hava) &&
            hava.TryGetValue(tarif.Dis ? "dis" : "ic", out var havaKatmani))
            Ekle(havaKatmani.Ad, havaKatmani.Db);
        if (durum.Kargasa && !tarif.Dis) Ekle(veri.Kargasa.Ad, veri.Kargasa.Db);
        foreach (var ek in ekler ?? []) Ekle(ek.Ad, ek.Db);
        return hedefler;
    }

    internal static IEnumerable<(float An, string Ad)> SahneIsaretleri(string sahneId)
    {
        var sahne = sahneId == null ? null : OrtamVerisi.Sahneler.GetValueOrDefault(sahneId);
        foreach (var isaret in sahne?.Isaretler ?? [])
            yield return (isaret[0].GetSingle(), isaret[1].GetString());
    }

    internal static int VaryantSayisi(string ad)
    {
        if (VaryantSayilari.TryGetValue(ad, out int adet)) return adet;
        while (ResourceLoader.Exists($"{OlayKlasoru}{ad}_{adet + 1}.ogg")) adet++;
        return VaryantSayilari[ad] = adet;
    }

    private void OrtamSesiniKur()
    {
        _sesZari.Seed = (ulong)(uint)GD.Hash(_sahneId ?? "prova");
        OrtamBusu();
        _yaziSesi = new AudioStreamPlayer
        {
            Stream = GD.Load<AudioStream>($"{OlayKlasoru}yazi_1.ogg"), VolumeDb = -20, MaxPolyphony = 2,
            Bus = OyunAyarlari.KanaliKur(SesTuru.Yazi),
        };
        AddChild(_yaziSesi);
    }

    private void OrtamiSifirla()
    {
        foreach (var oynatici in SesOynaticilari) oynatici.Stop();
        foreach (var katman in _ortamKatmanlari.Values) katman.Kazanc = 0;
        _siradakiOlay.Clear();
        _gorunenDekor = null;
        _hatiraOrani = 0;
        OrtamiGuncelle(0);
    }

    private void OrtamiDurdur()
    {
        foreach (var oynatici in SesOynaticilari) oynatici.Stop();
        HatiraSuzgeci(0);
    }

    // Hatıra süzgeci paylaşılan bus üzerindedir: sinematik yarıda kapansa da sonraki ekrana taşınmamalı.
    public override void _ExitTree() => HatiraSuzgeci(0);

    /// <summary>Dekor() ilk çağrıldığında çizilen arka plan, o karenin görünen mekânıdır.</summary>
    private void DekoruKaydet(string id)
    {
        if (_dekorSecildi) return;
        _dekorSecildi = true;
        _gorunenDekor = id;
    }

    private KatmanDurumu Katman(string ad)
    {
        if (_ortamKatmanlari.TryGetValue(ad, out var durum)) return durum;
        string yol = $"{KatmanKlasoru}{ad}.ogg";
        AudioStream akis = null;
        if (ResourceLoader.Exists(yol))
        {
            akis = GD.Load<AudioStream>(yol);
            if (akis is AudioStreamOggVorbis ogg) ogg.Loop = true;
        }
        else GD.PushWarning($"Ortam katmanı bulunamadı: {yol}");
        var oynatici = new AudioStreamPlayer { Stream = akis, Bus = OrtamBusAdi, VolumeDb = -80 };
        AddChild(oynatici);
        return _ortamKatmanlari[ad] = new KatmanDurumu { Oynatici = oynatici };
    }

    private void OrtamiGuncelle(float delta)
    {
        var veri = OrtamVerisi;
        string dekor = GorunenDekor;
        var hedefler = OrtamHedefleri(_sahneId, dekor, Zaman);
        float genel = Akis(0, .6f) * (1 - Akis(Sure - .9f, Sure));
        float yumusatma = delta <= 0 ? 1 : 1 - Mathf.Exp(-delta * 3.5f / veri.GecisSuresi);
        foreach (string ad in hedefler.Keys) Katman(ad);
        foreach (var (ad, katman) in _ortamKatmanlari)
        {
            float hedef = hedefler.TryGetValue(ad, out float db) ? Mathf.DbToLinear(db) : 0;
            katman.Kazanc += (hedef - katman.Kazanc) * yumusatma;
            if (hedef == 0 && katman.Kazanc < .0005f) katman.Kazanc = 0;
            float duzey = katman.Kazanc * genel;
            var oynatici = katman.Oynatici;
            oynatici.VolumeDb = duzey > 1e-5f ? Mathf.LinearToDb(duzey) : -80;
            if (oynatici.Stream == null) continue;
            if (katman.Kazanc > 0 && !oynatici.Playing && !Durakladi)
                oynatici.Play(_sesZari.Randf() * (float)oynatici.Stream.GetLength() * .9f);
            else if (katman.Kazanc == 0 && oynatici.Playing) oynatici.Stop();
        }
        var durum = SahneDurumu(_sahneId, Zaman);
        _hatiraOrani = delta <= 0 ? (durum.Hatira ? 1 : 0)
            : Mathf.MoveToward(_hatiraOrani, durum.Hatira ? 1 : 0, delta / veri.GecisSuresi);
        HatiraSuzgeci(_hatiraOrani);
        if (delta > 0 && genel > .5f) SeyrekOlaylar(dekor, durum);
    }

    private void SeyrekOlaylar(string dekor, OrtamDurumu durum)
    {
        var tarif = Tarif(dekor);
        if (tarif == null) return;
        foreach (var olay in tarif.Olaylar)
        {
            if (olay.Vakit != null && !olay.Vakit.Contains(durum.Vakit)) continue;
            string anahtar = $"{dekor}/{olay.Ad}";
            if (!_siradakiOlay.TryGetValue(anahtar, out float an))
            {
                _siradakiOlay[anahtar] = OrtamZamani + _sesZari.RandfRange(olay.Aralik[0] * .3f, olay.Aralik[1]);
                continue;
            }
            if (OrtamZamani < an) continue;
            _siradakiOlay[anahtar] = OrtamZamani + _sesZari.RandfRange(olay.Aralik[0], olay.Aralik[1]);
            float db = olay.Db + durum.Ayar.GetValueOrDefault(olay.Ad) + (durum.Hatira ? OrtamVerisi.Hatira.Db : 0);
            OlayCal(olay.Ad, db + _sesZari.RandfRange(-3, 1), ortam: true);
        }
    }

    private void OlayCal(string ad, float db, bool ortam)
    {
        int adet = VaryantSayisi(ad);
        if (adet == 0)
        {
            GD.PushWarning($"Olay sesi bulunamadı: {ad}");
            return;
        }
        string dosya = $"{ad}_{_sesZari.RandiRange(1, adet)}";
        string anahtar = ortam ? dosya + "#ortam" : dosya;
        if (!_olayOynaticilari.TryGetValue(anahtar, out var oynatici))
        {
            oynatici = new AudioStreamPlayer
            {
                Stream = GD.Load<AudioStream>($"{OlayKlasoru}{dosya}.ogg"), MaxPolyphony = 3,
                Bus = ortam ? OrtamBusAdi : OyunAyarlari.KanaliKur(SesTuru.Efekt),
            };
            AddChild(oynatici);
            _olayOynaticilari[anahtar] = oynatici;
        }
        oynatici.VolumeDb = db;
        oynatici.PitchScale = _sesZari.RandfRange(.95f, 1.05f);
        oynatici.Play();
        CalanOlaySayisi++;
    }

    /// <summary>Çekim planındaki sahne işareti: kapı, nal, yüzük gibi eylem sesleri.</summary>
    private void IsaretCal(string ad) => OlayCal(ad, IsaretDuzeyleri.GetValueOrDefault(ad, -10), ortam: false);

    /// <summary>Sinematik ortamının kanalı: hatıra süzgecini taşır ve ayarlardaki ortam kanalına akar.</summary>
    internal static int OrtamBusu()
    {
        string ortam = OyunAyarlari.KanaliKur(SesTuru.Ortam);
        int bus = AudioServer.GetBusIndex(OrtamBusAdi);
        if (bus >= 0) return bus;
        AudioServer.AddBus();
        bus = AudioServer.BusCount - 1;
        AudioServer.SetBusName(bus, OrtamBusAdi);
        AudioServer.SetBusSend(bus, ortam);
        AudioServer.AddBusEffect(bus, new AudioEffectLowPassFilter { CutoffHz = 20000 });
        AudioServer.SetBusEffectEnabled(bus, 0, false);
        return bus;
    }

    private static void HatiraSuzgeci(float oran)
    {
        int bus = OrtamBusu();
        if (AudioServer.GetBusEffect(bus, 0) is not AudioEffectLowPassFilter suzgec) return;
        suzgec.CutoffHz = Mathf.Exp(Mathf.Lerp(Mathf.Log(20000f), Mathf.Log(OrtamVerisi.Hatira.KesimHz), oran));
        AudioServer.SetBusEffectEnabled(bus, 0, oran > .01f);
        MuzikYonetmeni.Hatira(oran, OrtamVerisi.Hatira.KesimHz);
    }

    /// <summary>Ses verisinin, dosyaların ve çekim planlarının birbirini tuttuğunu denetler.</summary>
    internal static List<string> OrtamSesiSorunlari()
    {
        var sorunlar = new List<string>();
        var veri = OrtamVerisi;
        var planlar = new[] { BolumBirPlanlari, BolumIkiPlanlari, BolumUcPlanlari, BolumDortPlanlari, BolumBesPlanlari, BolumAltiPlanlari }
            .SelectMany(p => p).ToDictionary(p => p.Key, p => p.Value);
        var sahneler = planlar.Keys.Append("ch01_s01").Append("ch01_s02").ToHashSet();
        var dekorlar = planlar.Values.SelectMany(p => p.Dekorlar).Concat(["vadi", "cinar", "kaleler", "gecit", "koy", "avlu", "oda", "kabul", "yamac_alti"])
            .Where(d => !DekorOlmayanlar.Contains(d)).ToHashSet();
        void Katman(string ad, string yer)
        {
            if (!ResourceLoader.Exists($"{KatmanKlasoru}{ad}.ogg")) sorunlar.Add($"{yer}: {ad} katman dosyası yok");
        }
        void Olay(string ad, string yer)
        {
            if (VaryantSayisi(ad) == 0) sorunlar.Add($"{yer}: {ad} olay dosyası yok");
        }
        void Vakit(string[] vakitler, string yer)
        {
            foreach (string v in vakitler ?? [])
                if (!Vakitler.Contains(v)) sorunlar.Add($"{yer}: bilinmeyen vakit {v}");
        }
        foreach (string dekor in dekorlar)
            if (Tarif(dekor) == null) sorunlar.Add($"{dekor}: ortam tarifi yok");
        using (var harita = JsonDocument.Parse(FileAccess.GetFileAsString("res://Veri/mekanlar.json")))
        {
            var mekanlar = harita.RootElement.GetProperty("mekanlar").EnumerateArray()
                .Select(m => m.GetProperty("anahtar").GetString())
                .Concat(KarakterGorselleri.Mekanlar.Values).Append(KarakterGorselleri.VarsayilanMekan).ToHashSet();
            foreach (string mekan in mekanlar)
                if (Tarif(veri.Mekanlar.GetValueOrDefault(mekan)) == null) sorunlar.Add($"{mekan}: mekânın ortam sesi yok");
            foreach (string mekan in veri.Mekanlar.Keys)
                if (!mekanlar.Contains(mekan)) sorunlar.Add($"{mekan}: bilinmeyen mekân");
        }
        if (veri.KartOrtami is not { Db: <= 0, AralikCarpani: >= 1 }) sorunlar.Add("kart ortamı ayarı geçersiz");
        foreach (var (ad, tarif) in veri.Ortamlar)
        {
            if (tarif.Katmanlar.Length == 0) sorunlar.Add($"{ad}: katmansız ortam");
            foreach (var k in tarif.Katmanlar) { Katman(k.Ad, ad); Vakit(k.Vakit, ad); }
            foreach (var o in tarif.Olaylar)
            {
                Olay(o.Ad, ad);
                Vakit(o.Vakit, ad);
                if (o.Aralik is not [var a, var b] || a <= 0 || b < a) sorunlar.Add($"{ad}/{o.Ad}: geçersiz aralık");
            }
        }
        foreach (var hava in veri.Hava.Values) foreach (var k in hava.Values) Katman(k.Ad, "hava");
        Katman(veri.Kargasa.Ad, "kargaşa");
        foreach (string sahne in sahneler)
            if (!veri.Sahneler.ContainsKey(sahne)) sorunlar.Add($"{sahne}: sahne ses kaydı yok");
        foreach (var (id, sahne) in veri.Sahneler)
        {
            if (!sahneler.Contains(id)) sorunlar.Add($"{id}: bilinmeyen sahne");
            Vakit([sahne.Vakit, .. (sahne.Donemler ?? []).Select(d => d.Vakit).Where(v => v != null)], id);
            foreach (var ek in sahne.Ek ?? []) Katman(ek.Ad, id);
            foreach (var (an, ad) in SahneIsaretleri(id)) Olay(ad, id);
            foreach (string hava in new[] { sahne.Hava }.Concat((sahne.Donemler ?? []).Select(d => d.Hava)))
                if (!string.IsNullOrEmpty(hava) && !veri.Hava.ContainsKey(hava)) sorunlar.Add($"{id}: bilinmeyen hava {hava}");
        }
        foreach (var (id, plan) in planlar)
            foreach (var (_, ad) in plan.Sesler) Olay(ad, id);
        foreach (string ad in new[] { "nefes", "nal", "metal", "kisneme", "vurus", "ayak", "kagit", "yazi" }) Olay(ad, "sabit işaret");
        return sorunlar;
    }
}
