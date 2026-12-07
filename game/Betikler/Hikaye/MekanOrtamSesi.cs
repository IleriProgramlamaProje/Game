using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

/// <summary>
/// Kart, mekân gezisi ve klasik oyun ekranlarının ortam sesi. Sahne görünümünde çizilen zeminin tarifini
/// sinematiklerle aynı katman ve olay dosyalarıyla çalar. Okumayı bölmesin diye düzeyi kart ayarı kadar alçak,
/// olayları daha seyrektir. Aynı anda yalnız dekoru en son çizilen ve görünür olan görünümün sesi duyulur.
/// Görünüm gizlenince, örneğin sinematik açılınca, ses geçişle susar. Ayrıntı: docs/ses_tasarimi.md.
/// </summary>
public partial class MekanOrtamSesi : Node
{
    private static readonly List<MekanOrtamSesi> Acik = new();

    private sealed class Katman
    {
        public AudioStreamPlayer Oynatici;
        public float Kazanc;
    }

    private readonly Dictionary<string, Katman> _katmanlar = new();
    private readonly Dictionary<string, AudioStreamPlayer> _olaylar = new();
    private readonly Dictionary<string, float> _siradakiOlay = new();
    private readonly RandomNumberGenerator _zar = new();
    private Control _sahip;
    private float _zaman;

    /// <summary>Çalınan ortam tarifinin adı; zeminin ortamı yoksa <c>null</c>.</summary>
    internal string Ortam { get; private set; }
    internal OrtamDurumu Durum { get; private set; } = Gunduz();
    internal int CalanOlaySayisi { get; private set; }

    /// <summary>Bu görünümün sesi şu an duyulması gereken ses mi.</summary>
    internal bool Etkin => Acik.LastOrDefault(o => o._sahip?.IsVisibleInTree() == true) == this;

    /// <summary>Şu an çalması gereken katmanlar ve dB düzeyleri; etkin değilse boş.</summary>
    internal Dictionary<string, float> Hedefler => Etkin ? KartHedefleri(Ortam, Durum) : new Dictionary<string, float>();

    internal IReadOnlyDictionary<string, float> EtkinKatmanlar =>
        _katmanlar.Where(k => k.Value.Kazanc > 0).ToDictionary(k => k.Key, k => k.Value.Kazanc);

    private static OrtamDurumu Gunduz() => new("gun", null, false, false, new HashSet<string>(), new Dictionary<string, float>());

    /// <summary>Ortam tarifinin kart ekranındaki katmanları: sinematik düzeyinin kart ayarı kadar altı.</summary>
    internal static Dictionary<string, float> KartHedefleri(string ortam, OrtamDurumu durum)
    {
        float fark = HikayeAcilisSinematigi.OrtamVerisi.KartOrtami.Db;
        return HikayeAcilisSinematigi.DurumHedefleri(ortam, durum).ToDictionary(h => h.Key, h => h.Value + fark);
    }

    public override void _EnterTree()
    {
        _sahip = GetParent() as Control;
        _zar.Randomize();
    }

    public override void _ExitTree()
    {
        Acik.Remove(this);
        foreach (var oynatici in _katmanlar.Values.Select(k => k.Oynatici).Concat(_olaylar.Values)) oynatici.Stop();
        foreach (var katman in _katmanlar.Values) katman.Kazanc = 0;
    }

    /// <summary>
    /// Görünen zeminin ortamını ve durumunu ayarlar. Vakit verilmezse gündüzdür. Ayarlanan görünüm, açık
    /// görünümlerin en üstüne geçer.
    /// </summary>
    internal void Ayarla(string ortam, OrtamDurumu? durum = null)
    {
        if (ortam != Ortam) _siradakiOlay.Clear();
        Ortam = ortam;
        Durum = durum ?? Gunduz();
        Acik.Remove(this);
        if (ortam != null) Acik.Add(this);
    }

