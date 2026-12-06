using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Krallik;
using Krallik.Hikaye;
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
            const string hikayeModelArgumani = "--gercek-hikaye-model=";
            var gercekHikaye = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(hikayeModelArgumani, StringComparison.Ordinal));
            if (gercekHikaye != null)
                await BirlesikOyun(gercekHikaye[hikayeModelArgumani.Length..]);
            else if (gercek != null)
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
                await BirlesikOyun();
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

    private async Task BirlesikOyun(string gercekAdres = null)
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini);
        var oturum = new HikayeOturumu(paket, 24);
        HikayeOturumu onceki = null;
        for (int i = 0; oturum.ModelKartiAdayi == null && i < 160; i++)
        {
            var aday = oturum.KayitAdayi(o => o.Asama == HikayeAsama.Kart
                ? o.KararVer(o.Kimlik, HikayeYon.Sol) : o.DevamEt(o.Kimlik));
            Dogrula(aday != null, "Hikâye havuzuna geçerli karar geçmişiyle ulaşılmalı.");
            onceki = oturum;
            oturum = aday;
        }
        var planKarti = oturum.ModelKartiAdayi;
        Dogrula(planKarti != null && onceki != null, "Model için normal hikâye havuz kartı bulunmalı.");
        string dizin = Path.Combine(Path.GetTempPath(), $"buyruk-birlesik-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dizin);
        string yol = Path.Combine(dizin, "hikaye_senaryo.json");
        HikayeEkrani ekran = null;
        using var sunucu = gercekAdres == null ? new HttpListener() : null;
        string taban = $"http://127.0.0.1:{BosPort()}/";
        string adres = gercekAdres ?? taban + "kart";
        if (sunucu != null)
        {
            sunucu.Prefixes.Add(taban);
            sunucu.Start();
        }

        async Task Bekle() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        void DugmeyeBas(string metin) => ekran.FindChildren("*", "Button", true, false)
            .OfType<Button>().Single(b => b.IsVisibleInTree() && b.Text == metin).EmitSignal(BaseButton.SignalName.Pressed);

        HikayeEkrani Ac(string sahne, string model)
        {
            if (ekran != null)
            {
                RemoveChild(ekran);
                ekran.QueueFree();
            }
            ekran = GD.Load<PackedScene>(sahne).Instantiate<HikayeEkrani>();
            ekran.SenaryoKayitYolu = yol;
            ekran.ProfilYolu = Path.Combine(dizin, "profil.json");
            ekran.ModelAdresi = model;
            AddChild(ekran);
            return ekran;
        }

        async Task<HikayeOturumu> DiskeYazilmasiniBekle(Func<HikayeOturumu, bool> hazir)
        {
            var zaman = Stopwatch.StartNew();
            while (zaman.Elapsed.TotalSeconds < 4.5)
            {
                var guncel = HikayeKayitDeposu.Oku(yol, paket);
                if (hazir(guncel)) return guncel;
                await Bekle();
            }
            throw new InvalidOperationException("Hikâye kartı kayıt zaman sınırında gelmedi.");
        }

        try
        {
            HikayeKayitDeposu.Yaz(yol, onceki);
            string eski = File.ReadAllText(yol);
            Ac("res://Sahneler/BuyrukYeniOyun.tscn", "");
            var slotlar = HikayeKayitDeposu.SlotlariBul(yol).ToDictionary(s => s.No, s => s.Yol);
            Dogrula(slotlar.Count == 2 && File.ReadAllText(yol) == eski &&
                HikayeKayitDeposu.Oku(slotlar[2], paket).Dugum.Id == "ch01_s01",
                "Hikâyeye Başla yeni slot oluşturmalı ve mevcut kaydı olduğu gibi korumalı.");

            Ac("res://Sahneler/BuyrukKayitlari.tscn", adres);
            DugmeyeBas("Slot 2 · Bölüm 1 · 0 karar");
            Dogrula(ekran.GetNode<Control>("%Sinematik").GetChildren().OfType<HikayeAcilisSinematigi>().Any(),
                "İkinci kayıt slotu gerçek hikâye açılışına dönmeli.");
            Ac("res://Sahneler/BuyrukKayitlari.tscn", adres);
            DugmeyeBas($"Slot 1 · Bölüm {onceki.Chapter.Id} · {onceki.Kararlar.Count} karar");
            await Bekle();
            await Bekle();

            var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
            var yanit = sunucu == null ? Task.CompletedTask : Hazirla(sunucu,
                planKarti with { Metin = "Sarayın kapısında toplanan insanlar bu sabah boyunca bir haber için uzun süre bekledi. " +
                    "Görevliler durumu dinledi, fakat hangi kararın verileceği hâlâ açıklanmadı." }, "gecerli", oturum.Devlet);
            var sinematik = ekran.GetNode<Control>("%Sinematik").GetChildren().OfType<HikayeAcilisSinematigi>().SingleOrDefault();
            if (sinematik != null) sinematik.Bitir();
            else
            {
                diyalog.Tamamla();
                ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
            }
            await yanit.WaitAsync(TimeSpan.FromSeconds(5));
            var etkin = await DiskeYazilmasiniBekle(o => o.Asama == HikayeAsama.Kart && o.ModelKartiAdayi == null);
            if (gercekAdres != null)
            {
                for (int i = 0; i < 8 && etkin.Kart?.Metin == oturum.Kart?.Metin; i++)
                {
                    diyalog.Tamamla();
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    diyalog.KlavyeyleOnayla();
                    var araSonuc = await DiskeYazilmasiniBekle(o => o.Asama == HikayeAsama.Sonuc);
                    oturum = araSonuc.KayitAdayi(o => o.DevamEt(o.Kimlik));
                    if (oturum?.ModelKartiAdayi == null) break;
                    diyalog.Tamamla();
                    await Bekle();
                    ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
                    etkin = await DiskeYazilmasiniBekle(o => o.Asama == HikayeAsama.Kart && o.ModelKartiAdayi == null);
                }
            }
            var dosya = HikayePaketi.Coz<HikayeKayit>(File.ReadAllText(yol), "model test kaydı");
            var modelJson = dosya.Girdiler.Last().ModelKarti;
            Dogrula(modelJson != null && etkin.Kart.Metin != oturum.Kart.Metin,
                "Normal hikâye akışı model yanıtını gösterilmeden önce kaydetmeli.");
            var modelKarti = YedekDeste.MetindenOlayYukle(modelJson, paket.Roller.Keys.ToHashSet());
            string saklanan = etkin.KaydiAl();
            sunucu?.Stop();
            Ac("res://Sahneler/BuyrukKayitlari.tscn", adres);
            DugmeyeBas($"Slot 1 · Bölüm {etkin.Chapter.Id} · {etkin.Kararlar.Count} karar");
            Dogrula(ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin == etkin.Kart.Metin &&
                HikayeKayitDeposu.Oku(yol, paket).KaydiAl() == saklanan, "Model kartı çevrimdışı aynı slotta açılmalı.");
            await Bekle();
            await Bekle();
            diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
            diyalog.Tamamla();
            diyalog.KlavyeyleYonel(KartTarafi.Sol);
            Dogrula(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, "Model kartı gerçek hikâye arayüzünde oynanmalı.");
            var sonuc = await DiskeYazilmasiniBekle(o => o.Asama == HikayeAsama.Sonuc);
            Dogrula(sonuc.SonKarar.KartId == modelKarti.OlayKimligi, "Model kartının kimliği ve sonucu karara işlenmeli.");
            if (gercekAdres != null)
            {
                GD.Print($"GERÇEK HİKÂYE MODEL KARTI · {modelKarti.Konusan} · {modelKarti.Konu} · {modelKarti.Metin}");
                return;
            }

            diyalog.Tamamla();
            await Bekle();
            ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
            var beklenen = sonuc.KayitAdayi(o => o.DevamEt(o.Kimlik));
            if (beklenen.ModelKartiAdayi != null)
            {
                var cevrimdisi = await DiskeYazilmasiniBekle(o => o.Asama == HikayeAsama.Kart && o.ModelKartiAdayi == null);
                Dogrula(cevrimdisi.Kart.Metin == beklenen.Kart.Metin,
                    "Model kapalıyken hikâyenin sırasındaki çevrimdışı havuz kartı görünmeli.");
            }
        }
        finally
        {
            ekran?.QueueFree();
            Directory.Delete(dizin, recursive: true);
        }
    }

    private OyunEkranlari Baslat(PackedScene sahne, string adres, Random baslangic = null)
    {
        var ekran = sahne.Instantiate<OyunEkranlari>();
        ekran.ModelAdresi = adres;
        ekran.BaslangicRastgele = baslangic;
        ekran.Animasyonlar = false;
        AddChild(ekran);
        ekran.GetNode<Button>("%TahtaCik").EmitSignal(BaseButton.SignalName.Pressed);
        Dogrula(ekran.AktifEkran == OyunEkranlari.Ekran.KartBekliyor && ekran.Oyun.Durum == null,
            "Sunucu isteğinde giriş kilitlenmeli.");
        ekran.GetNode<Button>("%TahtaCik").EmitSignal(BaseButton.SignalName.Pressed);
        ekran.HaritayiAc();
        Dogrula(ekran.Oyun.Durum == null && ekran.AktifEkran == OyunEkranlari.Ekran.KartBekliyor,
            "İstek sürerken ikinci Tahta Çık basışı veya harita oyunu değiştirmemeli.");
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

    private static async Task Hazirla(HttpListener sunucu, Kart kart, string tur,
        IReadOnlyDictionary<string, int> durum = null)
    {
        var baglam = await sunucu.GetContextAsync().ConfigureAwait(false);
        using var istek = await JsonDocument.ParseAsync(baglam.Request.InputStream).ConfigureAwait(false);
        var veri = istek.RootElement;
        Dogrula(baglam.Request.RawUrl == "/kart" && baglam.Request.HttpMethod == "POST" &&
            veri.GetProperty("konusan").GetString() == kart.Konusan && veri.GetProperty("konu").GetString() == kart.Konu &&
            Gostergeler.Siralama.All(k => veri.GetProperty(k).GetInt32() == (durum?.GetValueOrDefault(k) ?? 50)), "HTTP istek sözleşmesi geçersiz.");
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
