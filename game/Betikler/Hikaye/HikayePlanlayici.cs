using System;
using System.Collections.Generic;
using System.Linq;

namespace Krallik.Hikaye;

internal static class HikayePlanlayici
{
    private static IEnumerable<Kart> Adaylar(HikayePaketi paket, HikayeDugum d)
    {
        var havuz = paket.Havuzlar[d.Havuz];
        return paket.Kartlar.Where(k => havuz.Roller.Contains(k.Konusan) &&
            (havuz.Konular.Length == 0 || havuz.Konular.Contains(k.Konu)) &&
            !(havuz.KacinilanKonular ?? []).Contains(k.Konu));
    }

    internal static string Grup(Kart k) => k.OlayGrubu == null ? "kart:" + k.OlayKimligi : "grup:" + k.OlayGrubu;

    internal static void KaynakDogrula(HikayePaketi paket, HikayeDugum dugum)
    {
        var adaylar = Adaylar(paket, dugum).ToArray();
        HikayePaketi.Sart(adaylar.Select(Grup).Distinct().Count() >= dugum.KartSayisi &&
            dugum.Kotalar.All(k => adaylar.Where(a => a.Konusan == k.Key && a.BelirliTercih)
                .Select(Grup).Distinct().Count() >= k.Value),
            $"{dugum.Id}: havuz kart sayısını veya belirli tercih kotasını karşılayamıyor.");
        var yasam = paket.Karakterler.ToDictionary(k => k.Key, k => k.Value.BaslangicDurumu);
        if (paket.Roller.Values.All(k => yasam[k.Id] == "canli"))
            Planla(paket, dugum, 0, new HashSet<string>(), null, yasam);
    }

    internal static Kart[] Planla(HikayePaketi paket, HikayeDugum dugum, ulong seed,
        IReadOnlySet<string> kullanilan, string sonRol, IReadOnlyDictionary<string, string> yasam)
    {
        var adaylar = Adaylar(paket, dugum).Where(k => yasam[paket.Roller[k.Konusan].Id] == "canli" &&
            !kullanilan.Contains(Grup(k))).ToArray();
        var sans = seed;
        for (int i = adaylar.Length - 1; i > 0; i--)
        {
            int j = (int)(Rastgele(ref sans) % (ulong)(i + 1));
            (adaylar[i], adaylar[j]) = (adaylar[j], adaylar[i]);
        }
        var secilen = new List<Kart>();
        var oncelikliKonular = (paket.Havuzlar[dugum.Havuz].OncelikliKonular ?? []).ToHashSet(StringComparer.Ordinal);
        var kalan = new Dictionary<string, int>(dugum.Kotalar);
        var gruplar = new HashSet<string>();
        // Her adımda kotayı tehlikeye atan kartlar elenir. Sınırlı arama açık veri hatasıyla biter.
        int deneme = 100_000;
        bool Sec(string onceki)
        {
            int yuva = dugum.KartSayisi - secilen.Count;
            int eksik = kalan.Values.Sum();
            if (yuva == 0) return eksik == 0;
            if (deneme-- <= 0) return false;
            var uygun = adaylar.Where(k => !gruplar.Contains(Grup(k))).ToArray();
            if (uygun.Select(Grup).Distinct().Count() < yuva ||
                kalan.Any(e => e.Value > 0 &&
                    uygun.Where(k => k.Konusan == e.Key && k.BelirliTercih).Select(Grup).Distinct().Count() < e.Value))
                return false;
            bool KotayaSayilir(Kart k) => k.BelirliTercih && kalan.GetValueOrDefault(k.Konusan) > 0;
            foreach (var kart in uygun.Where(k => k.Konusan != onceki && (yuva > eksik || KotayaSayilir(k)))
                .OrderByDescending(KotayaSayilir).ThenByDescending(k => oncelikliKonular.Contains(k.Konu)))
            {
                bool kota = KotayaSayilir(kart);
                if (kota) kalan[kart.Konusan]--;
                gruplar.Add(Grup(kart));
                secilen.Add(kart);
                if (Sec(kart.Konusan)) return true;
                secilen.RemoveAt(secilen.Count - 1);
                gruplar.Remove(Grup(kart));
                if (kota) kalan[kart.Konusan]++;
                if (deneme <= 0) return false;
            }
            return false;
        }

        if (!Sec(sonRol))
        {
            if (paket.Manifest.KrizPolitikasi == "kuyrukla")
                return EsnekPlanla(adaylar, dugum.KartSayisi, dugum.Kotalar, sonRol, oncelikliKonular);
            throw new FormatException($"{dugum.Id}: canlı rollerle tekrarsız kart sırası ve belirli tercih kotaları sağlanamadı.");
        }
        return secilen.ToArray();
    }

    private static Kart[] EsnekPlanla(Kart[] adaylar, int kartSayisi, Dictionary<string, int> kotalar, string sonRol,
        IReadOnlySet<string> oncelikliKonular)
    {
        var kullanilan = new HashSet<string>();
        var secilen = new List<Kart>();
        var kalan = new Dictionary<string, int>(kotalar);
        while (secilen.Count < kartSayisi)
        {
            bool Kota(Kart k) => k.BelirliTercih && kalan.GetValueOrDefault(k.Konusan) > 0;
            var secim = adaylar.Where(k => k.Konusan != sonRol && !kullanilan.Contains(Grup(k)))
                .OrderByDescending(Kota).ThenByDescending(k => oncelikliKonular.Contains(k.Konu)).FirstOrDefault();
            if (secim == null) break;
            if (Kota(secim)) kalan[secim.Konusan]--;
            kullanilan.Add(Grup(secim));
            secilen.Add(secim);
            sonRol = secim.Konusan;
        }
        return secilen.ToArray();
    }

    internal static ulong Rastgele(ref ulong durum)
    {
        unchecked
        {
            ulong z = durum += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
