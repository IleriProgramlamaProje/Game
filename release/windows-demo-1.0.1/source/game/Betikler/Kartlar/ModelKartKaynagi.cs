using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Krallik;

/// <summary>Tek bir asenkron isteği hazırlar; senkron seçim yedekli kaynağa devredilir.</summary>
public sealed class ModelKartKaynagi : IKartKaynagi, IDisposable
{
    private readonly PythonBaglantisi _baglanti;
    private readonly YedekliKartKaynagi _kaynak;
    private readonly IReadOnlySet<string> _roller;
    private string _hazir;
    private int _bekliyor;
    public ModelKartKaynagi(IKartKaynagi yerel, PythonBaglantisi baglanti, IReadOnlySet<string> roller)
    {
        _baglanti = baglanti;
        _roller = roller;
        _kaynak = new YedekliKartKaynagi(yerel, () => { var s = _hazir; _hazir = null; return s; }, roller, true);
    }
    public async Task HazirlaAsync(Gostergeler durum, string konu, string konusan, CancellationToken iptal)
    {
        if (Interlocked.CompareExchange(ref _bekliyor, 1, 0) != 0) return;
        _hazir = null;
        try
        {
            string json = await _baglanti.KartIsteAsync(durum, konu, konusan, iptal);
            if (json == null) return;
            try
            {
                var kart = YedekDeste.MetindenOlayYukle(json, _roller);
                if (kart.Konusan == konusan && (kart.Kaynak == "model" || kart.Kaynak == "altin_set")) _hazir = json;
            }
            catch (FormatException) { }
        }
        finally { Interlocked.Exchange(ref _bekliyor, 0); }
    }
    public Kart Sonraki() => _kaynak.Sonraki();
    public Kart Sonraki(IEnumerable<string> kullanilmisOlaylar) => _kaynak.Sonraki(kullanilmisOlaylar);
    public int Konum => _kaynak.Konum;
    public void KonumaGit(int konum) => _kaynak.KonumaGit(konum);
    public void Sifirla() => _kaynak.Sifirla();
    public void Dispose() => _baglanti.Dispose();
}
