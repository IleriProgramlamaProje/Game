using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace Krallik.Hikaye;

public static class HikayeKosulu
{
    private static readonly string[] Islemler = ["gte", "gt", "lte", "lt", "eq"];

    public readonly record struct Deger(BigInteger Pay, BigInteger Payda) : IComparable<Deger>
    {
        public int CompareTo(Deger diger) => (Pay * diger.Payda).CompareTo(diger.Pay * Payda);
        public static Deger operator -(Deger a, Deger b) =>
            new(a.Pay * b.Payda - b.Pay * a.Payda, a.Payda * b.Payda);
    }

    public static bool Bos(JsonElement json) => json.ValueKind == JsonValueKind.Undefined;

    public static bool Eslesir(JsonElement kosul, IReadOnlyDictionary<string, int> iliskiler)
    {
        var alanlar = Nesne(kosul);
        if (alanlar.Length == 1)
        {
            var alan = alanlar[0];
            if (alan.Name == "not") return !Eslesir(alan.Value, iliskiler);
            if (alan.Name is "all" or "any")
            {
                // Doğrulamada da tüm alt ifadeler okunur.
                var kararlar = Dizi(alan.Value).Select(k => Eslesir(k, iliskiler)).ToArray();
                return alan.Name == "all" ? kararlar.All(k => k) : kararlar.Any(k => k);
            }
        }
        var sol = alanlar.Where(a => !Islemler.Contains(a.Name)).ToArray();
        var sag = alanlar.Where(a => Islemler.Contains(a.Name)).ToArray();
        if (sol.Length != 1 || sag.Length != 1) throw new FormatException("Koşulda bir ifade ve bir karşılaştırma gerekli.");
        int fark = Ifade(sol[0], iliskiler).CompareTo(Puan(sag[0].Value, iliskiler));
        return sag[0].Name switch
        {
            "gte" => fark >= 0, "gt" => fark > 0, "lte" => fark <= 0, "lt" => fark < 0, _ => fark == 0
        };
    }

    public static Deger Puan(JsonElement ifade, IReadOnlyDictionary<string, int> iliskiler)
    {
        if (ifade.ValueKind == JsonValueKind.Number && ifade.TryGetInt32(out int sayi)) return new(sayi, 1);
        var alanlar = Nesne(ifade);
        if (alanlar.Length != 1) throw new FormatException("Tek bir ilişki ifadesi gerekli.");
        return Ifade(alanlar[0], iliskiler);
    }

    private static Deger Ifade(JsonProperty alan, IReadOnlyDictionary<string, int> iliskiler)
    {
        int Iliski(JsonElement id)
        {
            if (id.ValueKind != JsonValueKind.String || !iliskiler.TryGetValue(id.GetString(), out int deger))
                throw new FormatException($"Bilinmeyen ilişki kimliği: {id}");
            return deger;
        }
        if (alan.Name == "relationship") return new(Iliski(alan.Value), 1);
        if (alan.Name == "subtract")
        {
            var ifadeler = Dizi(alan.Value);
            if (ifadeler.Length != 2) throw new FormatException("subtract iki ifade almalı.");
            return Puan(ifadeler[0], iliskiler) - Puan(ifadeler[1], iliskiler);
        }
        if (alan.Name is not ("relationship_average" or "relationship_min" or "relationship_sum"))
            throw new FormatException($"Bilinmeyen ilişki ifadesi: {alan.Name}");
        var sayilar = Dizi(alan.Value).Select(Iliski).ToArray();
        return alan.Name == "relationship_min"
            ? new(sayilar.Min(), 1)
            : new(sayilar.Aggregate(BigInteger.Zero, (toplam, n) => toplam + n),
                alan.Name == "relationship_sum" ? 1 : sayilar.Length);
    }

    private static JsonProperty[] Nesne(JsonElement deger) =>
        deger.ValueKind == JsonValueKind.Object ? deger.EnumerateObject().ToArray() :
        throw new FormatException("Koşul nesnesi bekleniyor.");

    private static JsonElement[] Dizi(JsonElement deger) =>
        deger.ValueKind == JsonValueKind.Array && deger.GetArrayLength() > 0 ? deger.EnumerateArray().ToArray() :
        throw new FormatException("Koşul en az bir öğe bekliyor.");

