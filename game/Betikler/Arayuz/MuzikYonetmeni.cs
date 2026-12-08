using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

internal sealed record MuzikParcasi(bool Dongu, float Db, string Yedek);
/// <summary>
/// Sahne içi müzik geçişi. Sinematikte anlatım satırları altyazı olmadığından anlatımdaki anlar saniyeyle
/// (<c>an</c>), konuşma satırları metinle (<c>metin</c>) işaretlenir.
/// </summary>
internal sealed record MuzikIsareti(string Metin, float? An, string[] Parca, string Vurgu, float? Gecis);
/// <summary>
/// Sahnenin müziği. <c>Db</c>, müziği o sahnenin ortam sesine göre dengeler: kalabalık avluda biraz yükselir,
/// sessiz odada biraz alçalır (araclar/ses/muzik_dengele.py hesaplar).
/// </summary>
internal sealed record SahneMuzigi(string[] Parca, string Vurgu, float? Gecikme, string[] Ardindan, MuzikIsareti[] Isaretler,
    float? Db);
internal sealed record KartDalgasiAyari(float Db, float[] Muzik, float[] Sessizlik, float[] IlkSessizlik, float Acilis, float Kapanis);
internal sealed record BolumMuzigi(string Acilis, Dictionary<string, string[]> Kart);
internal sealed record HikayesizMuzik(string[] Kart, Dictionary<string, string> Sonlar);
internal sealed record MuzikVerisi(float Gecis, float BolumGecikmesi, KartDalgasiAyari KartDalgasi,
    Dictionary<string, string[]> Ekranlar, Dictionary<string, BolumMuzigi> Bolumler, HikayesizMuzik Hikayesiz,
    string Kriz, Dictionary<string, MuzikParcasi> Parcalar, Dictionary<string, SahneMuzigi> Sahneler);

/// <summary>
/// Oyunun müziği. Sahne değişse de susmasın diye ağacın köküne bir kez eklenir ve oyun boyunca yaşar.
/// Bir "yatak" (sahnenin ya da ekranın parçaları, katman katman) çapraz geçişle çalar; aynı yatak istenirse
/// kesilmez. Kart ekranında müzik dalga dalga gelir: bir süre çalar, sonra yalnız ortam sesi kalır. Vurgular
/// (bölüm açılışı, mühür, kriz, son) yatağın üstünde tek sefer çalar. Dosyası olmayan parça (henüz üretilmemiş
/// Suno parçası) sessizce atlanır. Veri: <c>res://Veri/muzik.json</c>; ayrıntı: docs/muzik_plani.md.
/// </summary>
public partial class MuzikYonetmeni : Node
{
    internal const string VeriYolu = "res://Veri/muzik.json";
    internal const string KodKlasoru = "res://Assets/muzik/kod/";
    internal const string SunoKlasoru = "res://Assets/muzik/suno/";
    private static MuzikVerisi _veri;
    private static MuzikYonetmeni _ornek;
    private static readonly Dictionary<string, AudioStream> Akislar = new();
    /// <summary>Dosyalar oyun sürerken değişmez; her karede diske sorulmasın.</summary>
    private static readonly Dictionary<string, string> CalinabilirOnbellegi = new();

