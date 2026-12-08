using System;
using System.Collections.Generic;
using System.Linq;

namespace Krallik.Hikaye;

public sealed record HikayeKrizOlayi(string Gosterge, int Sinir, int Donem, string KartId);
public sealed record HikayeKrizAnligi(Dictionary<string, int> Donemler, HikayeKrizOlayi[] Bekleyen,
    HikayeKrizOlayi Aktif, int BlokSayisi, bool OncekiKartKriz);

public sealed partial class HikayeOturumu
{
    private readonly Dictionary<string, int> _sinirDonemleri = new();
    private readonly List<HikayeKrizOlayi> _bekleyenKrizler = new();
    private HikayeKrizOlayi _aktifKriz;
    private int _blokKrizSayisi;
    private bool _oncekiKartKriz;

    private bool KrizKuyruguVar => _paket.Manifest.KrizPolitikasi == "kuyrukla";

    /// <summary>
    /// Bir gösterge 0'a her düştüğünde (zaten 0'dayken yeniden düşürülmesi dahil) bir kurtulma hakkı harcanır ve
    /// kriz kartı gelir. Her göstergenin bütün hikâye boyunca bu kadar hakkı vardır; bölüm başında yenilenmez.
    /// Hakkı bitmiş gösterge yeniden 0'a düşerse hükümdarlık çöker. 100 oyunu bitirmez.
    /// </summary>
    public const int KurtulmaHakki = 3;
    /// <summary>Hikâyenin bütün dallarını uçtan uca dolaşan içerik testleri yenilgiyi kapatır; oyunda hep açıktır.</summary>
    internal static bool YenilgiAcik = true;
    private readonly Dictionary<string, int> _kurtulmalar = new();
    public string YenilgiGostergesi { get; private set; }
    /// <summary>Bu bölüme girildiği andaki olay sayısı; "bölüm başından dene" kaydı buraya kadar yeniden oynar.</summary>
    public int BolumBasiGirdisi { get; private set; }
    public int KalanKurtulma(string gosterge) => KurtulmaHakki - _kurtulmalar.GetValueOrDefault(gosterge);

    private void KrizleriKuyrukla(IReadOnlyDictionary<string, int> farklar, IReadOnlyDictionary<string, int> etkiler)
    {
        if (!KrizKuyruguVar || SiyasiSon != null) return;
        for (int i = 0; i < Gostergeler.Siralama.Count; i++)
        {
            string gosterge = Gostergeler.Siralama[i];
            int simdi = _devlet[gosterge];
            bool sifiraDustu = simdi == 0 && etkiler.GetValueOrDefault(gosterge) < 0;
            if (farklar.GetValueOrDefault(gosterge) == 0 && !sifiraDustu) continue;
            _bekleyenKrizler.RemoveAll(o => o.Gosterge == gosterge && (o.Sinir != simdi || sifiraDustu));
            if (sifiraDustu)
            {
                if (KalanKurtulma(gosterge) <= 0)
                {
                    if (YenilgiAcik) YenilgiGostergesi ??= gosterge;
                    continue;
                }
                _kurtulmalar[gosterge] = _kurtulmalar.GetValueOrDefault(gosterge) + 1;
            }
            if (simdi is not (0 or 100)) continue;
            int donem = _sinirDonemleri[gosterge] = _sinirDonemleri.GetValueOrDefault(gosterge) + 1;
            string id = $"C{127 + 2 * i + (simdi == 100 ? 1 : 0)}";
            _bekleyenKrizler.Add(new(gosterge, simdi, donem, id));
        }
    }

    private HikayeKrizOlayi KrizSec()
    {
        if (!KrizKuyruguVar || _oncekiKartKriz || _blokKrizSayisi == 2 || SiyasiSon != null) return null;
        var normal = _plan[_konum];
        if (normal.BelirliTercih && Dugum.Kotalar.TryGetValue(normal.Konusan, out int hedef) &&
            _blokKota.GetValueOrDefault(normal.Konusan) < hedef)
            return null;

        var secim = _bekleyenKrizler.MinBy(o => o.KartId);
        if (secim == null) return null;
        _bekleyenKrizler.Remove(secim);
        _blokKrizSayisi++;
        return secim;
    }

    private string KrizKonusani(HikayeOzelKart kart)
    {
        if (_yasam[kart.Speaker] == "canli" && (kart.Id != "C128" || !OlayGerceklesti("c098_b")))
            return kart.Speaker;
        return _yasam["idris"] == "canli" ? "idris" : null;
    }

    private HikayeSecenek KrizSecenegi(HikayeOzelKart kart, HikayeYon yon)
    {
        var secimler = _oncekiDenge?.KrizSecenekleri[kart.Id] ?? kart.Options;
        var secim = secimler[(int)yon].Etki;
        if (_oncekiDenge == null && kart.Id == "C131" && yon == HikayeYon.Sag && R("savci") < 45)
            return secim with
            {
                DevletEtkisi = new() { ["para"] = 10, ["yonetim"] = -5 },
                Sonuc = "Savcı yeterli güvence bulamadığı için avans vermedi. Kemal, tüccarlarla ödemeleri takside bağladı."
            };
        if (kart.Id == "C133" && yon == HikayeYon.Sag)
        {
            bool muttefik = Oldu("c108_a") && R("batur") >= 65 ||
                Oldu("darbe_uzlasildi") && R("kutalmis") >= 65 && _yasam["kutalmis"] == "canli";
            return muttefik
                ? secim with { DevletEtkisi = new() { ["ordu"] = _oncekiDenge == null ? 20 : 10, ["yonetim"] = -5 } }
                : secim with { Sonuc = "Destek verebilecek bir müttefik yok. Sungur sivilleri güvenli bölgeye çeker." };
        }
        return secim;
    }
}
