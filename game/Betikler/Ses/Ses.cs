using Godot;
using System;
using System.Collections.Generic;

namespace Krallik;

/// <summary>
/// Oyun efektleri (autoload). <see cref="Cal"/> ile olay adıyla çalınır; ses dosyası yoksa ya da ses kapalıysa sessiz geçer,
/// oyun hiçbir zaman sese bağlı kalmaz. Bütün düğmelere tıklama sesi kendiliğinden bağlanır; aynı karede kendi sesi olan
/// bir olay (harita, mekân, karar…) çalarsa tıklama susturulur, sesler üst üste binmez.
/// Sesler Kenney'nin CC0 paketlerinden; kaynaklar <c>Assets/sesler/KAYNAKLAR.md</c>.
/// </summary>
public partial class Ses : Node
{
    public const string Klasor = "res://Assets/sesler/";
    public const string Kanal = "Efekt";

    /// <summary>Olay → dosyalar (birden çoksa rastgele biri çalar, tekrar eden ses yorucu olmasın).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Olaylar = new Dictionary<string, string[]>
    {
        ["dugme"] = new[] { "dugme.wav" },
        ["harita_ac"] = new[] { "harita_ac.ogg" },
        ["harita_kapat"] = new[] { "harita_kapat.ogg" },
        ["kart"] = new[] { "kart1.ogg", "kart2.ogg", "kart3.ogg" },
        ["karar"] = new[] { "karar.ogg" },
        ["para"] = new[] { "para.ogg" },
        ["mekan"] = new[] { "mekan.ogg" },
        ["kaydet"] = new[] { "kaydet.ogg" },
        ["son"] = new[] { "son.ogg" },
    };

    private const int OynaticiSayisi = 6;
    private static Ses _ornek;
    private readonly List<AudioStreamPlayer> _oynaticilar = new();
    private readonly Dictionary<string, AudioStream> _onbellek = new();
    private int _sira;
    private AudioStreamPlayer _sonDugme;
    private ulong _sonDugmeKaresi = ulong.MaxValue, _sonOzelKaresi = ulong.MaxValue;

    /// <summary>Son çalınan olaylar; testler için.</summary>
    public static List<string> Gecmis { get; } = new();

    public override void _EnterTree() => _ornek = this;
    public override void _ExitTree() { if (_ornek == this) _ornek = null; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        string kanal = AudioServer.GetBusIndex(Kanal) >= 0 ? Kanal : "Master";
        for (int i = 0; i < OynaticiSayisi; i++)
        {
            var o = new AudioStreamPlayer { Bus = kanal, VolumeDb = -4 };
            AddChild(o);
            _oynaticilar.Add(o);
        }
        // Sık çalınanlar önceden yüklenir: ilk dokunuşta takılma olmasın.
        foreach (var dosyalar in Olaylar.Values)
            foreach (var d in dosyalar) Yukle(d);
        GetTree().NodeAdded += DugmeyiBagla;
        DugmeleriBagla(GetTree().Root);
    }

    private void DugmeleriBagla(Node dugum)
    {
        DugmeyiBagla(dugum);
        foreach (var cocuk in dugum.GetChildren()) DugmeleriBagla(cocuk);
    }

    private void DugmeyiBagla(Node dugum)
    {
        if (dugum is not BaseButton dugme || dugme.HasMeta("ses_bagli") || dugme.HasMeta("sessiz")) return;
        dugme.SetMeta("ses_bagli", true);
        dugme.Pressed += () => Cal("dugme");
    }

    private AudioStream Yukle(string dosya)
    {
        if (_onbellek.TryGetValue(dosya, out var akis)) return akis;
        string yol = Klasor + dosya;
        akis = ResourceLoader.Exists(yol) ? GD.Load<AudioStream>(yol) : null;
        _onbellek[dosya] = akis;
        return akis;
    }

    /// <summary>Olayın sesini çalar. Bilinmeyen olay, eksik dosya ya da kapalı ses sessizce geçilir.</summary>
    public static void Cal(string olay)
    {
        Gecmis.Add(olay);
        if (Gecmis.Count > 32) Gecmis.RemoveAt(0);
        _ornek?.CalIc(olay);
    }

    private void CalIc(string olay)
    {
        if (!Olaylar.TryGetValue(olay, out var dosyalar) || OyunAyarlari.SesDuzeyi == 0) return;
        var akis = Yukle(dosyalar[dosyalar.Length == 1 ? 0 : Random.Shared.Next(dosyalar.Length)]);
        if (akis == null) return;
        ulong kare = Engine.GetProcessFrames();
        if (olay == "dugme") { if (_sonOzelKaresi == kare) return; }
        else
        {
            _sonOzelKaresi = kare;
            if (_sonDugme != null && _sonDugmeKaresi == kare) { _sonDugme.Stop(); _sonDugme = null; }
        }

        // Boş oynatıcı yoksa en eskisi kesilir.
        AudioStreamPlayer oynatici = _oynaticilar.Find(o => !o.Playing) ?? _oynaticilar[_sira++ % _oynaticilar.Count];
        oynatici.Stream = akis;
        oynatici.PitchScale = olay == "dugme" ? 1f : (float)(0.96 + Random.Shared.NextDouble() * 0.08);
        oynatici.Play();
        if (olay == "dugme") { _sonDugme = oynatici; _sonDugmeKaresi = kare; }
    }
}
