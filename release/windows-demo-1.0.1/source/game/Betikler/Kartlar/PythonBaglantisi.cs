using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Krallik;

public sealed record PythonYaniti(int? Durum, string Govde, string HataKodu = null)
{
    public bool Basarili => Durum is >= 200 and < 300;
    public bool OturumKayip => Durum == 409 && HataKodu == "oturum_yok";
}

/// <summary>Sunucudan yalnızca tek kart yanıtı alır; oyun durumunu değiştirmez.</summary>
public sealed class PythonBaglantisi : IDisposable
{
    private readonly HttpClient _istemci;
    private readonly Uri _adres;
    public PythonBaglantisi(string adres, HttpMessageHandler handler = null)
    {
        _adres = new Uri(adres);
        _istemci = handler == null ? new HttpClient() : new HttpClient(handler);
        _istemci.Timeout = Timeout.InfiniteTimeSpan;
    }
    public static int Yuvarla(int deger) => Math.Min(100, ((Math.Clamp(deger, 0, 100) + 2) / 5) * 5);

    public Task<string> KartIsteAsync(Gostergeler gostergeler, string konu, string konusan, CancellationToken iptal)
    {
        var d = gostergeler.Degerler;
        var istek = new { yonetim = Yuvarla(d["yonetim"]), halk = Yuvarla(d["halk"]), para = Yuvarla(d["para"]), ordu = Yuvarla(d["ordu"]), konu, konusan };
        return GonderAsync(_adres, istek, iptal);
    }
    public Task<string> HavuzIslemiAsync(string islem, object istek, CancellationToken iptal) =>
        GonderAsync(new Uri(_adres, "/havuz/" + islem), istek, iptal);

    public Task<PythonYaniti> HavuzYanitiAsync(string islem, object istek, CancellationToken iptal) =>
        GonderSonucAsync(new Uri(_adres, "/havuz/" + islem), istek, iptal);

    private async Task<string> GonderAsync(Uri adres, object istek, CancellationToken iptal)
    {
        var sonuc = await GonderSonucAsync(adres, istek, iptal);
        return sonuc.Basarili ? sonuc.Govde : null;
    }

    private async Task<PythonYaniti> GonderSonucAsync(Uri adres, object istek, CancellationToken iptal)
    {
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(TimeSpan.FromSeconds(3));
        using var govde = new StringContent(JsonSerializer.Serialize(istek), Encoding.UTF8, "application/json");
        try
        {
            using var mesaj = new HttpRequestMessage(HttpMethod.Post, adres) { Content = govde };
            using var yanit = await _istemci.SendAsync(mesaj, HttpCompletionOption.ResponseHeadersRead, sure.Token);
            if (yanit.Content.Headers.ContentLength > 1024 * 1024) return new((int)yanit.StatusCode, null);
            using var akis = await yanit.Content.ReadAsStreamAsync(sure.Token);
            using var sinirli = new System.IO.MemoryStream();
            var tampon = new byte[8192];
            int okunan;
            while ((okunan = await akis.ReadAsync(tampon, sure.Token)) > 0)
            {
                if (sinirli.Length + okunan > 1024 * 1024) return new((int)yanit.StatusCode, null);
                sinirli.Write(tampon, 0, okunan);
            }
            string metin = Encoding.UTF8.GetString(sinirli.GetBuffer(), 0, (int)sinirli.Length);
            string kod = null;
            if (!yanit.IsSuccessStatusCode)
            {
                try
                {
                    using var json = JsonDocument.Parse(metin);
                    kod = json.RootElement.GetProperty("hata").GetProperty("kod").GetString();
                }
                catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException) { }
            }
            return new((int)yanit.StatusCode, metin, kod);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.IO.IOException)
        {
            iptal.ThrowIfCancellationRequested();
            return new(null, null);
        }
    }
    public void Dispose() => _istemci.Dispose();
}
