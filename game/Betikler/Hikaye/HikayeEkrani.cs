using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeEkrani : Control
{
    private const string Menu = "res://Sahneler/AnaMenu.tscn";
    private const string Jenerik = "res://Sahneler/Credits.tscn";
    public enum GirisBicimi { Gelistirme, YeniOyun, Kayitlar }
    [Export] public GirisBicimi AnaGiris { get; set; }
    internal string ModelAdresi { get; set; }
    private Uri _modelAdresi;
    private CancellationTokenSource _modelIstek;
    private bool _modelSonucuBekliyor;
    private string _seciliSlot;
    private const string PaketArgumani = "--hikaye-paket=";
    internal string KayitYolu { get; set; } = Globalize("user://hikaye_demo.json");
    internal string KesitKayitYolu { get; set; } = Globalize("user://hikaye_ilk_buyruk.json");
    internal string SenaryoKayitYolu { get; set; } = Globalize("user://hikaye_senaryo.json");
    internal string ProfilYolu { get; set; } = Globalize("user://hikaye_profil.json");
    private static string Globalize(string yol) => ProjectSettings.GlobalizePath(yol);

    private DiyalogKutusu _diyalog;
    private SahneGorunumu _gorunum;
    private HikayeSahneOynaticisi _oynatici;
    private HikayeAcilisSinematigi _acilisSinematigi;
    private MuzikYonetmeni _muzik;
    /// <summary>Açılış müziği çalınmış son bölüm; bölüm değişince bölüm açılışı çalar, kayıttan açılınca çalmaz.</summary>
    private int? _muzikBolumu;
    /// <summary>Son oynatılan sinematik ve bölüm kaynağı; ardından gelen kartın ortamı onun vaktini sürdürür.</summary>
    private (string Id, string Kaynak) _sonSinematik;
    private HikayePaketi _paket;
    private HikayeOturumu _oturum;
    private static readonly string[] GostergeSirasi = ["yonetim", "halk", "para", "ordu"];
    private readonly Dictionary<string, Label> _gostergeDegerleri = new();
    private Label _onizleme, _etkiler;
    private Button _devam;
    private VBoxContainer _katman;
    private Mekan[] _haritaMekanlari;
    private Tema _haritaTemasi;
    private string _sonHaritaMekani = Mekan.TahtSalonuAnahtari;
    private ColorRect _zemin;
    private bool _puanSayisi;
    private bool _dugmeyleIlerle;
    private bool _katmanAcik;
    private bool _ekranDegisti;
    private bool _ziyaretciHareketiniAtla;
    private enum HikayeSecimi { Demo, IlkBuyruk, Senaryo }
    private HikayeSecimi _secim;
    private Action _katmanGeri;
    private string _gosterilenKimlik;
    private string _gosterilenDevir;
    private Control _eskiOdak;
    private string AktifKayitYolu => _secim switch
    {
        HikayeSecimi.IlkBuyruk => KesitKayitYolu,
        HikayeSecimi.Senaryo => _seciliSlot ?? SenaryoKayitYolu,
        _ => KayitYolu
    };

    public override void _Ready()
    {
        OyunAyarlari.IlkKezUygula();
        _muzik = MuzikYonetmeni.Bul(this);
        _muzik.Ekran("ana_menu");
        _diyalog = Bul<DiyalogKutusu>("DiyalogKutusu");
        _gorunum = Bul<SahneGorunumu>("Gorunum");
        _gorunum.Takip(SahneKadrajiniHesapla);
        foreach (string id in GostergeSirasi) _gostergeDegerleri[id] = Bul<Label>($"Deger_{id}");
        _onizleme = Bul<Label>("KararOnizleme");
        _etkiler = Bul<Label>("EylemBilgisi");
        _devam = Bul<Button>("Devam");
        _oynatici = new(Bul<Control>("Sinematik"), _diyalog);
        _oynatici.SatirDegisti += SatirGoster;
        _oynatici.SahneTamamlandi += kimlik => Isle(oturum => oturum.DevamEt(kimlik));
        _oynatici.DurumDegisti += IlerlemeDugmesi;
        _diyalog.MetinBitti += IlerlemeDugmesi;
        _diyalog.SonrakiIstegi += () => { if (_dugmeyleIlerle) Devam(); };
        _diyalog.KararOnaylandi += taraf => Karar(taraf == KartTarafi.Sol ? HikayeYon.Sol : HikayeYon.Sag);
        _diyalog.Onizleme += Onizle;
        _devam.Pressed += Devam;
        var gunluk = Bul<Button>("Gunluk");
        var duraklat = Bul<Button>("Duraklat");
        gunluk.Pressed += GunluguAc;
        duraklat.Pressed += Duraklat;
        var harita = Bul<Button>("Harita");
        harita.Pressed += HaritayiAc;
        foreach (var dugme in new[] { gunluk, duraklat, harita }) DarDugme(dugme, yatayBosluk: 5);
        Resized += GuvenliYerlesim;
        GuvenliYerlesim();
        if (AnaGiris == GirisBicimi.Gelistirme) Giris();
        else BirlesikOyunuAc();
    }

    private T Bul<T>(string id) where T : Node => GetNode<T>("%" + id);

    public override void _ExitTree()
    {
        var istek = _modelIstek;
        _modelIstek = null;
        istek?.Cancel();
        _oynatici?.Temizle();
    }

    private void BirlesikOyunuAc()
    {
        _secim = HikayeSecimi.Senaryo;
        try
        {
            _paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: !OS.IsDebugBuild());
            foreach (string uyari in _paket.Uyarilar) GD.PushWarning(uyari);
            if (!OS.HasFeature("mobile"))
            {
                string ortam = OS.GetEnvironment("BUYRUK_MODEL_URL");
                _modelAdresi = PythonBaglantisi.YerelAdres(ModelAdresi ??
                    (string.IsNullOrWhiteSpace(ortam) ? "http://127.0.0.1:8000/kart" : ortam));
            }
            if (AnaGiris == GirisBicimi.Kayitlar)
            {
                KayitlariGoster();
                return;
            }
            var aday = new HikayeOturumu(_paket, GD.Randi());
            _seciliSlot = HikayeKayitDeposu.YeniSlot(SenaryoKayitYolu, aday);
            OturumuAc(aday);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, MenuyeDon); }
    }

    private void KayitlariGoster()
    {
        Bul<Control>("Cerceve").Hide();
        KatmanAc("Kayıt Slotları", MenuyeDon);
        bool kayitVar = false;
        foreach (var (no, yol) in HikayeKayitDeposu.SlotlariBul(SenaryoKayitYolu))
        {
            kayitVar = true;
            string etiket;
            try
            {
                var kayit = HikayeKayitDeposu.Oku(yol, _paket);
                etiket = $"Slot {no} · Bölüm {kayit.Chapter.Id} · {kayit.Kararlar.Count} karar";
            }
            catch (Exception hata) when (Gosterilebilir(hata)) { etiket = $"Slot {no} · Kayıt açılamadı"; }
            Dugme(etiket, () =>
            {
                _seciliSlot = yol;
                Baslat(yukle: true);
            }, "PrimaryButton");
        }
        if (!kayitVar) Satir("Henüz kayıtlı bir oyun yok.");
        Dugme("Keşifler", KesifleriGoster);
        Dugme("Ana Menü", MenuyeDon);
    }

    private void GiriseDon()
    {
        if (AnaGiris == GirisBicimi.Gelistirme) Giris();
        else if (AnaGiris == GirisBicimi.Kayitlar) KayitlariGoster();
        else MenuyeDon();
    }

    private void GuvenliYerlesim()
    {
        var cerceve = Bul<Control>("Cerceve");
        var kenar = GuvenliAlan.Kenarlar(GetWindow());
        float yan = Mathf.Max(0, (Size.X - 680) / 2);
        cerceve.OffsetLeft = yan + kenar.X;
        cerceve.OffsetRight = -yan - kenar.Z;
        cerceve.OffsetTop = kenar.Y;
        cerceve.OffsetBottom = -kenar.W;
        _diyalog.KartBoyunuSinirla(KartYuksekligi(Size.Y - kenar.Y - kenar.W));
    }

    private static float KartYuksekligi(float guvenliYukseklik) =>
        Mathf.Clamp(guvenliYukseklik * .34f, 144, 220);

    private Rect2 SahneKadrajiniHesapla()
    {
        var ekran = GetGlobalRect();
        var kenar = GuvenliAlan.Kenarlar(GetWindow());
        float yukseklik = ekran.Size.Y - kenar.Y - kenar.W;
        const float ust = 68;
        float alt = KartYuksekligi(yukseklik) + 20;
        return new Rect2(ekran.Position + new Vector2(kenar.X, kenar.Y + ust),
            new Vector2(Mathf.Max(1, ekran.Size.X - kenar.X - kenar.Z), Mathf.Max(1, yukseklik - ust - alt)));
    }

    private void Giris()
    {
        Bul<Control>("Cerceve").Hide();
        bool anaSayfa = _secim == HikayeSecimi.Demo;
        string baslik = _secim switch { HikayeSecimi.IlkBuyruk => "İlk buyruk", HikayeSecimi.Senaryo => "Buyruk", _ => "Hikâye" };
        KatmanAc(baslik, anaSayfa ? MenuyeDon : () => PaketiSec(HikayeSecimi.Demo));
        try
        {
            var paketParametresi = OS.IsDebugBuild()
                ? OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(PaketArgumani + "res://", StringComparison.Ordinal))
                : null;
            string dizin = _secim switch
            {
                HikayeSecimi.IlkBuyruk => HikayePaketi.IlkBuyrukDizini,
                HikayeSecimi.Senaryo => HikayePaketi.SenaryoDizini,
                _ => paketParametresi == null ? HikayePaketi.Dizin : paketParametresi[PaketArgumani.Length..].TrimEnd('/') + "/"
            };
            _paket = HikayePaketi.GodotYukle(dizin, yayin: !OS.IsDebugBuild());
            if (anaSayfa && paketParametresi != null)
            {
                string id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(dizin)))[..12];
                KayitYolu = Globalize($"user://hikaye_yazar_{id}.json");
            }
            foreach (string uyari in _paket.Uyarilar) GD.PushWarning(uyari);
            _gorunum.TahtSalonu(Doku("taht_salonu"), Doku("hukumdar_bey"));
            if (anaSayfa && paketParametresi == null)
            {
                Dugme("Hikâyeyi Oyna", () => PaketiSec(HikayeSecimi.Senaryo), "PrimaryButton");
                Dugme("İlk buyruk", () => PaketiSec(HikayeSecimi.IlkBuyruk));
                Satir("Hikâye demosu · İki bölüm");
            }
            if (_secim == HikayeSecimi.Senaryo) Dugme("Keşifler", KesifleriGoster);
            bool kayitVar = HikayeKayitDeposu.Var(AktifKayitYolu);
            if (kayitVar)
                Dugme("Hikâyeye Devam Et", () => Baslat(yukle: true), anaSayfa ? "" : "PrimaryButton");
            Dugme("Yeni Hikâye", YeniHikaye, !anaSayfa && !kayitVar ? "PrimaryButton" : "");
        }
        catch (Exception hata) when (Gosterilebilir(hata))
        {
            Satir(hata.Message);
        }
        if (anaSayfa) Dugme("Ana Menü", MenuyeDon);
        else Dugme("Hikâyelere Dön", () => PaketiSec(HikayeSecimi.Demo));
    }

    private void PaketiSec(HikayeSecimi secim)
    {
        _secim = secim;
        Giris();
    }

    private void YeniHikaye()
    {
        if (!HikayeKayitDeposu.Var(AktifKayitYolu))
        {
            Baslat(yukle: false);
            return;
        }
        KatmanAc("Yeni Hikâye", Giris);
        Satir("Yeni hikâyeyi başlatırsan mevcut hikâye kaydın değiştirilir.");
        Dugme("Yeni Hikâyeyi Başlat", () => Baslat(yukle: false), "PrimaryButton");
        Dugme("Vazgeç", Giris);
    }

    private void SinematigiOynat(HikayeSahne sahne, Action bitis, float muzikGecikmesi = 0)
    {
        Bul<Control>("Cerceve").Hide();
        _gorunum.Hide();
        var sinematik = new HikayeAcilisSinematigi();
        sinematik.Kur(sahne, id => _paket.Karakterler[id].Baslik,
            id => Doku(_paket.Karakterler[id].Portre), () => SinematikMenusunuAc(sinematik), () => _diyalog.HarfHizi,
            _paket.Sahneler.GetValueOrDefault(sahne.Id) ?? sahne, _oturum.OlayGerceklesti,
            id => _oturum.Yasam.GetValueOrDefault(id, "canli") == "canli");
        _acilisSinematigi = sinematik;
        _sonSinematik = (sahne.Id, sahne.SourceRef);
        sinematik.Tamamlandi += bitis;
        _muzik.SahneBasladi(sahne.Id, muzikGecikmesi);
        sinematik.SozAcildi += metin => _muzik.SatirAcildi(sahne.Id, metin);
        sinematik.ZamanIlerledi += an => _muzik.ZamanGecti(sahne.Id, an);
        Bul<Control>("Sinematik").AddChild(sinematik);
    }

    private void SinematigiKaldir()
    {
        if (_acilisSinematigi == null) return;
        _acilisSinematigi.GetParent().RemoveChild(_acilisSinematigi);
        _acilisSinematigi.QueueFree();
        _acilisSinematigi = null;
        _gorunum.Show();
    }

    private void Baslat(bool yukle)
    {
        try
        {
            var aday = yukle ? HikayeKayitDeposu.Oku(AktifKayitYolu, _paket) : new(_paket, GD.Randi());
            if (!yukle) HikayeKayitDeposu.Yaz(AktifKayitYolu, aday);
            OturumuAc(aday, yukle);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, GiriseDon); }
    }

    private void OturumuAc(HikayeOturumu aday, bool yukle = false)
    {
        _oturum = aday;
        _gosterilenDevir = null;
        _muzikBolumu = yukle ? _oturum.Chapter.Id : null;
        KatmaniKapat();
        Bul<Control>("Cerceve").Show();
        Goster(modelIste: !yukle);
    }

    private void Goster() => Goster(modelIste: true);

    private void Goster(bool modelIste)
    {
        SinematigiKaldir();
        _oynatici.Temizle();
        _gorunum.KartMimikleriniTemizle();
        _ekranDegisti = true;
        Callable.From(() => _ekranDegisti = false).CallDeferred();
        _gosterilenKimlik = _oturum.Kimlik;
        float muzikGecikmesi = BolumMuzigi();
        if (_secim == HikayeSecimi.Senaryo && _oturum.Asama == HikayeAsama.Kart &&
            _gosterilenDevir != _gosterilenKimlik && DevirGorusmesi(_oturum.Dugum.KartId) is { } devir)
        {
            _gosterilenDevir = _gosterilenKimlik;
            SinematigiOynat(devir, () => Goster(modelIste: false), muzikGecikmesi);
            return;
        }
        if (_secim == HikayeSecimi.Senaryo && _oturum.Sahne is { } acilis &&
            HikayeAcilisSinematigi.Destekler(acilis.Id))
        {
            string kimlik = _gosterilenKimlik;
            SinematigiOynat(acilis, () => Isle(oturum => oturum.DevamEt(kimlik)), muzikGecikmesi);
            return;
        }
        Bul<Control>("Cerceve").Show();
        foreach (var (id, etiket) in _gostergeDegerleri)
        {
            etiket.Text = _oturum.Devlet.TryGetValue(id, out int deger) ? deger.ToString() : "–";
            etiket.AccessibilityName = etiket.TooltipText = $"{Gostergeler.Ad(id)} {etiket.Text}";
        }
        _diyalog.Kaydirilabilir = _oturum.Asama == HikayeAsama.Kart;
        _onizleme.Visible = _diyalog.Kaydirilabilir;
        _etkiler.Hide();
        _devam.Show();
        _devam.Text = "Devam Et";
        _dugmeyleIlerle = false;
        var kart = _oturum.Kart;
        if (modelIste && _modelAdresi != null && _oturum.ModelKartiAdayi is { } aday)
        {
            _diyalog.Kaydirilabilir = false;
            _diyalog.Etkin = false;
            _onizleme.Hide();
            _devam.Hide();
            _diyalog.Goster("", "Sıradaki kart hazırlanıyor…");
            ModelKartiniHazirla(aday);
            return;
        }
        if (_oturum.Asama is HikayeAsama.Kart or HikayeAsama.Sonuc) KartMuzigi();
        switch (_oturum.Asama)
        {
            case HikayeAsama.Kart:
                _devam.Hide();
                KimligiGoster(kart.KonusanId, KartMetni(_oturum, kart.Metin), KartMekani(), null, true);
                KartMimiginiGoster(kart.KonusanId);
                Onizle(0);
                _diyalog.GrabFocus(true);
                break;
            case HikayeAsama.Sonuc:
                _etkiler.Text = Etkiler(_oturum.SonKarar) + KurtulmaUyarisi();
                _etkiler.Show();
                KonusaniGoster(_oturum.AktifKonusan, KartMekani(), null, false);
                _diyalog.Goster("Kararın Sonucu", _oturum.SonKarar.Sonuc);
                KartMimiginiGoster(_oturum.AktifKonusan);
                break;
            case HikayeAsama.Yenilgi:
                YenilgiGoster();
                break;
            case HikayeAsama.Bitti:
                if (_paket.Manifest.Kesit)
                {
                    KatmanAc("Kesit tamamlandı", MenuyeDon);
                    Dugme("Ana Menü", MenuyeDon, "PrimaryButton");
                    break;
                }
                KatmanAc("Hikâyenin Sonu", MenuyeDon);
                foreach (string baslik in _oturum.FinalBasliklari) Satir(baslik);
                if (_paket.EpilogAlbumu.Length > 0)
                {
                    try { HikayeKayitDeposu.KesifKaydet(ProfilYolu, _oturum.SiyasiSon); }
                    catch (Exception hata) when (Gosterilebilir(hata)) { GD.PushWarning(hata.Message); }
                    Dugme("Son Hükümdarlık Kaydı", SonKaydiGoster, "PrimaryButton");
                }
                Dugme("Emeği Geçenler", () => GetTree().ChangeSceneToFile(Jenerik));
                Dugme("Ana Menü", MenuyeDon);
                break;
            default:
                if (_oturum.Sahne is { } sahne)
                {
                    _dugmeyleIlerle = true;
                    if (_secim == HikayeSecimi.Senaryo) _muzik.SahneBasladi(sahne.Id, muzikGecikmesi);
                    _oynatici.Oynat(sahne, _gosterilenKimlik, VarlikYolu);
                }
                else
                {
                    var bilgi = _paket.Gunluk[_oturum.Dugum.BilgiAc[0]];
                    _diyalog.Goster(bilgi.Baslik, bilgi.Metin);
                    if (_oturum.Dugum.Sunum == "harita") HaritayiAc();
                }
                break;
        }
        IlerlemeDugmesi();
    }

    /// <summary>
    /// Yeni bölüme geçilince bölümün açılış müziği çalar; dönen değer, sahnenin müziğinin ne kadar sonra
    /// gireceğidir. Yalnız birleşik hikâyede çalar, kayıttan açılınca o bölümün açılışı yeniden çalmaz.
    /// </summary>
    private float BolumMuzigi()
    {
        if (_secim != HikayeSecimi.Senaryo || _oturum.Chapter.Id == _muzikBolumu) return 0;
        _muzikBolumu = _oturum.Chapter.Id;
        if (MuzikYonetmeni.Veri.Bolumler.GetValueOrDefault(_oturum.Chapter.Id.ToString())?.Acilis is not { } acilis) return 0;
        _muzik.Vurgu(acilis);
        return MuzikYonetmeni.Veri.BolumGecikmesi;
    }

    /// <summary>
    /// Kart ekranında bölümün kart fonu dalga dalga çalar; gece sahnesinden gelen kartlarda gece fonu. Karar bir
    /// göstergeyi kritik sınıra getirdiyse kısa kriz vurgusu duyulur.
    /// </summary>
    private void KartMuzigi()
    {
        bool senaryo = _secim == HikayeSecimi.Senaryo;
        string vakit = senaryo ? KartOrtamDurumu().Vakit : "gun";
        _muzik.Kart(senaryo ? MuzikYonetmeni.KartFonu(_oturum.Chapter.Id, vakit, _oturum.Rota) : []);
        if (_oturum.Asama == HikayeAsama.Sonuc && _oturum.SonKarar?.Krizler.Length > 0) _muzik.Vurgu(MuzikYonetmeni.Veri.Kriz);
    }

    internal static HikayeSahne DevirGorusmesi(string kart) => kart switch
    {
        "C123" => new("ch06_s06_devir_zorunlu", null,
        [
            new("togan", "Bu meclis benim buyruğumu istiyor. Sana zarar vermelerini istemiyorum. Ama yönetimi senden devralacağım.", null, null, null, null),
            new("aras", "Bugün ağabeyin olarak değil, hanın olarak mı konuşayım?", null, null, null, null),
            new("togan", "İkisini ayırmayı ikimiz de öğrenemedik. Bugün ikisi de burada.", null, null, null, null)
        ], null, "VI.06"),
        "C124" => new("ch06_s06_devir_gonullu", null,
        [
            new("aras", "Burada kalırsam bir daha babamın istediği gibi mi yaşayacağım, kendi istediğim gibi mi?", null, null, null, null),
            new("togan", "Buna sen karar verirsin.", null, null, null, null)
        ], null, "VI.06"),
        _ => null
    };

    private async void ModelKartiniHazirla(Kart aday)
    {
        var oturum = _oturum;
        string kimlik = oturum.Kimlik;
        using var istek = new CancellationTokenSource();
        _modelIstek = istek;
        string json = await PythonBaglantisi.KartIste(_modelAdresi, oturum.Devlet, aday,
            _paket.Roller.Keys.ToHashSet(StringComparer.Ordinal), istek.Token);
        if (_modelIstek != istek || _oturum != oturum) return;
        _modelIstek = null;
        try
        {
            _oturum = HikayeKayitDeposu.Isle(AktifKayitYolu, oturum, o => o.ModelKartiniSec(kimlik, json));
            if (_katmanAcik) _modelSonucuBekliyor = true;
            else Goster(modelIste: false);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, MenuyeDon); }
    }

    private void SatirGoster(HikayeSatir satir) => KimligiGoster(satir.KonusanId,
        MetinYerlestirici.Yerlestir(satir.Metin, MetinYerlestirici.Hitap), satir.Mekan ?? "taht_salonu", satir.Portre,
        satir.Hareket != "sabit" && !_ziyaretciHareketiniAtla, satir.KonusanBasligi);

    internal static string KartMetni(HikayeOturumu oturum, string metin)
    {
        if (!oturum.OlayGerceklesti("sinir_ateskes")) return metin;
        return oturum.AktifOzelKartId switch
        {
            "C076" => "Birlikler geri çekildi. Önceki sınır olaylarından kalan yaralılara dönelim. " + metin,
            "C078" => "Geri çekilme tamamlandı. Önceki sınır olaylarının hesabı hâlâ açık. " + metin,
            _ => metin
        };
    }

    private string KartMekani() => _oturum.AktifKartRolu is { } rol &&
        KarakterGorselleri.Mekanlar.TryGetValue(rol, out var mekan) ? mekan : "taht_salonu";

    private static readonly Dictionary<string, Texture2D> KartDekorlari = new();

    private bool SenaryoKartiniGoster(string id)
    {
        if (_secim != HikayeSecimi.Senaryo || _oturum.Asama is not (HikayeAsama.Kart or HikayeAsama.Sonuc))
            return false;
        string dekor = _oturum.Dugum.SourceRef switch
        {
            "I.03" => "yas_odasi",
            "I.05" => "sofra",
            "I.06" => "kabul",
            "I.08" => "saray_onu",
            "II.01" => "akcay_ovasi",
            "II.02" => "carsi_gun",
            "II.03" => "kabul",
            "II.05" => id == "ahu" ? "saray_bahcesi" : "sofra",
            "II.06" => "misafir_odasi",
            "II.07" => "elcilik_odasi",
            "III.01" or "III.03" or "III.04" => "arsiv",
            "III.02" => id is "savci" or "sungur" or "turgut" or "alper" ? "sinir_kapisi" : "elcilik_odasi",
            "III.05" => id == "togan" ? "orhan_odasi" : "arsiv",
            "III.06" => id == "ahu" ? "gece_bahcesi" : "misafir_odasi",
            "III.07" or "IV.01D" => "divan",
            "IV.02D" => "arsiv",
            "IV.01K" => "kale_meclisi",
            "IV.02K" => "sinir_karakolu",
            "IV.01B" => "elcilik_odasi",
            "IV.02B" => "sinir_kapisi",
            "IV.03" => id == "cicek" ? "kervan_hani" : "carsi_gun",
            "IV.04" => "vadi",
            "IV.05" => "misafir_odasi",
            "IV.07" => "arsiv",
            "V.01" => "saray_bahcesi",
            "V.02" => "oda",
            "V.03" => "arsiv",
            "V.04" => id is "ahu" or "suna" ? "elcilik_odasi" : "misafir_odasi",
            "V.05" => id == "elif" ? "arsiv" : "ust_avlu_bes",
            "V.08" => id is "sungur" or "alper" ? "kriz_avlusu_bes" : "oda",
            "V.09" => "safak_odasi_bes",
            "VI.01" => id == "demir" ? "carsi_gun" : "arsiv",
            "VI.02" => "koy",
            "VI.03" => "mahkeme_alti",
            "VI.04" => "yas_odasi",
            "VI.06" => _oturum.OlayGerceklesti("darbe_aktif") && !_oturum.OlayGerceklesti("v08_savunma")
                ? "divan" : "elcilik_odasi",
            "VI.09" => id == "ahu" ? "gece_bahcesi" : "oda",
            _ => null
        };
        if (dekor == null) return false;
        if (!KartDekorlari.TryGetValue(dekor, out var zemin))
        {
            zemin = new AtlasTexture
            {
                Atlas = GD.Load<Texture2D>($"res://Assets/hikaye/acilis/{dekor}.svg"),
                Region = new Rect2(0, 159, 480, 360)
            };
            KartDekorlari.Add(dekor, zemin);
        }
        var aras = Doku(_paket.Karakterler[_oturum.Oyuncu].Portre);
        var konusan = id != null && id != _oturum.Oyuncu ? Doku(_paket.Karakterler[id].Portre) : null;
        _gorunum.Mekan(zemin, konusan == null ? [aras] : [aras, konusan], new Color("fff5e9"));
        _gorunum.OrtamSesi.Ayarla(dekor, KartOrtamDurumu());
        return true;
    }

    /// <summary>
    /// Kart ekranının ortamı, kartı açan sinematiğin son vaktini, havasını ve kargaşasını sürdürür. Kayıttan
    /// açılınca aynı bölüm kaynağının son sinematiği esas alınır; rota seçimi sahneleri sayılmaz.
    /// </summary>
    internal OrtamDurumu KartOrtamDurumu()
    {
        string kaynak = _oturum.Dugum.SourceRef;
        string sahne = _sonSinematik.Id != null && _sonSinematik.Kaynak == kaynak ? _sonSinematik.Id
            : _paket.Sahneler.Values.LastOrDefault(s => s.SourceRef == kaynak && !s.Id.StartsWith("rota_", StringComparison.Ordinal))?.Id;
        return HikayeAcilisSinematigi.SonDurum(sahne);
    }

    private void KimligiGoster(string id, string metin, string mekan, string portre, bool hareket, string konusanBasligi = null)
    {
        KonusaniGoster(id, mekan, portre, hareket);
        _diyalog.Goster(konusanBasligi ?? (id == null ? "" : _paket.Karakterler[id].Baslik), metin);
    }

    private void KartMimiginiGoster(string konusan)
    {
        if (_secim != HikayeSecimi.Senaryo || HikayeKartMimikPlani.EtkinMimik(_oturum) is not { } mimik) return;
        string oyuncu = _oturum.Oyuncu;
        _gorunum.KartMimikleriniGoster(mimik, oyuncu, Doku(_paket.Karakterler[oyuncu].Portre), konusan,
            konusan == null ? null : Doku(_paket.Karakterler[konusan].Portre), _diyalog);
    }

    private void KonusaniGoster(string id, string mekan, string portre, bool hareket)
    {
        if (SenaryoKartiniGoster(id)) return;
        _gorunum.TahtSalonu(Doku(mekan), Doku(_paket.Karakterler[_oturum.Oyuncu].Portre));
        bool oncekiAninda = _gorunum.Aninda;
        _gorunum.Aninda = oncekiAninda || !hareket;
        if (id == null || id == _oturum.Oyuncu) _gorunum.ZiyaretciGitsin();
        else _gorunum.ZiyaretciGelsin(Doku(portre ?? _paket.Karakterler[id].Portre) ?? Doku("portre_placeholder"));
        _gorunum.Aninda = oncekiAninda;
    }

    private void Onizle(float oran)
    {
        if (_oturum?.Kart is not { } kart) return;
        _onizleme.Text = oran < 0 ? kart.Sol : oran > 0 ? kart.Sag : "Sola veya sağa kaydır";
    }

    private void Karar(HikayeYon yon)
    {
        string kimlik = _gosterilenKimlik;
        Isle(oturum => oturum.KararVer(kimlik, yon));
    }

    private void Devam()
    {
        if (_katmanAcik || _ekranDegisti || _oturum == null || _modelIstek != null) return;
        if (_dugmeyleIlerle)
        {
            _ziyaretciHareketiniAtla = _gorunum.Yuruyor && _diyalog.Bitti;
            try { _oynatici.Ilerle(); }
            finally { _ziyaretciHareketiniAtla = false; }
        }
        else if (!_diyalog.Bitti) _diyalog.Ilerle();
        else
        {
            string kimlik = _gosterilenKimlik;
            if (_secim == HikayeSecimi.Senaryo && SessizGuvenlikCekimi(_oturum) is { } guvenlik)
            {
                // Kriz önlendiyse koşullu güvenlik düğümü atlanır. Sessiz çekim aynı sonuç kaydı üzerinden oynar.
                SinematigiOynat(guvenlik, () => Isle(oturum => oturum.DevamEt(kimlik)));
                return;
            }
            Isle(oturum => oturum.DevamEt(kimlik));
        }
        IlerlemeDugmesi();
    }

    internal static HikayeSahne SessizGuvenlikCekimi(HikayeOturumu oturum) =>
        oturum is { Asama: HikayeAsama.Sonuc, AktifOzelKartId: "C110" } && !oturum.OlayGerceklesti("darbe_aktif")
            ? oturum.Paket.Sahneler["ch05_s08_guvenlik"] with { Satirlar = [] } : null;

    private void IlerlemeDugmesi()
    {
        if (_devam == null || _oturum == null) return;
        _devam.Disabled = _katmanAcik || !_diyalog.Bitti || _dugmeyleIlerle && !_oynatici.Ilerleyebilir;
    }

    /// <summary>Sonuçta 0'daki göstergeler için kalan kurtulma hakkı; asıl hikâyede (kriz kuyruğu) görünür.</summary>
    private string KurtulmaUyarisi()
    {
        if (_paket.Manifest.KrizPolitikasi != "kuyrukla") return "";
        if (_oturum.YenilgiGostergesi is { } yenilen)
            return $"\n{Gostergeler.Ad(yenilen)} yeniden tükendi; kurtulma hakkı kalmadı.";
        var tukenen = Gostergeler.Siralama.Where(g => _oturum.Devlet.GetValueOrDefault(g, 1) == 0)
            .Select(g => $"{Gostergeler.Ad(g)} tükendi · kalan kurtulma hakkı {_oturum.KalanKurtulma(g)}").ToArray();
        return tukenen.Length == 0 ? "" : "\n" + string.Join("\n", tukenen);
    }

    /// <summary>Bir gösterge kurtulma hakları bittikten sonra yeniden 0'a düştü: hükümdarlık çöker.</summary>
    private void YenilgiGoster()
    {
        string ad = Gostergeler.Ad(_oturum.YenilgiGostergesi);
        KatmanAc("Hükümdarlık Çöktü", MenuyeDon);
        Satir($"{ad} tükendi. {HikayeOturumu.KurtulmaHakki} kurtulma hakkının hepsi daha önce kullanılmıştı.");
        Satir($"Bölüm {_oturum.Chapter.Id} başından yeniden deneyebilir ya da hikâyeye baştan başlayabilirsin.");
        Dugme("Bölüm Başından Dene", BolumBasindanDene, "PrimaryButton");
        Dugme("Baştan Başla", () => Baslat(yukle: false));
        Dugme("Ana Menü", MenuyeDon);
    }

    private void BolumBasindanDene()
    {
        try
        {
            var aday = _oturum.BolumBasindan();
            HikayeKayitDeposu.Yaz(AktifKayitYolu, aday);
            OturumuAc(aday);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, MenuyeDon); }
    }

    private void Isle(Func<HikayeOturumu, bool> islem)
    {
        if (_katmanAcik || _ekranDegisti || _oturum == null || _modelIstek != null) return;
        try
        {
            var aday = HikayeKayitDeposu.Isle(AktifKayitYolu, _oturum, islem);
            if (ReferenceEquals(aday, _oturum)) return;
            _oturum = aday;
            Goster();
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, MenuyeDon); }
    }

    private static bool Gosterilebilir(Exception hata) => hata is FormatException or IOException or UnauthorizedAccessException;
    private string VarlikYolu(string id) => id != null ? _paket.Varliklar.GetValueOrDefault(id) : null;
    private Texture2D Doku(string id) => VarlikYolu(id) is { } yol && ResourceLoader.Exists(yol, "Texture2D")
        ? GD.Load<Texture2D>(yol) : null;

    private string Etkiler(HikayeKarar karar)
    {
        static string Fark(int fark) => fark.ToString("+0;-0;0");
        string devlet = string.Join(" · ", karar.DevletFarki.Select(d => $"{Gostergeler.Ad(d.Key)} {Fark(d.Value)}"));
        string iliski = string.Join(" · ", karar.IliskiFarki.Select(d => $"{_paket.Karakterler[d.Key].Isim} {Fark(d.Value)}"));
        return string.Join("\n", new[] { devlet.Length > 0 ? $"Devlet  {devlet}" : "",
            iliski.Length > 0 ? $"İlişki  {iliski}" : "",
            karar.Krizler.Length > 0 ? "Devlet göstergelerinden biri kritik sınırda." : "" }.Where(s => s.Length > 0));
    }

    private void Duraklat()
    {
        if (_katmanAcik || _oturum == null) return;
        KatmanAc("Duraklatıldı", KatmaniKapat);
        Satir($"Bölüm {_oturum.Chapter.Id} · {_oturum.Chapter.Baslik}");
        if (_oturum.Chapter.AyBaslangic is { } ay)
            Satir(ay == 0 ? "İlk hafta" : $"Ay {ay}–{_oturum.Chapter.AyBitis}");
        if (_oturum.BlokUzunlugu > 0)
            Satir($"Karar {_oturum.BlokKonumu + 1}/{_oturum.BlokUzunlugu}");
        Satir("Sahne ortasında çıkarsan son güvenli kayıt noktasına dönersin.");
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
        if (_dugmeyleIlerle && (_oturum.Dugum.Tip == "cinematic" || _oturum.Asama is HikayeAsama.Final or HikayeAsama.SiyasiSon))
            Dugme("Sahneyi Atla", () =>
            {
                KatmaniKapat();
                _oynatici.Atla();
            });
        Dugme("Kaydet ve Çık", MenuyeDon);
        OynatmaAyarlari();
    }

    private void SinematikMenusunuAc(HikayeAcilisSinematigi sinematik)
    {
        if (_katmanAcik) return;
        KatmanAc("Sahne Menüsü", KatmaniKapat);
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
        Dugme("Sahneyi Atla", () =>
        {
            KatmaniKapat();
            sinematik.Bitir();
        });
        Dugme("Kaydet ve Çık", MenuyeDon);
        OynatmaAyarlari();
    }

    private void OynatmaAyarlari()
    {
        var hiz = new OptionButton { CustomMinimumSize = new Vector2(0, 44) };
        hiz.AddItem("Yazı hızı · Yavaş");
        hiz.AddItem("Yazı hızı · Normal");
        hiz.AddItem("Yazı hızı · Hızlı");
        hiz.Select(_diyalog.HarfHizi < 55 ? 0 : _diyalog.HarfHizi > 55 ? 2 : 1);
        hiz.ItemSelected += i => _diyalog.HarfHizi = new[] { 30f, 55f, 90f }[i];
        _katman.AddChild(hiz);
        foreach (var tur in OyunAyarlari.SesTurleri)
        {
            var baslik = Etiket("");
            var kaydirici = new HSlider { Name = $"{tur}Ses", CustomMinimumSize = new Vector2(0, 32) };
            _katman.AddChild(baslik);
            _katman.AddChild(kaydirici);
            AyarlarEkrani.SesKaydiricisiniBagla(tur, kaydirici, baslik);
        }
    }

    private void GunluguAc()
    {
        if (_katmanAcik || _oturum == null) return;
        KatmanAc("Günlük", KatmaniKapat);
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
        if (_oturum.Gunluk.Count == 0) Satir("Henüz bir bilgi kaydı açılmadı.");
        foreach (var bilgi in _oturum.Gunluk)
        {
            string kisi = bilgi.KarakterId != null ? _paket.Karakterler[bilgi.KarakterId].Baslik : "";
            Satir(string.Join(" · ", new[] { kisi, bilgi.Baslik }.Where(s => s.Length > 0)) + $"\n{bilgi.Metin}");
        }
        var puan = new CheckButton { Text = "İlişki puanlarını göster", ButtonPressed = _puanSayisi };
        DarDugme(puan);
        puan.Toggled += goster => _puanSayisi = goster;
        _katman.AddChild(puan);
        var kisiler = _paket.Karakterler.Values.Where(k => _oturum.Yasam[k.Id] != "tanisilmadi" &&
            (_oturum.Yasam[k.Id] != "olu" || _oturum.Gunluk.Any(b => b.KarakterId == k.Id)))
            .OrderBy(k => k.Baslik).ToArray();
        var profiller = new OptionButton { CustomMinimumSize = new Vector2(0, 44), FitToLongestItem = false };
        DarDugme(profiller);
        profiller.AddItem("Karakter profilleri");
        profiller.SetItemDisabled(0, true);
        foreach (var kisi in kisiler) profiller.AddItem(kisi.Baslik);
        profiller.Select(0);
        profiller.ItemSelected += i => { if (i > 0) Profil(kisiler[i - 1]); };
        _katman.AddChild(profiller);
    }

    private void KesifleriGoster()
    {
        KatmanAc("Keşifler", GiriseDon);
        try
        {
            var bilinenler = HikayeKayitDeposu.KesifleriOku(ProfilYolu).ToHashSet();
            var basliklar = _paket.Finaller.Siyasi.Where(f => bilinenler.Contains(f.Id)).Select(f => f.Baslik).Distinct().ToArray();
            if (basliklar.Length == 0) Satir("Henüz bir siyasi son keşfedilmedi.");
            foreach (string baslik in basliklar) Satir(baslik);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { Satir(hata.Message); }
        Dugme("Geri Dön", GiriseDon, "PrimaryButton");
    }

    private void SonKaydiGoster()
    {
        KatmanAc("Son hükümdarlık kaydı", Goster);
        Dugme("Geri Dön", Goster, "PrimaryButton");
        Satir(string.Join(" · ", _oturum.FinalBasliklari));
        Satir($"{_oturum.Kararlar.Count} karar · {string.Join(" · ", _oturum.Devlet.Select(d => $"{Gostergeler.Ad(d.Key)} {d.Value}"))}");
        foreach (var (id, metin) in _oturum.KarakterEpiloglari)
        {
            string bag = _oturum.Iliskiler.TryGetValue(id, out int puan) ? $" · {puan}" : "";
            Satir($"{_paket.Karakterler[id].Baslik}{bag}\n{metin}");
        }
    }

    private void GunlugeDon()
    {
        KatmaniKapat();
        GunluguAc();
    }

    private void Profil(HikayeKarakter karakter)
    {
        KatmanAc(karakter.Baslik, GunlugeDon);
        Dugme("Günlüğe Dön", GunlugeDon);
        var portre = new TextureRect { Texture = Doku(karakter.Portre) ?? Doku("portre_placeholder"),
            CustomMinimumSize = new Vector2(0, 92), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _katman.AddChild(portre);
        if (_oturum.Iliskiler.TryGetValue(karakter.Id, out int deger))
        {
            double oran = ((double)deger - _paket.Denge.Min) / ((double)_paket.Denge.Max - _paket.Denge.Min);
            Satir($"İlişki  {(_puanSayisi ? deger.ToString() : oran >= 0.65 ? "Yakın" : oran >= 0.45 ? "Dengeli" : "Mesafeli")}");
        }
        var sekmeler = new TabContainer();
        _katman.AddChild(sekmeler);
        foreach (var (id, baslik) in new[] { ("kimlik", "Kimlik"), ("gecmis", "Geçmiş"), ("kisilik", "Kişilik"), ("baglar", "Bağlar") })
        {
            var sekme = new VBoxContainer { Name = baslik };
            sekmeler.AddChild(sekme);
            if (id == "kimlik") sekme.AddChild(Etiket(karakter.Baslik));
            var bilgiler = _oturum.Gunluk.Where(b => b.KarakterId == karakter.Id && b.Sekme == id).ToArray();
            foreach (var b in bilgiler)
            {
                string seviye = b.Seviye switch { "soylenti" => "Söylenti", "taniklik" => "Tanıklık", _ => "Doğrulanmış" };
                sekme.AddChild(Etiket($"{b.Baslik} · {seviye}\n{b.Metin}"));
            }
            if (bilgiler.Length == 0 && id != "kimlik") sekme.AddChild(Etiket("Bu bölümde henüz bilgi açılmadı."));
        }
    }

    private void HaritayiAc()
    {
        if (_katmanAcik || _oturum == null) return;
        if (_haritaMekanlari == null)
        {
            _haritaTemasi = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json"));
            _haritaMekanlari = MekanListesi.Oku(Godot.FileAccess.GetFileAsString("res://Veri/mekanlar.json"),
                _haritaTemasi.Karakterler.Select(r => r.Anahtar).ToHashSet(StringComparer.Ordinal));
        }
        HaritaPaneli();
    }

    private void HaritaPaneli()
    {
        KatmanAc("Krallık Haritası", KatmaniKapat);
        var harita = new KrallikHaritasi
        {
            Name = "KrallikHaritasi",
            CustomMinimumSize = new Vector2(0, Mathf.Clamp(Size.Y * .63f, 340, 510))
        };
        _katman.AddChild(harita);
        var bilgi = Etiket("");
        _katman.AddChild(bilgi);
        harita.Kur(_haritaMekanlari);
        harita.DurumuGoster(m => !m.TahtSalonu && Mekan.Tehlikede(_oturum.Devlet[m.Gosterge]));
        harita.MekanOdaklandi += m => bilgi.Text = m.TahtSalonu
            ? "Taht Salonu · Hikâyeye dön"
            : $"{m.Ad} · {Gostergeler.Ad(m.Gosterge)} {_oturum.Devlet[m.Gosterge]}";
        harita.MekanSecildi += m =>
        {
            _sonHaritaMekani = m.Anahtar;
            if (m.TahtSalonu) KatmaniKapat();
            else MekanPaneli(m);
        };
        harita.Odakla(_sonHaritaMekani);
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
    }

    private void MekanPaneli(Mekan mekan)
    {
        KatmanAc(mekan.Ad, HaritaPaneli);
        int deger = _oturum.Devlet[mekan.Gosterge];
        var gorunum = new SahneGorunumu
        {
            Name = "ZiyaretGorunumu",
            CustomMinimumSize = new Vector2(0, Mathf.Clamp(Size.Y * .46f, 210, 350))
        };
        _katman.AddChild(gorunum);

        HikayeKarakter ErisilebilirKarakter(string rol) =>
            _paket.Roller.TryGetValue(rol, out var kisi) && _oturum.Yasam[kisi.Id] == "canli" ? kisi : null;
        var roller = KarakterGorselleri.Sakinler(mekan.Anahtar, mekan.Sozcu, 2);
        var sakinler = new[] { Doku(_paket.Karakterler[_oturum.Oyuncu].Portre) }.Concat(roller.Select(rol =>
            ErisilebilirKarakter(rol) is { } kisi ? Doku(kisi.Portre) : GD.Load<Texture2D>(KarakterGorselleri.PortreYolu(rol))))
            .Where(doku => doku != null).ToArray();
        gorunum.Mekan(GD.Load<Texture2D>(KarakterGorselleri.MekanCizimi(mekan.Anahtar)), sakinler, SahneGorunumu.MekanTonu(deger));

        var sozcu = ErisilebilirKarakter(mekan.Sozcu);
        string baslik = sozcu?.Baslik ?? _haritaTemasi.Karakterler.First(rol => rol.Anahtar == mekan.Sozcu).Unvan;
        Satir($"{Gostergeler.Ad(mekan.Gosterge)} {deger}");
        Satir($"{baslik}\n{MetinYerlestirici.Yerlestir(mekan.Durum(deger), MetinYerlestirici.Hitap)}");
        Dugme("Haritaya Dön", HaritaPaneli, "PrimaryButton");
        Dugme("Taht Salonuna Dön", KatmaniKapat);
    }

    private void KatmanAc(string baslik, Action geri)
    {
        if (!_katmanAcik) _eskiOdak = GetViewport().GuiGetFocusOwner();
        _katmanAcik = true;
        _katmanGeri = geri;
        _diyalog.SuruklemeyiIptalEt();
        _diyalog.Etkin = false;
        _oynatici.Duraklat(true);
        _gorunum.KartMimikleriniDuraklat(true);
        _acilisSinematigi?.Duraklat(true);
        if (_zemin != null)
        {
            RemoveChild(_zemin);
            _zemin.QueueFree();
        }
        _zemin = new ColorRect { Color = new Color(0.957f, 0.914f, 0.82f, 0.99f) };
        AddChild(_zemin);
        _zemin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var kaydir = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        _zemin.AddChild(kaydir);
        kaydir.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var guvenli = GuvenliAlan.Kenarlar(GetWindow());
        kaydir.OffsetTop = guvenli.Y + 12;
        kaydir.OffsetBottom = -guvenli.W - 12;
        kaydir.OffsetLeft = guvenli.X + 12;
        kaydir.OffsetRight = -guvenli.Z - 12;
        var merkez = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        kaydir.AddChild(merkez);
        _katman = new VBoxContainer();
        merkez.AddChild(_katman);
        void Yerlestir() => _katman.CustomMinimumSize = new Vector2(Mathf.Clamp(kaydir.Size.X - 24, 220, 420), 0);
        kaydir.Resized += Yerlestir;
        Yerlestir();
        _katman.AddThemeConstantOverride("separation", 10);
        var baslikEtiketi = Etiket(baslik);
        baslikEtiketi.ThemeTypeVariation = "MenuTitle";
        baslikEtiketi.AddThemeFontSizeOverride("font_size", 30);
        _katman.AddChild(baslikEtiketi);
    }

    private void KatmaniKapat()
    {
        if (_zemin != null)
        {
            RemoveChild(_zemin);
            _zemin.QueueFree();
            _zemin = null;
        }
        _katmanAcik = false;
        _oynatici.Duraklat(false);
        _gorunum.KartMimikleriniDuraklat(false);
        _acilisSinematigi?.Duraklat(false);
        _diyalog.Etkin = _diyalog.Kaydirilabilir && _diyalog.Bitti;
        if (_modelSonucuBekliyor)
        {
            _modelSonucuBekliyor = false;
            Goster(modelIste: false);
        }
        if (IsInstanceValid(_eskiOdak) && _eskiOdak.IsVisibleInTree()) _eskiOdak.GrabFocus(true);
    }

    private static Label Etiket(string metin) => new() { Text = metin, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private void Satir(string metin) => _katman.AddChild(Etiket(metin));

    private void Dugme(string metin, Action islem, string tur = "")
    {
        var dugme = new Button { Text = metin, ThemeTypeVariation = tur, CustomMinimumSize = new Vector2(0, 48) };
        _katman.AddChild(dugme);
        dugme.Pressed += islem;
        if (GetViewport().GuiGetFocusOwner() == null) dugme.GrabFocus(true);
    }

    internal static void DarDugme(Button dugme, float yatayBosluk = 10)
    {
        dugme.AddThemeFontSizeOverride("font_size", 15);
        foreach (string durum in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var stil = (StyleBox)dugme.GetThemeStylebox(durum).Duplicate();
            stil.ContentMarginLeft = stil.ContentMarginRight = yatayBosluk;
            dugme.AddThemeStyleboxOverride(durum, stil);
        }
    }

    private void HataGoster(Exception hata, Action geri)
    {
        KatmanAc("Hikâye Açılamadı", geri);
        Satir(hata.Message);
        Dugme("Geri Dön", geri, "PrimaryButton");
    }

    private void MenuyeDon() => GetTree().ChangeSceneToFile(Menu);

    public override void _UnhandledInput(InputEvent olay)
    {
        if (olay.IsActionPressed("ui_cancel") && olay is not InputEventKey { Echo: true })
        {
            Geri();
            GetViewport().SetInputAsHandled();
        }
        else if (_acilisSinematigi != null)
        {
            if (!_katmanAcik && olay.IsActionPressed("ui_accept") && olay is not InputEventKey { Echo: true })
            {
                _acilisSinematigi.Ilerle();
                GetViewport().SetInputAsHandled();
            }
        }
        else if (!_katmanAcik && olay is not InputEventKey { Echo: true } && _oturum?.Asama != HikayeAsama.Kart &&
            (olay.IsActionPressed("ui_accept") || _dugmeyleIlerle &&
                olay is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }))
        {
            Devam();
            GetViewport().SetInputAsHandled();
        }
        else if (!_katmanAcik && _oturum?.Asama != HikayeAsama.Kart &&
            (olay.IsActionPressed("ui_left") || olay.IsActionPressed("ui_right"))) GetViewport().SetInputAsHandled();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest && _oynatici != null) Geri();
    }

    private void Geri()
    {
        if (_katmanAcik) _katmanGeri?.Invoke();
        else if (_acilisSinematigi != null) _acilisSinematigi.Geri();
        else Duraklat();
    }
}
