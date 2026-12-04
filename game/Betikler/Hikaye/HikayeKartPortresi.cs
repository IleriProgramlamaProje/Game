using System;
using Godot;
using static Krallik.Hikaye.HikayeAcilisSinematigi;

namespace Krallik.Hikaye;

internal partial class HikayeKartPortresi : Control
{
    private const string DokuYolu = "res://Assets/hikaye/acilis/kart_portreleri.svg";
    private static Texture2D _atlas;
    private TextureRect _portre;
    private Texture2D _beklenen;
    private YuzParcalari _yuz;
    private Rect2 _bolge;
    private string _kisi;
    private int _bakis;
    private float _zaman;
    private Func<(string Metin, int Gorunen, float Konum)> _yaziAkisi;

    internal string Kisi => _kisi;
    internal YuzIfadesi Ifade { get; private set; }
    internal bool Konusuyor => _yaziAkisi != null;
    internal AgizPozu Dudak
    {
        get
        {
            var (metin, gorunen, konum) = _yaziAkisi?.Invoke() ?? default;
            return HarfAgzi(metin, gorunen, konum, _yuz?.AgizOlcegi ?? Vector2.One);
        }
    }

    public override void _Ready()
    {
        _portre = GetParent<TextureRect>();
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += QueueRedraw;
        SetProcess(false);
    }

    internal void Kur(string kisi, Texture2D beklenen, YuzIfadesi ifade, int bakis,
        Func<(string Metin, int Gorunen, float Konum)> yaziAkisi)
    {
        _atlas ??= GD.Load<Texture2D>(DokuYolu);
        (_bolge, _yuz) = KartPortresi(kisi, _atlas.GetWidth() / 6);
        _kisi = kisi;
        _beklenen = beklenen;
        _bakis = bakis;
        _yaziAkisi = yaziAkisi;
        Ifade = ifade;
        SetProcess(true);
        GorunurluguGuncelle();
    }

    internal void Temizle()
    {
        _beklenen = null;
        _kisi = null;
        _yaziAkisi = null;
        SetProcess(false);
        GorunurluguGuncelle();
    }

    internal void Duraklat(bool duraklat) => SetProcess(_kisi != null && !duraklat);

    public override void _Process(double delta)
    {
        GorunurluguGuncelle();
        if (!IsVisibleInTree()) return;
        _zaman += (float)delta;
        QueueRedraw();
    }

    private void GorunurluguGuncelle()
    {
        Visible = _beklenen != null && _portre.Texture == _beklenen;
        // Çizim katmanı aynı TextureRect ile taşınır. Mevcut portre kimliği yürüyüşü yönetir.
        _portre.SelfModulate = Visible ? Colors.Transparent : Colors.White;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!Visible || _yuz == null) return;
        var alan = new Rect2(Vector2.Zero, Size);
        DrawTextureRectRegion(_atlas, alan, _bolge);
        YuzuCiz(this, _kisi, alan, Colors.White, _yuz, YuzPozu.Olustur(Ifade), Dudak, _zaman, _bakis);
    }
}
