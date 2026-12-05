using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using IO = System.IO;

// Yalnız teslim kabul sürücüsü. Üretim sınıfları ve kurallar değiştirilmez.
public partial class TeslimProvasi : Node
{
    private string _dir, _kip;
    private readonly List<object> _kararlar = new(), _olaylar = new();
    private OyunEkranlari _ekran;
    private Tema _tema;
    private OyunKayitDeposu _depo;
    private const BindingFlags Gizli = BindingFlags.Instance | BindingFlags.NonPublic;
    private HavuzluModelKartKaynagi Kaynak => (HavuzluModelKartKaynagi)typeof(OyunEkranlari).GetField("_modelKaynak", Gizli).GetValue(_ekran);
    private string Rol => (string)typeof(OyunEkranlari).GetField("_sonrakiRol", Gizli).GetValue(_ekran);
    private static void Kontrol(bool ok, string s) { if (!ok) throw new Exception(s); }
    private void Yaz(string ad, object value)
    {
        string p = IO.Path.Combine(_dir, ad), tmp = p + ".tmp";
        IO.File.WriteAllText(tmp, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
        IO.File.Move(tmp, p, true);
    }
    private void Olay(string ad, bool gecti, object bilgi = null)
    {
        var row = new { olay = ad, gecti, bilgi, zaman = DateTimeOffset.UtcNow };
        _olaylar.Add(row); Yaz("olaylar-"+_kip+".json", _olaylar); GD.Print("TESLIM_OLAY " + JsonSerializer.Serialize(row));
    }
    private async Task Bekle(Func<bool> durum, int ms = 10000)
    {
        var s = Stopwatch.StartNew();
        while (!durum() && s.ElapsedMilliseconds < ms) await Task.Delay(20);
        Kontrol(durum(), "Beklenen koşul gelmedi: " + _kip);
    }
    private async Task JsonBekle(string ad, int ms = 60000) => await Bekle(() => IO.File.Exists(IO.Path.Combine(_dir, ad)), ms);
    private async Task<object> Durum()
    {
        try { using var h = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(2) }; return JsonSerializer.Deserialize<JsonElement>(await h.GetStringAsync("http://127.0.0.1:8000/havuz/durum")); }
        catch (Exception e) { return new { hata = e.GetType().Name }; }
    }
    private async Task Ac(OturumKaydi kayit = null)
    {
        if (_ekran != null && GodotObject.IsInstanceValid(_ekran)) { _ekran.QueueFree(); await Task.Delay(350); }
        if (GetTree().CurrentScene != null && GetTree().CurrentScene != this) { GetTree().CurrentScene.QueueFree(); GetTree().CurrentScene = null; await Task.Delay(100); }
        _ekran = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn").Instantiate<OyunEkranlari>();
        _ekran.Animasyonlar = false; _ekran.KayitDeposu = _depo;
        _ekran.BaslangicRastgele = new Random(20261203);
        _ekran.YuklenecekKayit = kayit;
        GetTree().Root.AddChild(_ekran); GetTree().CurrentScene = _ekran;
        if (kayit == null) _ekran.GetNode<Button>("%Beyim").EmitSignal(BaseButton.SignalName.Pressed);
        Kontrol(Kaynak != null, "Gerçek ağ kaynağı etkin değil.");
        await Kaynak.PlanlamaTamamlandi;
    }
    private static double Puan(Gostergeler durum, Secenek secenek)
    {
        var a = Gostergeler.Siralama.Select(g => Math.Clamp(durum.Degerler[g]+secenek.Etki.GetValueOrDefault(g),0,100)).ToArray();
        return a.Any(v => v == 0 || v == 100) ? 100000 + a.Sum(v => Math.Pow(v-50,2)) : a.Sum(v => Math.Pow(v-50,2));
    }
    private async Task BirKarar(string tempo, int sira, int okuma)
    {
        if (_ekran.Oyun.Asama == Asama.Son)
        {
            string eski = Kaynak.Oturum;
            _ekran.GetNode<Button>("%Yeniden").EmitSignal(BaseButton.SignalName.Pressed);
            _ekran.GetNode<Button>("%Beyim").EmitSignal(BaseButton.SignalName.Pressed);
            await Kaynak.PlanlamaTamamlandi;
            Olay("hukumdar_yeniden_"+tempo+"_"+sira, eski != Kaynak.Oturum);
        }
        await Task.Delay(okuma);
        var oyun = _ekran.Oyun; long id = oyun.KartKimligi;
        var kart = oyun.AktifKart; string session = Kaynak.Oturum;
        bool sag = Puan(oyun.Durum.Gostergeler,kart.Sag) < Puan(oyun.Durum.Gostergeler,kart.Sol);
        var secenek = sag ? kart.Sag : kart.Sol;
        var req = KartIstegi.Olustur(oyun.Durum.Gostergeler, "serbest", Rol, secenek.Etki);
        int adet = oyun.Durum.KararSayisi;
        var diyalog = _ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
        diyalog.SuruklemeyiBaslat(200); diyalog.SuruklemeyiBitir(200+(sag?1:-1)*(diyalog.Esik+5));
        Kontrol(oyun.Durum.KararSayisi == adet+1 && oyun.Asama == Asama.Sonuc, "Sürükleme kararı uygulanmadı.");
        var sw = Stopwatch.StartNew();
        _ekran.GetNode<Button>("%Devam").EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle(() => oyun.KartKimligi > id || oyun.Asama == Asama.Son, 6000); sw.Stop();
        bool sonrakiModel = oyun.Asama != Asama.Son && oyun.AktifKart.Kaynak == "model";
        bool eskiKullanildi = sonrakiModel && (Kaynak.SonKabulEdilenIstek != req || Kaynak.Oturum != session);
        var row = new { tempo, sira, okuma_ms = okuma, kart = kart.Id, kart_kaynagi = kart.Kaynak,
            sag, durum = oyun.Durum.Gostergeler.Degerler, toplam_karar = oyun.Durum.KararSayisi,
            oyun_bitti = oyun.Asama == Asama.Son, sonraki_kaynak = oyun.Asama == Asama.Son ? "son" : oyun.AktifKart.Kaynak,
            yanit_ms = sw.Elapsed.TotalMilliseconds, eski_kart_kullanimi = eskiKullanildi ? 1 : 0,
            oturum = session, istek = req, kabul_edilen = Kaynak.SonKabulEdilenIstek, eski_yanit_reddi = Kaynak.EskiYanitReddedildi };
        _kararlar.Add(row); Yaz("kararlar-"+_kip+".json", _kararlar); GD.Print("TESLIM_KARAR " + JsonSerializer.Serialize(row));
        Kontrol(!eskiKullanildi, "Eski veya uyumsuz kart kullanıldı.");
    }
    private async Task Tempo()
    {
        foreach (var tempo in new[] { (ad:"normal", ms:20000), (ad:"hizli", ms:1000) })
        {
            Olay("baslangic_"+tempo.ad, true, await Durum());
            await Ac();
            for (int i=1;i<=20;i++) await BirKarar(tempo.ad,i,tempo.ms);
            _ekran.QueueFree(); await Task.Delay(500);
            Olay("bitis_"+tempo.ad, true, await Durum());
        }
    }
    private async Task Ariza()
    {
        await Ac(); await Task.Delay(20000);
        string onceki = Kaynak.Oturum;
        Yaz("sunucuyu-kapat.json", new { oturum = onceki }); await JsonBekle("sunucu-kapali.json");
        for (int i=1;i<=3;i++) await BirKarar("sunucu_kapali",i,1000);
        Olay("kesinti_yedek", _ekran.Oyun.AktifKart.Kaynak != "model");
        Yaz("sunucuyu-ac.json", new { oturum = onceki }); await JsonBekle("sunucu-acik.json",90000);
        for (int i=1;i<=3;i++) await BirKarar("sunucu_yeniden_acik",i,1000);
        Olay("ayni_oturum_toparlanma", _ekran.Oyun.AktifKart.Kaynak == "model", new { onceki, simdiki = Kaynak.Oturum, sunucu = await Durum() });
        // Aynı sahnede yeniden yükleme düğmesi: yeni hükümdarlık ve yeni HTTP oturumu.
        string eski = Kaynak.Oturum;
        _ekran.GetNode<Button>("%TekrarYukle").EmitSignal(BaseButton.SignalName.Pressed);
        _ekran.GetNode<Button>("%Beyim").EmitSignal(BaseButton.SignalName.Pressed);
        await Kaynak.PlanlamaTamamlandi;
        Olay("yeni_oyun_oturumu", Kaynak.Oturum != eski, new { sunucu = await Durum() });
        await BirKarar("yeni_oyun_toparlanma",1,20000);
        var kayit = _depo.Listele(_tema).Kayitlar.First(k => k.Oyun.KararSayisi == _ekran.Oyun.Durum.KararSayisi && k.Oyun.AktifOlay.Id == _ekran.Oyun.AktifKart.Id);
        Yaz("yukleme-referans.json", new { kayit = kayit.Id, http_oturumu = Kaynak.Oturum, anlik = _ekran.Oyun.AnligiAl(), karakterler = kayit.Karakterler });
        string sonOturum = Kaynak.Oturum;
        _ekran.GetNode<Button>("%KaydetVeDon").EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle(() => GetTree().CurrentScene is AnaMenu);
        Olay("gercek_sahne_degisti", !GodotObject.IsInstanceValid(_ekran), await Durum());
        // Gerçek kayıt listesi düğmesi ve ChangeSceneToNode üzerinden yükleme.
        var liste = GD.Load<PackedScene>("res://Sahneler/KayitliOyunlar.tscn").Instantiate<KayitliOyunlarEkrani>();
        liste.KayitDeposu = _depo; GetTree().ChangeSceneToNode(liste);
        await Bekle(() => GetTree().CurrentScene == liste && liste.IsNodeReady());
        var dugmeler = liste.GetNode<VBoxContainer>("%KayitListesi");
        Kontrol(dugmeler.GetChildCount()>0,"Kayıt listesi boş.");
        dugmeler.GetChild<Button>(0).EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle(() => GetTree().CurrentScene is OyunEkranlari);
        _ekran = (OyunEkranlari)GetTree().CurrentScene; _ekran.Animasyonlar = false;
        await Kaynak.PlanlamaTamamlandi;
        Olay("kayit_listesinden_yukleme", Kaynak.Oturum != sonOturum && _ekran.Oyun.Durum.KararSayisi == kayit.Oyun.KararSayisi,
            new { eski = sonOturum, yeni = Kaynak.Oturum });
        _ekran.QueueFree(); await Task.Delay(500);
    }
    private async Task Yukle()
    {
        using var d = JsonDocument.Parse(IO.File.ReadAllText(IO.Path.Combine(_dir,"yukleme-referans.json")));
        var r = d.RootElement;
        var kayit = _depo.Yukle(r.GetProperty("kayit").GetGuid(),_tema);
        await Ac(kayit);
        bool ayni = JsonSerializer.Serialize(_ekran.Oyun.AnligiAl()) == r.GetProperty("anlik").GetRawText();
        // JSON boşluklarından bağımsız alan karşılaştırması.
        ayni = JsonSerializer.Serialize(_ekran.Oyun.AnligiAl()) == JsonSerializer.Serialize(r.GetProperty("anlik").Deserialize<OyunAnligi>());
        Olay("uygulama_yeniden_baslama_ve_kayit", ayni && Kaynak.Oturum != r.GetProperty("http_oturumu").GetString(),
            new { kayit = kayit.Id, yeni_oturum = Kaynak.Oturum, sunucu = await Durum() });
        await BirKarar("kayit_sonrasi_devam",1,20000);
        _ekran.QueueFree(); await Task.Delay(500);
    }
    private Guid OyunKayitKimligi => (Guid)typeof(OyunEkranlari).GetField("_oturumId",Gizli).GetValue(_ekran);
    private async Task Toparlanma()
    {
        await Ac();
        var ilkOyun=_ekran.Oyun;var ilkDurum=ilkOyun.Durum;Guid kayitId=OyunKayitKimligi;
        var ilkKaynak=Kaynak;
        for(int tur=1;tur<=3;tur++)
        {
            await Task.Delay(20000); // Eski sunucuda hazır veya etkin üretim varken kes.
            string eski=Kaynak.Oturum;int onceKarar=ilkOyun.Durum.KararSayisi;int onceKonum=Kaynak.Konum;
            Yaz("kapat-"+tur+".json",new{tur,oturum=eski});await JsonBekle("kapali-"+tur+".json");
            Kontrol(ilkOyun.Asama!=Asama.Son,"Kesinti testi hükümdarlığı bitti; yeni oyun açılmaz.");
            await BirKarar("kesinti_"+tur,1,1000);
            Olay("kesinti_yedek_"+tur,ilkOyun.AktifKart.Kaynak!="model");
            Yaz("ac-"+tur+".json",new{tur});await JsonBekle("acik-"+tur+".json",90000);
            await BirKarar("yenileme_tetik_"+tur,1,1000);
            await Kaynak.PlanlamaTamamlandi;
            bool model=false;
            for(int deneme=1;deneme<=3 && !model;deneme++)
            {
                Kontrol(ilkOyun.Asama!=Asama.Son,"Toparlanırken hükümdarlık bitti; yeni oyun açılmaz.");
                await BirKarar("toparlanma_"+tur,deneme,25000);
                model=ilkOyun.AktifKart.Kaynak=="model";
            }
            var disk=_depo.Yukle(kayitId,_tema);
            bool korundu=ReferenceEquals(ilkOyun,_ekran.Oyun) && ReferenceEquals(ilkDurum,ilkOyun.Durum)
                && ReferenceEquals(ilkKaynak,Kaynak) && OyunKayitKimligi==kayitId && ilkOyun.Durum.KararSayisi>=onceKarar+3
                && Kaynak.Konum>=onceKonum && disk.Oyun.KararSayisi==ilkOyun.Durum.KararSayisi
                && JsonSerializer.Serialize(disk.Oyun)==JsonSerializer.Serialize(ilkOyun.AnligiAl());
            Olay("otomatik_toparlanma_"+tur,model && korundu && eski!=Kaynak.Oturum,
                new{eski,yeni=Kaynak.Oturum,model,korundu,karar=ilkOyun.Durum.KararSayisi,kayit=kayitId,yenileme=Kaynak.OturumYenilemeSayisi});
            Kontrol(model && korundu,"Aynı oyunda model geri gelmedi veya ilerleme sıfırlandı.");
        }
        string sonOturum=Kaynak.Oturum;
        var kayit=_depo.Yukle(kayitId,_tema);
        Yaz("yukleme-referans.json",new{kayit=kayitId,http_oturumu=sonOturum,anlik=ilkOyun.AnligiAl(),karakterler=kayit.Karakterler});
        _ekran.GetNode<Button>("%KaydetVeDon").EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle(()=>GetTree().CurrentScene is AnaMenu);
        Olay("gercek_sahne_degisti",!GodotObject.IsInstanceValid(_ekran),await Durum());
        var liste=GD.Load<PackedScene>("res://Sahneler/KayitliOyunlar.tscn").Instantiate<KayitliOyunlarEkrani>();
        liste.KayitDeposu=_depo;GetTree().ChangeSceneToNode(liste);
        await Bekle(()=>GetTree().CurrentScene==liste && liste.IsNodeReady());
        liste.GetNode<VBoxContainer>("%KayitListesi").GetChild<Button>(0).EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle(()=>GetTree().CurrentScene is OyunEkranlari);
        _ekran=(OyunEkranlari)GetTree().CurrentScene;_ekran.Animasyonlar=false;await Kaynak.PlanlamaTamamlandi;
        Olay("kayit_listesinden_yukleme",OyunKayitKimligi==kayitId && Kaynak.Oturum!=sonOturum
            && JsonSerializer.Serialize(_ekran.Oyun.AnligiAl())==JsonSerializer.Serialize(kayit.Oyun));
        _ekran.QueueFree();await Task.Delay(500);
    }
    public override async void _Ready()
    {
        _dir = System.Environment.GetEnvironmentVariable("TESLIM_DIZINI");
        _kip = System.Environment.GetEnvironmentVariable("TESLIM_KIP") ?? "tempo";
        try
        {
            // TCP reddi aynı anda tamamlanabilir; ilk _Ready sırasında root hâlâ
            // çocuk ekliyor olabilir. Gerçek sahneyi sonraki karede kur.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _tema = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json"));
            _depo = new OyunKayitDeposu(IO.Path.Combine(_dir,"kayitlar"));
            // İzinli loopback hariç gerçek internet TCP denemesi. Bağlanırsa çevrimdışı sayılmaz.
            if(System.Environment.GetEnvironmentVariable("TESLIM_AG_DENETIMI")!="atla")
            {
                using var tcp = new System.Net.Sockets.TcpClient();
                bool eristi = false;
                try { await tcp.ConnectAsync("1.1.1.1",443).WaitAsync(TimeSpan.FromSeconds(2)); eristi=true; } catch { }
                Olay("godot_internet_engeli", !eristi);
            }
            if (_kip == "tempo") await Tempo(); else if (_kip == "ariza") await Ariza(); else if(_kip=="toparlanma") await Toparlanma(); else await Yukle();
            Olay("tamamlandi",true); GetTree().Quit(0);
        }
        catch (Exception e) { Olay("calisma_hatasi",false,e.ToString()); GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
}
