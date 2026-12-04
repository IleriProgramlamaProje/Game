using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Krallik.Hikaye;
using static Krallik.Hikaye.HikayeAcilisSinematigi.YuzIfadesi;

public partial class HikayeMimikProvasi : Control
{
    private const string Sofra = "ch01_s05";
    private const string Yas = "ch01_s03";
    private static readonly Dictionary<string, HikayeAcilisSinematigi.MimikPlani> SofraMimikleri = new()
    {
        ["aras"] = new(1, Endiseli, Saskin, HafifGulumseme, Sakin, Sakin, Sefkatli, Kararli, HafifGulumseme),
        ["selcen"] = new(-1, Sakin, HafifGulumseme, HafifGulumseme, Sakin, Endiseli, Sefkatli, Endiseli, HafifGulumseme)
    };
    private static readonly Dictionary<string, HikayeAcilisSinematigi.MimikPlani> YasMimikleri = new()
    {
        ["aras"] = new(-1, Endiseli, Saskin, Kederli, Endiseli, Kederli, Kederli, Endiseli, Kararli),
        ["narin"] = new(1, Kederli, Kederli, Kederli, Sefkatli, Sefkatli, Kararli, Kederli, Kederli),
        ["togan"] = new(-1, Endiseli, Endiseli, Endiseli, Endiseli, Endiseli, Endiseli, Kararli, Endiseli)
    };

    private HikayePaketi _paket;
    private HikayeAcilisSinematigi _sinematik;
    private HBoxContainer _sahneler;
    private Button _sofra, _yas, _yeniden;
    private Label _durum;
    private string _etkinSahne;

    public override void _Ready()
    {
        _paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini);
        _sahneler = new HBoxContainer { Position = new Vector2(10, 10) };
        _sofra = Dugme(_sahneler, "Sofra", () => Ac(Sofra));
        _yas = Dugme(_sahneler, "Yas Odası", () => Ac(Yas));
        _durum = new Label { Text = "Duraklatıldı", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _durum.AddThemeColorOverride("font_color", new Color("f3e4c4"));
        _durum.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _durum.OffsetTop = 58;
        _durum.Hide();
        _yeniden = Dugme(this, "Baştan Oynat", () => Ac(_etkinSahne));
        _yeniden.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        _yeniden.OffsetLeft = -64;
        _yeniden.OffsetRight = 64;
        _yeniden.OffsetTop = -64;
        _yeniden.OffsetBottom = -20;
        _yeniden.Hide();
        AddChild(_sahneler);
        AddChild(_durum);
        Ac(Sofra);

        if (OS.GetCmdlineUserArgs().Contains("--dogrula"))
            Callable.From(Dogrula).CallDeferred();
    }

    private static Button Dugme(Control ebeveyn, string metin, Action eylem)
    {
        var dugme = new Button { Text = metin, CustomMinimumSize = new Vector2(0, 44) };
        dugme.Pressed += eylem;
        ebeveyn.AddChild(dugme);
        return dugme;
    }

    private void Ac(string id)
    {
        SinematigiKaldir();
        var sahne = _paket.Sahneler[id];
        _etkinSahne = id;
        _sofra.Disabled = id == Sofra;
        _yas.Disabled = id == Yas;
        _yeniden.Hide();
        _durum.Hide();
        _sinematik = new HikayeAcilisSinematigi();
        _sinematik.Kur(sahne, kimlik => _paket.Karakterler[kimlik].Baslik,
            kimlik => GD.Load<Texture2D>(_paket.Varliklar[_paket.Karakterler[kimlik].Portre]),
            Duraklat, () => 34f, sahne, _ => false);
        _sinematik.MimikleriKur(id == Sofra ? SofraMimikleri : YasMimikleri, yakinPlan: true);
        _sinematik.Tamamlandi += _yeniden.Show;
        AddChild(_sinematik);
        MoveChild(_sinematik, 0);
        _sinematik.Ilerle();
    }

    private void SinematigiKaldir()
    {
        if (_sinematik == null) return;
        _sinematik.Tamamlandi -= _yeniden.Show;
        _sinematik.Bitir();
        RemoveChild(_sinematik);
        _sinematik.QueueFree();
        _sinematik = null;
    }

    private void Duraklat()
    {
        _sinematik.Duraklat(!_sinematik.Durakladi);
        _durum.Visible = _sinematik.Durakladi;
    }

    private static void Kosul(bool durum, string hata)
    {
        if (!durum) throw new InvalidOperationException(hata);
    }

    private void SonrakiRepligiAc()
    {
        var replik = _sinematik.GetNode<Label>("Replik");
        if (replik.IsVisibleInTree())
        {
            if (replik.VisibleCharacters >= 0) _sinematik.Ilerle();
            _sinematik.Ilerle();
        }
        _sinematik.Ilerle();
    }

