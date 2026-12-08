using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Krallik.Hikaye;

public enum HikayeAsama { Sahne, Kart, Sonuc, Final, Bitti, SiyasiSon, Yenilgi }
public enum HikayeYon { Sol, Sag }
public sealed record HikayeKarar(
    int Sira, string DugumId, string KartId, HikayeYon KaynakYon, HikayeYon GosterilenYon,
    string KaynakSurum, Dictionary<string, int> DevletFarki, Dictionary<string, int> IliskiFarki,
    string Sonuc, string[] Krizler, string InstanceToken, int EventSeq, string SourceOption,
    Dictionary<string, int> IstenenDevletEtkisi, Dictionary<string, int> IstenenIliskiEtkisi);
public sealed record HikayeKapi(string DugumId, string Hedef, Dictionary<string, int> Iliskiler,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    Dictionary<string, int> RotaPuanlari = null);
public sealed record HikayeGirdi(string Islem, string Kimlik,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string ModelKarti = null);
public sealed record HikayeKartGosterimi(
    string Kimlik, string KonusanId, string Metin, string Sol, string Sag, string Rol, bool Ters);

public sealed partial class HikayeOturumu
{
    private readonly HikayePaketi _paket;
    private readonly HikayeOncekiDenge _oncekiDenge;
    private string IcerikSurumu => _oncekiDenge?.ContentVersion ?? _paket.Manifest.ContentVersion;
    private readonly Dictionary<string, int> _devlet = Gostergeler.Siralama.ToDictionary(k => k, _ => 50);
    private readonly Dictionary<string, int> _iliski;
    private readonly Dictionary<string, string> _yasam;
    private readonly Dictionary<string, HashSet<string>> _aktorBilgileri;
    private readonly HashSet<string> _olaylar = new();
    private readonly HashSet<string> _tamamlanan = new();
    private readonly HashSet<string> _gruplar = new();
    private readonly HashSet<string> _kullanilanKartlar = new();
    private readonly Dictionary<string, int> _blokKota = new();
    private readonly List<HikayeKarar> _kararlar = new();
    private readonly List<HikayeKapi> _kapilar = new();
    private readonly List<HikayeGirdi> _girdiler = new();
    private Kart[] _plan = [];
    private Kart _modelKarti;
    private bool _modelSecildi;
    private string _sonRol;
    private bool _ters;
    private ulong _rastgele;
    private int _konum;
    private int _finalKonum;
    private HikayeFinal[] _final = [];
    private HikayeFinal _siyasiSon;