    internal enum Kesisim { Ayrik, Ortak, Belirsiz }

    internal static Kesisim KesisimiBul(JsonElement a, JsonElement b,
        IReadOnlyDictionary<string, int> iliskiler, HikayeDenge denge)
    {
        if (KarsilastirmalarCelisiyor(a, b)) return Kesisim.Ayrik;
        if ((Bos(a) || Eslesir(a, iliskiler)) && (Bos(b) || Eslesir(b, iliskiler))) return Kesisim.Ortak;
        var araliklar = new Dictionary<string, (int Alt, int Ust)>(StringComparer.Ordinal);

        void KarakterleriEkle(JsonElement oge)
        {
            if (oge.ValueKind == JsonValueKind.String && iliskiler.ContainsKey(oge.GetString()))
                araliklar.TryAdd(oge.GetString(), (denge.Min, denge.Max));
            else if (oge.ValueKind == JsonValueKind.Object)
                foreach (var alan in oge.EnumerateObject()) KarakterleriEkle(alan.Value);
            else if (oge.ValueKind == JsonValueKind.Array)
                foreach (var deger in oge.EnumerateArray()) KarakterleriEkle(deger);
        }

        KarakterleriEkle(a);
        KarakterleriEkle(b);
        int kalan = 16_384;
        Kesisim Tara()
        {
            if (--kalan < 0) return Kesisim.Belirsiz;
            bool? ilk = Bos(a) ? true : AraliktaEslesir(a, araliklar);
            bool? ikinci = Bos(b) ? true : AraliktaEslesir(b, araliklar);
            if (ilk == false || ikinci == false) return Kesisim.Ayrik;
            if (ilk == true && ikinci == true) return Kesisim.Ortak;
            var parca = araliklar.MaxBy(e => (long)e.Value.Ust - e.Value.Alt);
            var (alt, ust) = parca.Value;
            int orta = (int)(alt + ((long)ust - alt) / 2);
            araliklar[parca.Key] = (alt, orta);
            var sol = Tara();
            araliklar[parca.Key] = (orta + 1, ust);
            var sag = sol == Kesisim.Ortak ? Kesisim.Ortak : Tara();
            araliklar[parca.Key] = (alt, ust);
            if (sag == Kesisim.Ortak) return Kesisim.Ortak;
            return sol == Kesisim.Ayrik && sag == Kesisim.Ayrik ? Kesisim.Ayrik : Kesisim.Belirsiz;
        }

        return Tara();
    }

    private static bool KarsilastirmalarCelisiyor(JsonElement a, JsonElement b)
    {
        var kurallar = new Dictionary<(string Sol, string Sag), int>();
        IEnumerable<JsonElement> Karsilastirmalar(JsonElement ifade)
        {
            if (Bos(ifade)) yield break;
            if (ifade.TryGetProperty("all", out var tumu))
            {
                foreach (var alt in tumu.EnumerateArray().SelectMany(Karsilastirmalar))
                    yield return alt;
            }
            else if (ifade.EnumerateObject().Count() == 2) yield return ifade;
        }

        foreach (var kural in Karsilastirmalar(a).Concat(Karsilastirmalar(b)))
        {
            var op = kural.EnumerateObject().Single(p => Islemler.Contains(p.Name));
            var alan = kural.EnumerateObject().Single(p => !Islemler.Contains(p.Name));
            string sol = JsonSerializer.Serialize(new Dictionary<string, JsonElement> { [alan.Name] = alan.Value });
            string sag = JsonSerializer.Serialize(op.Value);
            int isaret = op.Name switch { "lt" => 1, "lte" => 3, "eq" => 2, "gte" => 6, _ => 4 };
            if (string.CompareOrdinal(sol, sag) > 0)
            {
                (sol, sag) = (sag, sol);
                isaret = (isaret & 2) | ((isaret & 1) << 2) | ((isaret & 4) >> 2);
            }
            int ortak = kurallar.GetValueOrDefault((sol, sag), 7) & isaret;
            if (ortak == 0) return true;
            kurallar[(sol, sag)] = ortak;
        }
        return false;
    }

