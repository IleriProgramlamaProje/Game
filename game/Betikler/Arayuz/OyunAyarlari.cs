using System;
using Godot;

/// <summary>
/// Ayarlardan ayrı ayrı açılıp kısılabilen ses türleri. Rüzgâr dışında her tür kendi ses kanalında çalar; rüzgâr
/// ortam kanalında çalar ve düzeyi yalnız rüzgâr katmanlarının kazancıdır.
/// </summary>
public enum SesTuru { Genel, Muzik, Ortam, Ruzgar, Efekt, Yazi }

/// <summary>
/// Ses düzeyleri ve tam ekran tercihini <c>user://ayarlar.cfg</c> içinde saklar ve uygular.
/// Oyun ilk menüyü açtığında bir kez yüklenir; Ayarlar ekranı her değişiklikte kaydeder.
/// Genel ses ana kanalı (Master), diğer türler ana kanala akan kendi kanallarını ölçekler.
/// </summary>
public static class OyunAyarlari
{
    public const string Dosya = "user://ayarlar.cfg";
    private const string Bolum = "ayarlar";
    private static bool _yuklendi;

    public static readonly SesTuru[] SesTurleri = Enum.GetValues<SesTuru>();
    private static readonly int[] Duzeyler = { 85, 100, 100, 100, 100, 100 };

    /// <summary>
    /// Kayıtlı düzeylerin ölçeği. 1: düzey doğrudan genlikti (%50 yalnız −6 dB). 2: düzeyin karesi genliktir
    /// (<see cref="KazancDb"/>). Eski dosyadaki düzeyler yüklenirken aynı sesi verecek biçimde çevrilir.
    /// </summary>
    private const int Olcek = 2;

    /// <summary>0–100 arası genel ses düzeyi.</summary>
    public static int SesDuzeyi => Duzey(SesTuru.Genel);
    public static bool TamEkran { get; private set; }

    /// <summary>Tam ekran yalnız masaüstünde anlamlıdır; telefonda uygulama zaten tam ekrandır.</summary>
    public static bool TamEkranDesteklenir => !OS.HasFeature("mobile") && !OS.HasFeature("web") && DisplayServer.GetName() != "headless";

    /// <summary>0–100 arası ses türü düzeyi.</summary>
    public static int Duzey(SesTuru tur) => Duzeyler[(int)tur];

    /// <summary>Ana kanala akan kendi kanalı olan tür. Genel ses ana kanalın kendisidir, rüzgâr ortam kanalındadır.</summary>
    public static bool KendiKanali(SesTuru tur) => tur is SesTuru.Muzik or SesTuru.Ortam or SesTuru.Efekt or SesTuru.Yazi;

    /// <summary>Rüzgâr katmanlarına eklenecek kazanç (dB); rüzgâr kapalıysa <c>null</c>.</summary>
    public static float? RuzgarKazanciDb => Duzey(SesTuru.Ruzgar) == 0 ? null : KazancDb(Duzey(SesTuru.Ruzgar));

    /// <summary>
    /// Kaydırıcı düzeyinin (0–100) kazancı. Kulak yüksekliği logaritmik duyar; genlik düzeyin karesi olunca
    /// kaydırıcının her yeri işe yarar: %70 yaklaşık −6 dB, %50 −12 dB, %25 −24 dB, %10 −40 dB.
    /// </summary>
    public static float KazancDb(int duzey) => duzey <= 0 ? -80 : Mathf.LinearToDb(Mathf.Pow(Mathf.Min(duzey, 100) / 100f, 2));