    public ulong Seed { get; }
    public Guid RunId { get; }
    public HikayeDugum Dugum { get; private set; }
    public HikayeAsama Asama { get; private set; }
    public string Rota { get; private set; }
    public string Kimlik => $"{RunId:N}:{Dugum.Id}:{_girdiler.Count}";
    public string Oyuncu => _paket.Manifest.Oyuncu;
    public HikayeChapter Chapter => _paket.Chapterlar[Dugum.Chapter];
    public IReadOnlyDictionary<string, int> Devlet => new ReadOnlyDictionary<string, int>(_devlet);
    public IReadOnlyDictionary<string, int> Iliskiler => new ReadOnlyDictionary<string, int>(_iliski);
    public IReadOnlyDictionary<string, string> Yasam => new ReadOnlyDictionary<string, string>(_yasam);
    private HashSet<string> OyuncuBilgisi => _aktorBilgileri["player"];
    public bool Biliyor(string aktor, string bilgi) => _aktorBilgileri.TryGetValue(aktor, out var bilgiler) && bilgiler.Contains(bilgi);
    public bool ArasBiliyor(string bilgi) => Biliyor(Oyuncu, bilgi);
    public bool OlayGerceklesti(string olay) => _olaylar.Contains(olay);
    public IReadOnlyList<HikayeBilgi> Gunluk => OyuncuBilgisi.Select(id => _paket.Gunluk[id])
        .Where(b => !OyuncuBilgisi.Any(id => _paket.Gunluk[id].YerineGectigi == b.Id)).OrderBy(b => b.Id).ToArray();
    public IReadOnlyList<HikayeKarar> Kararlar => _kararlar.AsReadOnly();
    public IReadOnlyList<HikayeKapi> Kapilar => _kapilar.AsReadOnly();
    public HikayeKarar SonKarar => _kararlar.LastOrDefault();
    public int BlokKonumu => _konum;
    public int BlokUzunlugu => _plan.Length;
    internal Kart AktifNormalKart => _aktifKriz == null && Dugum.Tip == "card_block" && _konum < _plan.Length ? _plan[_konum] : null;
    internal Kart ModelKartiAdayi => Asama == HikayeAsama.Kart && !_modelSecildi ? AktifNormalKart : null;
    internal string AktifOzelKartId => _aktifKriz?.KartId ?? Dugum.KartId;
    internal string AktifKartRolu => AktifNormalKart?.Konusan;
    internal string AktifKonusan => _aktifKriz != null ? KrizKonusani(_paket.OzelKartlar[_aktifKriz.KartId]) :
        AktifKartRolu is { } rol ? _paket.Roller[rol].Id :
        _paket.OzelKart(Dugum)?.Speaker ?? Dugum.KonusanId;
    public string SiyasiSon => _siyasiSon?.Id;
    public IReadOnlyList<string> FinalBasliklari =>
        (_siyasiSon == null ? _final : _final.Prepend(_siyasiSon)).Select(f => f.Baslik).Where(f => f != null).ToArray();
    public HikayeSahne Sahne
    {
        get
        {
            string id = Asama switch
            {
                HikayeAsama.SiyasiSon => _siyasiSon.SahneId,
                HikayeAsama.Final => _final[_finalKonum].SahneId,
                _ => Dugum.SahneId
            };
            if (id == null) return null;
            if (id == "karakter_albumu")
                return new(id, null, KarakterEpiloglari.Take(8).Select(k =>
                    new HikayeSatir(k.KarakterId, k.Metin, null, "koy_tarla", "sabit", null, Ani: true)).ToArray(), null);
            var sahne = _paket.Sahneler[id];
            var satirlar = sahne.Satirlar.Where(s => GecmisUygun(s.GerekliGecmis) &&
                (HikayeKosulu.Bos(s.Kosul) || HikayeKosulu.Eslesir(s.Kosul, _iliski)) &&
                (s.KonusanId == null || s.Ani || _yasam[s.KonusanId] is not ("olu" or "ayrilmis") || !KrizKuyruguVar)).ToArray();
            return satirlar.Length == sahne.Satirlar.Length ? sahne : sahne with { Satirlar = satirlar };
        }
    }

    public HikayeOturumu(HikayePaketi paket, ulong seed) : this(paket, seed, Guid.NewGuid()) { }

    private HikayeOturumu(HikayePaketi paket, ulong seed, Guid runId, HikayeOncekiDenge oncekiDenge = null)
    {
        _paket = paket;
        _oncekiDenge = oncekiDenge;
        Seed = _rastgele = seed;
        RunId = runId;
        _iliski = paket.Karakterler.Values.Where(k => HikayePaketi.IliskiTutulur(k.Id))
            .ToDictionary(k => k.Id, k => k.BaslangicIliskisi ?? paket.Denge.Varsayilan);
        _yasam = paket.Karakterler.Values.ToDictionary(k => k.Id, k => k.BaslangicDurumu);
        _aktorBilgileri = paket.Karakterler.Keys.Append("player").ToDictionary(k => k, _ => new HashSet<string>());
        Gir(paket.Manifest.Baslangic);
    }