    private static bool? AraliktaEslesir(JsonElement kosul,
        IReadOnlyDictionary<string, (int Alt, int Ust)> araliklar)
    {
        var alanlar = Nesne(kosul);
        if (alanlar.Length == 1)
        {
            var alan = alanlar[0];
            if (alan.Name == "not") return !AraliktaEslesir(alan.Value, araliklar);
            var kararlar = Dizi(alan.Value).Select(k => AraliktaEslesir(k, araliklar)).ToArray();
            bool yeterli = alan.Name == "any";
            if (kararlar.Contains(yeterli)) return yeterli;
            return kararlar.All(k => k == !yeterli) ? !yeterli : null;
        }

        var sol = IfadeAraligi(alanlar.Single(a => !Islemler.Contains(a.Name)), araliklar);
        var karsilastirma = alanlar.Single(a => Islemler.Contains(a.Name));
        var sag = PuanAraligi(karsilastirma.Value, araliklar);
        int alt = sol.Alt.CompareTo(sag.Ust);
        int ust = sol.Ust.CompareTo(sag.Alt);

        return karsilastirma.Name switch
        {
            "gte" => alt >= 0 ? true : ust < 0 ? false : null,
            "gt" => alt > 0 ? true : ust <= 0 ? false : null,
            "lte" => ust <= 0 ? true : alt > 0 ? false : null,
            "lt" => ust < 0 ? true : alt >= 0 ? false : null,
            _ => alt == 0 && ust == 0 ? true : alt > 0 || ust < 0 ? false : null
        };
    }

    private static (Deger Alt, Deger Ust) PuanAraligi(JsonElement ifade,
        IReadOnlyDictionary<string, (int Alt, int Ust)> araliklar)
    {
        if (ifade.ValueKind != JsonValueKind.Number) return IfadeAraligi(Nesne(ifade).Single(), araliklar);
        var deger = new Deger(ifade.GetInt32(), 1);
        return (deger, deger);
    }

    private static (Deger Alt, Deger Ust) IfadeAraligi(JsonProperty alan,
        IReadOnlyDictionary<string, (int Alt, int Ust)> araliklar)
    {
        if (alan.Name == "subtract")
        {
            var ifadeler = Dizi(alan.Value);
            var sol = PuanAraligi(ifadeler[0], araliklar);
            var sag = PuanAraligi(ifadeler[1], araliklar);
            return (sol.Alt - sag.Ust, sol.Ust - sag.Alt);
        }
        if (alan.Name == "relationship")
        {
            var (alt, ust) = araliklar[alan.Value.GetString()];
            return (new(alt, 1), new(ust, 1));
        }
        var grup = Dizi(alan.Value).Select(k => araliklar[k.GetString()]).ToArray();
        if (alan.Name == "relationship_min") return (new(grup.Min(k => k.Alt), 1), new(grup.Min(k => k.Ust), 1));
        int payda = alan.Name == "relationship_sum" ? 1 : grup.Length;
        return (new(grup.Aggregate(BigInteger.Zero, (toplam, k) => toplam + k.Alt), payda),
            new(grup.Aggregate(BigInteger.Zero, (toplam, k) => toplam + k.Ust), payda));
    }

    public static string Hedef(HikayeDugum dugum, IReadOnlyDictionary<string, int> iliskiler,
        Func<HikayeGecmisKosulu, bool> gecmisUygun = null)
    {
        var adaylar = dugum.Dallar.Where(d => (d.GerekliGecmis == null || gecmisUygun?.Invoke(d.GerekliGecmis) == true) &&
            (Bos(d.Kosul) || Eslesir(d.Kosul, iliskiler)));
        if (dugum.Strateji == "argmax")
            adaylar = adaylar.OrderByDescending(d => Puan(d.Puan, iliskiler))
                .ThenByDescending(d => Bos(d.EsitlikPuani) ? new Deger(0, 1) : Puan(d.EsitlikPuani, iliskiler))
                .ThenBy(d => d.Oncelik);
        return adaylar.FirstOrDefault()?.Hedef ?? dugum.Fallback;
    }
}
