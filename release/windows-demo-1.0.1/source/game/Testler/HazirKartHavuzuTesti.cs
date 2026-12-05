using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public partial class HazirKartHavuzuTesti : Node
{
    private sealed class Handler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Isle;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken t) => Isle(r, t);
    }
    private static HttpResponseMessage Cevap(object value) => new(HttpStatusCode.OK)
        { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    private static void Kontrol(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    public override async void _Ready()
    {
        try
        {
            var roller = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json")).Karakterler.Select(r => r.Anahtar).ToHashSet();
            string json = Godot.FileAccess.GetFileAsString("res://Veri/yedek_deste.json");
            await Birim(json, roller);
            string adres = System.Environment.GetEnvironmentVariable("HAVUZ_TEST_URL");
            if (!string.IsNullOrEmpty(adres))
            {
                if (System.Environment.GetEnvironmentVariable("HAVUZ_UI_ONLY") == "1") await Arayuz(adres);
                else await Canli(json, roller, adres);
            }
            GD.Print("HAZIR KART HAVUZU TESTLERİ BAŞARILI");
            GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }

    private static async Task Birim(string json, HashSet<string> roller)
    {
        var handler = new Handler();
        var kart = new YedekDeste(json, roller).KartlariYukle()[0] with { Kaynak = "model" };
        var durum = new Gostergeler();
        var req = KartIstegi.Olustur(durum, "serbest", kart.Konusan);
        int bozuk = 0, ac = 0, plan = 0, aktif = 0, maxAktif = 0;
        TaskCompletionSource<bool> basladi = null, birak = null;
        handler.Isle = async (r, t) =>
        {
            aktif++; maxAktif = Math.Max(maxAktif, aktif);
            try
            {
                using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                var root = doc.RootElement;
                string token = root.GetProperty("oturum").GetString();
                if (r.RequestUri.AbsolutePath.EndsWith("/ac")) { ac++; return Cevap(new { acildi = true }); }
                if (r.RequestUri.AbsolutePath.EndsWith("/hazirla"))
                {
                    Kontrol(root.GetProperty("adaylar")[0].EnumerateObject().Count() == 6, "API isteği tam altı alan içermeli.");
                    plan++;
                    if (basladi != null) { basladi.TrySetResult(true); await birak.Task; }
                    return Cevap(new { kabul = 2 });
                }
                if (r.RequestUri.AbsolutePath.EndsWith("/kapat")) return Cevap(new { kapandi = true });
                var meta = bozuk switch { 1 => req with { para = 55 }, 2 => req with { konu = "savas" },
                    3 => req with { konusan = "elci" == req.konusan ? "kadi" : "elci" }, _ => req };
                long tur = root.GetProperty("tur").GetInt64();
                if (basladi != null) { basladi.TrySetResult(true); await birak.Task; }
                return Cevap(new { oturum = token, tur = bozuk == 5 ? tur - 1 : tur,
                    uretilen_istek = meta, yas_ms = bozuk == 4 ? 45001 : 1, kart });
            }
            finally { aktif--; }
        };
        using var kaynak = new HavuzluModelKartKaynagi(new YedekDeste(json, roller), new PythonBaglantisi("http://127.0.0.1:8000/kart", handler), roller);
        kaynak.ArkaPlandaHazirla(1, new[] { req }); await kaynak.PlanlamaTamamlandi;
        await kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
        Kontrol(kaynak.Sonraki().Kaynak == "model" && kaynak.Konum == 0, "Uyumlu hazır kart kullanılmalı.");
        for (bozuk = 1; bozuk <= 5; bozuk++)
        {
            int once = kaynak.Konum;
            await kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
            kaynak.Sonraki(); Kontrol(kaynak.Konum == once + 1, "Uyumsuz/eski kart yedeğe dönmeli: " + bozuk);
        }
        bozuk = 0;
        basladi = new(); birak = new();
        var gec = kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
        await basladi.Task;
        string eski = kaynak.Oturum;
        kaynak.Sifirla();
        birak.SetResult(true); await gec; await kaynak.PlanlamaTamamlandi;
        Kontrol(eski != kaynak.Oturum && ac == 2, "Yeni oyunda yeni oturum açılmalı.");
        kaynak.Sonraki(); Kontrol(kaynak.Konum == 1, "Gecikmiş eski oturum yanıtı kullanılamaz.");
        // Gönderimi tut: yüz hızlı plan, yalnız etkin ve en yeni bekleyen planı tutmalı.
        basladi = new(); birak = new(); int planOnce = plan;
        kaynak.ArkaPlandaHazirla(2, new[] { req }); await basladi.Task;
        for (int i = 3; i <= 100; i++) kaynak.ArkaPlandaHazirla(i, new[] { req });
        birak.SetResult(true); await kaynak.PlanlamaTamamlandi;
        Kontrol(plan - planOnce == 2 && maxAktif <= 2, "Hazırlama görevleri birikmemeli.");
        basladi = new(); birak = new();
        gec = kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
        await basladi.Task; kaynak.Dispose(); birak.SetResult(true);
        try { await gec; } catch (OperationCanceledException) { }
        kaynak.Sonraki(); Kontrol(kaynak.Konum == 2, "Kapanış sonrası model kartı kullanılamaz.");
        GD.Print("HAVUZ BİRİM: uyum; durum/konu/rol/yaş/tur reddi; geç oturum; 100 plan sınırı; sahne kapanışı başarılı.");
    }

    private static async Task Canli(string json, HashSet<string> roller, string adres)
    {
        var rows = new List<object>();
        foreach (var tempo in new[] { (ad: "normal", ms: 20000), (ad: "hizli", ms: 1000) })
        {
            using var kaynak = new HavuzluModelKartKaynagi(new YedekDeste(json, roller), new PythonBaglantisi(adres), roller);
            var oyun = new OyunYoneticisi(kaynak); oyun.Baslat(Hukumdar.Bey);
            for (int i = 0; i < 3; i++)
            {
                string rol = new[] { "elci", "ciftci", "kadi" }[i];
                var durum = oyun.Durum.Gostergeler;
                var adaylar = new[] { KartIstegi.Olustur(durum, "serbest", rol, oyun.AktifKart.Sol.Etki),
                    KartIstegi.Olustur(durum, "serbest", rol, oyun.AktifKart.Sag.Etki) }.Where(r => !r.Sinirda);
                kaynak.ArkaPlandaHazirla(oyun.KartKimligi, adaylar); await kaynak.PlanlamaTamamlandi;
                await Task.Delay(tempo.ms);
                oyun.KararVer(false, oyun.KartKimligi);
                if (durum.Sinirda) break;
                int once = kaynak.Konum;
                var sw = Stopwatch.StartNew();
                await kaynak.HazirlaAsync(durum, "serbest", rol, CancellationToken.None);
                oyun.DevamEt(); sw.Stop();
                bool model = kaynak.Konum == once;
                bool eski = model && kaynak.SonKabulEdilenIstek != KartIstegi.Olustur(durum, "serbest", rol);
                Kontrol(!eski, "Canlı akışta eski/uyumsuz kart kullanıldı.");
                oyun.AktifKart.Dogrula(roller);
                var row = new { tempo = tempo.ad, okuma_ms = tempo.ms, karar = i + 1, model, yedek = !model,
                    yanit_ms = sw.Elapsed.TotalMilliseconds, eski_kart_kullanimi = eski ? 1 : 0,
                    oturum = kaynak.Oturum, kabul_edilen = kaynak.SonKabulEdilenIstek };
                rows.Add(row); GD.Print("HAVUZ_CANLI " + JsonSerializer.Serialize(row));
            }
            string eskiToken = kaynak.Oturum;
            oyun.Baslat(Hukumdar.Hatun); await kaynak.PlanlamaTamamlandi;
            Kontrol(eskiToken != kaynak.Oturum && kaynak.Konum == 1, "Yeniden başlatma yerel ilk kartı kullanmalı.");
        }
        string yol = System.Environment.GetEnvironmentVariable("HAVUZ_TEST_RAPOR");
        if (!string.IsNullOrEmpty(yol)) System.IO.File.WriteAllText(yol, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
    }

    private async Task Arayuz(string adres)
    {
        var ekran = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn").Instantiate<OyunEkranlari>();
        ekran.Animasyonlar = false;
        ekran.KartSunucuAdresi = adres;
        ekran.KayitDeposu = new OyunKayitDeposu(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "buyruk-havuz-ui-" + Guid.NewGuid()));
        // Gerçek oyun gibi root'a eklenir: ağ bağlantısı bu koşulda etkin.
        GetTree().Root.AddChild(ekran);
        ekran.GetNode<Button>("%Beyim").EmitSignal(BaseButton.SignalName.Pressed);
        await Task.Delay(20000);
        long once = ekran.Oyun.KartKimligi;
        var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
        diyalog.SuruklemeyiBaslat(200);
        diyalog.SuruklemeyiBitir(200 - diyalog.Esik - 5);
        Kontrol(ekran.AktifEkran == OyunEkranlari.Ekran.Sonuc && ekran.Oyun.Durum.KararSayisi == 1, "Canlı arayüz kararı uygulanmalı.");
        var sw = Stopwatch.StartNew();
        ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
        while (ekran.Oyun.KartKimligi == once && sw.ElapsedMilliseconds < 4000)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Kontrol(ekran.Oyun.KartKimligi > once && ekran.AktifEkran == OyunEkranlari.Ekran.Oyun, "Canlı arayüzde sonraki karta geçilmeli.");
        GD.Print("HAVUZ_ARAYUZ " + JsonSerializer.Serialize(new { yanit_ms = sw.Elapsed.TotalMilliseconds, kaynak = ekran.Oyun.AktifKart.Kaynak, karar = ekran.Oyun.Durum.KararSayisi }));
        ekran.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await Task.Delay(300); // Sahne kapanışındaki oturum kapatma isteğinin tamamlanması.
        GD.Print("CANLI OYUN SAHNESİ HAVUZ BAĞLANTISI BAŞARILI");
    }
}
