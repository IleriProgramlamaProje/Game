using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Üstten bakışlı krallık haritası. Her mekânın adı haritada bir düğmedir: ok tuşları en yakın mekâna
/// atlar (Godot odak komşuluğu), Enter ya da dokunma içeri girer. Zemin yalnız araziyi çizer; her mekân üstüne
/// ayrı bir çizim olarak oturur ve göstergesinin aralığına göre değişir (ordu çökerken kale yıkılır, taşınca
/// ordugâha döner). Tehlikedeki göstergenin mekân adı kırmızıdır.
/// </summary>
public partial class KrallikHaritasi : Control
{
    /// <summary>Çizimin birim boyutu (300×400).</summary>
    public static readonly Vector2 CizimBoyutu = new(300, 400);
    /// <summary>Mekân çiziminin harita birimindeki boyutu; ortası mekânın <see cref="Mekan.Harita"/> noktasıdır.</summary>
    public static readonly Vector2 MekanBoyutu = new(80, 64);
    public event Action<Mekan> MekanSecildi;
    public event Action<Mekan> MekanOdaklandi;
    public IReadOnlyDictionary<string, Button> Isaretler => _isaretler;
    public Mekan Secili { get; private set; }

    private TextureRect _cizim;
    private readonly Dictionary<string, Button> _isaretler = new();
    private readonly Dictionary<string, Mekan> _mekanlar = new();
    private readonly Dictionary<string, TextureRect> _cizimler = new();
    /// <summary>Mekânın haritada gösterilen hâli (0–4); testler ve ekran görüntüleri için.</summary>
    public IReadOnlyDictionary<string, string> MekanCizimleri => _cizimler.ToDictionary(c => c.Key, c => c.Value.Texture?.ResourcePath);
    private static readonly Color Parsomen = new(0.965f, 0.925f, 0.84f, 0.95f);
    private static readonly Color Altin = new(0.72f, 0.54f, 0.23f);
    private static readonly Color Bordo = new(0.557f, 0.137f, 0.157f, 0.95f);
    private static readonly Color Murekkep = new(0.2f, 0.13f, 0.06f);
    private static readonly Color AcikYazi = new(0.98f, 0.945f, 0.86f);

    public override void _Ready()
    {
        _cizim = new TextureRect
        {
            Name = "Cizim", MouseFilter = MouseFilterEnum.Ignore, Texture = GD.Load<Texture2D>(KarakterGorselleri.HaritaYolu),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale
        };
        AddChild(_cizim);
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += Yerlestir;
    }

    public void Kur(IEnumerable<Mekan> mekanlar)
    {
        foreach (var d in _isaretler.Values) d.QueueFree();
        foreach (var c in _cizimler.Values) c.QueueFree();
        _isaretler.Clear();
        _cizimler.Clear();
        _mekanlar.Clear();
        foreach (var mekan in mekanlar)
        {
            var cizim = new TextureRect
            {
                Name = "Cizim_" + mekan.Anahtar, MouseFilter = MouseFilterEnum.Ignore,
                Texture = GD.Load<Texture2D>(KarakterGorselleri.HaritaMekanYolu(mekan.Anahtar, 2)),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale
            };
            AddChild(cizim);
            // Çizimler zeminin hemen üstünde, bütün ad düğmelerinin altında kalır.
            MoveChild(cizim, _cizim.GetIndex() + 1);
            _cizimler[mekan.Anahtar] = cizim;
            var dugme = new Button
            {
                Name = "Isaret_" + mekan.Anahtar, Text = mekan.Ad, FocusMode = FocusModeEnum.All,
                CustomMinimumSize = new Vector2(0, 44), ClipText = false
            };
            Stil(dugme, false);
            dugme.Pressed += () => MekanSecildi?.Invoke(mekan);
            dugme.FocusEntered += () => { Secili = mekan; MekanOdaklandi?.Invoke(mekan); };
            dugme.MouseEntered += () => MekanOdaklandi?.Invoke(mekan);
            AddChild(dugme);
            _isaretler[mekan.Anahtar] = dugme;
            _mekanlar[mekan.Anahtar] = mekan;
        }
        Callable.From(Yerlestir).CallDeferred();
    }

    /// <summary>
    /// Her mekânın çizimi göstergesinin aralığına geçer; göstergesi uçta olan mekânın adı kırmızı zemine geçer.
    /// <paramref name="deger"/> göstergesiz mekân (taht salonu) için null döner.
    /// </summary>
    public void DurumuGoster(Func<Mekan, int?> deger)
    {
        foreach (var (anahtar, dugme) in _isaretler)
        {
            var mekan = _mekanlar[anahtar];
            int? d = deger(mekan);
            bool tehlike = d is int t && Mekan.Tehlikede(t);
            Stil(dugme, tehlike);
            // Kırmızı ad bir uyarıdır, takılı kalmış seçim değil: başında uyarı işareti durur.
            dugme.Text = tehlike ? "⚠ " + mekan.Ad : mekan.Ad;
            string yol = KarakterGorselleri.HaritaMekanYolu(anahtar, d is int v ? Mekan.Aralik(v) : 2);
            if (_cizimler[anahtar].Texture?.ResourcePath != yol) _cizimler[anahtar].Texture = GD.Load<Texture2D>(yol);
        }
    }