    private async void Dogrula()
    {
        try
        {
            _sinematik.SetProcess(false);
            bool acik = false, yuvarlak = false, dis = false, kapali = false;
            for (int i = 0; i < 90; i++)
            {
                _sinematik._Process(1d / 60);
                var agiz = _sinematik.DudakPozu("selcen");
                if (!acik && agiz.Aciklik >= 3.8f && agiz.YariEn > 4)
                {
                    acik = true;
                    await Goruntu("01-sofra-acik-agiz");
                }
                if (!yuvarlak && agiz.Aciklik >= 2.35f && agiz.YariEn < 3)
                {
                    yuvarlak = true;
                    await Goruntu("02-sofra-yuvarlak-agiz");
                }
                dis |= agiz.Dis > .5f;
                kapali |= agiz.Aciklik < .1f && i > 7;
                Kosul(_sinematik.DudakPozu("aras").Aciklik == 0, "Dinleyen Aras'ın ağzı kapalı kalmalı.");
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Kosul(acik && yuvarlak && dis && kapali, "Selcen açık, yuvarlak, dişli ve kapalı ağız pozlarına geçmeli.");

            Duraklat();
            float once = _sinematik.OrtamZamani;
            var eski = _sinematik.DudakPozu("selcen");
            _sinematik._Process(.12);
            Kosul(_sinematik.OrtamZamani == once && _sinematik.DudakPozu("selcen") == eski,
                "Duraklatma dudak hareketini de durdurmalı.");
            Duraklat();

            _sinematik.Ilerle();
            Kosul(_sinematik.DudakPozu("selcen").Aciklik == 0, "Tek dokunuş tüm yazıyı açınca ağız kapanmalı.");
            var endise = _sinematik.MimikPozu("aras");
            SonrakiRepligiAc();
            _sinematik._Process(.12);
            var gecis = _sinematik.MimikPozu("aras");
            _sinematik._Process(.19);
            var saskin = _sinematik.MimikPozu("aras");
            Kosul(endise.KasYuksekligi < gecis.KasYuksekligi && gecis.KasYuksekligi < saskin.KasYuksekligi &&
                Mathf.IsEqualApprox(saskin.KasYuksekligi, HikayeAcilisSinematigi.YuzPozu.Olustur(Saskin).KasYuksekligi),
                "Aras endişeden şaşkınlığa yumuşak geçmeli.");

            bool arasAgziniActi = false;
            for (int i = 0; i < 80 && !arasAgziniActi; i++)
            {
                _sinematik._Process(1d / 60);
                var agiz = _sinematik.DudakPozu("aras");
                Kosul(agiz.YariEn <= 2.8f && agiz.Aciklik <= 2.05f, "Aras'ın konuşma pozu portreye sığmalı.");
                arasAgziniActi = agiz.Aciklik >= 1.8f && agiz.YariEn > 2.2f;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Kosul(arasAgziniActi, "Aras kendi repliğinde küçük ve görünür bir ağız açıklığına ulaşmalı.");
            await Goruntu("06-sofra-aras-konusuyor");

            _sinematik._Process(2.3);
            Kosul(_sinematik.GetNode<Label>("Replik").VisibleCharacters < 0 && _sinematik.DudakPozu("aras").Aciklik == 0,
                "Altyazı kendiliğinden bitince dudaklar okuma boyunca kapalı kalmalı.");
            SonrakiRepligiAc();
            _sinematik._Process(.3);
            Kosul(_sinematik.MimikPozu("aras").AgizKivrimi > 1 && _sinematik.DudakPozu("aras").Aciklik == 0,
                "Aras konuşmadığında da Selcen'in takılmasına gülümsemeli.");
            await Goruntu("03-sofra-dinleyen-gulumseme");

            _yas.EmitSignal(BaseButton.SignalName.Pressed);
            _sinematik.SetProcess(false);
            _sinematik._Process(.36);
            Kosul(_sinematik.MimikPozu("narin").AgizKivrimi < 0 &&
                _sinematik.MimikPozu("narin").GozAcikligi < _sinematik.MimikPozu("aras").GozAcikligi,
                "Yas odasında Narin'in kederi ile Aras'ın endişesi ayrı görünmeli.");
            await Goruntu("04-yas-narin");
            SonrakiRepligiAc();
            _sinematik._Process(.28);
            Kosul(_sinematik.DudakPozu("narin").Aciklik == 0 && _sinematik.MimikPozu("narin").AgizKivrimi < 0,
                "Sonraki replikte Narin dinlemeye geçmeli ve keder ifadesi kalmalı.");
            for (int i = 1; i < 6; i++) SonrakiRepligiAc();
            _sinematik._Process(.37);
            Kosul(_sinematik.GetNode<Label>("Konusan").Text == _paket.Karakterler["togan"].Baslik &&
                _sinematik.DudakPozu("togan").Aciklik > 0 && _sinematik.DudakPozu("narin").Aciklik == 0,
                "Togan sahneye girince konuşan yüz değişmeli.");
            await Goruntu("05-yas-togan");
            SinematigiKaldir();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            GD.Print("MİMİK PROVASI BAŞARILI: 4 ağız biçimi, yumuşak ifade geçişi, dinleyen tepkisi, dokunma, metin bitişi ve duraklatma.");
            GetTree().Quit();
        }
        catch (Exception hata)
        {
            GD.PushError(hata.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task Goruntu(string ad)
    {
        if (DisplayServer.GetName() == "headless") return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Vector2I boyut = GetWindow().Size;
        string dizin = ProjectSettings.GlobalizePath($"res://.godot/testler/mimik/{boyut.X}x{boyut.Y}");
        Directory.CreateDirectory(dizin);
        var hata = GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dizin, ad + ".png"));
        Kosul(hata == Error.Ok, $"Mimik karesi yazılamadı: {ad}");
    }
}
