using System;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

public sealed class HikayeSahneOynaticisi
{
    private readonly Control _yuva;
    private readonly DiyalogKutusu _diyalog;
    private readonly AudioStreamPlayer _ses;
    private Node _varlik;
    private AnimationPlayer _animasyon;
    private HikayeSahne _sahne;
    private Func<string, string> _varlikYolu;
    private string _kimlik;
    private int _satir;
    private bool _durakladi;
    private bool _animasyonBitti;
    private bool _tamamlandi;

    public event Action<HikayeSatir> SatirDegisti;
    public event Action<string> SahneTamamlandi;
    public event Action DurumDegisti;
    public bool Ilerleyebilir => !_tamamlandi && !_durakladi;

    public HikayeSahneOynaticisi(Control yuva, DiyalogKutusu diyalog)
    {
        _yuva = yuva;
        _diyalog = diyalog;
        _ses = new AudioStreamPlayer { Bus = OyunAyarlari.KanaliKur(SesTuru.Efekt) };
        _yuva.AddChild(_ses);
    }

    public void Oynat(HikayeSahne sahne, string kimlik, Func<string, string> varlikYolu)
    {
        Temizle();
        _sahne = sahne;
        _varlikYolu = varlikYolu;
        _kimlik = kimlik;
        _satir = 0;
        _tamamlandi = false;
        _animasyonBitti = true;
        string yol = varlikYolu(sahne.Varlik);
        if (yol != null && ResourceLoader.Exists(yol, "PackedScene"))
        {
            _varlik = GD.Load<PackedScene>(yol).Instantiate();
            if (_varlik is HikayeS1Giris giris) giris.Kur(sahne.SourceRef);
            _yuva.AddChild(_varlik);
            _animasyon = _varlik as AnimationPlayer ??
                _varlik.FindChildren("*", "AnimationPlayer", recursive: true, owned: false).OfType<AnimationPlayer>().FirstOrDefault();
            if (_animasyon != null && _animasyon.HasAnimation("play"))
            {
                _animasyonBitti = false;
                _animasyon.AnimationFinished += animasyon =>
                {
                    if (animasyon != "play" || _kimlik != kimlik || _tamamlandi) return;
                    _animasyonBitti = true;
                    DurumDegisti?.Invoke();
                };
                _animasyon.Play("play");
            }
        }
        SatirOynat();
    }

    private void SatirOynat()
    {
        var satir = _sahne.Satirlar[_satir];
        if (_animasyonBitti && satir.Hareket is not (null or "giris" or "sabit") &&
            _animasyon?.HasAnimation(satir.Hareket) == true)
            _animasyon.Play(satir.Hareket);
        string muzik = _varlikYolu(satir.Muzik ?? _sahne.Muzik);
        var akim = muzik != null && ResourceLoader.Exists(muzik, "AudioStream") ? GD.Load<AudioStream>(muzik) : null;
        if (_ses.Stream != akim)
        {
            _ses.Stop();
            _ses.Stream = akim;
            if (akim != null) _ses.Play();
        }
        SatirDegisti?.Invoke(satir);
    }

    public void Ilerle()
    {
        if (!Ilerleyebilir) return;
        if (!_diyalog.Bitti)
        {
            _diyalog.Ilerle();
            return;
        }
        if (_animasyon?.IsPlaying() == true)
        {
            _animasyon.Seek(_animasyon.CurrentAnimationLength, update: true, updateOnly: true);
            _animasyon.Pause();
            _animasyonBitti = true;
        }
        if (++_satir < _sahne.Satirlar.Length) SatirOynat();
        else Tamamla();
    }

    public void Atla()
    {
        if (!_durakladi && !_tamamlandi) Tamamla();
    }

    private void Tamamla()
    {
        _tamamlandi = true;
        SahneTamamlandi?.Invoke(_kimlik);
    }

    public void Duraklat(bool duraklat)
    {
        _durakladi = duraklat;
        _ses.StreamPaused = duraklat;
        if (_animasyon != null) _animasyon.SpeedScale = duraklat ? 0 : 1;
        _diyalog.YaziyiDuraklat(duraklat);
        DurumDegisti?.Invoke();
    }

    public void Temizle()
    {
        _ses.Stop();
        _ses.Stream = null;
        _varlik?.QueueFree();
        _varlik = null;
        _animasyon = null;
        _tamamlandi = true;
        _durakladi = false;
        _kimlik = null;
    }
}