    private HikayeOturumu(HikayeOturumu kaynak)
    {
        _paket = kaynak._paket;
        _oncekiDenge = kaynak._oncekiDenge;
        RunId = kaynak.RunId;
        Seed = kaynak.Seed;
        _devlet = new(kaynak._devlet);
        _iliski = new(kaynak._iliski);
        _yasam = new(kaynak._yasam);
        _aktorBilgileri = kaynak._aktorBilgileri.ToDictionary(k => k.Key, k => new HashSet<string>(k.Value));
        _olaylar = new(kaynak._olaylar);
        _tamamlanan = new(kaynak._tamamlanan);
        _gruplar = new(kaynak._gruplar);
        _kullanilanKartlar = new(kaynak._kullanilanKartlar);
        _blokKota = new(kaynak._blokKota);
        _kararlar = new(kaynak._kararlar);
        _kapilar = new(kaynak._kapilar);
        _girdiler = new(kaynak._girdiler);
        _plan = kaynak._plan;
        _modelKarti = kaynak._modelKarti;
        _modelSecildi = kaynak._modelSecildi;
        _sonRol = kaynak._sonRol;
        _ters = kaynak._ters;
        _rastgele = kaynak._rastgele;
        _konum = kaynak._konum;
        _finalKonum = kaynak._finalKonum;
        _final = kaynak._final;
        _siyasiSon = kaynak._siyasiSon;
        _sinirDonemleri = new(kaynak._sinirDonemleri);
        _kurtulmalar = new(kaynak._kurtulmalar);
        YenilgiGostergesi = kaynak.YenilgiGostergesi;
        BolumBasiGirdisi = kaynak.BolumBasiGirdisi;
        _bekleyenKrizler = new(kaynak._bekleyenKrizler);
        _aktifKriz = kaynak._aktifKriz;
        _blokKrizSayisi = kaynak._blokKrizSayisi;
        _oncekiKartKriz = kaynak._oncekiKartKriz;
        Dugum = kaynak.Dugum;
        Asama = kaynak.Asama;
        Rota = kaynak.Rota;
    }

    internal HikayeOturumu KayitAdayi(Func<HikayeOturumu, bool> islem)
    {
        var aday = new HikayeOturumu(this);
        return islem(aday) ? aday : null;
    }

    public HikayeKartGosterimi Kart
    {
        get
        {
            if (Asama != HikayeAsama.Kart) return null;
            if (_aktifKriz != null)
            {
                var kriz = _paket.OzelKartlar[_aktifKriz.KartId];
                return new(Kimlik, AktifKonusan, Yerlestir(kriz.Text), kriz.Options[0].Label, kriz.Options[1].Label, null, false);
            }
            if (Dugum.Tip == "story_card")
            {
                if (_paket.OzelKart(Dugum) is { } ozel)
                    return new(Kimlik, ozel.Speaker, Yerlestir(ozel.Text), ozel.Options[0].Label, ozel.Options[1].Label, null, false);
                return new(Kimlik, Dugum.KonusanId, Yerlestir(Dugum.Metin), Dugum.Sol.Etiket, Dugum.Sag.Etiket, null, false);
            }
            var normal = _modelKarti ?? _plan[_konum];
            var kart = _ters ? normal.TaraflariTersCevir() : normal;
            return new(Kimlik, _paket.Roller[kart.Konusan].Id, Yerlestir(kart.Metin),
                Yerlestir(kart.Sol.Etiket), Yerlestir(kart.Sag.Etiket), kart.Konusan, _ters);
        }
    }

    internal bool ModelKartiniSec(string kimlik, string json, bool gecmisten = false)
    {
        if (kimlik != Kimlik || ModelKartiAdayi is not { } aday) return false;
        Kart model = null;
        if (json is { Length: > 0 and <= 8192 })
        {
            try
            {
                var kart = YedekDeste.MetindenOlayYukle(json, _paket.Roller.Keys.ToHashSet(StringComparer.Ordinal));
                if (kart.Kaynak == "model" && kart.Konusan == aday.Konusan && kart.Konu == aday.Konu &&
                    (!aday.BelirliTercih || !Dugum.Kotalar.ContainsKey(aday.Konusan) || kart.BelirliTercih) && kart.Metin.Length <= 600 && kart.Sol.Sonuc.Length <= 400 && kart.Sag.Sonuc.Length <= 400 &&
                    !_kararlar.Any(k => k.KartId == kart.OlayKimligi) &&
                    !_paket.Kartlar.Any(k => k.OlayKimligi == kart.OlayKimligi) &&
                    !_paket.OzelKartlar.ContainsKey(kart.OlayKimligi))
                    model = kart;
            }
            catch (FormatException) { }
        }
        if (gecmisten && json != null && model == null) return false;
        _modelKarti = model;
        _modelSecildi = true;
        _girdiler.Add(new("model", kimlik, model == null ? null : json));
        return true;
    }

