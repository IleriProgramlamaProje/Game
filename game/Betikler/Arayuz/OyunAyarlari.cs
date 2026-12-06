using Godot;
using System.Collections.Generic;

/// <summary>
/// Ses düzeyi, müzik, titreşim ve tam ekran tercihini <c>user://ayarlar.cfg</c> içinde saklar ve uygular.
/// Oyun ilk menüyü açtığında bir kez yüklenir; Ayarlar ekranı her değişiklikte kaydeder.
/// </summary>
public static class OyunAyarlari
{
    public const string Dosya = "user://ayarlar.cfg";
    private const string Bolum = "ayarlar";
    private static bool _yuklendi;

    /// <summary>0–100 arası ana ses düzeyi.</summary>
    public static int SesDuzeyi { get; private set; } = 70;
    public static bool TamEkran { get; private set; }
    public static bool Muzik { get; private set; } = true;
    public static bool Titresim { get; private set; } = true;

    /// <summary>Ana sesin altındaki kanallar: arka plan müziği, rüzgâr/yağmur, harf sesi ve diğer efektler.</summary>
    public const string MuzikKanali = "Muzik", OrtamKanali = "Ortam", YaziKanali = "Yazi", EfektKanali = "Efekt";
    public static readonly string[] Kanallar = [MuzikKanali, OrtamKanali, YaziKanali, EfektKanali];
    private static readonly Dictionary<string, int> _kanalDuzeyleri = new()
    {
        [MuzikKanali] = 80, [OrtamKanali] = 100, [YaziKanali] = 100, [EfektKanali] = 100,
    };

    /// <summary>Kanalın 0–100 arası düzeyi; ana ses düzeyiyle çarpılarak duyulur.</summary>
    public static int KanalDuzeyi(string kanal) => _kanalDuzeyleri[kanal];

    /// <summary>Titreşim yalnız telefonda anlamlıdır.</summary>
    public static bool TitresimDesteklenir => OS.HasFeature("mobile");

    /// <summary>Tam ekran yalnız masaüstünde anlamlıdır; telefonda uygulama zaten tam ekrandır.</summary>
    public static bool TamEkranDesteklenir => !OS.HasFeature("mobile") && !OS.HasFeature("web") && DisplayServer.GetName() != "headless";

    public static void IlkKezUygula()
    {
        if (_yuklendi) return;
        _yuklendi = true;
        var dosya = new ConfigFile();
        if (dosya.Load(Dosya) == Error.Ok)
        {
            SesDuzeyi = Mathf.Clamp((int)dosya.GetValue(Bolum, "ses", SesDuzeyi), 0, 100);
            TamEkran = (bool)dosya.GetValue(Bolum, "tam_ekran", TamEkran);
            Muzik = (bool)dosya.GetValue(Bolum, "muzik", Muzik);
            Titresim = (bool)dosya.GetValue(Bolum, "titresim", Titresim);
            foreach (string kanal in Kanallar)
                _kanalDuzeyleri[kanal] = Mathf.Clamp((int)dosya.GetValue(Bolum, "kanal_" + kanal.ToLowerInvariant(), _kanalDuzeyleri[kanal]), 0, 100);
        }
        KanallariKur();
        SesiUygula();
        if (TamEkran) EkraniUygula();
    }

    public static void SesiAyarla(int duzey)
    {
        SesDuzeyi = Mathf.Clamp(duzey, 0, 100);
        SesiUygula();
        Kaydet();
    }

    public static void TamEkraniAyarla(bool tamEkran)
    {
        TamEkran = tamEkran;
        EkraniUygula();
        Kaydet();
    }

    public static void KanalDuzeyiniAyarla(string kanal, int duzey)
    {
        _kanalDuzeyleri[kanal] = Mathf.Clamp(duzey, 0, 100);
        KanaliUygula(kanal);
        Kaydet();
    }

    /// <summary>Eksik kanalları Master'a bağlı olarak oluşturur; sahneler sesleri bu kanallara yollar.</summary>
    private static void KanallariKur()
    {
        foreach (string kanal in Kanallar)
        {
            if (AudioServer.GetBusIndex(kanal) < 0)
            {
                AudioServer.AddBus();
                int yeni = AudioServer.BusCount - 1;
                AudioServer.SetBusName(yeni, kanal);
                AudioServer.SetBusSend(yeni, "Master");
            }
            KanaliUygula(kanal);
        }
    }

    private static void KanaliUygula(string kanal)
    {
        int indeks = AudioServer.GetBusIndex(kanal);
        if (indeks < 0) return;
        int duzey = _kanalDuzeyleri[kanal];
        AudioServer.SetBusMute(indeks, duzey == 0);
        AudioServer.SetBusVolumeDb(indeks, Mathf.LinearToDb(Mathf.Max(duzey, 1) / 100f));
    }

    public static void MuzigiAyarla(bool acik)
    {
        Muzik = acik;
        MuzikCalar.Ornek?.Uygula();
        Kaydet();
    }

    public static void TitresimiAyarla(bool acik)
    {
        Titresim = acik;
        Kaydet();
    }

    /// <summary>Titreşim açıksa ve cihaz destekliyorsa telefonu kısa süre titretir.</summary>
    public static void Titret(int milisaniye, float guc = -1)
    {
        if (Titresim && TitresimDesteklenir) Input.VibrateHandheld(milisaniye, guc);
    }

    private static void SesiUygula()
    {
        int ana = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusMute(ana, SesDuzeyi == 0);
        AudioServer.SetBusVolumeDb(ana, Mathf.LinearToDb(SesDuzeyi / 100f));
    }

    private static void EkraniUygula()
    {
        if (!TamEkranDesteklenir) return;
        DisplayServer.WindowSetMode(TamEkran ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    private static void Kaydet()
    {
        var dosya = new ConfigFile();
        dosya.SetValue(Bolum, "ses", SesDuzeyi);
        dosya.SetValue(Bolum, "tam_ekran", TamEkran);
        dosya.SetValue(Bolum, "muzik", Muzik);
        dosya.SetValue(Bolum, "titresim", Titresim);
        foreach (string kanal in Kanallar)
            dosya.SetValue(Bolum, "kanal_" + kanal.ToLowerInvariant(), _kanalDuzeyleri[kanal]);
        var hata = dosya.Save(Dosya);
        if (hata != Error.Ok) GD.PushWarning($"Ayarlar kaydedilemedi: {hata}");
    }
}