    /// <summary>Eski (doğrudan genlik) ölçekteki düzeyi yeni ölçekte aynı sesi veren düzeye çevirir; kaydırıcının 5'lik adımına oturur.</summary>
    internal static int EskiOlcektenCevir(int eski) =>
        eski <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(eski / 100f) * 20) * 5, 5, 100);

    public static string Kanal(SesTuru tur) => tur switch
    {
        SesTuru.Muzik => "Muzik",
        SesTuru.Ortam or SesTuru.Ruzgar => "Ortam",
        SesTuru.Efekt => "Efekt",
        SesTuru.Yazi => "Yazi",
        _ => "Master",
    };

    public static string TurAdi(SesTuru tur) => tur switch
    {
        SesTuru.Muzik => "Müzik",
        SesTuru.Ortam => "Ortam sesleri",
        SesTuru.Ruzgar => "Rüzgâr",
        SesTuru.Efekt => "Sahne efektleri",
        SesTuru.Yazi => "Yazı sesi",
        _ => "Genel ses",
    };

    public static string TurAciklamasi(SesTuru tur) => tur switch
    {
        SesTuru.Muzik => "Menü, sahne ve kart ekranı müzikleri",
        SesTuru.Ortam => "Kuşlar, su, ateş, kalabalık, çarşı ve düğün",
        SesTuru.Ruzgar => "Esinti, sert rüzgâr ve duvar ardı uğultu",
        SesTuru.Efekt => "Kapı, nal, yüzük, kılıç gibi eylem sesleri",
        SesTuru.Yazi => "Sinematik altyazılarının tıkırtısı",
        _ => "Bütün seslerin ortak düzeyi",
    };

    private static string Anahtar(SesTuru tur) => tur == SesTuru.Genel ? "ses" : "ses_" + tur.ToString().ToLowerInvariant();

    public static void IlkKezUygula()
    {
        if (_yuklendi) return;
        _yuklendi = true;
        var dosya = new ConfigFile();
        if (dosya.Load(Dosya) == Error.Ok)
        {
            bool eski = (int)dosya.GetValue(Bolum, "olcek", 1) < Olcek;
            foreach (var tur in SesTurleri)
            {
                if (!dosya.HasSectionKey(Bolum, Anahtar(tur))) continue;
                int duzey = Mathf.Clamp((int)dosya.GetValue(Bolum, Anahtar(tur)), 0, 100);
                Duzeyler[(int)tur] = eski ? EskiOlcektenCevir(duzey) : duzey;
            }
            TamEkran = (bool)dosya.GetValue(Bolum, "tam_ekran", TamEkran);
            if (eski) Kaydet();
        }
        SesiUygula();
        if (TamEkran) EkraniUygula();
    }

    public static void SesiAyarla(int duzey) => SesiAyarla(SesTuru.Genel, duzey);

    public static void SesiAyarla(SesTuru tur, int duzey)
    {
        Duzeyler[(int)tur] = Mathf.Clamp(duzey, 0, 100);
        KanallariKur();
        KanalaUygula(tur);
        Kaydet();
    }

    public static void TamEkraniAyarla(bool tamEkran)
    {
        TamEkran = tamEkran;
        EkraniUygula();
        Kaydet();
    }

    /// <summary>Ses türünün kanal adı; kanal yoksa önce kurulur. Ses çalan her oynatıcı kanalını buradan alır.</summary>
    public static string KanaliKur(SesTuru tur)
    {
        KanallariKur();
        return Kanal(tur);
    }

    /// <summary>
    /// Müzik, ortam, efekt ve yazı kanallarını ana kanalın hemen arkasına kurar. Sonradan eklenen kanallar (sinematiğin
    /// hatıra kanalı gibi) bunlara akabilsin diye hep onlardan önce dururlar.
    /// </summary>
    public static void KanallariKur()
    {
        foreach (var tur in SesTurleri)
        {
            if (!KendiKanali(tur) || AudioServer.GetBusIndex(Kanal(tur)) >= 0) continue;
            AudioServer.AddBus(1);
            AudioServer.SetBusName(1, Kanal(tur));
            AudioServer.SetBusSend(1, "Master");
            KanalaUygula(tur);
        }
        SinirlayiciyiKur();
    }

    /// <summary>
    /// Ana kanalın sonunda güvenlik sınırlayıcısı: müzik, ortam ve efektler aynı anda tepe yapınca ses kırpılıp
    /// cızırdamasın. Olağan düzeylerde hiç devreye girmez.
    /// </summary>
    private static void SinirlayiciyiKur()
    {
        int ana = AudioServer.GetBusIndex("Master");
        for (int i = 0; i < AudioServer.GetBusEffectCount(ana); i++)
            if (AudioServer.GetBusEffect(ana, i) is AudioEffectHardLimiter) return;
        AudioServer.AddBusEffect(ana, new AudioEffectHardLimiter { CeilingDb = -.5f, PreGainDb = 0, Release = .1f });
    }

    private static void SesiUygula()
    {
        KanallariKur();
        foreach (var tur in SesTurleri) KanalaUygula(tur);
    }

    private static void KanalaUygula(SesTuru tur)
    {
        if (tur != SesTuru.Genel && !KendiKanali(tur)) return;
        int kanal = AudioServer.GetBusIndex(Kanal(tur));
        if (kanal < 0) return;
        AudioServer.SetBusMute(kanal, Duzey(tur) == 0);
        AudioServer.SetBusVolumeDb(kanal, KazancDb(Duzey(tur)));
    }

    private static void EkraniUygula()
    {
        if (!TamEkranDesteklenir) return;
        DisplayServer.WindowSetMode(TamEkran ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    private static void Kaydet()
    {
        var dosya = new ConfigFile();
        foreach (var tur in SesTurleri) dosya.SetValue(Bolum, Anahtar(tur), Duzey(tur));
        dosya.SetValue(Bolum, "olcek", Olcek);
        dosya.SetValue(Bolum, "tam_ekran", TamEkran);
        var hata = dosya.Save(Dosya);
        if (hata != Error.Ok) GD.PushWarning($"Ayarlar kaydedilemedi: {hata}");
    }
}
