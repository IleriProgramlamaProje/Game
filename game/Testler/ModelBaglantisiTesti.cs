using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Krallik;
using FileAccess = Godot.FileAccess;

public partial class ModelBaglantisiTesti : Node
{
    private sealed class SabitBaslangic(int konum) : Random
    {
        public override int Next(int maxValue) => Math.Clamp(konum, 0, maxValue - 1);
    }

    private static void Dogrula(bool sonuc, string mesaj)
    {
        if (!sonuc) throw new InvalidOperationException(mesaj);
    }

    public override async void _Ready()
    {
        try
        {
            var boyut = new Vector2I(360, 800);
            GetWindow().Size = boyut;
            GetWindow().ContentScaleSize = boyut;
            GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
            var sahne = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn");
            var tema = Tema.Oku(FileAccess.GetFileAsString("res://Veri/tema.json"));
            var roller = tema.Karakterler.Select(r => r.Anahtar).ToHashSet();
            var deste = new YedekDeste(FileAccess.GetFileAsString(OyunEkranlari.GemmaDesteYolu), roller);
            var gercek = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--gercek-model=", StringComparison.Ordinal));
            if (gercek != null)
            {
                const string siraArgumani = "--model-kart-sirasi=";
                var sira = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(siraArgumani, StringComparison.Ordinal));
                int konum = sira == null ? 0 : int.Parse(sira[siraArgumani.Length..]);
                var ekran = Baslat(sahne, gercek["--gercek-model=".Length..], new SabitBaslangic(konum));
                await KartBekle(ekran);
                Dogrula(ekran.Oyun.AktifKart.Kaynak == "model", "Gerçek servis oynanabilir bir kart döndürmedi.");
                GD.Print($"GERÇEK MODEL KARTI · {ekran.Oyun.AktifKart.Konusan} · {ekran.Oyun.AktifKart.Metin}");
                KararVer(ekran);
                GD.Print($"GERÇEK MODEL SONUCU · {ekran.Oyun.SonKarar.Sonuc}");
                ekran.QueueFree();
            }
            else
            {
                int port = BosPort();
                await Sunucuyla(sahne, deste, port, "gecerli");
                await Sunucuyla(sahne, deste, port, "sure_icinde");
                await Sunucuyla(sahne, deste, port, "uzun");
                await Sunucuyla(sahne, deste, port, "bozuk");
                await Sunucuyla(sahne, deste, port, "eksik");
                await Sunucuyla(sahne, deste, port, "http");
                await Sunucuyla(sahne, deste, port, "yavas");
                var kapali = Baslat(sahne, $"http://127.0.0.1:{port}/kart");
                await KartBekle(kapali);
                Dogrula(kapali.Oyun.AktifKart.Id == deste.KartlariYukle()[0].Id, "Kapalı servis Gemma destesine dönmeli.");
                kapali.QueueFree();
                Dogrula(PythonBaglantisi.YerelAdres("http://example.com/kart") == null, "Ağ adresi loopback olmalı.");
                await Kayitlar(sahne, tema, roller);
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GD.Print("MODEL BAĞLANTISI TESTİ BAŞARILI");
            GetTree().Quit();
        }
        catch (Exception hata)
        {
            GD.PushError(hata.ToString());
            foreach (var ekran in GetChildren().OfType<OyunEkranlari>()) ekran.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetTree().Quit(1);
        }
    }

    private OyunEkranlari Baslat(PackedScene sahne, string adres, Random baslangic = null)
    {
        var ekran = sahne.Instantiate<OyunEkranlari>();
        ekran.ModelAdresi = adres;
        ekran.BaslangicRastgele = baslangic;
        ekran.Animasyonlar = false;
        AddChild(ekran);
        ekran.GetNode<Button>("%Beyim").EmitSignal(BaseButton.SignalName.Pressed);
        Dogrula(ekran.AktifEkran == OyunEkranlari.Ekran.KartBekliyor && ekran.Oyun.Durum == null,
            "Sunucu isteğinde giriş kilitlenmeli.");
        ekran.GetNode<Button>("%Hatunum").EmitSignal(BaseButton.SignalName.Pressed);
        ekran.HaritayiAc();
        Dogrula(ekran.Oyun.Durum == null && ekran.AktifEkran == OyunEkranlari.Ekran.KartBekliyor,
            "İstek sürerken ikinci hükümdar seçimi veya harita oyunu değiştirmemeli.");
        return ekran;
    }