    internal static MuzikVerisi Veri => _veri ??= JsonSerializer.Deserialize<MuzikVerisi>(
        FileAccess.GetFileAsString(VeriYolu),
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });

    private sealed class Katman
    {
        public string Ad;
        public AudioStreamPlayer Oynatici;
        public float Kazanc, Hedef, Hiz;
        /// <summary>Parçanın düzeyi; sahne değişip düzey farklılaşınca sıçramadan <see cref="HedefDb"/>'ye kayar.</summary>
        public float Db, HedefDb, DbHiz;
        /// <summary>Çalmaya başlayacağı saniye; oynatıcı ağaca girince bir sonraki karede başlar.</summary>
        public float? Baslangic;
        public bool Suruyor => Oynatici.Playing || Baslangic != null;
    }

    /// <summary>Tek seferlik vurgu; menüye dönülürken ya da müzik susarken kesilmez, söner.</summary>
    private sealed class VurguSesi
    {
        public AudioStreamPlayer Oynatici;
        public float Db, Kazanc, Hiz;
    }

    private enum DalgaEvresi { Yok, Sessiz, Caliyor }

    /// <summary>
    /// Sahne efekti çalarken müzik kısa bir süre kısılır (efekt kanalından beslenen sıkıştırıcı). Eşik, efekt kanalının
    /// ham düzeyine göredir; vurucu bir efekt (tepe −12 dBFS) müziği yaklaşık 4 dB kısar, yumuşak olanlar daha az.
    /// </summary>
    internal const float KismaEsigiDb = -22, KismaOrani = 1.25f;
    internal const int SuzgecSirasi = 0, KismaSirasi = 1;

    private readonly Dictionary<string, Katman> _katmanlar = new();
    private readonly List<(string Ad, float Db)> _bekleyenVurgular = new();
    private readonly List<VurguSesi> _vurgular = new();
    private readonly RandomNumberGenerator _zar = new();
    private string[] _yatak = [];
    private string[] _ardindan;
    private float _yatakDb, _sahneDb;
    private int _efektDuzeyi = -1;
    private (string[] Parcalar, float Gecis, float Db, double An)? _bekleyenYatak;
    private string _sahne;
    private float _sahneZamani;
    private string[] _dalgaAdaylari;
    private DalgaEvresi _dalga;
    private double _dalgaSonu;
    private string _sonDalga;
    private double _saat;

    /// <summary>Çalan ya da çalmak üzere olan yatağın parçaları (dosyası olmayanlar dahil).</summary>
    internal IReadOnlyList<string> Yatak => _bekleyenYatak?.Parcalar ?? _yatak;
    internal string Sahne => _sahne;
    internal bool DalgaAcik => _dalga != DalgaEvresi.Yok;
    internal bool DalgaCaliyor => _dalga == DalgaEvresi.Caliyor;
    internal IReadOnlyList<string> DalgaAdaylari => _dalgaAdaylari ?? [];
    internal IReadOnlyDictionary<string, float> Kazanclar => _katmanlar.ToDictionary(k => k.Key, k => k.Value.Kazanc);
    internal IEnumerable<AudioStreamPlayer> Oynaticilar =>
        _katmanlar.Values.Select(k => k.Oynatici).Concat(_vurgular.Select(v => v.Oynatici));
    internal IReadOnlyDictionary<string, float> Duzeyler => _katmanlar.ToDictionary(k => k.Key, k => k.Value.Db);
    internal List<string> CalanVurgular { get; } = new();

    /// <summary>
    /// Şu an duyulan bir müzik var mı. Ayarlardaki müzik kaydırıcısı, çalan müzik varsa üstüne ayrıca örnek çalmaz:
    /// kaydırıcının etkisi çalan müzikte duyulur.
    /// </summary>
    internal static bool Duyuluyor => _ornek != null && IsInstanceValid(_ornek) && _ornek.DuyulanVar;

    internal bool DuyulanVar => _katmanlar.Values.Any(k => k.Oynatici.Playing && k.Kazanc > .3f) ||
        _vurgular.Any(v => v.Oynatici.Playing && v.Kazanc > .3f);

    /// <summary>Kökteki tek yönetmen; yoksa kurulur. Kök çocuk eklerken meşgul olabileceği için ekleme ertelenir.</summary>
    public static MuzikYonetmeni Bul(Node herhangi)
    {
        if (_ornek != null && IsInstanceValid(_ornek)) return _ornek;
        var kok = herhangi.GetTree().Root;
        _ornek = kok.GetNodeOrNull<MuzikYonetmeni>(nameof(MuzikYonetmeni));
        if (_ornek != null) return _ornek;
        _ornek = new MuzikYonetmeni { Name = nameof(MuzikYonetmeni), ProcessMode = ProcessModeEnum.Always };
        kok.CallDeferred(Node.MethodName.AddChild, _ornek);
        return _ornek;
    }

    public override void _Ready() => MuzikBusu();

    public override void _ExitTree()
    {
        if (_ornek == this) _ornek = null;
    }

    internal static string Yol(string parca) =>
        (parca.Length > 1 && parca[0] == 'M' && char.IsDigit(parca[1]) ? SunoKlasoru : KodKlasoru) + parca + ".ogg";

    /// <summary>Parçanın çalınabilir hali: dosyası yoksa tanımlı yedeği, o da yoksa <c>null</c>.</summary>
    internal static string Calinabilir(string parca)
    {
        if (parca == null) return null;
        if (CalinabilirOnbellegi.TryGetValue(parca, out string sonuc)) return sonuc;
        string aday = parca;
        for (int i = 0; aday != null && i < 4; i++)
        {
            if (ResourceLoader.Exists(Yol(aday))) break;
            aday = Veri.Parcalar.GetValueOrDefault(aday)?.Yedek;
        }
        return CalinabilirOnbellegi[parca] = aday != null && ResourceLoader.Exists(Yol(aday)) ? aday : null;
    }

    private static AudioStream Akis(string parca)
    {
        if (Akislar.TryGetValue(parca, out var akis)) return akis;
        akis = GD.Load<AudioStream>(Yol(parca));
        if (akis is AudioStreamOggVorbis ogg) ogg.Loop = Veri.Parcalar.GetValueOrDefault(parca)?.Dongu ?? false;
        return Akislar[parca] = akis;
    }

    // ---- Komutlar ----

    /// <summary>Menü ve jenerik gibi ekranların müziği. Aynı parça çalıyorsa sürer.</summary>
    public void Ekran(string ad)
    {
        _sahne = null;
        _sahneDb = 0;
        DalgayiKapat();
        VurgulariSondur(Veri.Gecis);
        YatagiKur(Veri.Ekranlar.GetValueOrDefault(ad) ?? [], Veri.Gecis, 0);
    }

    /// <summary>Sahnenin yatağını ve açılış vurgusunu çalar. <paramref name="gecikme"/> kadar sonra yatak girer.</summary>
    public void SahneBasladi(string sahneId, float gecikme = 0)
    {
        _sahne = sahneId;
        _sahneZamani = 0;
        DalgayiKapat();
        var tarif = Veri.Sahneler.GetValueOrDefault(sahneId);
        if (tarif == null)
        {
            Sus();
            return;
        }
        if (tarif.Vurgu != null) Vurgu(tarif.Vurgu);
        _ardindan = tarif.Ardindan;
        _sahneDb = tarif.Db ?? 0;
        YatagiKur(tarif.Parca ?? [], Veri.Gecis, _sahneDb, gecikme + (tarif.Gecikme ?? 0));
    }

    /// <summary>Sinematikte bir söz açıldı: sahnenin işaretlerinden metni tutan varsa yatağı değiştirir ya da vurgu çalar.</summary>
    public void SatirAcildi(string sahneId, string metin)
    {
        if (sahneId != _sahne || metin == null) return;
        foreach (var isaret in Veri.Sahneler.GetValueOrDefault(sahneId)?.Isaretler ?? [])
            if (isaret.Metin != null && metin.Contains(isaret.Metin, StringComparison.Ordinal)) IsaretiUygula(isaret);
    }

    /// <summary>Sinematiğin saati ilerledi; aradaki saniye işaretleri sırayla uygulanır. Atlanan anlar da sayılır.</summary>
    public void ZamanGecti(string sahneId, float an)
    {
        if (sahneId != _sahne) return;
        float onceki = _sahneZamani;
        _sahneZamani = an;
        if (an <= onceki) return;
        foreach (var isaret in Veri.Sahneler.GetValueOrDefault(sahneId)?.Isaretler ?? [])
            if (isaret.An is { } t && t > onceki && t <= an) IsaretiUygula(isaret);
    }

    private void IsaretiUygula(MuzikIsareti isaret)
    {
        if (isaret.Vurgu != null) Vurgu(isaret.Vurgu);
        if (isaret.Parca == null) return;
        _ardindan = null;
        YatagiKur(isaret.Parca, isaret.Gecis ?? Veri.Gecis, _sahneDb);
    }

    /// <summary>
    /// Kart ekranı: adaylardan biri dalga dalga çalar. Aynı adaylarla yeniden çağrılınca dalga bozulmaz; kartlar
    /// arka arkaya açılırken müzik baştan başlamaz.
    /// </summary>
    public void Kart(string[] adaylar)
    {
        adaylar ??= [];
        if (_dalga != DalgaEvresi.Yok && _dalgaAdaylari.SequenceEqual(adaylar)) return;
        bool caliyordu = _dalga == DalgaEvresi.Caliyor && _yatak.Length == 1 && adaylar.Contains(_yatak[0]);
        _sahne = null;
        _ardindan = null;
        _dalgaAdaylari = adaylar;
        if (caliyordu) return;
        var ayar = Veri.KartDalgasi;
        YatagiKur([], ayar.Kapanis, ayar.Db);
        _dalga = DalgaEvresi.Sessiz;
        _dalgaSonu = _saat + Aralik(ayar.IlkSessizlik);
    }

    /// <summary>Bölümün kart fonu: vakte göre gündüz ya da gece listesi, rotaya özel liste varsa o.</summary>
    internal static string[] KartFonu(int bolum, string vakit, string rota)
    {
        var kart = Veri.Bolumler.GetValueOrDefault(bolum.ToString())?.Kart;
        if (kart == null) return [];
        if (rota != null && kart.TryGetValue(rota, out var rotaListesi)) return rotaListesi;
        return kart.GetValueOrDefault(vakit is "gece" or "aksam" ? "gece" : "gun") ?? [];
    }

    /// <summary>Yatağın üstünde tek sefer çalan parça.</summary>
    public void Vurgu(string ad)
    {
        if (Calinabilir(ad) is not { } parca) return;
        _bekleyenVurgular.Add((parca, ParcaDb(parca)));
        CalanVurgular.Add(parca);
        if (IsInsideTree()) VurgulariCal();
    }

    /// <summary>Müziği söndürür; çalan vurgular da aynı sürede söner.</summary>
    public void Sus(float gecis = -1)
    {
        _sahne = null;
        _ardindan = null;
        if (gecis < 0) gecis = Veri.Gecis;
        DalgayiKapat();
        VurgulariSondur(gecis);
        YatagiKur([], gecis, 0);
    }

    // ---- İşleyiş ----

    private static float Aralik(float[] aralik) => (float)GD.RandRange(aralik[0], aralik[^1]);

    private void DalgayiKapat()
    {
        _dalga = DalgaEvresi.Yok;
        _dalgaAdaylari = null;
    }

    private void YatagiKur(string[] parcalar, float gecis, float db, float gecikme = 0)
    {
        if (gecikme > 0)
        {
            _bekleyenYatak = (parcalar, gecis, db, _saat + gecikme);
            foreach (var katman in _katmanlar.Values) Hedefle(katman, 0, gecis);
            return;
        }
        _bekleyenYatak = null;
        _yatak = parcalar;
        _yatakDb = db;
        var calinacak = parcalar.Select(Calinabilir).Where(p => p != null).ToHashSet();
        foreach (var katman in _katmanlar.Values)
            if (!calinacak.Contains(katman.Ad)) Hedefle(katman, 0, gecis);
        foreach (string parca in calinacak)
        {
            // Çalan (ya da sönmekte olan) parça kesilmez, kaldığı yerden yeniden yükselir; sahnenin düzeyi
            // farklıysa geçiş süresince ona kayar.
            if (_katmanlar.TryGetValue(parca, out var katman) && katman.Suruyor)
            {
                DbHedefle(katman, ParcaDb(parca) + db, gecis);
                Hedefle(katman, 1, gecis);
                continue;
            }
            Baslat(parca, gecis, 0);
        }
    }

    private void Baslat(string parca, float gecis, float konum)
    {
        if (!_katmanlar.TryGetValue(parca, out var katman))
        {
            var oynatici = new AudioStreamPlayer { Stream = Akis(parca), Bus = MuzikKanali(), VolumeDb = -80 };
            AddChild(oynatici);
            katman = _katmanlar[parca] = new Katman { Ad = parca, Oynatici = oynatici };
            oynatici.Finished += () => ParcaBitti(parca);
        }
        katman.Kazanc = 0;
        katman.Db = katman.HedefDb = ParcaDb(parca) + _yatakDb;
        katman.Baslangic = konum;
        katman.Oynatici.Stop();
        Hedefle(katman, 1, gecis);
        Uygula(katman);
    }

    private static float ParcaDb(string parca) => Veri.Parcalar.GetValueOrDefault(parca)?.Db ?? 0;

    private static void Hedefle(Katman katman, float hedef, float gecis)
    {
        katman.Hedef = hedef;
        katman.Hiz = 1 / Mathf.Max(gecis, .05f);
    }

    private static void DbHedefle(Katman katman, float db, float gecis)
    {
        katman.HedefDb = db;
        katman.DbHiz = Mathf.Abs(db - katman.Db) / Mathf.Max(gecis, .5f);
    }

    /// <summary>
    /// Kazanç (0–1) → genlik: eş güçlü S eğrisi, sin(π/2 · s), s = k²(3 − 2k). İki parça aynı sürede çapraz
    /// geçerken toplam güç sabit kalır, geçişin ortası boşalmaz; geçişin başı ve sonu da yumuşak açılıp kapanır.
    /// </summary>
    internal static float Genlik(float kazanc)
    {
        float s = kazanc * kazanc * (3 - 2 * kazanc);
        return Mathf.Sin(Mathf.Pi / 2 * s);
    }

    private static float SesDb(float db, float kazanc)
    {
        float genlik = Genlik(kazanc);
        return genlik > 1e-4f ? db + Mathf.LinearToDb(genlik) : -80;
    }

    private void ParcaBitti(string parca)
    {
        if (!_yatak.Select(Calinabilir).Contains(parca)) return;
        if (_ardindan != null)
        {
            var sonraki = _ardindan;
            _ardindan = null;
            YatagiKur(sonraki, Veri.Gecis, _yatakDb);
        }
        else if (_dalga == DalgaEvresi.Caliyor) DalgaBitir();
    }

    public override void _Process(double delta)
    {
        _saat += delta;
        if (_bekleyenYatak is { } bekleyen && _saat >= bekleyen.An)
            YatagiKur(bekleyen.Parcalar, bekleyen.Gecis, bekleyen.Db);
        // Ardından parça istenmiş ama ilk parçanın dosyası yoksa sıradaki hemen girer; varsa sonlu parçanın
        // son geçiş süresinde, sönen kuyruğunun üstüne çapraz geçerek girer.
        if (_ardindan != null && _bekleyenYatak == null && (!_yatak.Select(Calinabilir).Any(p => p != null) || SonunaGeldi()))
        {
            var sonraki = _ardindan;
            _ardindan = null;
            YatagiKur(sonraki, Veri.Gecis, _yatakDb);
        }
        DalgayiIlerlet();
        float adim = (float)delta;
        foreach (var katman in _katmanlar.Values)
        {
            if (katman.Baslangic is { } konum)
            {
                katman.Baslangic = null;
                katman.Oynatici.Play(konum);
            }
            katman.Kazanc = Mathf.MoveToward(katman.Kazanc, katman.Hedef, katman.Hiz * adim);
            katman.Db = Mathf.MoveToward(katman.Db, katman.HedefDb, katman.DbHiz * adim);
            Uygula(katman);
            if (katman.Hedef == 0 && katman.Kazanc == 0 && katman.Oynatici.Playing) katman.Oynatici.Stop();
        }
        VurgulariCal();
        VurgulariIslet(adim);
        EfektKismasiniAyarla();
    }

    private static void Uygula(Katman katman) => katman.Oynatici.VolumeDb = SesDb(katman.Db, katman.Kazanc);

    /// <summary>Yataktaki sonlu parça son geçiş süresine girdi mi.</summary>
    private bool SonunaGeldi()
    {
        foreach (string parca in _yatak.Select(Calinabilir).Where(p => p != null))
        {
            if (!_katmanlar.TryGetValue(parca, out var katman) || !katman.Oynatici.Playing || katman.Oynatici.Stream is not { } akis ||
                (Veri.Parcalar.GetValueOrDefault(parca)?.Dongu ?? false))
                continue;
            if (akis.GetLength() - katman.Oynatici.GetPlaybackPosition() <= Veri.Gecis) return true;
        }
        return false;
    }

    private void DalgayiIlerlet()
    {
        if (_dalga == DalgaEvresi.Yok || _saat < _dalgaSonu) return;
        var ayar = Veri.KartDalgasi;
        if (_dalga == DalgaEvresi.Caliyor)
        {
            DalgaBitir();
            return;
        }
        var adaylar = _dalgaAdaylari.Select(Calinabilir).Where(p => p != null).Distinct().ToArray();
        if (adaylar.Length == 0)
        {
            _dalgaSonu = _saat + Aralik(ayar.Sessizlik);
            return;
        }
        string parca = adaylar.Length > 1 ? adaylar.Where(p => p != _sonDalga).ElementAt(_zar.RandiRange(0, adaylar.Length - 2))
            : adaylar[0];
        _sonDalga = parca;
        _yatak = [parca];
        _yatakDb = ayar.Db;
        var akis = Akis(parca);
        float uzunluk = (float)akis.GetLength();
        bool dongu = Veri.Parcalar.GetValueOrDefault(parca)?.Dongu ?? false;
        float sure = Aralik(ayar.Muzik);
        float konum = dongu && uzunluk > 0 ? _zar.RandfRange(0, uzunluk) : 0;
        Baslat(parca, ayar.Acilis, konum);
        _dalga = DalgaEvresi.Caliyor;
        _dalgaSonu = _saat + (dongu || uzunluk <= 0 ? sure : Mathf.Min(sure, uzunluk - ayar.Kapanis));
    }

    private void DalgaBitir()
    {
        var ayar = Veri.KartDalgasi;
        foreach (var katman in _katmanlar.Values) Hedefle(katman, 0, ayar.Kapanis);
        _yatak = [];
        _dalga = DalgaEvresi.Sessiz;
        _dalgaSonu = _saat + ayar.Kapanis + Aralik(ayar.Sessizlik);
    }

    private void VurgulariCal()
    {
        if (_bekleyenVurgular.Count == 0 || !IsInsideTree()) return;
        foreach (var (parca, db) in _bekleyenVurgular)
        {
            var vurgu = _vurgular.FirstOrDefault(v => !v.Oynatici.Playing);
            if (vurgu == null)
            {
                vurgu = new VurguSesi { Oynatici = new AudioStreamPlayer { Bus = MuzikKanali() } };
                AddChild(vurgu.Oynatici);
                _vurgular.Add(vurgu);
            }
            vurgu.Db = db;
            vurgu.Kazanc = 1;
            vurgu.Hiz = 0;
            vurgu.Oynatici.Stream = Akis(parca);
            vurgu.Oynatici.VolumeDb = db;
            vurgu.Oynatici.Play();
        }
        _bekleyenVurgular.Clear();
    }

    /// <summary>Çalan vurgular <paramref name="gecis"/> saniyede söner; bekleyenler hiç başlamaz.</summary>
    private void VurgulariSondur(float gecis)
    {
        _bekleyenVurgular.Clear();
        foreach (var vurgu in _vurgular.Where(v => v.Oynatici.Playing)) vurgu.Hiz = 1 / Mathf.Max(gecis, .05f);
    }

    private void VurgulariIslet(float adim)
    {
        foreach (var vurgu in _vurgular.Where(v => v.Hiz > 0))
        {
            vurgu.Kazanc = Mathf.MoveToward(vurgu.Kazanc, 0, vurgu.Hiz * adim);
            vurgu.Oynatici.VolumeDb = SesDb(vurgu.Db, vurgu.Kazanc);
            if (vurgu.Kazanc > 0) continue;
            vurgu.Oynatici.Stop();
            vurgu.Hiz = 0;
        }
    }

    // ---- Kanal ----

    private static string MuzikKanali()
    {
        MuzikBusu();
        return OyunAyarlari.Kanal(SesTuru.Muzik);
    }

    /// <summary>
    /// Müzik kanalı: önce hatıra süzgeci (kapalı başlar), sonra efekt kanalından beslenen kısma sıkıştırıcısı.
    /// </summary>
    internal static int MuzikBusu()
    {
        int bus = AudioServer.GetBusIndex(OyunAyarlari.KanaliKur(SesTuru.Muzik));
        if (AudioServer.GetBusEffectCount(bus) == SuzgecSirasi)
        {
            AudioServer.AddBusEffect(bus, new AudioEffectLowPassFilter { CutoffHz = 20000 });
            AudioServer.SetBusEffectEnabled(bus, SuzgecSirasi, false);
        }
        if (AudioServer.GetBusEffectCount(bus) == KismaSirasi)
        {
            AudioServer.AddBusEffect(bus, new AudioEffectCompressor
            {
                Sidechain = OyunAyarlari.KanaliKur(SesTuru.Efekt), Threshold = KismaEsigiDb, Ratio = KismaOrani,
                AttackUs = 5000, ReleaseMs = 500, Gain = 0, Mix = 1,
            });
            KismayiUygula(bus);
        }
        return bus;
    }

    private void EfektKismasiniAyarla()
    {
        if (_efektDuzeyi == OyunAyarlari.Duzey(SesTuru.Efekt)) return;
        _efektDuzeyi = OyunAyarlari.Duzey(SesTuru.Efekt);
        KismayiUygula(MuzikBusu());
    }

    /// <summary>
    /// Sıkıştırıcı efekt kanalının ayar düzeyinden önceki sesini duyar; efektler kısıldıkça eşik yükselir, müzik
    /// de daha az kısılır. Efektler kapalıysa kısma da kapanır.
    /// </summary>
    private static void KismayiUygula(int bus)
    {
        int duzey = OyunAyarlari.Duzey(SesTuru.Efekt);
        AudioServer.SetBusEffectEnabled(bus, KismaSirasi, duzey > 0);
        if (AudioServer.GetBusEffect(bus, KismaSirasi) is AudioEffectCompressor sikistirici)
            sikistirici.Threshold = Mathf.Min(0, KismaEsigiDb - OyunAyarlari.KazancDb(duzey));
    }

    /// <summary>
    /// Sinematiğin hatıra planlarında müzik de ortam sesi gibi uzaklaşır: 0 şimdiki zaman, 1 tam hatıra.
    /// Kesim frekansı ortam sesinin hatıra ayarından gelir.
    /// </summary>
    public static void Hatira(float oran, float kesimHz)
    {
        int bus = MuzikBusu();
        if (AudioServer.GetBusEffect(bus, SuzgecSirasi) is not AudioEffectLowPassFilter suzgec) return;
        suzgec.CutoffHz = Mathf.Exp(Mathf.Lerp(Mathf.Log(20000f), Mathf.Log(kesimHz), oran));
        AudioServer.SetBusEffectEnabled(bus, SuzgecSirasi, oran > .01f);
    }

    /// <summary>Müzik verisinin ve dosyaların birbirini tuttuğunu denetler. Üretilmemiş Suno parçaları sorun sayılmaz.</summary>
    internal static List<string> Sorunlar(IEnumerable<string> sahneKimlikleri)
    {
        var sorunlar = new List<string>();
        var veri = Veri;
        void Parca(string ad, string yer)
        {
            if (ad == null) return;
            if (!veri.Parcalar.TryGetValue(ad, out var parca)) sorunlar.Add($"{yer}: tanımsız parça {ad}");
            else if (Yol(ad).StartsWith(KodKlasoru, StringComparison.Ordinal) && !ResourceLoader.Exists(Yol(ad)))
                sorunlar.Add($"{yer}: kodla üretilen {ad} dosyası yok");
            else if (parca.Yedek != null && !veri.Parcalar.ContainsKey(parca.Yedek)) sorunlar.Add($"{ad}: tanımsız yedek {parca.Yedek}");
        }
        foreach (var (ad, parcalar) in veri.Ekranlar) foreach (string p in parcalar) Parca(p, ad);
        foreach (var (no, bolum) in veri.Bolumler)
        {
            Parca(bolum.Acilis, $"bölüm {no}");
            foreach (string p in bolum.Kart.Values.SelectMany(l => l)) Parca(p, $"bölüm {no} kartı");
        }
        foreach (string p in veri.Hikayesiz.Kart.Concat(veri.Hikayesiz.Sonlar.Values).Append(veri.Kriz)) Parca(p, "hikâyesiz");
        foreach (var (id, sahne) in veri.Sahneler)
        {
            foreach (string p in (sahne.Parca ?? []).Concat(sahne.Ardindan ?? []).Append(sahne.Vurgu)) Parca(p, id);
            foreach (var isaret in sahne.Isaretler ?? [])
            {
                if ((isaret.Metin == null) == (isaret.An == null)) sorunlar.Add($"{id}: işaret ya metinle ya saniyeyle verilmeli");
                foreach (string p in (isaret.Parca ?? []).Append(isaret.Vurgu)) Parca(p, $"{id} işareti");
            }
        }
        foreach (string id in sahneKimlikleri)
            if (!veri.Sahneler.ContainsKey(id)) sorunlar.Add($"{id}: müzik haritasında yok");
        return sorunlar;
    }
}
