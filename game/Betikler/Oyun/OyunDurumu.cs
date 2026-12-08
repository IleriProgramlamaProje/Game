using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Krallik;

public sealed class Gostergeler
{
    public static readonly IReadOnlyList<string> Siralama = Array.AsReadOnly(new[] { "yonetim", "halk", "para", "ordu" });
    public static string Ad(string anahtar) => anahtar switch
    {
        "yonetim" => "Yönetim", "halk" => "Halk", "para" => "Para", "ordu" => "Ordu",
        _ => throw new ArgumentException("Bilinmeyen gösterge")
    };
    private readonly Dictionary<string, int> _degerler = Siralama.ToDictionary(x => x, _ => 50);
    public IReadOnlyDictionary<string, int> Degerler => new ReadOnlyDictionary<string, int>(_degerler);
    public event Action<string, int> GostergeDegisti;
    public bool Sinirda => _degerler.Values.Any(x => x == 0 || x == 100);

    public static void EtkiyiDogrula(IReadOnlyDictionary<string, int> etki)
    {
        if (etki == null || etki.Count < 1 || etki.Count > 3 || !etki.Values.Any(v => v < 0) ||
            etki.Any(p => !Siralama.Contains(p.Key) || p.Value is not (-15 or -10 or -5 or 5 or 10 or 15)))
            throw new FormatException("Karar 1–3 geçerli etki ve en az bir düşüş içermeli (±5/10/15).");
    }
    public void Uygula(IReadOnlyDictionary<string, int> etki)
    {
        EtkiyiDogrula(etki); // Tamamını doğrulamadan hiçbir değeri değiştirme.
        foreach (var (anahtar, fark) in etki) _degerler[anahtar] = Math.Clamp(_degerler[anahtar] + fark, 0, 100);
        foreach (var anahtar in etki.Keys) GostergeDegisti?.Invoke(anahtar, _degerler[anahtar]);
    }

    /// <summary>Çarşı takası: kaynaktan bedel düşer, hedefe kazanç eklenir. Kurallar <see cref="Takas"/>'ta.</summary>
    internal void Takasla(string kaynak, string hedef)
    {
        _degerler[kaynak] -= Takas.Bedel;
        _degerler[hedef] += Takas.Kazanc;
        GostergeDegisti?.Invoke(kaynak, _degerler[kaynak]);
        GostergeDegisti?.Invoke(hedef, _degerler[hedef]);
    }
}

/// <summary>
/// Çarşıdaki dönüştürme: bir göstergeden 10 verip diğerine 4 alınır (her zaman zararlı).
/// Yılda bir kez yapılır; takas bir göstergeyi 0'a ya da 100'e götüremez, yani tek başına oyunu bitiremez.
/// </summary>
public static class Takas
{
    public const int Bedel = 10;
    public const int Kazanc = 4;
    public static readonly IReadOnlyList<(string Kaynak, string Hedef)> Ciftler = Array.AsReadOnly(new[]
    {
        ("para", "ordu"), ("para", "yonetim"), ("para", "halk"), ("yonetim", "para")
    });

    /// <summary>Takas yapılamıyorsa oyuncuya gösterilecek nedeni, yapılabiliyorsa null döndürür.</summary>
    public static string Engel(IReadOnlyDictionary<string, int> degerler, string kaynak, string hedef, bool buYilYapildi)
    {
        if (!Ciftler.Contains((kaynak, hedef))) return "Bu takas çarşıda yapılmıyor.";
        if (buYilYapildi) return "Bu yılın takas hakkı kullanıldı.";
        if (degerler[kaynak] - Bedel <= 0) return $"{Krallik.Gostergeler.Ad(kaynak)} vermeye yetmiyor.";
        if (degerler[hedef] + Kazanc >= 100) return $"{Krallik.Gostergeler.Ad(hedef)} zaten taşmak üzere.";
        return null;
    }
}

public sealed record TakasKaydi
{
    /// <summary>Takastan önce verilmiş karar sayısı; kayıt geri yüklenirken geçmiş bu sırayla yeniden oynanır.</summary>
    public required int KararSirasi { get; init; }
    public required string Kaynak { get; init; }
    public required string Hedef { get; init; }
}

public enum Asama { Acilis, Kart, Sonuc, Son }

public sealed class OyunDurumu
{
    public Gostergeler Gostergeler { get; } = new();
    public YilSayaci Zaman { get; }
    public int KararSayisi => Zaman.KararSayisi;
    public OyunDurumu(int kacKarardaBirYil = 5)
    {
        Zaman = new YilSayaci(kacKarardaBirYil);
    }
}