    private static string Yerlestir(string metin) => MetinYerlestirici.Yerlestir(metin, MetinYerlestirici.Hitap);

    public bool KararVer(string kimlik, HikayeYon yon)
    {
        if (Asama != HikayeAsama.Kart || kimlik != Kimlik || yon is not (HikayeYon.Sol or HikayeYon.Sag))
            return false;

        string oyuncuYon = yon == HikayeYon.Sol ? "Sol" : "Sağ";
        string tercih;
        string kartId;
        string konusan;
        Kart normal = null;
        HikayeSecenek secenek;
        if (_aktifKriz != null)
        {
            var kriz = _paket.OzelKartlar[_aktifKriz.KartId];
            kartId = kriz.Id;
            konusan = AktifKonusan;
            tercih = null;
            secenek = KrizSecenegi(kriz, yon);
            _paket.SecenegiDogrula(secenek, kartId);
        }
        else if (Dugum.Tip == "story_card")
        {
            var ozel = _paket.OzelKart(Dugum);
            kartId = ozel?.Id ?? Dugum.Id;
            konusan = AktifKonusan;
            tercih = Dugum.Istedigi;
            secenek = ozel == null ? (yon == HikayeYon.Sol ? Dugum.Sol : Dugum.Sag) : ozel.Options[(int)yon].Etki;
            _paket.SecenegiDogrula(secenek, kartId);
        }
        else
        {
            normal = _plan[_konum];
            var secilen = _modelKarti ?? normal;
            var gosterilen = _ters ? secilen.TaraflariTersCevir() : secilen;
            kartId = secilen.OlayKimligi;
            konusan = _paket.Roller[normal.Konusan].Id;
            tercih = gosterilen.Istedigi;
            var karar = yon == HikayeYon.Sol ? gosterilen.Sol : gosterilen.Sag;
            Gostergeler.EtkiyiDogrula(karar.Etki);
            secenek = new HikayeSecenek(karar.Etiket, new(), karar.Etki, karar.Sonuc);
        }
        var iliski = new Dictionary<string, int>(secenek.IliskiEtkisi);
        if (KrizKuyruguVar) KosulluIliski(kartId, yon, iliski);
        if (_iliski.ContainsKey(konusan) && !iliski.ContainsKey(konusan) && tercih is "Sol" or "Sağ")
            iliski.Add(konusan, tercih == oyuncuYon ? _paket.Denge.Istenen : _paket.Denge.Diger);

        var devletFarki = Farklar(_devlet, AltinKaybiniYumusat(secenek.DevletEtkisi), 0, 100);
        var iliskiFarki = Farklar(_iliski, iliski, _paket.Denge.Min, _paket.Denge.Max);
        foreach (var (id, fark) in devletFarki) _devlet[id] += fark;
        foreach (var (id, fark) in iliskiFarki) _iliski[id] += fark;
        KrizleriKuyrukla(devletFarki, AltinKaybiniYumusat(secenek.DevletEtkisi));
        _olaylar.UnionWith(secenek.Olaylar ?? []);
        if (normal != null)
        {
            _kullanilanKartlar.Add(normal.OlayKimligi);
            _gruplar.Add(HikayePlanlayici.Grup(normal));
            _sonRol = normal.Konusan;
            if (normal.BelirliTercih && Dugum.Kotalar.ContainsKey(normal.Konusan))
                _blokKota[normal.Konusan] = _blokKota.GetValueOrDefault(normal.Konusan) + 1;
        }
        else _sonRol = konusan == null ? null : _paket.Karakterler[konusan].Rol;
        var kaynakYon = _ters ? (yon == HikayeYon.Sol ? HikayeYon.Sag : HikayeYon.Sol) : yon;
        var krizler = SonKontrolu.Bul(_devlet).ToArray();
        _kararlar.Add(new(_kararlar.Count + 1, Dugum.Id, kartId, kaynakYon, yon,
            normal == null ? IcerikSurumu :
                $"{IcerikSurumu}/kart-v{_paket.Manifest.CardSchemaVersion}" +
                (_modelKarti == null ? "" : "/model"),
            devletFarki, iliskiFarki, Yerlestir(secenek.Sonuc), krizler, kimlik,
            _girdiler.Count + 1, kaynakYon == HikayeYon.Sol ? "A" : "B", new(secenek.DevletEtkisi), iliski));
        _girdiler.Add(new(yon == HikayeYon.Sol ? "sol" : "sag", kimlik));
        Asama = HikayeAsama.Sonuc;
        return true;
    }