    public void Odakla(string anahtar)
    {
        if (_isaretler.TryGetValue(anahtar, out var dugme)) dugme.GrabFocus(true);
    }

    private static void Stil(Button dugme, bool tehlike)
    {
        StyleBoxFlat Kutu(Color zemin, Color kenar, int kalinlik) => new()
        {
            BgColor = zemin, BorderColor = kenar, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, ContentMarginLeft = 10, ContentMarginRight = 10,
            ContentMarginTop = 4, ContentMarginBottom = 4,
            BorderWidthLeft = kalinlik, BorderWidthTop = kalinlik, BorderWidthRight = kalinlik, BorderWidthBottom = kalinlik
        };
        // Normal mekân parşömen üstünde mürekkeple, kritik mekân kırmızı mühür üstünde açık yazıyla.
        var zemin = tehlike ? Bordo : Parsomen;
        var yazi = tehlike ? AcikYazi : Murekkep;
        dugme.AddThemeStyleboxOverride("normal", Kutu(zemin, Altin, 2));
        dugme.AddThemeStyleboxOverride("hover", Kutu(zemin.Lightened(0.12f), Bordo, 2));
        dugme.AddThemeStyleboxOverride("pressed", Kutu(zemin.Darkened(0.12f), Altin, 2));
        dugme.AddThemeStyleboxOverride("focus", Kutu(new Color(0, 0, 0, 0), Bordo, 3));
        dugme.AddThemeColorOverride("font_color", yazi);
        dugme.AddThemeColorOverride("font_focus_color", yazi);
        dugme.AddThemeColorOverride("font_hover_color", yazi);
        dugme.AddThemeColorOverride("font_pressed_color", yazi);
        dugme.TooltipText = tehlike ? "Bu mekânda durum kritik: gösterge uca yaklaştı" : "";
    }

    /// <summary>Çizimin alana sığan dikdörtgeni; düğmeler bunun içinde, mekânın etiket noktasında ortalanır.</summary>
    public Rect2 CizimAlani { get; private set; }

    private void Yerlestir()
    {
        if (_cizim == null || Size.X <= 0 || Size.Y <= 0) return;
        float olcek = Mathf.Min(Size.X / CizimBoyutu.X, Size.Y / CizimBoyutu.Y);
        var boyut = CizimBoyutu * olcek;
        CizimAlani = new Rect2(((Size - boyut) / 2).Floor(), boyut);
        _cizim.Position = CizimAlani.Position;
        _cizim.Size = boyut;
        foreach (var (anahtar, cizim) in _cizimler)
        {
            var h = _mekanlar[anahtar].Harita;
            cizim.Size = MekanBoyutu * olcek;
            cizim.Position = (CizimAlani.Position + new Vector2(h[0], h[1]) * boyut - cizim.Size / 2).Floor();
        }
        // Küçük haritada adlar da küçülür ki birbirine binmesin; telefonda 14, dar masaüstü penceresinde 11.
        int yazi = Mathf.Clamp(Mathf.RoundToInt(boyut.X / 24), 11, 15);
        foreach (var (anahtar, dugme) in _isaretler)
        {
            var e = _mekanlar[anahtar].Etiket;
            dugme.AddThemeFontSizeOverride("font_size", yazi);
            foreach (string durum in new[] { "normal", "hover", "pressed", "focus" })
                if (dugme.GetThemeStylebox(durum) is StyleBoxFlat kutu) kutu.ContentMarginLeft = kutu.ContentMarginRight = yazi < 13 ? 5 : 10;
            dugme.Size = Vector2.Zero;
            dugme.Size = dugme.GetCombinedMinimumSize();
            var merkez = CizimAlani.Position + new Vector2(e[0], e[1]) * boyut;
            // Düğme haritanın dışına taşmaz.
            dugme.Position = new Vector2(
                Mathf.Clamp(merkez.X - dugme.Size.X / 2, CizimAlani.Position.X + 2, CizimAlani.End.X - dugme.Size.X - 2),
                Mathf.Clamp(merkez.Y - dugme.Size.Y / 2, CizimAlani.Position.Y + 2, CizimAlani.End.Y - dugme.Size.Y - 2)).Floor();
        }
    }

    public IEnumerable<Mekan> Mekanlar => _mekanlar.Values;
}
