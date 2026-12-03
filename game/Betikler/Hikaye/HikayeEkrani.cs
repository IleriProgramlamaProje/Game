using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;

namespace Krallik.Hikaye;

public partial class HikayeEkrani : Control
{
    private const string Menu = "res://Sahneler/AnaMenu.tscn";
    private const string Jenerik = "res://Sahneler/Credits.tscn";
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
    private HikayePaketi _paket;
    private HikayeOturumu _oturum;
    private Label _baslik, _durum, _onizleme, _etkiler;
    private Button _devam, _atla;
    private VBoxContainer _katman;
    private ColorRect _zemin;
    private bool _puanSayisi;
    private bool _dugmeyleIlerle;
    private bool _katmanAcik;
    private bool _ekranDegisti;
    private enum HikayeSecimi { Demo, IlkBuyruk, Senaryo }
    private HikayeSecimi _secim;
    private Action _katmanGeri;
    private string _gosterilenKimlik;
    private Control _eskiOdak;
    private string AktifKayitYolu => _secim switch
    {
        HikayeSecimi.IlkBuyruk => KesitKayitYolu,
        HikayeSecimi.Senaryo => SenaryoKayitYolu,
        _ => KayitYolu
    };

    public override void _Ready()
    {
        OyunAyarlari.IlkKezUygula();
        _diyalog = Bul<DiyalogKutusu>("DiyalogKutusu");
        _diyalog.EnFazlaSatir = 5;
        _gorunum = Bul<SahneGorunumu>("Gorunum");
        _gorunum.Takip(() => Bul<Control>("SahneBosluk").GetGlobalRect());
        _baslik = Bul<Label>("Chapter");
        _durum = Bul<Label>("Durum");
        _onizleme = Bul<Label>("KararOnizleme");
        _etkiler = Bul<Label>("EylemBilgisi");
        _devam = Bul<Button>("Devam");
        _atla = Bul<Button>("Atla");
        _oynatici = new(Bul<Control>("Sinematik"), _diyalog);
        _oynatici.SatirDegisti += SatirGoster;
        _oynatici.SahneTamamlandi += kimlik => Isle(oturum => oturum.DevamEt(kimlik));
        _oynatici.DurumDegisti += IlerlemeDugmesi;
        _diyalog.MetinBitti += IlerlemeDugmesi;
        _diyalog.KararOnaylandi += taraf => Karar(taraf == KartTarafi.Sol ? HikayeYon.Sol : HikayeYon.Sag);
        _diyalog.Onizleme += Onizle;
        _devam.Pressed += Devam;
        _atla.Pressed += () => { if (!_katmanAcik && !_ekranDegisti) _oynatici.Atla(); };
        var gunluk = Bul<Button>("Gunluk");
        var duraklat = Bul<Button>("Duraklat");
        gunluk.Pressed += GunluguAc;
        duraklat.Pressed += Duraklat;
        foreach (var dugme in new[] { gunluk, duraklat, _atla }) DarDugme(dugme);
        Resized += GuvenliYerlesim;
        GuvenliYerlesim();
        Giris();
    }

    private T Bul<T>(string id) where T : Node => GetNode<T>("%" + id);

    public override void _ExitTree() => _oynatici?.Temizle();