    /// <summary>
    /// Hikâyede altın, kartların çoğu onu azalttığı için en hızlı biten gösterge. Kartın kaynağı
    /// (senaryo, yedek deste, model ya da kriz) ne olursa olsun altın kayıpları bu oranla küçülür;
    /// kazançlar ve diğer göstergeler değişmez. -10 → -6, -5 → -3, -15 → -9.
    /// </summary>
    public const double AltinKayipCarpani = 0.6;

    internal static IReadOnlyDictionary<string, int> AltinKaybiniYumusat(IReadOnlyDictionary<string, int> etki) =>
        etki.TryGetValue("para", out int para) && para < 0
            ? etki.ToDictionary(e => e.Key, e => e.Key == "para"
                ? (int)Math.Round(e.Value * AltinKayipCarpani, MidpointRounding.AwayFromZero) : e.Value)
            : etki;

    private static Dictionary<string, int> Farklar(Dictionary<string, int> onceki,
        IReadOnlyDictionary<string, int> etkiler, int alt, int ust) =>
        etkiler.ToDictionary(e => e.Key, e => (int)(Math.Clamp((long)onceki[e.Key] + e.Value, alt, ust) - onceki[e.Key]));

    public bool DevamEt(string kimlik)
    {
        if (kimlik != Kimlik || Asama is HikayeAsama.Kart or HikayeAsama.Bitti or HikayeAsama.Yenilgi) return false;
        _girdiler.Add(new("devam", kimlik));
        if (Asama == HikayeAsama.Sonuc && YenilgiGostergesi != null)
        {
            Asama = HikayeAsama.Yenilgi;
            return true;
        }
        if (Asama == HikayeAsama.Final)
        {
            if (++_finalKonum == _final.Length)
            {
                EtkileriUygula();
                Asama = HikayeAsama.Bitti;
            }
            return true;
        }
        if (Asama == HikayeAsama.Sonuc && Dugum.Tip == "card_block")
        {
            _oncekiKartKriz = _aktifKriz != null;
            _aktifKriz = null;
            if (++_konum < _plan.Length)
            {
                KartiAc();
                return true;
            }
        }
        EtkileriUygula();
        Gir(Dugum.Sonraki);
        return true;
    }

    private void EtkileriUygula()
    {
        if (!_tamamlanan.Add(Dugum.Id)) throw new InvalidOperationException($"{Dugum.Id} zaten tamamlandı.");
        foreach (string bilgi in Dugum.BilgiAc)
        {
            var kayit = _paket.Gunluk[bilgi];
            if (GecmisUygun(kayit.GerekliGecmis))
                foreach (string aktor in kayit.Alicilar) _aktorBilgileri[aktor].Add(bilgi);
        }
        foreach (string bilgi in Dugum.ArasaBildirilir)
            if (OyuncuBilgisi.Contains(bilgi)) _aktorBilgileri[Oyuncu].Add(bilgi);
        _olaylar.UnionWith(Dugum.Olaylar);
        foreach (var (id, durum) in Dugum.DurumDegisimleri) _yasam[id] = durum;
        AnlatiKuraliniUygula(Dugum.BitisKurali);
    }

