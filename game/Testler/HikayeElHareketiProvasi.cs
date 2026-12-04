using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Krallik.Hikaye;
using static Krallik.Hikaye.HikayeAcilisSinematigi.KolProvaSahnesi;

public partial class HikayeElHareketiProvasi : Control
{
    private HikayeAcilisSinematigi _sinematik;
    private HikayeAcilisSinematigi.KolProvaSahnesi _sahne;
    private Button _mektup, _yamac, _uzanma, _temas, _birakma;

    public override void _Ready()
    {
        var secim = new HBoxContainer { Position = new Vector2(10, 10) };
        AddChild(secim);
        _mektup = Dugme(secim, "Mektup", () => Ac(Mektup));
        _yamac = Dugme(secim, "Yamaç", () => Ac(Yamac));

        var anlar = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        AddChild(anlar);
        anlar.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        anlar.OffsetLeft = 10;
        anlar.OffsetRight = -10;
        anlar.OffsetTop = -51;
        anlar.OffsetBottom = -7;
        Dugme(anlar, "Baştan", () => Ac(_sahne));
        _uzanma = Dugme(anlar, "Uzanma", () => _sinematik.KolProvaAniniGoster(_sahne == Mektup ? 2.1f : 2.05f));
        _temas = Dugme(anlar, "Temas", () => _sinematik.KolProvaAniniGoster(_sahne == Mektup ? 3.35f : 3.4f));
        _birakma = Dugme(anlar, "Bırakma", () => _sinematik.KolProvaAniniGoster(_sahne == Mektup ? 5.6f : 6.36f));
        foreach (var dugme in anlar.GetChildren().OfType<Button>())
        {
            HikayeEkrani.DarDugme(dugme, yatayBosluk: 6);
            dugme.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }

        Ac(Mektup);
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

    private void Ac(HikayeAcilisSinematigi.KolProvaSahnesi sahne)
    {
        Kaldir();
        _sahne = sahne;
        _mektup.Disabled = sahne == Mektup;
        _yamac.Disabled = sahne == Yamac;
        _sinematik = new HikayeAcilisSinematigi();
        _sinematik.KolProvasiniKur(sahne, () => _sinematik.Duraklat(!_sinematik.Durakladi));
        AddChild(_sinematik);
        MoveChild(_sinematik, 0);
    }

    private void Kaldir()
    {
        if (_sinematik == null) return;
        _sinematik.Bitir();
        RemoveChild(_sinematik);
        _sinematik.QueueFree();
        _sinematik = null;
    }

    private async void Dogrula()
    {
        try
        {
            await ToSignal(GetTree().CreateTimer(.16), SceneTreeTimer.SignalName.Timeout);
            Kosul(_sinematik.Zaman > 0, "Mektup provası açıldığında kendiliğinden oynamalı.");
            Kosul(_birakma.GetGlobalRect().End.X <= Size.X, "Bırakma düğmesi dar ekrana sığmalı.");
            var yakin = HikayeAcilisSinematigi.KolEklemleriniHesapla(Vector2.Zero, new(0, 1), Vector2.Down, 20, 16, 4, 1, 0);
            var uzak = HikayeAcilisSinematigi.KolEklemleriniHesapla(Vector2.Zero, new(500, 0), Vector2.Right, 20, 16, 4, 1, 0);
            KolBagli(yakin, 20, 16, 4);
            KolBagli(uzak, 20, 16, 4);

            foreach (float an in new[] { .8f, 2.1f, 3.35f, 5.6f })
            {
                var kare = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, an);
                KolBagli(kare.Aras, 19 * 218 / 112f, 18 * 218 / 112f, 3.1f * 218 / 112);
                KolBagli(kare.Karsi, 19 * 218 / 112f, 18 * 218 / 112f, 3.1f * 218 / 112);
            }
            var once = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, 2.1f);
            var temas = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, 3.35f);
            var sonra = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, 5.6f);
            Kosul(once.Aras.Avuc.DistanceTo(once.ArasTutamagi) < .1f && once.Karsi.Avuc.DistanceTo(once.KarsiTutamagi) > 5 &&
                temas.Aras.Avuc.DistanceTo(temas.ArasTutamagi) < .1f && temas.Karsi.Avuc.DistanceTo(temas.KarsiTutamagi) < .1f &&
                sonra.Aras.Avuc.DistanceTo(sonra.ArasTutamagi) > 10 && sonra.Karsi.Avuc.DistanceTo(sonra.KarsiTutamagi) < .1f,
                "Mektup önce Aras'a, temasta iki avuca ve devirden sonra Selcen'e bağlı olmalı.");
            var devirOncesi = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, 3.799f);
            var devirSonrasi = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, 3.801f);
            Kosul(devirOncesi.ArasTutamagi.DistanceTo(devirSonrasi.ArasTutamagi) < .2f, "Mektup el değiştirirken sıçramamalı.");
            for (int adim = 0; adim <= 18; adim++)
            {
                float an = 3.8f + adim * .1f;
                var kol = HikayeAcilisSinematigi.KolProvasindaTemas(Mektup, an).Karsi;
                var onKol = kol.Bilek - kol.Dirsek;
                float dirsekAcisi = Mathf.RadToDeg(Mathf.Abs((kol.Omuz - kol.Dirsek).AngleTo(onKol)));
                float bilekAcisi = Mathf.RadToDeg(Mathf.Abs(onKol.AngleTo(kol.ElYonu)));
                Kosul(dirsekAcisi >= 48 && bilekAcisi <= 30,
                    $"Mektubu geri çekerken Selcen'in pozu aşırı bükülüyor. t={an}, dirsek={dirsekAcisi}, bilek={bilekAcisi}");
                Kosul(kol.Dirsek.X <= kol.Omuz.X - 20 && kol.Dirsek.Y > kol.Omuz.Y,
                    $"Mektubu geri çekerken Selcen'in dirseği gövdenin dış kenarında kalmalı. t={an}");
                if (adim == 18)
                    Kosul(dirsekAcisi >= 95 && kol.Dirsek.Y > kol.Omuz.Y && kol.Avuc.Y > kol.Dirsek.Y,
                        "Bırakma sonunda dirsek omzun altında ve mektup bel hizasına yakın olmalı.");
            }
            await UcAniGor("mektup");
            _sinematik.KolProvaAniniGoster(4.55f);
            await Goruntu("mektup-4-geri-cekme");

            _yamac.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree().CreateTimer(.16), SceneTreeTimer.SignalName.Timeout);
            foreach (float an in new[] { 2.05f, 3.4f, 4.6f, 6.36f })
            {
                var kare = HikayeAcilisSinematigi.KolProvasindaTemas(Yamac, an);
                KolBagli(kare.Aras, 38, 36, 6.2f);
                KolBagli(kare.Karsi, 19 * 215 / 112f, 18 * 215 / 112f, 3.1f * 215 / 112);
            }
            var uzanma = HikayeAcilisSinematigi.KolProvasindaTemas(Yamac, 2.05f);
            var yakalama = HikayeAcilisSinematigi.KolProvasindaTemas(Yamac, 3.4f);
            var cekis = HikayeAcilisSinematigi.KolProvasindaTemas(Yamac, 4.6f);
            var birakma = HikayeAcilisSinematigi.KolProvasindaTemas(Yamac, 6.36f);
            Kosul(uzanma.Aras.Avuc.DistanceTo(uzanma.Karsi.Bilek) > 5 &&
                yakalama.Aras.Avuc.DistanceTo(yakalama.Karsi.Bilek) < .1f &&
                cekis.Aras.Avuc.DistanceTo(cekis.Karsi.Bilek) < .1f &&
                birakma.Aras.Avuc.DistanceTo(birakma.Karsi.Bilek) > 10,
                "Togan'ın bileği yakalama ve çekme boyunca Aras'ın avucunda kalmalı.");
            await UcAniGor("yamac");
            _sinematik.GetNode<Button>("SahneMenusu").EmitSignal(BaseButton.SignalName.Pressed);
            Kosul(!_sinematik.Durakladi, "Sahne menüsü sabit görüntüden oynatmaya dönebilmeli.");
            Kaldir();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            GD.Print("EL HAREKETİ PROVASI BAŞARILI: kol uzunlukları, mektup devri, bilek teması ve prova düğmeleri.");
            GetTree().Quit();
        }
        catch (Exception hata)
        {
            GD.PushError(hata.ToString());
            GetTree().Quit(1);
        }
    }

    private static void KolBagli(HikayeAcilisSinematigi.KolPozu kol, float ust, float alt, float el)
    {
        const float tolerans = .005f;
        float ustOlcum = kol.Omuz.DistanceTo(kol.Dirsek);
        float altOlcum = kol.Dirsek.DistanceTo(kol.Bilek);
        float elOlcum = kol.Bilek.DistanceTo(kol.Avuc);
        Kosul(Mathf.Abs(ustOlcum - ust) < tolerans && Mathf.Abs(altOlcum - alt) < tolerans &&
            Mathf.Abs(elOlcum - el) < tolerans,
            $"Kol uzunluğu sapması: omuz–dirsek {ustOlcum}/{ust}, dirsek–bilek {altOlcum}/{alt}, bilek–avuç {elOlcum}/{el}");
    }

    private async Task UcAniGor(string ad)
    {
        foreach (var (dugme, safha) in new[] { (_uzanma, "1-uzanma"), (_temas, "2-temas"), (_birakma, "3-birakma") })
        {
            dugme.EmitSignal(BaseButton.SignalName.Pressed);
            Kosul(_sinematik.Durakladi && _sinematik.Zaman > 0, "Prova düğmesi seçilen anda durmalı.");
            await Goruntu($"{ad}-{safha}");
        }
    }

    private async Task Goruntu(string ad)
    {
        if (DisplayServer.GetName() == "headless") return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Vector2I boyut = GetWindow().Size;
        string dizin = ProjectSettings.GlobalizePath($"res://.godot/testler/el-hareketi/{boyut.X}x{boyut.Y}");
        Directory.CreateDirectory(dizin);
        var hata = GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dizin, $"{ad}.png"));
        Kosul(hata == Error.Ok, $"Oyun içi kare yazılamadı: {ad}");
    }

    private static void Kosul(bool durum, string hata)
    {
        if (!durum) throw new InvalidOperationException(hata);
    }
}