    private void GuvenliYerlesim()
    {
        var cerceve = Bul<Control>("Cerceve");
        var kenar = GuvenliAlan.Kenarlar(GetWindow());
        float yan = Mathf.Max(0, (Size.X - 680) / 2);
        cerceve.OffsetLeft = yan + kenar.X;
        cerceve.OffsetRight = -yan - kenar.Z;
        cerceve.OffsetTop = kenar.Y;
        cerceve.OffsetBottom = -kenar.W;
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

    private void SinematigiOynat(HikayeSahne sahne, Action bitis)
    {
        Bul<Control>("Cerceve").Hide();
        _gorunum.Hide();
        var sinematik = new HikayeAcilisSinematigi();
        sinematik.Kur(sahne, id => _paket.Karakterler[id].Isim,
            id => Doku(_paket.Karakterler[id].Portre), () => SinematikMenusunuAc(sinematik), () => _diyalog.HarfHizi, _paket.Sahneler[sahne.Id], _oturum.OlayGerceklesti);
        _acilisSinematigi = sinematik;
        sinematik.Tamamlandi += bitis;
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
            _oturum = aday;
            KatmaniKapat();
            Bul<Control>("Cerceve").Show();
            Goster();
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { HataGoster(hata, Giris); }
    }

    private void Goster()
    {
        SinematigiKaldir();
        _oynatici.Temizle();
        _ekranDegisti = true;
        Callable.From(() => _ekranDegisti = false).CallDeferred();
        _gosterilenKimlik = _oturum.Kimlik;
        if (_secim == HikayeSecimi.Senaryo && _oturum.Sahne is { } acilis &&
            HikayeAcilisSinematigi.Destekler(acilis.Id))
        {
            string kimlik = _gosterilenKimlik;
            SinematigiOynat(acilis, () => Isle(oturum => oturum.DevamEt(kimlik)));
            return;
        }
        Bul<Control>("Cerceve").Show();
        _baslik.Text = _oturum.Chapter.Baslik;
        if (_oturum.Chapter.AyBaslangic is { } ay)
            _baslik.Text += ay == 0 ? "\nİlk hafta" : $"\nAy {ay}–{_oturum.Chapter.AyBitis}";
        _durum.Text = string.Join("  ·  ", _oturum.Devlet.Select(d => $"{Gostergeler.Ad(d.Key)} {d.Value}"));
        if (_oturum.BlokUzunlugu > 0)
            _durum.Text += $"\nKarar {_oturum.BlokKonumu + 1}/{_oturum.BlokUzunlugu}";
        _diyalog.Kaydirilabilir = _oturum.Asama == HikayeAsama.Kart;
        _onizleme.Visible = _diyalog.Kaydirilabilir;
        _etkiler.Hide();
        _atla.Hide();
        _devam.Show();
        _devam.Text = "Devam Et";
        _dugmeyleIlerle = false;
        var kart = _oturum.Kart;
        switch (_oturum.Asama)
        {
            case HikayeAsama.Kart:
                _devam.Hide();
                KimligiGoster(kart.KonusanId, kart.Metin, KartMekani(), null, true);
                Onizle(0);
                _diyalog.GrabFocus(true);
                break;
            case HikayeAsama.Sonuc:
                _etkiler.Text = Etkiler(_oturum.SonKarar);
                _etkiler.Show();
                KonusaniGoster(_oturum.AktifKonusan, KartMekani(), null, false);
                _diyalog.Goster("Kararın Sonucu", _oturum.SonKarar.Sonuc);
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
                    _atla.Visible = _oturum.Dugum.Tip == "cinematic" || _oturum.Asama is HikayeAsama.Final or HikayeAsama.SiyasiSon;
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

    private void SatirGoster(HikayeSatir satir) => KimligiGoster(satir.KonusanId,
        MetinYerlestirici.Yerlestir(satir.Metin, "Beyim"), satir.Mekan ?? "taht_salonu", satir.Portre,
        satir.Hareket != "sabit", satir.KonusanBasligi);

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
            "III.07" => "divan",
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
        return true;
    }

    private void KimligiGoster(string id, string metin, string mekan, string portre, bool hareket, string konusanBasligi = null)
    {
        KonusaniGoster(id, mekan, portre, hareket);
        _diyalog.Goster(konusanBasligi ?? (id == null ? "" : _paket.Karakterler[id].Baslik), metin);
    }

    private void KonusaniGoster(string id, string mekan, string portre, bool hareket)
    {
        if (SenaryoKartiniGoster(id)) return;
        _gorunum.TahtSalonu(Doku(mekan), Doku(_paket.Karakterler[_oturum.Oyuncu].Portre));
        if (id == null || id == _oturum.Oyuncu) _gorunum.ZiyaretciGitsin();
        else
        {
            _gorunum.Aninda = !hareket;
            _gorunum.ZiyaretciGelsin(Doku(portre ?? _paket.Karakterler[id].Portre) ?? Doku("portre_placeholder"));
            _gorunum.Aninda = false;
        }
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
        if (_katmanAcik || _ekranDegisti || _oturum == null) return;
        if (_dugmeyleIlerle) _oynatici.Ilerle();
        else if (!_diyalog.Bitti) _diyalog.Ilerle();
        else
        {
            string kimlik = _gosterilenKimlik;
            Isle(oturum => oturum.DevamEt(kimlik));
        }
        IlerlemeDugmesi();
    }

    private void IlerlemeDugmesi()
    {
        if (_devam == null || _oturum == null) return;
        _devam.Disabled = _katmanAcik || _dugmeyleIlerle && !_oynatici.Ilerleyebilir;
    }

    private void Isle(Func<HikayeOturumu, bool> islem)
    {
        if (_katmanAcik || _ekranDegisti || _oturum == null) return;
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
        Satir("Sahne ortasında çıkarsan son güvenli kayıt noktasına dönersin.");
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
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
        Satir("Ses düzeyi");
        var ses = new HSlider { MinValue = 0, MaxValue = 100, Value = OyunAyarlari.SesDuzeyi, CustomMinimumSize = new Vector2(0, 32) };
        ses.ValueChanged += deger => OyunAyarlari.SesiAyarla((int)deger);
        _katman.AddChild(ses);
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
        KatmanAc("Keşifler", Giris);
        try
        {
            var bilinenler = HikayeKayitDeposu.KesifleriOku(ProfilYolu).ToHashSet();
            var basliklar = _paket.Finaller.Siyasi.Where(f => bilinenler.Contains(f.Id)).Select(f => f.Baslik).Distinct().ToArray();
            if (basliklar.Length == 0) Satir("Henüz bir siyasi son keşfedilmedi.");
            foreach (string baslik in basliklar) Satir(baslik);
        }
        catch (Exception hata) when (Gosterilebilir(hata)) { Satir(hata.Message); }
        Dugme("Geri Dön", Giris, "PrimaryButton");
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
        KatmanAc("Krallık Haritası", KatmaniKapat);
        var harita = new TextureRect { Texture = GD.Load<Texture2D>(KarakterGorselleri.HaritaYolu),
            CustomMinimumSize = new Vector2(0, 300), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _katman.AddChild(harita);
        if (_paket.Devletler.Count > 0) Satir(string.Join(" · ", _paket.Devletler.Values.Select(d => d.Isim)));
        Dugme("Oyuna Dön", KatmaniKapat, "PrimaryButton");
    }

    private void KatmanAc(string baslik, Action geri)
    {
        if (!_katmanAcik) _eskiOdak = GetViewport().GuiGetFocusOwner();
        _katmanAcik = true;
        _katmanGeri = geri;
        _diyalog.SuruklemeyiIptalEt();
        _diyalog.Etkin = false;
        _oynatici.Duraklat(true);
        _acilisSinematigi?.Duraklat(true);
        if (_zemin != null)
        {
            RemoveChild(_zemin);
            _zemin.QueueFree();
        }
        _zemin = new ColorRect { Color = new Color(0.06f, 0.09f, 0.16f, 0.97f) };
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
        _acilisSinematigi?.Duraklat(false);
        _diyalog.Etkin = _diyalog.Kaydirilabilir && _diyalog.Bitti;
        if (IsInstanceValid(_eskiOdak) && _eskiOdak.IsVisibleInTree()) _eskiOdak.GrabFocus(true);
    }

    private static Label Etiket(string metin) => new() { Text = metin, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private void Satir(string metin) => _katman.AddChild(Etiket(metin));

    private void Dugme(string metin, Action islem, string tur = "")
    {
        var dugme = new Button { Text = metin, ThemeTypeVariation = tur, CustomMinimumSize = new Vector2(0, 44) };
        _katman.AddChild(dugme);
        dugme.Pressed += islem;
        if (GetViewport().GuiGetFocusOwner() == null) dugme.GrabFocus(true);
    }

    private static void DarDugme(Button dugme)
    {
        dugme.AddThemeFontSizeOverride("font_size", 15);
        foreach (string durum in new[] { "normal", "hover", "pressed", "disabled", "focus" })
        {
            var stil = (StyleBox)dugme.GetThemeStylebox(durum).Duplicate();
            stil.ContentMarginLeft = stil.ContentMarginRight = 10;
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
        else if (!_katmanAcik && olay.IsActionPressed("ui_accept") && olay is not InputEventKey { Echo: true } &&
            _oturum?.Asama != HikayeAsama.Kart)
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
