using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Krallik;

public sealed record KartIstegi(int yonetim, int halk, int para, int ordu, string konu, string konusan)
{
    public static KartIstegi Olustur(Gostergeler durum, string konu, string rol, IReadOnlyDictionary<string, int> etki = null)
    {
        int Al(string g) => PythonBaglantisi.Yuvarla(Math.Clamp(durum.Degerler[g] + (etki?.GetValueOrDefault(g) ?? 0), 0, 100));
        return new(Al("yonetim"), Al("halk"), Al("para"), Al("ordu"), konu.Trim().Replace(' ', '_'), rol);
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Sinirda => new[] { yonetim, halk, para, ordu }.Any(v => v == 0 || v == 100);
}

/// <summary>Üretim beklemez. En yeni tek hazırlama planını gönderir; yalnız tam eşleşen hazır kartı alır.</summary>
public sealed class HavuzluModelKartKaynagi : IKartKaynagi, IDisposable
{
    private sealed record Plan(string Oturum, long Tur, KartIstegi[] Adaylar);
    private readonly object _kilit = new();
    private readonly PythonBaglantisi _baglanti;
    private readonly YedekliKartKaynagi _kaynak;
    private readonly IReadOnlySet<string> _roller;
    private readonly CancellationTokenSource _omur = new();
    private CancellationTokenSource _oturumOmru = new();
    private string _oturum = Guid.NewGuid().ToString(), _sunucuOturumu;
    private long _tur = -1;
    private Plan _bekleyen, _sonPlan;
    private int _yenilemeDenemesi;
    private long _yenilemePenceresi = Stopwatch.GetTimestamp();
    private bool _pompaCalisiyor, _kapali;
    private int _aliyor;
    private string _hazir;
    private long _hazirBitis;
    public Task PlanlamaTamamlandi { get; private set; } = Task.CompletedTask;
    public string Oturum { get { lock (_kilit) return _oturum; } }
    public int EskiYanitReddedildi { get; private set; }
    public KartIstegi SonKabulEdilenIstek { get; private set; }
    public int OturumYenilemeSayisi { get; private set; }

    public HavuzluModelKartKaynagi(IKartKaynagi yerel, PythonBaglantisi baglanti, IReadOnlySet<string> roller)
    {
        _baglanti = baglanti;
        _roller = roller;
        _kaynak = new YedekliKartKaynagi(yerel, () =>
        {
            lock (_kilit)
            {
                var s = !_kapali && Stopwatch.GetTimestamp() <= _hazirBitis ? _hazir : null;
                _hazir = null;
                return s;
            }
        }, roller);
    }

    public void ArkaPlandaHazirla(long tur, IEnumerable<KartIstegi> adaylar)
    {
        lock (_kilit)
        {
            if (_kapali || tur < _tur) return;
            _tur = tur;
            _hazir = null;
            // Tek yuva: hızlı seçimler eski gönderilmemiş planların yerini alır.
            _bekleyen = _sonPlan = new(_oturum, tur, adaylar.Distinct().Take(2).ToArray());
            PompayiBaslat();
        }
    }

    private void PompayiBaslat()
    {
        if (_pompaCalisiyor) return;
        _pompaCalisiyor = true;
        PlanlamaTamamlandi = PlanlariGonderAsync();
    }

