using Godot;

/// <summary>
/// Oyunun ana müziğini sahneler arasında kesintisiz çalar (autoload). Menülerde ve klasik oyunda tam,
/// hikâye sahnelerinde sinematik seslerin önüne geçmesin diye kısık çalar. Ayarlardan kapatılabilir.
/// Parça "The Tavern's Buantest" Suno ile üretildi; sonu döngüye uygun kırpıldı.
/// </summary>
public partial class MuzikCalar : Node
{
    public const string TemaYolu = "res://Assets/muzik/tema.ogg";
    private const float TamDuzey = -9;
    private const float HikayeDuzeyi = -21;
    private const float Sessiz = -60;

    public static MuzikCalar Ornek { get; private set; }

    private AudioStreamPlayer _oynatici;
    private Tween _gecis;

    public bool Caliyor => _oynatici?.Playing == true;

    public override void _Ready()
    {
        Ornek = this;
        ProcessMode = ProcessModeEnum.Always;
        OyunAyarlari.IlkKezUygula();
        var akis = GD.Load<AudioStreamOggVorbis>(TemaYolu);
        if (akis == null)
        {
            GD.PushWarning($"Müzik yüklenemedi: {TemaYolu}");
            return;
        }
        akis.Loop = true;
        _oynatici = new AudioStreamPlayer { Stream = akis, VolumeDb = Sessiz, Bus = OyunAyarlari.MuzikKanali };
        AddChild(_oynatici);
        GetTree().SceneChanged += Uygula;
        Uygula();
    }

    public override void _ExitTree()
    {
        if (Ornek == this) Ornek = null;
    }

    /// <summary>Ayar ya da sahne değişince müziği açar, kapatır veya düzeyini yumuşakça değiştirir.</summary>
    public void Uygula()
    {
        if (_oynatici == null) return;
        _gecis?.Kill();
        if (!OyunAyarlari.Muzik)
        {
            _oynatici.Stop();
            return;
        }
        if (!_oynatici.Playing) _oynatici.Play();
        _gecis = CreateTween();
        _gecis.TweenProperty(_oynatici, "volume_db", HedefDuzey(), 1.2);
    }

    public float HedefDuzey()
    {
        string sahne = GetTree().CurrentScene?.SceneFilePath ?? "";
        return HikayeSahnesi(sahne) ? HikayeDuzeyi : TamDuzey;
    }

    public static bool HikayeSahnesi(string yol) =>
        yol.Contains("/Hikaye") || yol.EndsWith("BuyrukYeniOyun.tscn") || yol.EndsWith("BuyrukKayitlari.tscn");
}