public sealed class OyunYoneticisi
{
    private readonly IKartKaynagi _kaynak;
    private readonly int _kacKarardaBirYil;
    private readonly List<KararKaydi> _kararlar = new();
    private readonly List<TakasKaydi> _takaslar = new();
    public IReadOnlyList<TakasKaydi> Takaslar => _takaslar.AsReadOnly();
    public bool BuYilTakasYapildi => Durum != null &&
        _takaslar.Any(t => t.KararSirasi / Durum.Zaman.KacKarardaBirYil == Durum.Zaman.TamamlananYil);
    public Asama Asama { get; private set; } = Asama.Acilis;
    public OyunDurumu Durum { get; private set; }
    public Kart AktifKart { get; private set; }
    public Secenek SonKarar { get; private set; }
    public long KartKimligi { get; private set; }
    public IReadOnlyList<string> SonAnahtarlari { get; private set; } = Array.Empty<string>();
    public OyunYoneticisi(IKartKaynagi kaynak, int kacKarardaBirYil = 5)
    {
        _kaynak = kaynak ?? throw new ArgumentNullException(nameof(kaynak));
        if (kacKarardaBirYil <= 0) throw new ArgumentOutOfRangeException(nameof(kacKarardaBirYil));
        _kacKarardaBirYil = kacKarardaBirYil;
    }
    /// <param name="baslangic">Destede başlanacak konum; her hükümdarlık aynı kartla açılmasın diye arayüz rastgele seçer.</param>
    /// <summary>Aras'ın hükümdarlığını baştan başlatır; oyunun tek hükümdarı odur.</summary>
    public void Baslat(int baslangic = 0)
    {
        _kaynak.Sifirla();
        if (baslangic > 0) _kaynak.KonumaGit(baslangic);
        _kararlar.Clear();
        _takaslar.Clear();
        Durum = new OyunDurumu(_kacKarardaBirYil);
        SonKarar = null;
        SonAnahtarlari = Array.Empty<string>();
        YeniKart();
    }
    public void AcilisaDon()
    {
        _kaynak.Sifirla();
        _kararlar.Clear();
        _takaslar.Clear();
        Durum = null;
        AktifKart = null;
        SonKarar = null;
        SonAnahtarlari = Array.Empty<string>();
        Asama = Asama.Acilis;
    }
    private void YeniKart()
    {
        AktifKart = _kaynak.Sonraki(_kararlar.Select(k => k.OlayId));
        KartKimligi++;
        Asama = Asama.Kart;
    }
    // Kimlik, eski karttan veya eski oturumdan gelen gecikmiş girdileri reddeder.
    public bool KararVer(bool sag, long kartKimligi)
    {
        if (Asama != Asama.Kart || kartKimligi != KartKimligi) return false;
        var secenek = sag ? AktifKart.Sag : AktifKart.Sol;
        Durum.Gostergeler.Uygula(secenek.Etki);
        _kararlar.Add(new KararKaydi { OlayId = AktifKart.OlayKimligi, Sag = sag, Etki = new(secenek.Etki) });
        SonKarar = secenek;
        Durum.Zaman.KarariSay();
        Asama = Asama.Sonuc;
        return true;
    }
    /// <summary>Kart ya da sonuç beklerken çarşıda takas. Kural dışıysa hiçbir şey değişmez.</summary>
    public string TakasEngeli(string kaynak, string hedef) =>
        Asama is not (Asama.Kart or Asama.Sonuc) || Durum == null ? "Şu an takas yapılamaz."
            : Takas.Engel(Durum.Gostergeler.Degerler, kaynak, hedef, BuYilTakasYapildi);

    public bool TakasYap(string kaynak, string hedef)
    {
        if (TakasEngeli(kaynak, hedef) != null) return false;
        Durum.Gostergeler.Takasla(kaynak, hedef);
        _takaslar.Add(new TakasKaydi { KararSirasi = Durum.KararSayisi, Kaynak = kaynak, Hedef = hedef });
        return true;
    }

    public bool DevamEt()
    {
        if (Asama != Asama.Sonuc) return false;
        SonAnahtarlari = SonKontrolu.Bul(Durum.Gostergeler);
        if (SonAnahtarlari.Count > 0) Asama = Asama.Son;
        else YeniKart();
        return true;
    }

    public OyunAnligi AnligiAl()
    {
        if (Durum == null) throw new InvalidOperationException("Henüz bir oturum başlamadı.");
        return new OyunAnligi
        {
            Asama = Asama, AktifOlay = AktifKart.Kopyala(),
            KararSayisi = Durum.KararSayisi, Yil = Durum.Zaman.TamamlananYil,
            YilOrani = Durum.Zaman.KacKarardaBirYil, KaynakKonumu = _kaynak.Konum,
            Gostergeler = new(Durum.Gostergeler.Degerler),
            Kararlar = _kararlar.Select(k => k with { Etki = new(k.Etki) }).ToArray(),
            Takaslar = _takaslar.Count == 0 ? null : _takaslar.ToArray()
        };
    }

    public void GeriYukle(OyunAnligi kayit, IReadOnlySet<string> roller)
    {
        var durum = kayit.Dogrula(roller);
        _kaynak.KonumaGit(kayit.KaynakKonumu);
        Durum = durum;
        AktifKart = kayit.AktifOlay.Kopyala();
        Asama = kayit.Asama;
        KartKimligi++;
        _kararlar.Clear();
        _kararlar.AddRange(kayit.Kararlar.Select(k => k with { Etki = new(k.Etki) }));
        _takaslar.Clear();
        if (kayit.Takaslar != null) _takaslar.AddRange(kayit.Takaslar);
        SonKarar = Asama is Asama.Sonuc or Asama.Son ? (_kararlar[^1].Sag ? AktifKart.Sag : AktifKart.Sol) : null;
        SonAnahtarlari = Asama == Asama.Son ? SonKontrolu.Bul(Durum.Gostergeler) : Array.Empty<string>();
    }
}