    private async Task PlanlariGonderAsync()
    {
        while (true)
        {
            Plan plan;
            string onceki;
            CancellationTokenSource istekOmru;
            lock (_kilit)
            {
                if (_kapali || _bekleyen == null) { _pompaCalisiyor = false; return; }
                plan = _bekleyen;
                _bekleyen = null;
                onceki = _sunucuOturumu;
                istekOmru = CancellationTokenSource.CreateLinkedTokenSource(_omur.Token, _oturumOmru.Token);
            }
            try
            {
                if (onceki != plan.Oturum)
                {
                    var acildi = await _baglanti.HavuzYanitiAsync("ac", new { oturum = plan.Oturum, onceki }, istekOmru.Token);
                    if (!acildi.Basarili || string.IsNullOrWhiteSpace(acildi.Govde)) continue;
                    lock (_kilit)
                    {
                        if (_kapali || plan.Oturum != _oturum || istekOmru.IsCancellationRequested) continue;
                        _sunucuOturumu = plan.Oturum;
                    }
                }
                lock (_kilit) if (_kapali || _oturum != plan.Oturum || _tur != plan.Tur) continue;
                if (plan.Tur >= 0)
                {
                    var cevap = await _baglanti.HavuzYanitiAsync("hazirla", new { oturum = plan.Oturum, tur = plan.Tur, adaylar = plan.Adaylar }, istekOmru.Token);
                    if (cevap.OturumKayip) OturumuYenile(plan.Oturum, plan.Tur);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            finally { istekOmru.Dispose(); }
        }
    }

    private void OturumuYenile(string eski, long tur, KartIstegi[] guncel = null)
    {
        CancellationTokenSource iptal;
        lock (_kilit)
        {
            // Aynı eski UUID için eşzamanlı 409'lar yalnız bir yenileme başlatabilir.
            if (_kapali || eski != _oturum || tur != _tur) return;
            long simdi = Stopwatch.GetTimestamp();
            if (Stopwatch.GetElapsedTime(_yenilemePenceresi, simdi).TotalSeconds >= 30)
            { _yenilemePenceresi = simdi; _yenilemeDenemesi = 0; }
            if (_yenilemeDenemesi >= 2) return;
            _yenilemeDenemesi++; OturumYenilemeSayisi++;
            iptal = _oturumOmru; _oturumOmru = new();
            _oturum = Guid.NewGuid().ToString();
            _hazir = null; SonKabulEdilenIstek = null;
            var adaylar = guncel ?? _sonPlan?.Adaylar ?? Array.Empty<KartIstegi>();
            _bekleyen = _sonPlan = new(_oturum, tur, adaylar);
            // /ac onceki ile eski sunucu kuyruğunu/havuzunu da kapatır.
            PompayiBaslat();
        }
        iptal.Cancel(); iptal.Dispose();
    }

    public async Task HazirlaAsync(Gostergeler durum, string konu, string rol, CancellationToken iptal)
    {
        if (Interlocked.CompareExchange(ref _aliyor, 1, 0) != 0) return;
        string oturum = null;
        try
        {
            long tur;
            CancellationTokenSource linked;
            lock (_kilit)
            {
                _hazir = null;
                SonKabulEdilenIstek = null;
                if (_kapali || _sunucuOturumu != _oturum || _tur < 0) return;
                oturum = _oturum; tur = _tur;
                linked = CancellationTokenSource.CreateLinkedTokenSource(iptal, _omur.Token, _oturumOmru.Token);
            }
            using var istekOmru = linked;
            var req = KartIstegi.Olustur(durum, konu, rol);
            var saat = Stopwatch.StartNew();
            var cevap = await _baglanti.HavuzYanitiAsync("al", new { oturum, tur, istek = req }, linked.Token);
            if (cevap.OturumKayip) { OturumuYenile(oturum, tur, new[] { req }); return; }
            string yanit = cevap.Basarili ? cevap.Govde : null;
            if (string.IsNullOrWhiteSpace(yanit)) return;
            try
            {
                using var json = JsonDocument.Parse(yanit);
                var root = json.RootElement;
                var metadata = root.GetProperty("uretilen_istek").Deserialize<KartIstegi>();
                double yas = root.GetProperty("yas_ms").GetDouble() + saat.Elapsed.TotalMilliseconds;
                string kartJson = root.GetProperty("kart").GetRawText();
                var kart = YedekDeste.MetindenOlayYukle(kartJson, _roller);
                lock (_kilit)
                {
                    if (_kapali || linked.IsCancellationRequested || oturum != _oturum || tur != _tur
                        || root.GetProperty("oturum").GetString() != oturum || root.GetProperty("tur").GetInt64() != tur
                        || metadata != req || !double.IsFinite(yas) || yas < 0 || yas > 45000
                        || kart.Kaynak != "model" || kart.Konusan != rol)
                    { EskiYanitReddedildi++; return; }
                    _hazirBitis = Stopwatch.GetTimestamp() + (long)((45000-yas) / 1000 * Stopwatch.Frequency);
                    _hazir = kartJson;
                    SonKabulEdilenIstek = metadata;
                }
            }
            catch (Exception e) when (e is JsonException or FormatException or KeyNotFoundException or InvalidOperationException) { }
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested && (_kapali || oturum != Oturum)) { }
        catch (ObjectDisposedException) when (_kapali) { }
        finally { Interlocked.Exchange(ref _aliyor, 0); }
    }

    private void YeniOturum()
    {
        CancellationTokenSource iptal;
        lock (_kilit)
        {
            if (_kapali) return;
            _oturum = Guid.NewGuid().ToString(); _tur = -1; _hazir = null;
            SonKabulEdilenIstek = null;
            iptal = _oturumOmru; _oturumOmru = new();
            _yenilemeDenemesi = 0; _yenilemePenceresi = Stopwatch.GetTimestamp();
            _bekleyen = _sonPlan = new(_oturum, -1, Array.Empty<KartIstegi>());
            PompayiBaslat();
        }
        iptal.Cancel(); iptal.Dispose();
    }
    public Kart Sonraki() => _kaynak.Sonraki();
    public Kart Sonraki(IEnumerable<string> kullanilmis) => _kaynak.Sonraki(kullanilmis);
    public int Konum => _kaynak.Konum;
    public void Sifirla() { _kaynak.Sifirla(); YeniOturum(); }
    public void KonumaGit(int konum) { _kaynak.KonumaGit(konum); YeniOturum(); }
    public void Dispose()
    {
        lock (_kilit) { if (_kapali) return; _kapali = true; _hazir = null; _bekleyen = null; }
        _omur.Cancel();
        _ = KapatAsync();
    }
    private async Task KapatAsync()
    {
        try
        {
            await PlanlamaTamamlandi;
            foreach (var token in new[] { _sunucuOturumu, _oturum }.Where(s => s != null).Distinct())
                await _baglanti.HavuzIslemiAsync("kapat", new { oturum = token }, CancellationToken.None);
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException) { }
        finally { _baglanti.Dispose(); }
    }
}