    public override void _Process(double delta)
    {
        float adim = (float)delta;
        var veri = HikayeAcilisSinematigi.OrtamVerisi;
        bool etkin = Etkin;
        var hedefler = Hedefler;
        float yumusatma = 1 - Mathf.Exp(-adim * 3.5f / veri.GecisSuresi);
        foreach (string ad in hedefler.Keys) KatmanAl(ad);
        foreach (var (ad, durum) in _katmanlar)
        {
            float hedef = hedefler.TryGetValue(ad, out float db) ? Mathf.DbToLinear(db) : 0;
            durum.Kazanc += (hedef - durum.Kazanc) * yumusatma;
            if (hedef == 0 && durum.Kazanc < .0005f) durum.Kazanc = 0;
            var oynatici = durum.Oynatici;
            oynatici.VolumeDb = durum.Kazanc > 1e-5f ? Mathf.LinearToDb(durum.Kazanc) : -80;
            if (oynatici.Stream == null) continue;
            if (durum.Kazanc > 0 && !oynatici.Playing)
                oynatici.Play(_zar.Randf() * (float)oynatici.Stream.GetLength() * .9f);
            else if (durum.Kazanc == 0 && oynatici.Playing) oynatici.Stop();
        }
        if (!etkin) return;
        _zaman += adim;
        SeyrekOlaylar();
    }

    private Katman KatmanAl(string ad)
    {
        if (_katmanlar.TryGetValue(ad, out var katman)) return katman;
        string yol = $"{HikayeAcilisSinematigi.KatmanKlasoru}{ad}.ogg";
        AudioStream akis = null;
        if (ResourceLoader.Exists(yol))
        {
            akis = GD.Load<AudioStream>(yol);
            if (akis is AudioStreamOggVorbis ogg) ogg.Loop = true;
        }
        else GD.PushWarning($"Ortam katmanı bulunamadı: {yol}");
        var oynatici = new AudioStreamPlayer { Stream = akis, VolumeDb = -80, Bus = OyunAyarlari.KanaliKur(SesTuru.Ortam) };
        AddChild(oynatici);
        return _katmanlar[ad] = new Katman { Oynatici = oynatici };
    }

    private void SeyrekOlaylar()
    {
        var tarif = HikayeAcilisSinematigi.Tarif(Ortam);
        if (tarif == null) return;
        var ayar = HikayeAcilisSinematigi.OrtamVerisi.KartOrtami;
        foreach (var olay in tarif.Olaylar)
        {
            if (olay.Vakit != null && !olay.Vakit.Contains(Durum.Vakit)) continue;
            if (!_siradakiOlay.TryGetValue(olay.Ad, out float an))
            {
                _siradakiOlay[olay.Ad] = _zaman + _zar.RandfRange(olay.Aralik[0] * .3f, olay.Aralik[1]) * ayar.AralikCarpani;
                continue;
            }
            if (_zaman < an) continue;
            _siradakiOlay[olay.Ad] = _zaman + _zar.RandfRange(olay.Aralik[0], olay.Aralik[1]) * ayar.AralikCarpani;
            OlayCal(olay.Ad, olay.Db + Durum.Ayar.GetValueOrDefault(olay.Ad) + ayar.Db + _zar.RandfRange(-3, 1));
        }
    }

    private void OlayCal(string ad, float db)
    {
        int adet = HikayeAcilisSinematigi.VaryantSayisi(ad);
        if (adet == 0)
        {
            GD.PushWarning($"Olay sesi bulunamadı: {ad}");
            return;
        }
        string dosya = $"{ad}_{_zar.RandiRange(1, adet)}";
        if (!_olaylar.TryGetValue(dosya, out var oynatici))
        {
            oynatici = new AudioStreamPlayer
            {
                Stream = GD.Load<AudioStream>($"{HikayeAcilisSinematigi.OlayKlasoru}{dosya}.ogg"), MaxPolyphony = 2,
                Bus = OyunAyarlari.KanaliKur(SesTuru.Ortam),
            };
            AddChild(oynatici);
            _olaylar[dosya] = oynatici;
        }
        oynatici.VolumeDb = db;
        oynatici.PitchScale = _zar.RandfRange(.95f, 1.05f);
        oynatici.Play();
        CalanOlaySayisi++;
    }
}