    private void Gir(string id)
    {
        for (;;)
        {
            int oncekiBolum = Dugum?.Chapter ?? -1;
            Dugum = _paket.Dugumler[id];
            if (Dugum.Chapter != oncekiBolum) BolumBasiGirdisi = _girdiler.Count;
            if (!Dugum.GerekliBilgi.All(OyuncuBilgisi.Contains) || !Dugum.GerekliDugum.All(_tamamlanan.Contains) ||
                !DurumUygun(Dugum.GerekliDurum) || !GecmisUygun(Dugum.GerekliGecmis))
                throw new FormatException($"{id}: düğümün anlatı giriş koşulları sağlanmadı.");
            _konum = 0;
            _ters = false;
            _plan = [];
            _modelKarti = null;
            _modelSecildi = false;
            _blokKota.Clear();
            _blokKrizSayisi = 0;
            _oncekiKartKriz = false;
            _aktifKriz = null;
            AnlatiKuraliniUygula(Dugum.GirisKurali);
            switch (Dugum.Tip)
            {
                case "route_entry":
                    Rota = Dugum.RotaAdi;
                    Olay($"rota_{Rota}");
                    EtkileriUygula();
                    id = Dugum.Sonraki;
                    continue;
                case "gate":
                    var anlik = new Dictionary<string, int>(_iliski);
                    string hedef = HikayeKosulu.Hedef(Dugum, anlik, GecmisUygun);
                    _kapilar.Add(new(Dugum.Id, hedef, anlik, Dugum.Id == "ch03_s07_rota" ? RotaToplamlari() : null));
                    if (Dugum.RotaKaydet) Rota = hedef;
                    EtkileriUygula();
                    id = hedef;
                    continue;
                case "card_block":
                    _plan = HikayePlanlayici.Planla(_paket, Dugum, HikayePlanlayici.Rastgele(ref _rastgele),
                        _gruplar, _sonRol, KartYetkileri());
                    if (_plan.Length == 0)
                    {
                        EtkileriUygula();
                        id = Dugum.Sonraki;
                        continue;
                    }
                    KartiAc();
                    return;
                case "story_card":
                    if (_yasam[AktifKonusan] != "canli")
                        throw new FormatException($"{id}: özel kartın konuşanı erişilebilir değil.");
                    Asama = HikayeAsama.Kart;
                    return;
                case "political_ending":
                    if (_siyasiSon != null) throw new FormatException($"{id}: siyasi son daha önce kesinleşti.");
                    var siyasiUygun = FinalUygunluk(FinalYasami());
                    _siyasiSon = Dugum.GirisKurali == "siyasi_son"
                        ? TekFinal(_paket.Finaller.Siyasi, siyasiUygun)
                        : SiyasiSonuSec(_paket.Finaller, siyasiUygun);
                    _bekleyenKrizler.Clear();
                    Asama = HikayeAsama.SiyasiSon;
                    return;
                case "slice_end":
                    EtkileriUygula();
                    Asama = HikayeAsama.Bitti;
                    return;
                case "ending":
                    var uygun = FinalUygunluk(FinalYasami());
                    var siyasi = _siyasiSon ?? SiyasiSonuSec(_paket.Finaller, uygun);
                    var epilog = EpiloguSec(_paket.Finaller, siyasi, uygun);
                    _final = _siyasiSon == null ? [siyasi, epilog] : [epilog];
                    if (_paket.Finaller.SonSahne is { } sonSahne)
                    {
                        epilog = TekFinal(_paket.Finaller.Epilog, uygun);
                        var secilen = new List<HikayeFinal>();
                        if (epilog.Id == "g2") secilen.Add(_paket.Finaller.Epilog.Single(f => f.Id == "g4"));
                        else if (epilog.Id != "g5" && Oldu("ahu_veda") && KisiselGuvenlik())
                            secilen.Add(_paket.Finaller.Epilog.Single(f => f.Id == "g5"));
                        secilen.Add(epilog);
                        secilen.Add(new("yillar_sonra", null, sonSahne, default, null, null));
                        secilen.Add(new("karakter_albumu", null, "karakter_albumu", default, null, null));
                        _final = secilen.ToArray();
                    }
                    _finalKonum = 0;
                    Asama = HikayeAsama.Final;
                    return;
                default:
                    Asama = HikayeAsama.Sahne;
                    if (Dugum.Tip is "dialogue" or "cinematic" && Sahne.Satirlar.Length == 0)
                    {
                        EtkileriUygula();
                        id = Dugum.Sonraki;
                        continue;
                    }
                    return;
            }
        }
    }