    private async Task KartBekle(OyunEkranlari ekran)
    {
        var zaman = Stopwatch.StartNew();
        while (ekran.AktifEkran == OyunEkranlari.Ekran.KartBekliyor && zaman.Elapsed.TotalSeconds < 4.5)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Dogrula(ekran.AktifEkran == OyunEkranlari.Ekran.Oyun && ekran.Oyun.Durum.Cinsiyet == Hukumdar.Bey,
            "Kart zaman sınırında aynı hükümdara gelmeli.");
    }

    private static void KararVer(OyunEkranlari ekran)
    {
        var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
        while (!diyalog.Bitti) diyalog.Ilerle();
        diyalog.SuruklemeyiBaslat(150);
        diyalog.SuruklemeyiGuncelle(150 + 1.5f * diyalog.Esik);
        diyalog.SuruklemeyiBitir(150 + 1.5f * diyalog.Esik);
        Dogrula(ekran.Oyun.Durum.KararSayisi == 1 && ekran.AktifEkran == OyunEkranlari.Ekran.Sonuc,
            "Model kartı kaydırılarak oynanmalı.");
    }

    private async Task Sunucuyla(PackedScene sahne, YedekDeste deste, int port, string tur)
    {
        string taban = $"http://127.0.0.1:{port}/";
        using var sunucu = new HttpListener();
        sunucu.Prefixes.Add(taban);
        sunucu.Start();
        var kart = deste.KartlariYukle()[0];
        var yanit = Hazirla(sunucu, kart, tur);
        var zaman = Stopwatch.StartNew();
        var ekran = Baslat(sahne, taban + "kart");
        await KartBekle(ekran);
        var etkin = ekran.Oyun.AnligiAl();
        if (tur is "gecerli" or "uzun" or "sure_icinde")
        {
            Dogrula(etkin.AktifOlay.Kaynak == "model" && etkin.KaynakKonumu == 0, "Model kartı yerel deste sırasını tüketmemeli.");
            if (tur == "uzun")
            {
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                var etiket = ekran.GetNode<Label>("%DiyalogMetni");
                Dogrula(diyalog.TamMetin == etkin.AktifOlay.Metin, "Uzun model kartının tamamı sunulmalı.");
                for (int i = 0; i < diyalog.SayfaSayisi; i++, diyalog.Ilerle())
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    Dogrula(etiket.GetLineCount() <= diyalog.SatirSiniri &&
                        diyalog.GetGlobalRect().Grow(1).Encloses(etiket.GetGlobalRect()),
                        "Uzun model metni konuşma alanına sığmalı.");
                }
            }
            KararVer(ekran);
            await yanit.WaitAsync(TimeSpan.FromSeconds(5));
            sunucu.Stop();
            ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
            await KartBekle(ekran);
            Dogrula(ekran.Oyun.AktifKart.Id == kart.Id && ekran.Oyun.Durum.KararSayisi == 1,
                "Sunucu oyun sırasında kapanırsa yerel sıra ve önceki karar korunmalı.");
        }
        else
        {
            Dogrula(etkin.AktifOlay.Id == kart.Id && etkin.KaynakKonumu == 1, $"{tur}: fallback ilk Gemma kartını vermeli.");
            if (tur == "yavas") Dogrula(zaman.Elapsed.TotalSeconds is >= 2.5 and < 4.5, "Yavaş cevap üç saniyede kesilmeli.");
            if (tur == "yavas") await yanit.WaitAsync(TimeSpan.FromSeconds(5));
            Dogrula(ekran.Oyun.AktifKart.Id == kart.Id, "Geç cevap gösterilen kartı değiştirmemeli.");
        }
        await yanit.WaitAsync(TimeSpan.FromSeconds(5));
        ekran.QueueFree();
    }

    private static async Task Hazirla(HttpListener sunucu, Kart kart, string tur)
    {
        var baglam = await sunucu.GetContextAsync().ConfigureAwait(false);
        using var istek = await JsonDocument.ParseAsync(baglam.Request.InputStream).ConfigureAwait(false);
        var veri = istek.RootElement;
        Dogrula(baglam.Request.RawUrl == "/kart" && baglam.Request.HttpMethod == "POST" &&
            veri.GetProperty("konusan").GetString() == kart.Konusan && veri.GetProperty("konu").GetString() == kart.Konu &&
            Gostergeler.Siralama.All(k => veri.GetProperty(k).GetInt32() == 50), "HTTP istek sözleşmesi geçersiz.");
        if (tur == "sure_icinde") await Task.Delay(2500).ConfigureAwait(false);
        if (tur == "yavas") await Task.Delay(3200).ConfigureAwait(false);
        if (tur == "uzun")
            kart = kart with { Metin = "Geçen kış kapıdaki köylüler, değirmenin taşını değiştirmemizi istemişti. " +
                "Usta yeni taşı yonttu, ama suyun yönü değişince çark yerinden oynadı. " +
                "Sabah un bekleyenler toplandı. Dereyi eski yatağına alırsak değirmen işler, öbür yandaki bostanlar susuz kalır." };
        string json = tur switch
        {
            "bozuk" => "{",
            "eksik" => "{\"kaynak\":\"model\"}",
            _ => JsonSerializer.Serialize(kart with { Id = "model:m6-dogrulama", Kaynak = "model" })
        };
        byte[] govde = Encoding.UTF8.GetBytes(json);
        baglam.Response.StatusCode = tur == "http" ? 503 : 200;
        baglam.Response.ContentLength64 = govde.Length;
        try { await baglam.Response.OutputStream.WriteAsync(govde).ConfigureAwait(false); }
        catch (HttpListenerException) when (tur == "yavas") { }
        finally { baglam.Response.Close(); }
    }

    private static int BosPort()
    {
        using var dinleyici = new TcpListener(IPAddress.Loopback, 0);
        dinleyici.Start();
        return ((IPEndPoint)dinleyici.LocalEndpoint).Port;
    }

    private async Task Kayitlar(PackedScene sahne, Tema tema, System.Collections.Generic.IReadOnlySet<string> roller)
    {
        var eskiDeste = new YedekDeste(FileAccess.GetFileAsString("res://Veri/yedek_deste.json"), roller);
        var eski = new OyunYoneticisi(eskiDeste);
        eski.Baslat(Hukumdar.Bey);
        Dogrula(eski.KararVer(true, eski.KartKimligi), "Eski oturumda karar verilemedi.");
        string dizin = Path.Combine(Path.GetTempPath(), $"buyruk-m6-{Guid.NewGuid():N}");
        var depo = new OyunKayitDeposu(dizin);
        var kayit = new OturumKaydi
        {
            Surum = OturumKaydi.GuncelSurum, Id = Guid.NewGuid(), KayitZamani = DateTimeOffset.UtcNow,
            Oyun = eski.AnligiAl(),
            Karakterler = new MetinYerlestirici(tema.Karakterler, Hukumdar.Bey, new Random(0)).KarakterKaydi()
        };
        depo.Kaydet(kayit);
        try
        {
            var ekran = sahne.Instantiate<OyunEkranlari>();
            ekran.KayitDeposu = depo;
            ekran.YuklenecekKayit = depo.Yukle(kayit.Id, tema);
            ekran.Animasyonlar = false;
            AddChild(ekran);
            Dogrula(ekran.Oyun.AktifKart.Id == kayit.Oyun.AktifOlay.Id, "Eski kayıt bekleyen kartı korumalı.");
            ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
            Dogrula(ekran.Oyun.AktifKart.Id == eskiDeste.KartlariYukle()[1].Id, "Eski kayıt aynı desteden ilerlemeli.");
            ekran.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        finally { Directory.Delete(dizin, recursive: true); }
    }
}
