using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeAcilisSinematigi : Control
{
    private static readonly Vector2 Kadraj = new(480, 720);
    private static readonly Color Karanlik = new("0c1218");
    private static readonly Color AltyaziZemini = new(.99f, .985f, .965f, .78f);
    private static readonly Color KoyuYazi = new("242426");
    private static readonly Color Krem = new("eee0bf");
    private static readonly Color[] Kumas = { new("b97a55"), new("68aaa5"), new("be9a56") };
    private static readonly float[] KurulusKesimleri = { 28.2f, 32.1f, 36.1f, 41, 44.3f, 47.7f };
    private const float OdaAvluKesimi = 7.5f;
    private const float GecisYarisi = .38f;
    private readonly record struct Replik(float Bas, float Son, int Satir, int Parca = 0);
    private static readonly Replik[] KurulusSozleri =
    {
        new(5.5f, 9.6f, 0), new(9.6f, 12.7f, 0, 1), new(12.7f, 16.7f, 0, 2),
        new(16.8f, 19.6f, 1), new(19.8f, 22.4f, 2), new(22.6f, 27.8f, 3),
        new(36.2f, 40.2f, 4), new(40.2f, 46.7f, 4, 1)
    };
    private static readonly Replik[] BosEyerSozleri =
    {
        new(10, 13, 0), new(16, 19, 1), new(20, 24, 2), new(24.7f, 26.8f, 3),
        new(31, 33.5f, 4), new(33.8f, 40.6f, 5), new(42.1f, 45, 6)
    };

    private readonly Dictionary<string, Texture2D> _dokular = new();
    private HikayeSatir[] _sozler;
    private string[][] _altyaziMetinleri;
    private string _sahneId;
    private CekimPlani _bolumPlani;
    private Func<string, Texture2D> _portre;
    private bool KurulusSahnesi => _sahneId == "ch01_s01";
    private bool BosEyerSahnesi => _sahneId == "ch01_s02";
    private Label _metin, _konusan;
    private Rect2 _altyaziAlani;
    private string _aktifReplik;
    private Button _menuDugmesi, _devamDugmesi;
    private Func<float> _harfHizi;
    private float _harfKonumu;
    private int _sonSesliHarf;
    private int _siradakiSoz;
    private float _atlamaZamani = float.NegativeInfinity;
    private Transform2D _sahneKamerasi;
    private Func<string, string> _konusanAdi;
    private Action _duraklatMenu;
    private bool _tamamlandi;
    public bool Durakladi { get; private set; }
    public float Zaman { get; private set; }
    internal float OrtamZamani { get; private set; }
    private Replik[] ZamanlananSozler => _bolumPlani?.Sozler ?? (KurulusSahnesi ? KurulusSozleri : BosEyerSozleri);
    private float Sure => _bolumPlani?.Sure ?? (KurulusSahnesi ? 52 : 48);
    internal Rect2 AltyaziAlani => _altyaziAlani;
    internal string SahneId => _sahneId;
    public event Action Tamamlandi;
    /// <summary>Bir söz ekrana gelirken metniyle bildirilir; müzik sahne içi geçişlerini buna göre yapar.</summary>
    public event Action<string> SozAcildi;
    /// <summary>Her karede sahnenin saati; müzik anlatımdaki anlara göre geçiş yapar.</summary>
    public event Action<float> ZamanIlerledi;
    internal IReadOnlyList<HikayeSatir> Sozler => _sozler;

    internal (float Cekim, double OkumaBeklemesi) OynatmaSuresi(Func<string, double> okumaSuresi)
    {
        double bekleme = 0;
        foreach (var replik in ZamanlananSozler)
        {
            if (replik.Satir >= _altyaziMetinleri.Length || replik.Bas >= Sure) continue;
            var parcalar = _altyaziMetinleri[replik.Satir];
            string metin = parcalar[Mathf.Min(replik.Parca, parcalar.Length - 1)];
            bekleme += Math.Max(0, okumaSuresi(metin) - (Math.Min(replik.Son, Sure) - replik.Bas));
        }
        return (Sure, bekleme);
    }

    public static bool Destekler(string id) => id is "ch01_s01" or "ch01_s02" ||
        BolumBirPlanlari.ContainsKey(id) || BolumIkiPlanlari.ContainsKey(id) || BolumUcPlanlari.ContainsKey(id)
        || BolumDortPlanlari.ContainsKey(id) || BolumBesPlanlari.ContainsKey(id) || BolumAltiPlanlari.ContainsKey(id);

    public void Kur(HikayeSahne sahne, Func<string, string> konusanAdi, Func<string, Texture2D> portre,
        Action duraklatMenu, Func<float> harfHizi, HikayeSahne kaynak, Func<string, bool> olayGerceklesti,
        Func<string, bool> canli = null)
    {
        _sahneId = sahne.Id;
        _bolumPlani = BolumBirPlanlari.GetValueOrDefault(sahne.Id) ?? BolumIkiPlanlari.GetValueOrDefault(sahne.Id)
            ?? BolumUcPlanlari.GetValueOrDefault(sahne.Id)
            ?? BolumDortPlanlari.GetValueOrDefault(sahne.Id)
            ?? BolumBesPlanlari.GetValueOrDefault(sahne.Id)
            ?? BolumAltiPlanlari.GetValueOrDefault(sahne.Id);
        _portre = portre;
        _konusanAdi = konusanAdi;
        _harfHizi = harfHizi;
        _duraklatMenu = duraklatMenu;
        _erenRahatladi = sahne.Id == "ch01_s08_03" && olayGerceklesti("c018_b");
        if (BolumUcPlanlari.ContainsKey(sahne.Id)) BolumUcSozleriniKur(sahne, kaynak, olayGerceklesti);
        else if (BolumDortPlanlari.ContainsKey(sahne.Id)) BolumDortSozleriniKur(sahne, kaynak, olayGerceklesti);
        else if (BolumBesPlanlari.ContainsKey(sahne.Id)) BolumBesSozleriniKur(sahne, kaynak, olayGerceklesti);
        else if (BolumAltiPlanlari.ContainsKey(sahne.Id)) BolumAltiSozleriniKur(sahne, kaynak, olayGerceklesti, canli ?? (_ => true));
        else _sozler = SahneReplikleri(sahne);
        _altyaziMetinleri = _sozler.Select((satir, sira) => (_sahneId, sira) switch
        {
            ("ch01_s01", 0) => AltyaziyiBol(satir.Metin, "Üç kardeş,", "Savaş bitince"),
            ("ch01_s01", 4) => AltyaziyiBol(satir.Metin, "Bu, onların"),
            ("ch02_s02_07", 0) => satir.Metin.Split(" / ", StringSplitOptions.TrimEntries),
            ("ch02_s01", 3) => AltyaziyiBol(satir.Metin, "Ama Timur"),
            ("ch02_s02", 6) => AltyaziyiBol(satir.Metin, "Biri sana kızdığında"),
            _ => new[] { satir.Metin }
        }).ToArray();
    }

    private static string[] AltyaziyiBol(string metin, params string[] ayraclar)
    {
        var parcalar = new string[ayraclar.Length + 1];
        int bas = 0;
        for (int i = 0; i < ayraclar.Length; i++)
        {
            int son = metin.IndexOf(ayraclar[i], bas, StringComparison.Ordinal);
            if (son < 0) return new[] { metin };
            parcalar[i] = metin[bas..son].Trim();
            bas = son;
        }
        parcalar[^1] = metin[bas..].Trim();
        return parcalar;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        TextureRepeat = TextureRepeatEnum.Disabled;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        string[] ortak = { "avlu", "at" };
        string[] sahne = KurulusSahnesi ? new[] { "vadi", "cinar", "kaleler", "gecit", "koy" } :
            _bolumPlani?.Dekorlar ?? new[] { "oda" };
        foreach (string ad in ortak.Concat(sahne))
            _dokular[ad] = GD.Load<Texture2D>($"res://Assets/hikaye/acilis/{ad}.svg");
        OyunculuguKur();
        if (_bolumPlani != null && (_govdeDokusu == null || BolumBesAltiMimikleri.ContainsKey(_sahneId)))
            foreach (string id in _bolumPlani.Kisiler)
            {
                if (_dokular.ContainsKey(id)) continue;
                if (_govdeDokusu != null && _mimikler.ContainsKey(id) && id != "orhan") continue;
                _dokular[id] = BolumIkiPortreleri.TryGetValue(id, out string dosya)
                    ? GD.Load<Texture2D>($"res://Assets/karakterler/senaryo_{dosya}.svg") : _portre(id);
            }

        _konusan = new Label { Name = "Konusan", MouseFilter = MouseFilterEnum.Ignore };
        _konusan.AddThemeFontSizeOverride("font_size", 12);
        _konusan.AddThemeColorOverride("font_color", new Color("614a35"));
        _metin = new Label { Name = "Replik", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping, MouseFilter = MouseFilterEnum.Ignore };
        _metin.AddThemeFontSizeOverride("font_size", 17);
        _metin.AddThemeColorOverride("font_color", KoyuYazi);
        _metin.AddThemeConstantOverride("line_spacing", 3);
        AddChild(_konusan);
        AddChild(_metin);

        _menuDugmesi = Dugme("", _duraklatMenu, new Color("182129"), Krem);
        _menuDugmesi.Name = "SahneMenusu";
        _menuDugmesi.TooltipText = "Sahne menüsü";
        _menuDugmesi.CustomMinimumSize = new Vector2(44, 44);
        _menuDugmesi.Draw += () =>
        {
            Vector2 merkez = _menuDugmesi.Size / 2;
            for (int i = -1; i <= 1; i++)
                _menuDugmesi.DrawLine(merkez + new Vector2(-8, i * 5), merkez + new Vector2(8, i * 5), Krem, 1.8f, true);
        };
        _devamDugmesi = Dugme("Devam Et", Ilerle, new Color("eee7d9", .8f), KoyuYazi, kompakt: true);
        _devamDugmesi.Name = "ReplikDevam";
        Resized += Yerlesim;
        OrtamSesiniKur();
        Bastan();
    }

    private Button Dugme(string yazi, Action eylem, Color zemin, Color metin, bool kompakt = false)
    {
        var dugme = new Button { Text = yazi, CustomMinimumSize = new Vector2(0, kompakt ? 28 : 40) };
        dugme.AddThemeFontSizeOverride("font_size", kompakt ? 11 : 13);
        foreach (string durum in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            dugme.AddThemeColorOverride(durum, metin);
        var normal = new StyleBoxFlat { BgColor = zemin, BorderColor = new Color(metin, .35f),
            BorderWidthBottom = 1, ContentMarginLeft = kompakt ? 6 : 10, ContentMarginRight = kompakt ? 6 : 10 };
        var vurgu = (StyleBoxFlat)normal.Duplicate();
        vurgu.BgColor = zemin.Lerp(metin, .13f);
        dugme.AddThemeStyleboxOverride("normal", normal);
        dugme.AddThemeStyleboxOverride("hover", vurgu);
        dugme.AddThemeStyleboxOverride("pressed", vurgu);
        dugme.Pressed += eylem;
        AddChild(dugme);
        return dugme;
    }

    internal Rect2 FilmAlani() => new(Vector2.Zero, Size);

    private Rect2 CekimKadraj()
    {
        float oran = Mathf.Max(0, Mathf.Min(Size.X / Kadraj.X, Size.Y / Kadraj.Y));
        Vector2 boyut = Kadraj * oran;
        return new Rect2((Size - boyut) / 2, boyut);
    }

    private void Yerlesim()
    {
        var kenar = GuvenliAlan.Kenarlar(GetWindow());
        _menuDugmesi.Size = new Vector2(44, 44);
        _menuDugmesi.Position = new Vector2(Size.X - kenar.Z - 54, kenar.Y + 10);
        bool goster = _aktifReplik != null;
        _metin.Visible = _konusan.Visible = goster;
        _devamDugmesi.Visible = goster && _metin.VisibleCharacters < 0;
        if (goster)
        {
            const float bosluk = 7;
            float sol = kenar.X + 10;
            float sag = Size.X - kenar.Z - 10;
            _devamDugmesi.ResetSize();
            float metinGenisligi = Mathf.Max(1, sag - sol - _devamDugmesi.Size.X - bosluk);
            _metin.Size = new Vector2(metinGenisligi, _metin.Size.Y);
            _metin.Text = _aktifReplik;
            int satirSayisi = _metin.GetLineCount();
            float metinBoyu = Mathf.Max(0, satirSayisi - 1) * _metin.GetThemeConstant("line_spacing");
            for (int i = 0; i < satirSayisi; i++) metinBoyu += _metin.GetLineHeight(i);
            float konusanBoyu = _konusan.GetLineHeight();
            _metin.Size = new Vector2(metinGenisligi, metinBoyu);
            _konusan.Size = new Vector2(metinGenisligi, konusanBoyu);
            float icerikBoyu = Mathf.Max(konusanBoyu + metinBoyu + 1, _devamDugmesi.Size.Y);
            float toplam = icerikBoyu + bosluk * 2 + kenar.W;
            _altyaziAlani = new Rect2(0, Size.Y - toplam, Size.X, toplam);
            float ust = _altyaziAlani.Position.Y + bosluk;
            _konusan.Position = new Vector2(sol, ust);
            _metin.Position = new Vector2(sol, ust + konusanBoyu + 1);
            _devamDugmesi.Position = new Vector2(sag - _devamDugmesi.Size.X,
                Size.Y - kenar.W - bosluk - _devamDugmesi.Size.Y);
        }
        else _altyaziAlani = default;
        QueueRedraw();
    }

    public void Bastan()
    {
        Zaman = 0;
        OrtamZamani = 0;
        _siradakiSoz = 0;
        _atlamaZamani = float.NegativeInfinity;
        _aktifReplik = null;
        MimikleriGuncelle(0, bastan: true);
        Yerlesim();
        OrtamiSifirla();
        Duraklat(false);
    }

    public void Duraklat(bool deger)
    {
        Durakladi = deger;
        foreach (var ses in SesOynaticilari) ses.StreamPaused = deger;
    }

    public void Geri() => _duraklatMenu();

    public void Bitir()
    {
        if (_tamamlandi) return;
        _tamamlandi = true;
        SetProcess(false);
        OrtamiDurdur();
        Tamamlandi?.Invoke();
    }

    public override void _GuiInput(InputEvent olay)
    {
        if (olay is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) return;
        if (_kolProvasi != null) Duraklat(!Durakladi);
        else Ilerle();
        AcceptEvent();
    }

    public void Ilerle()
    {
        if (Durakladi || _tamamlandi) return;
        if (_aktifReplik == null)
        {
            var zamanlar = ZamanlananSozler;
            while (_siradakiSoz < zamanlar.Length && zamanlar[_siradakiSoz].Satir >= _sozler.Length)
                _siradakiSoz++;
            if (_siradakiSoz == zamanlar.Length)
            {
                Bitir();
                return;
            }

            var sonraki = zamanlar[_siradakiSoz];
            Zaman = sonraki.Bas;
            _atlamaZamani = Zaman;
            RepligiAc(sonraki);
            return;
        }
        if (_metin.VisibleCharacters >= 0)
        {
            _metin.VisibleCharacters = -1;
            _yaziSesi.Stop();
            _devamDugmesi.Show();
            return;
        }
        _aktifReplik = null;
        _siradakiSoz++;
        Yerlesim();
    }

    public override void _Process(double delta)
    {
        if (Durakladi || _tamamlandi) return;
        OrtamZamani += (float)delta;
        var zamanlar = ZamanlananSozler;
        float onceki = Zaman;
        float sonraki = Zaman + (float)delta;
        bool repligiActi = false;
        if (_siradakiSoz < zamanlar.Length)
        {
            var replik = zamanlar[_siradakiSoz];
            Zaman = Mathf.Min(sonraki, _aktifReplik == null ? replik.Bas : replik.Son);
            if (_aktifReplik == null && Zaman >= replik.Bas)
            {
                if (replik.Satir < _sozler.Length)
                {
                    RepligiAc(replik);
                    repligiActi = true;
                }
                else _siradakiSoz++;
            }
        }
        else Zaman = sonraki;
        if (_zamanaBagliMimikler) MimikleriGuncelle(0);
        ZamanIlerledi?.Invoke(Zaman);
        SesliIsaretler(onceki);
        OrtamiGuncelle((float)delta);
        if (!repligiActi) YaziyiAkit((float)delta);
        QueueRedraw();
        if (Zaman >= Sure) Bitir();
    }

    private void RepligiAc(Replik replik)
    {
        MimikleriGuncelle(replik.Satir);
        var satir = _sozler[replik.Satir];
        var parcalar = _altyaziMetinleri[replik.Satir];
        _aktifReplik = parcalar[Mathf.Min(replik.Parca, parcalar.Length - 1)];
        if (replik.Parca == 0) SozAcildi?.Invoke(satir.Metin);
        _konusan.Text = satir.KonusanBasligi ?? _konusanAdi(satir.KonusanId);
        _metin.VisibleCharacters = 0;
        _harfKonumu = 0;
        _sonSesliHarf = -3;
        Yerlesim();
    }

    private void YaziyiAkit(float delta)
    {
        if (_aktifReplik == null || _metin.VisibleCharacters < 0) return;
        _harfKonumu += delta * _harfHizi();
        int onceki = _metin.VisibleCharacters;
        int harf = Mathf.Min((int)_harfKonumu, _aktifReplik.Length);
        if (harf == onceki) return;
        _metin.VisibleCharacters = harf == _aktifReplik.Length ? -1 : harf;
        if (_metin.VisibleCharacters < 0) _devamDugmesi.Show();
        for (int i = Mathf.Max(onceki, _sonSesliHarf + 3); i < harf; i++)
        {
            if (!char.IsLetterOrDigit(_aktifReplik[i])) continue;
            _yaziSesi.PitchScale = 1 + (i % 5 - 2) * .035f;
            _yaziSesi.Play();
            _sonSesliHarf = i;
            break;
        }
    }

    public override void _Draw()
    {
        _dekorSecildi = false;
        Rect2 kadraj = CekimKadraj();
        float oran = kadraj.Size.X / Kadraj.X;
        if (oran <= 0) return;
        DrawRect(FilmAlani(), Karanlik);
        if (_kolProvasi is { } prova) KolProvasiniCiz(kadraj.Position, oran, prova);
        else if (KurulusSahnesi) Kurulus(kadraj.Position, oran);
        else if (BosEyerSahnesi) BosEyer(kadraj.Position, oran);
        else if (BolumIkiPlanlari.ContainsKey(_sahneId)) BolumIkisiniCiz(kadraj.Position, oran);
        else if (BolumUcPlanlari.ContainsKey(_sahneId)) BolumUcunuCiz(kadraj.Position, oran);
        else if (BolumDortPlanlari.ContainsKey(_sahneId)) BolumDordunuCiz(kadraj.Position, oran);
        else if (BolumBesPlanlari.ContainsKey(_sahneId)) BolumBesiniCiz(kadraj.Position, oran);
        else if (BolumAltiPlanlari.ContainsKey(_sahneId)) BolumAltisiniCiz(kadraj.Position, oran);
        else BolumBirSahnesiniCiz(kadraj.Position, oran);
        DrawSetTransform(Vector2.Zero);
        DrawRect(FilmAlani(), new Color(Karanlik, GecisKararmasi(Zaman)));
        float ustGolge = 5 * oran, altGolge = 9 * oran;
        for (int i = 0; i < 22; i++)
        {
            DrawRect(new Rect2(0, i * ustGolge, Size.X, ustGolge), new Color(Karanlik, .19f * (1 - i / 22f)));
            DrawRect(new Rect2(0, Size.Y - (i + 1) * altGolge, Size.X, altGolge),
                new Color(Karanlik, .48f * (1 - i / 22f)));
        }
        if (_aktifReplik != null) DrawRect(_altyaziAlani, AltyaziZemini);
    }

    internal float GecisKararmasi(float an)
    {
        if (an >= _atlamaZamani && an < _atlamaZamani + GecisYarisi) return 0;
        float kararma = Mathf.Max(1 - Yumusat(an / 1.5f), Yumusat((an - (Sure - 1.2f)) / 1.2f));
        if (BosEyerSahnesi) return Mathf.Max(kararma, KesimKararmasi(an, OdaAvluKesimi));
        foreach (float kesim in _bolumPlani?.Kesimler ?? KurulusKesimleri)
            kararma = Mathf.Max(kararma, KesimKararmasi(an, kesim));
        return kararma;
    }

    private static float KesimKararmasi(float an, float kesim) =>
        Yumusat(1 - Mathf.Abs(an - kesim) / GecisYarisi);

    private static float Yumusat(float oran)
    {
        oran = Mathf.Clamp(oran, 0, 1);
        return oran * oran * (3 - 2 * oran);
    }

    private float Akis(float bas, float son) => Yumusat((Zaman - bas) / (son - bas));

    private void Kamera(Vector2 kok, float oran, Vector2 odak, float yakinlik)
    {
        float olcek = oran * yakinlik;
        _sahneKamerasi = new Transform2D(Vector2.Right * olcek, Vector2.Down * olcek,
            kok + (Kadraj / 2 - odak * yakinlik) * oran);
        DrawSetTransformMatrix(_sahneKamerasi);
    }

    private void Doku(string ad, float x, float y, float w, float h, Color? ton = null)
        => DrawTextureRect(_dokular[ad], new Rect2(x, y, w, h), false, ton ?? Colors.White);

    private Rect2 GorunenDekorAlani() => _sahneKamerasi.AffineInverse() * FilmAlani();

    /// <summary>
    /// Bölüm III, IV ve VI'nın köy çekimlerinde oyuncular 480–510 hizasında durur; köy dekorunun meydanı ise
    /// 500'de başlar, yalağın önü 560 dolayındadır. Dekor yukarı alınır ki oyuncular meydanda, çeşmenin ve
    /// örsün hizasında dursun (Bölüm I'de sucu 561'de, yalağın önündedir).
    /// </summary>
    private void KoyMeydani() => Dekor("koy", new Vector2(0, -64));

    private void Dekor(string id, Vector2 konum = default)
    {
        // Doku örneklemesi, çizimin dışını aynı kenar renkleriyle sürdürür. Sahnedeki nesnelerin ölçeği sabit kalır.
        DekoruKaydet(id);
        _isikDekoru = id;
        var doku = _dokular[id];
        var gorunen = GorunenDekorAlani();
        var dokuOlcegi = doku.GetSize() / Kadraj;
        DrawTextureRectRegion(doku, gorunen, new Rect2((gorunen.Position - konum) * dokuOlcegi, gorunen.Size * dokuOlcegi),
            clipUV: false);
    }

    private void Kurulus(Vector2 kok, float oran)
    {
        if (Zaman < KurulusKesimleri[0])
        {
            float yuksel = Akis(1.7f, 6.4f);
            Vector2 odak = new Vector2(269, 548).Lerp(new Vector2(240, 362), yuksel);
            float zoom = Mathf.Lerp(3.24f, 1.04f, yuksel);
            Kamera(kok, oran, odak + new Vector2(Mathf.Sin(OrtamZamani * .19f) * 3 * yuksel, 0), zoom);
            Dekor("vadi");
            float ruzgar = Mathf.Sin(OrtamZamani * .67f);
            Dekor("cinar", new Vector2(-10 + ruzgar * 3, -4));
            Kuslar();
            float adim = Akis(14, 17) * 2;
            float kilicY = 537 - (1 - Akis(.9f, 1.9f)) * 42;
            var kavrama = new Vector2(264, kilicY - 108);
            string[] kardesler = ["kardes_bir", "kardes_iki", "kardes_uc"];
            SahneOyuncusu[] ucKardes = new SahneOyuncusu[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 192 + i * 61;
                float y = 534 + (i == 1 ? -15 : 2) - adim;
                var el = kavrama + new Vector2((i - 1) * 3, (i - 1) * 9);
                var tut = new KolIstegi(el, Yon: i == 2 ? Vector2.Left : Vector2.Right, Kavrama: .92f);
                ucKardes[i] = OyuncuPozu(kardesler[i], x, y, 180, Kumas[i], i == 2 ? tut : null, i < 2 ? tut : null);
            }
            OyuncuyuCiz(ucKardes[1], sagOnde: true);
            OyuncuyuCiz(ucKardes[0], sagOnde: true);
            OyuncuyuCiz(ucKardes[2], solOnde: true);
            Kilic(new Vector2(272, kilicY));
            for (int i = 0; i < ucKardes.Length; i++)
            {
                var poz = ucKardes[i];
                EliCiz(poz.Govde, i == 2 ? poz.Sol : poz.Sag);
            }
            Otlar();
            Yapraklar();
            return;
        }
        if (Zaman < KurulusKesimleri[1])
        {
            Vector2 odak = new(240, 542);
            Kamera(kok, oran, odak, 2.03f);
            Dekor("vadi");
            // Eski ceviz masa; kılıç üçe ayrılır, her parça bir kardeşin renginde kumaşa sarılır.
            EsyaAlanda("masa_ustu", new Rect2(100, 375, 280, 346), new Color("e6dccd"));
            float ayril = Akis(28.55f, 29.65f);
            float ser = Akis(29.3f, 30.0f);
            float sar = Akis(30.0f, 31.7f);
            var sargi = EsyaDokusu("sargi_kumas");
            var boyut = sargi.GetSize();
            for (int i = 0; i < 3; i++)
            {
                float x = 240 + (i - 1) * 60 * ayril;
                float y = 595 - i * 48 * (1 - ayril);
                DrawSetTransform(kok + (Kadraj / 2 + (new Vector2(x, y) - odak) * 2.03f) * oran,
                    (i - 1) * (.07f + .24f * ayril), Vector2.One * (oran * 2.03f));
                // Parçanın altına kardeşin renginde bir bez serilir. Bez kenarlarından katlanıp parçanın ağzını sarar;
                // kabza ile kırık uçlar dışarıda kalır, iki yerinden iple bağlanır.
                float serEni = Mathf.Lerp(44, 18, sar);
                if (ser > 0) DrawTextureRect(sargi, new Rect2(-serEni / 2, -54, serEni, 52), false, new Color(Kumas[i], ser));
                DrawTextureRect(EsyaDokusu(i == 2 ? "kilic_kabza" : i == 1 ? "kilic_orta" : "kilic_uc"),
                    new Rect2(-18, -52, 36, 48), false, new Color("f2ece2"));
                if (sar > 0)
                {
                    var bant = i == 2 ? new Rect2(-9, -33, 18, 25) : new Rect2(-9, -45, 18, 34);
                    DrawTextureRectRegion(sargi, bant, new Rect2(boyut.X * .3f, 0, boyut.X * .4f, boyut.Y),
                        new Color(Kumas[i].Darkened(.08f), sar));
                    var ip = new Color("3e3024", sar);
                    foreach (float oran2 in new[] { .2f, .78f })
                    {
                        float iy = bant.Position.Y + bant.Size.Y * oran2;
                        DrawLine(new Vector2(-10, iy), new Vector2(10, iy - 1), ip, 1.8f, true);
                    }
                    if (sar > .9f) DrawLine(new Vector2(10, bant.Position.Y + bant.Size.Y * .78f - 1),
                        new Vector2(14, bant.End.Y + 3), ip, 1.2f, true);
                }
            }
            return;
        }
        if (Zaman < KurulusKesimleri[2])
        {
            Kamera(kok, oran, new Vector2(195, 418), 2.1f);
            Dekor("vadi");
            Dekor("cinar");
            for (int i = 0; i < 3; i++)
            {
                float kesik = Akis(32.2f + i * .58f, 32.7f + i * .58f);
                Vector2 uc = new(180 + i * 10, 391);
                DrawLine(uc, uc + new Vector2(-3, 40 * kesik), new Color("ce9a6a"), 2.2f, true);
                DrawLine(uc + new Vector2(4, 1), uc + new Vector2(4, 39 * kesik), new Color("342720"), 1 + 5 * Akis(34, 35.5f), true);
                if (kesik is > 0 and < 1)
                {
                    var temas = uc + new Vector2(-3, 40 * kesik);
                    DrawLine(temas + new Vector2(-47, 19), temas + new Vector2(-30, 8), new Color("775443"), 12, true);
                    DrawLine(temas + new Vector2(-30, 8), temas + new Vector2(-9, 4), new Color("9c714f"), 9, true);
                    DrawCircle(temas + new Vector2(-6, 3), 4.4f, new Color("dba481"), true, -1, true);
                }
            }
            Yapraklar();
            return;
        }
        if (Zaman < KurulusKesimleri[3])
        {
            Kamera(kok, oran, new Vector2(240, 360), 1);
            Dekor("kaleler");
            Sancak(54, 340, Kumas[1]);
            Sancak(268, 399, Kumas[0]);
            Sancak(435, 361, Kumas[2]);
            return;
        }
        if (Zaman < KurulusKesimleri[4])
        {
            Kamera(kok, oran, new Vector2(240, 360), 1);
            Dekor("gecit");
            for (int i = 0; i < 5; i++)
            {
                float x = 57 + 34 * i + 104 * Akis(40.1f, 45);
                float y = 624 - .42f * x + Mathf.Sin(OrtamZamani * 7 + i) * 1.6f;
                Doku("at", x, y, 55, 42, new Color("9d7363"));
                Esya("kervan_yuku", new Vector2(x + 23, y + 19), 19, Kumas[i % 3].Lightened(.12f));
            }
            return;
        }
        if (Zaman < KurulusKesimleri[5])
        {
            Kamera(kok, oran, new Vector2(240, 385), 1.08f);
            Dekor("koy");
            float su = Akis(44.5f, 46);
            var kova = new Vector2(128, 529 - 31 * su);
            var sucu = Oyuncu("kardes_bir", 151, 561, 118, new(kova - new Vector2(2, 7), Yon: Vector2.Down),
                ton: new Color("8d8e7b"));
            float koruk = Mathf.Sin(OrtamZamani * 6) * 5;
            var demirci = Oyuncu("kardes_iki", 290, 572, 118, sag: new(new Vector2(318, 521 + koruk), Yon: Vector2.Down),
                ton: new Color("a98568"));
            // Sucu yalaktan kovayı ipiyle çeker; demirci çekiciyle örse vurur.
            DrawLine(sucu.Sol.Avuc, kova + new Vector2(0, -2), new Color("6b5a44"), 1.4f, true);
            Esya("kova", kova + new Vector2(0, 14), 16, new Color("c9bfb2"));
            var cekicBasi = new Vector2(327, 528 + koruk * .4f);
            var sap = cekicBasi - demirci.Sag.Avuc;
            float cekicBoyu = 24;
            EsyaAlanda("cekic", new Rect2(demirci.Sag.Avuc + sap * .5f - new Vector2(7, cekicBoyu / 2), new Vector2(14, cekicBoyu)),
                new Color("d8cbbb"), Mathf.Atan2(sap.Y, sap.X) + Mathf.Pi / 2);
            for (int i = 0; i < 21; i++)
            {
                float faz = Mathf.PosMod(OrtamZamani * 1.66f + i * .087f, 1);
                var p = new Vector2(362 + (i % 8 - 4) * 7 * faz, 535 - faz * (28 + i % 17));
                DrawCircle(p, 1.1f, new Color("f5ac66", 1 - faz));
            }
            DrawRect(GorunenDekorAlani(), new Color(Karanlik, Akis(45.8f, 47.7f) * .86f));
            return;
        }
        Kamera(kok, oran, new Vector2(240, 360), 1);
        Dekor("avlu");
        AvluAti(144, 455, 1);
        Yagmur();
    }

    private void BosEyer(Vector2 kok, float oran)
    {
        if (Zaman < OdaAvluKesimi)
        {
            float pencere = Akis(4, 7.4f);
            Kamera(kok, oran, new Vector2(240, 360).Lerp(new Vector2(316, 319), pencere), 1 + .63f * pencere);
            Dekor("oda");
            float uyan = Akis(2.15f, 4.25f);
            float arasX = 204 + 137 * pencere;
            // Aras masanın ardında oturur, kalkıp pencereye yürür; masa önde çizildiği için ayakları masanın gerisinde kalır.
            float arasY = 536 - 56 * uyan;
            var isleme = Oyuncu("selcen_genc", 299, 477, 137, sol: new(new Vector2(269, 443), .9f, Vector2.Left),
                sag: new(new Vector2(315, 444), .82f, Vector2.Left), ton: new Color("ba9a82"));
            var kasnak = isleme.Sol.Avuc.Lerp(isleme.Sag.Avuc, .5f);
            EsyaAlanda("kasnak", new Rect2(kasnak - new Vector2(19, 12), new Vector2(38, 32)), new Color("e4d6c4"), -.12f);
            EliCiz(isleme.Govde, isleme.Sol);
            EliCiz(isleme.Govde, isleme.Sag);
            Oyuncu("aras_genc", arasX, arasY, 172, sag: SelamJesti(arasX, arasY, 172, Jest(2.1f, 2.6f, 3.6f, 4.7f), 1),
                ton: new Color("c2a688"));
            EsyaAlanda("oda_masasi", new Rect2(90, 480, 346, 176), new Color("e8dccb"));
            Esya("mum", new Vector2(174, 503), 12, new Color("e8dccb"));
            DrawCircle(new Vector2(174, 476), 5 + Mathf.Sin(OrtamZamani * 13) * .9f, new Color("ffc176"));
            DrawCircle(new Vector2(174, 476), 2, new Color("fff0b1"));
            if (Zaman is > 2 and < 3.35f)
            {
                float vurgu = Mathf.Max(0, Mathf.Sin((Zaman - 2) * 15)) * .35f;
                DrawLine(new Vector2(143, 255), new Vector2(143, 438), new Color(Krem, vurgu), 2);
            }
            Yagmur(new Rect2(290, 255, 144, 160));
            return;
        }

        float yaklas = Akis(11, 14.5f);
        float sik = Akis(27, 30) * (1 - Akis(39, 45));
        var odak = new Vector2(240 + sik * 4, 385 + 73 * sik);
        Kamera(kok, oran, odak, 1.08f + .4f * sik);
        Dekor("avlu");
        AvluAti(154, 404, 1 + .02f * Mathf.Sin(OrtamZamani * 2.5f));
        float arasYer = Mathf.Lerp(110, 196, Akis(8, 11)) + yaklas * 7 - 24 * Akis(41, 44);
        float toganYer = Mathf.Lerp(358, 302, Akis(12.4f, 15.4f)) + 26 * Akis(41, 44);
        if (Zaman > 27)
        {
            float selcenYer = 435 - 47 * Akis(28, 30);
            Oyuncu("selcen_genc", selcenYer, 530, 136,
                sol: new(new Vector2(toganYer + 39, 538), Jest(28.4f, 30.8f, 32, 35), Vector2.Left),
                ton: new Color("aaa5a7", Akis(27, 28.1f)));
        }
        Vector2 temas = new(255, 537);
        float dizginTemasi = Jest(13f, 15.1f, 16f, 17.3f);
        float yuzukSun = Jest(26.8f, 30f, 40.9f, 42.2f);
        float yuzukAl = Jest(38.7f, 40.45f, 41f, 43.5f);
        var togan = Oyuncu("togan_genc", toganYer, 594, 170,
            sol: new(temas + new Vector2(2, -3 * yuzukSun), Mathf.Max(dizginTemasi, yuzukSun), Vector2.Left),
            sag: SelamJesti(toganYer, 594, 170, .57f, 1), ton: new Color("a2a9b0"), sagSargi: true);
        var aras = Oyuncu("aras_genc", arasYer, 606, 172,
            sag: new(temas - new Vector2(3, 0), Mathf.Max(dizginTemasi, yuzukAl), Vector2.Right),
            ton: new Color("bdb0a1"));
        if (Zaman < 17.3f)
        {
            Vector2 dizgin = Zaman < 16 ? togan.Sol.Avuc : aras.Sag.Avuc.Lerp(new Vector2(210, 481), Akis(16, 17.3f));
            DrawPolyline([new(190, 456), new(215, 501), dizgin], new Color("bc9577"), 2, true);
            EliCiz(togan.Govde, togan.Sol);
            if (dizginTemasi > .15f) EliCiz(aras.Govde, aras.Sag);
        }
        if (Zaman > 41)
        {
            float yaklasma = Akis(41, 44.5f);
            float saril = Jest(42.2f, 44.4f, 45.2f, 47f);
            Oyuncu("narin", Mathf.Lerp(413, 252, yaklasma), Mathf.Lerp(613, 623, yaklasma), 161,
                sol: new(OmuzKonumu(aras.Govde, 1) + new Vector2(5, 6), saril, Vector2.Left),
                sag: new(togan.Sag.Dirsek + new Vector2(-16, 4), saril * .42f, Vector2.Right),
                ton: new Color("b3a7a3", Akis(41, 42)));
        }
        if (Zaman >= 27.2f)
        {
            Vector2 yuzuk = AvuctanAvuca(togan.Sol, aras.Sag, 40.55f) + new Vector2(0, -3);
            EsyaAlanda("yuzuk", new Rect2(yuzuk - new Vector2(6, 6), new Vector2(12, 10)), EsyaTonu);
            if (Zaman > 44) DrawArc(yuzuk, 7 + Mathf.PosMod(OrtamZamani * 8, 4), 0, Mathf.Tau, 16,
                new Color("a4c2d1", .45f), 1, true);
        }
        Yagmur();
    }

    private void Cokgen(Color renk, params Vector2[] noktalar) => DrawColoredPolygon(noktalar, renk);

    /// <summary>Kurucu kılıç, bütün hâliyle: ucu <paramref name="uc"/>'ta, kabzası hafif sola yatık.</summary>
    private void Kilic(Vector2 uc) => Esya("kurucu_kilic", uc + new Vector2(0, 1), 36, EsyaTonu, -.067f, uc);

    /// <summary>
    /// Direği (x, y)'de yere dikili sancak. Bez, devletin rengine boyanan çizimdir; dilimler hâlinde çizilir ve
    /// rüzgârda serbest ucu daha çok dalgalanır, kıvrımların gölgeli yüzü koyulaşır.
    /// </summary>
    private void Sancak(float x, float y, Color renk, float olcek = 1, float direk = 1, float ruzgar = 1)
    {
        Esya("sancak_direk", new Vector2(x, y), 6 * olcek, EsyaTonu, yukseklikOrani: direk);
        var bez = EsyaDokusu("sancak_bez");
        const int dilim = 10;
        float en = 40 * olcek, boy = 21 * olcek;
        var ust = new Vector2(x + olcek, y - (70 * direk - 8) * olcek);
        var taban = EsyaTonu * renk.Lightened(.1f);
        float Faz(float u) => OrtamZamani * (3 + ruzgar) + x * .04f - u * 3.2f;
        Vector2 Nokta(float u, float v) => ust + new Vector2(u * en * (1 - .05f * u),
            v * boy + Mathf.Sin(Faz(u)) * 3.4f * olcek * ruzgar * u);
        Color Ton(float u)
        {
            float isik = Mathf.Cos(Faz(u)) * .13f * u;
            return isik >= 0 ? taban.Lightened(isik) : taban.Darkened(-isik);
        }
        for (int i = 0; i < dilim; i++)
        {
            float u0 = i / (float)dilim, u1 = (i + 1) / (float)dilim;
            Color c0 = Ton(u0), c1 = Ton(u1);
            DrawPolygon([Nokta(u0, 0), Nokta(u1, 0), Nokta(u1, 1), Nokta(u0, 1)], [c0, c1, c1, c0],
                [new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1)], bez);
        }
    }

    private void AvluAti(float x, float y, float boy)
    {
        if (Isik != null) ZeminGolgesi(new Vector2(x + 104 * boy, y + 150 * boy), 150 * boy, 20 * boy);
        else DrawArc(new Vector2(x + 106, y + 151), 60, .04f, 2.95f, 24, new Color("60707a", .5f), 2, true);
        Doku("at", x, y + Mathf.Sin(OrtamZamani * 3) * 1.1f, 205 * boy, 155 * boy);
        float sallan = Mathf.Sin(OrtamZamani * 4.5f) * 2;
        DrawArc(new Vector2(x + 96 + sallan, y + 96), 5, 0, Mathf.Tau, 12, new Color("dbb384"), 1, true);
    }

    private void Kuslar()
    {
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector2(Mathf.PosMod(287 + OrtamZamani * (11 + i) + i * 23, 510), 286 + i * 8 - 9 * Mathf.Sin(i + OrtamZamani * .42f));
            float kanat = Mathf.Sin(OrtamZamani * 8 + i) * 2;
            DrawPolyline(new[] { p + new Vector2(-5, kanat), p, p + new Vector2(5, kanat - 1) }, new Color("625649"), 1, true);
        }
    }

    private void Otlar()
    {
        for (int i = 0; i < 64; i++)
        {
            float x = (i * 71) % 484;
            float y = 550 + (i * 43) % 168;
            float boy = 6 + i % 17;
            float egim = Mathf.Sin(OrtamZamani * 2.4f + i) * 4 + 4;
            DrawLine(new Vector2(x, y), new Vector2(x + egim, y - boy), i % 5 == 0 ? new Color("8f7e50") : new Color("49543a"), 1, true);
        }
    }

    private void Yapraklar()
    {
        for (int i = 0; i < 31; i++)
        {
            float x = Mathf.PosMod(i * 67 + OrtamZamani * (11 + i % 7), 500);
            float y = 157 + Mathf.PosMod(i * 31 + OrtamZamani * (8 + i % 6), 354);
            float egim = Mathf.Sin(OrtamZamani * 4 + i) * 3;
            DrawLine(new Vector2(x, y), new Vector2(x + 3, y + egim), new Color("b39555", .63f), 1.6f, true);
        }
    }

    private void Yagmur(Rect2? bolge = null)
    {
        Rect2 alan = bolge ?? new Rect2(0, 0, 480, 720);
        int adet = bolge.HasValue ? 26 : 105;
        for (int i = 0; i < adet; i++)
        {
            float x = alan.Position.X + Mathf.PosMod(i * 109 - OrtamZamani * (23 + i % 13), alan.Size.X);
            float y = alan.Position.Y + Mathf.PosMod(i * 73 + OrtamZamani * (210 + i % 8 * 18), alan.Size.Y);
            var p = new Vector2(x, y);
            DrawLine(p, p + new Vector2(-4, 10 + i % 14), new Color("a4bdc9", .18f + i % 4 * .045f), 1, true);
        }
        if (bolge.HasValue) return;
        for (int i = 0; i < 16; i++)
        {
            float faz = Mathf.PosMod(OrtamZamani * 2.2f + i * .37f, 1);
            Vector2 p = new(i * 107 % 477, 544 + i * 57 % 171);
            DrawLine(p - new Vector2(8 * faz, 0), p + new Vector2(8 * faz, 0),
                new Color("acc6d2", .38f * (1 - faz)), 1, true);
        }
    }

    private void SesliIsaretler(float onceki)
    {
        void Ses(float an, string ad)
        {
            if (onceki <= an && Zaman > an) IsaretCal(ad);
        }

        if (KurulusSahnesi)
        {
            Ses(.22f, "nefes"); Ses(.64f, "nefes"); Ses(1.08f, "nefes");
            Ses(1.72f, "nal"); Ses(2.06f, "nal"); Ses(2.34f, "nal");
            Ses(1.86f, "metal"); Ses(28.62f, "metal");
            Ses(49.2f, "kisneme");
        }
        else if (BosEyerSahnesi)
        {
            Ses(2f, "vurus"); Ses(2.32f, "vurus"); Ses(2.68f, "vurus");
            Ses(3.34f, "nal"); Ses(3.78f, "nal");
            Ses(8.2f, "nal"); Ses(8.65f, "nal"); Ses(27.9f, "metal");
        }
        else
        {
            if (_sahneId == "ch05_s07" && !_besOlayi("elif_guvende"))
            {
                Ses(2f, "kapi");
                Ses(10.9f, "ayak");
                Ses(11.3f, "ayak");
                Ses(11.75f, "ayak");
                if (_besOlayi("elif_olum"))
                {
                    Ses(14.5f, "metal");
                    Ses(15.2f, "kagit");
                    Ses(18.6f, "ayak");
                    Ses(38.9f, "kagit");
                }
            }
            foreach (var (an, ad) in _bolumPlani.Sesler) Ses(an, ad);
        }
        foreach (var (an, ad) in SahneIsaretleri(_sahneId)) Ses(an, ad);
    }
}