    private void KartiAc()
    {
        _modelKarti = null;
        _modelSecildi = false;
        _aktifKriz = KrizSec();
        _ters = _aktifKriz == null && (HikayePlanlayici.Rastgele(ref _rastgele) & 1) != 0;
        Asama = HikayeAsama.Kart;
    }

    private bool DurumUygun(IReadOnlyDictionary<string, string> gerekli) =>
        gerekli == null || gerekli.All(d => _yasam[d.Key] == d.Value);

    private bool GecmisUygun(HikayeGecmisKosulu kosul) => kosul == null ||
        (kosul.Olaylar ?? []).All(OlayGerceklesti) && !(kosul.GerceklesmemisOlaylar ?? []).Any(OlayGerceklesti) &&
        (kosul.OyuncuBilgileri ?? []).All(OyuncuBilgisi.Contains) && (kosul.ArasBilgileri ?? []).All(ArasBiliyor) &&
        (kosul.KisiBilgileri == null || kosul.KisiBilgileri.All(k => k.Value.All(bilgi => Biliyor(k.Key, bilgi)))) &&
        (kosul.SiyasiSonlar == null || kosul.SiyasiSonlar.Contains(SiyasiSon));

    private Dictionary<string, string> FinalYasami()
    {
        var sonuc = new Dictionary<string, string>(_yasam);
        foreach (var (kisi, durum) in Dugum.DurumDegisimleri) sonuc[kisi] = durum;
        return sonuc;
    }

    private Func<HikayeFinal, bool> FinalUygunluk(IReadOnlyDictionary<string, string> yasam) =>
        f => FinalUygun(f, Rota, _iliski, yasam, GecmisUygun);

    private static bool FinalUygun(HikayeFinal f, string rota,
        IReadOnlyDictionary<string, int> ilis, IReadOnlyDictionary<string, string> yasam,
        Func<HikayeGecmisKosulu, bool> gecmisUygun) =>
        (f.Rota == null || f.Rota == rota) &&
        (f.GerekliDurum == null || f.GerekliDurum.All(d => yasam[d.Key] == d.Value)) &&
        (f.GerekliGecmis == null || gecmisUygun?.Invoke(f.GerekliGecmis) == true) &&
        (HikayeKosulu.Bos(f.Kosul) || HikayeKosulu.Eslesir(f.Kosul, ilis));

    private static HikayeFinal SiyasiSonuSec(HikayeFinaller finaller, Func<HikayeFinal, bool> uygun) =>
        finaller.Siyasi.FirstOrDefault(f => f.Id != finaller.SiyasiFallback && uygun(f)) ??
        finaller.RotaFallback.FirstOrDefault(uygun) ?? finaller.Siyasi.Single(f => f.Id == finaller.SiyasiFallback);

    private static HikayeFinal TekFinal(IEnumerable<HikayeFinal> finaller, Func<HikayeFinal, bool> uygun)
    {
        var eslesenler = finaller.Where(uygun).Take(2).ToArray();
        return eslesenler.Length == 1 ? eslesenler[0] : throw new FormatException("Kesinleşmiş tek hikâye sonu bulunamadı.");
    }

    private static HikayeFinal EpiloguSec(HikayeFinaller finaller, HikayeFinal siyasi, Func<HikayeFinal, bool> uygun) =>
        finaller.Epilog.FirstOrDefault(f => f.Id != finaller.EpilogFallback && uygun(f) &&
            (f.SiyasiSonlar == null || f.SiyasiSonlar.Contains(siyasi.Id))) ??
        finaller.Epilog.Single(f => f.Id == finaller.EpilogFallback);

    public static HikayeFinal[] FinalSec(HikayeFinaller finaller, string rota,
        IReadOnlyDictionary<string, int> ilis, IReadOnlyDictionary<string, string> yasam,
        Func<HikayeGecmisKosulu, bool> gecmisUygun = null)
    {
        bool Uygun(HikayeFinal final) => FinalUygun(final, rota, ilis, yasam, gecmisUygun);
        var siyasi = SiyasiSonuSec(finaller, Uygun);
        return [siyasi, EpiloguSec(finaller, siyasi, Uygun)];
    }
}
