using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public partial class PythonBaglantisiTesti : Node
{
    private sealed class Yanitlayici : HttpMessageHandler
    {
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Isle;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken t) => Isle(r, t);
    }
    private static HttpResponseMessage Cevap(HttpStatusCode kod, string metin) => new(kod) { Content = new StringContent(metin, Encoding.UTF8, "application/json") };
    private static void Dogrula(bool kosul, string mesaj) { if (!kosul) throw new Exception(mesaj); }

    public override async void _Ready()
    {
        try
        {
            var tema = Tema.Oku(FileAccess.GetFileAsString("res://Veri/tema.json"));
            var roller = tema.Karakterler.Select(r => r.Anahtar).ToHashSet();
            string json = FileAccess.GetFileAsString("res://Veri/yedek_deste.json");
            var deste = new YedekDeste(json, roller);
            var kart = deste.KartlariYukle()[0];
            var y = new Yanitlayici();
            string gonderilen = null;
            int sayi = 0;
            y.Isle = async (r, t) => { sayi++; gonderilen = await r.Content.ReadAsStringAsync(t); return Cevap(HttpStatusCode.OK, JsonSerializer.Serialize(kart)); };
            using var kaynak = new ModelKartKaynagi(deste, new PythonBaglantisi("http://127.0.0.1:8000/kart", y), roller);
            var durum = new Gostergeler();
            await kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
            Dogrula(kaynak.Sonraki().Id == kart.Id && kaynak.Konum == 0, "Başarılı yanıt kullanılmalı.");
            using (var istek = JsonDocument.Parse(gonderilen))
                Dogrula(istek.RootElement.GetProperty("yonetim").GetInt32() == 50 && istek.RootElement.GetProperty("konusan").GetString() == kart.Konusan, "İstek alanları yanlış.");
            Dogrula(PythonBaglantisi.Yuvarla(47) == 45 && PythonBaglantisi.Yuvarla(48) == 50 && PythonBaglantisi.Yuvarla(100) == 100, "Yuvarlama yanlış.");
            foreach (var cevap in new[] { Cevap(HttpStatusCode.OK, "{bozuk"), Cevap(HttpStatusCode.InternalServerError, "{}") })
            {
                y.Isle = (r, t) => Task.FromResult(cevap);
                int eski = kaynak.Konum;
                await kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
                kaynak.Sonraki();
                Dogrula(kaynak.Konum == eski + 1, "Bozuk yanıt veya HTTP hatası yedeğe dönmeli.");
            }
            y.Isle = (r, t) => throw new HttpRequestException("kapalı");
            await kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
            int kapali = kaynak.Konum;
            kaynak.Sonraki();
            Dogrula(kaynak.Konum == kapali + 1, "Kapalı sunucu yedeğe dönmeli.");
            y.Isle = async (r, t) => { sayi++; await Task.Delay(10000, t); return Cevap(HttpStatusCode.OK, "{}"); };
            int once = sayi;
            var saat = System.Diagnostics.Stopwatch.StartNew();
            var ilk = kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
            var ikinci = kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, CancellationToken.None);
            await Task.WhenAll(ilk, ikinci);
            Dogrula(sayi == once + 1 && saat.ElapsedMilliseconds >= 2800 && saat.ElapsedMilliseconds < 5000, "Tek istek ve üç saniye sınırı gerekli.");
            int gecikme = kaynak.Konum;
            kaynak.Sonraki();
            Dogrula(kaynak.Konum == gecikme + 1, "Süre aşımı yedeğe dönmeli.");
            using var iptal = new CancellationTokenSource();
            var bekleyen = kaynak.HazirlaAsync(durum, "serbest", kart.Konusan, iptal.Token);
            iptal.Cancel();
            try { await bekleyen; throw new Exception("İptal edilmedi."); }
            catch (OperationCanceledException) { }
            string gercekSunucu = System.Environment.GetEnvironmentVariable("KART_API_TEST_URL");
            if (!string.IsNullOrEmpty(gercekSunucu))
            {
                using var canliDeste = new ModelKartKaynagi(new YedekDeste(json, roller), new PythonBaglantisi(gercekSunucu), roller);
                await canliDeste.HazirlaAsync(durum, "serbest", "elci", CancellationToken.None);
                var sonuc = canliDeste.Sonraki();
                Dogrula(canliDeste.Konum == 0 && sonuc.Konusan == "elci" && sonuc.Kaynak == "altin_set", "Gerçek HTTP sunucusu yanıtı kullanılmalı.");
                GD.Print("GERÇEK SAHTE SUNUCU BAĞLANTISI BAŞARILI");
            }
            GD.Print("PYTHON BAĞLANTISI TESTLERİ BAŞARILI");
            GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
}
