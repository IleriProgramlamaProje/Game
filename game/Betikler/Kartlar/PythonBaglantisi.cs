using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using Godot;

namespace Krallik;

internal static class PythonBaglantisi
{
    internal static bool Izle => OS.GetCmdlineUserArgs().Contains("--model-izle", StringComparer.Ordinal);
    internal static Uri YerelAdres(string deger)
    {
        if (!Uri.TryCreate(deger, UriKind.Absolute, out var adres) ||
            adres.Scheme != Uri.UriSchemeHttp || !adres.IsLoopback ||
            adres.UserInfo.Length != 0 || adres.Query.Length != 0 ||
            adres.Fragment.Length != 0 || adres.AbsolutePath != "/kart")
            return null;
        return adres;
    }

    private const int AzamiBayt = 8192;
    private static readonly System.Net.Http.HttpClient Istemci = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false
    }) { Timeout = Timeout.InfiniteTimeSpan };

    internal static async Task<string> KartIste(Uri adres, IReadOnlyDictionary<string, int> durum,
        Kart aday, IReadOnlySet<string> roller, CancellationToken iptal)
    {
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(TimeSpan.FromSeconds(3));
        var veri = durum.ToDictionary(p => p.Key, p => (object)p.Value, StringComparer.Ordinal);
        veri["konu"] = aday.Konu;
        veri["konusan"] = aday.Konusan;
        using var istek = new HttpRequestMessage(HttpMethod.Post, adres)
        {
            Content = new StringContent(JsonSerializer.Serialize(veri), Encoding.UTF8, "application/json")
        };
        try
        {
            using var yanit = await Istemci.SendAsync(istek, HttpCompletionOption.ResponseHeadersRead, sure.Token).ConfigureAwait(false);
            if (Izle) GD.Print($"Model kartı HTTP {(int)yanit.StatusCode}");
            if (yanit.StatusCode != System.Net.HttpStatusCode.OK ||
                yanit.Content.Headers.ContentLength > AzamiBayt) return null;
            using var akim = await yanit.Content.ReadAsStreamAsync(sure.Token).ConfigureAwait(false);
            byte[] govde = new byte[AzamiBayt + 1];
            int uzunluk = await akim.ReadAtLeastAsync(govde, govde.Length, false, sure.Token).ConfigureAwait(false);
            return uzunluk <= AzamiBayt ? YanitiDogrula(govde, uzunluk, aday, roller) : null;
        }
        catch (Exception hata) when (hata is OperationCanceledException or HttpRequestException or IOException)
        {
            if (Izle) GD.Print($"Model kartı alınamadı · {hata.GetType().Name}");
            return null;
        }
    }

    private static string YanitiDogrula(byte[] govde, int uzunluk, Kart aday, IReadOnlySet<string> roller)
    {
        try
        {
            string json = new UTF8Encoding(false, true).GetString(govde, 0, uzunluk);
            var kart = YedekDeste.MetindenOlayYukle(json, roller);
            if (kart.Kaynak == "model" && kart.Konusan == aday.Konusan && kart.Konu == aday.Konu &&
                kart.Metin.Length <= 600 && kart.Sol.Sonuc.Length <= 400 && kart.Sag.Sonuc.Length <= 400)
                return json;
        }
        catch (Exception hata) when (hata is FormatException or DecoderFallbackException)
        {
            if (Izle) GD.Print($"Model kartı biçim hatası · {hata.Message}");
        }
        return null;
    }
}
