using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Krallik.Hikaye;

public enum HikayeAsama { Sahne, Kart, Sonuc, Final, Bitti, SiyasiSon }
public enum HikayeYon { Sol, Sag }
public sealed record HikayeKarar(
    int Sira, string DugumId, string KartId, HikayeYon KaynakYon, HikayeYon GosterilenYon,
    string KaynakSurum, Dictionary<string, int> DevletFarki, Dictionary<string, int> IliskiFarki,
    string Sonuc, string[] Krizler, string InstanceToken, int EventSeq, string SourceOption,
    Dictionary<string, int> IstenenDevletEtkisi, Dictionary<string, int> IstenenIliskiEtkisi);
public sealed record HikayeKapi(string DugumId, string Hedef, Dictionary<string, int> Iliskiler);
public sealed record HikayeGirdi(string Islem, string Kimlik);
public sealed record HikayeKartGosterimi(
    string Kimlik, string KonusanId, string Metin, string Sol, string Sag, string Rol, bool Ters);

public sealed partial class HikayeOturumu
{
    private readonly HikayePaketi _paket;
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
    internal string AktifKartRolu => Dugum.Tip == "card_block" && _konum < _plan.Length ? _plan[_konum].Konusan : null;
    internal string AktifKonusan => AktifKartRolu is { } rol ? _paket.Roller[rol].Id :
        _paket.OzelKart(Dugum)?.Speaker ?? Dugum.KonusanId;
    public string SiyasiSon => _siyasiSon?.Id;
    public IReadOnlyList<string> FinalBasliklari =>
        (_siyasiSon == null ? _final : _final.Prepend(_siyasiSon)).Select(f => f.Baslik).ToArray();
    public HikayeSahne Sahne => Asama switch
    {
        HikayeAsama.SiyasiSon => _paket.Sahneler[_siyasiSon.SahneId],
        HikayeAsama.Final => _paket.Sahneler[_final[_finalKonum].SahneId],
        _ => Dugum.SahneId != null ? _paket.Sahneler[Dugum.SahneId] : null
    };

    public HikayeOturumu(HikayePaketi paket, ulong seed) : this(paket, seed, Guid.NewGuid()) { }

    private HikayeOturumu(HikayePaketi paket, ulong seed, Guid runId)
    {
        _paket = paket;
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
        _sonRol = kaynak._sonRol;
        _ters = kaynak._ters;
        _rastgele = kaynak._rastgele;
        _konum = kaynak._konum;
        _finalKonum = kaynak._finalKonum;
        _final = kaynak._final;
        _siyasiSon = kaynak._siyasiSon;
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
            if (Dugum.Tip == "story_card")
            {
                if (_paket.OzelKart(Dugum) is { } ozel)
                    return new(Kimlik, ozel.Speaker, Yerlestir(ozel.Text), ozel.Options[0].Label, ozel.Options[1].Label, null, false);
                return new(Kimlik, Dugum.KonusanId, Yerlestir(Dugum.Metin), Dugum.Sol.Etiket, Dugum.Sag.Etiket, null, false);
            }
            var kart = _ters ? _plan[_konum].TaraflariTersCevir() : _plan[_konum];
            return new(Kimlik, _paket.Roller[kart.Konusan].Id, Yerlestir(kart.Metin),
                Yerlestir(kart.Sol.Etiket), Yerlestir(kart.Sag.Etiket), kart.Konusan, _ters);
        }
    }

    private static string Yerlestir(string metin) => MetinYerlestirici.Yerlestir(metin, "Beyim");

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
        if (Dugum.Tip == "story_card")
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
            var gosterilen = _ters ? normal.TaraflariTersCevir() : normal;
            kartId = normal.OlayKimligi;
            konusan = _paket.Roller[normal.Konusan].Id;
            tercih = gosterilen.Istedigi;
            var karar = yon == HikayeYon.Sol ? gosterilen.Sol : gosterilen.Sag;
            Gostergeler.EtkiyiDogrula(karar.Etki);
            secenek = new HikayeSecenek(karar.Etiket, new(), karar.Etki, karar.Sonuc);
        }
        var iliski = new Dictionary<string, int>(secenek.IliskiEtkisi);
        if (_iliski.ContainsKey(konusan) && !iliski.ContainsKey(konusan) && tercih is "Sol" or "Sağ")
            iliski.Add(konusan, tercih == oyuncuYon ? _paket.Denge.Istenen : _paket.Denge.Diger);

        var devletFarki = Farklar(_devlet, secenek.DevletEtkisi, 0, 100);
        var iliskiFarki = Farklar(_iliski, iliski, _paket.Denge.Min, _paket.Denge.Max);
        foreach (var (id, fark) in devletFarki) _devlet[id] += fark;
        foreach (var (id, fark) in iliskiFarki) _iliski[id] += fark;
        _olaylar.UnionWith(secenek.Olaylar ?? []);
        if (normal != null)
        {
            _kullanilanKartlar.Add(kartId);
            _gruplar.Add(HikayePlanlayici.Grup(normal));
            _sonRol = normal.Konusan;
            if (normal.BelirliTercih && Dugum.Kotalar.ContainsKey(normal.Konusan))
                _blokKota[normal.Konusan] = _blokKota.GetValueOrDefault(normal.Konusan) + 1;
        }
        else _sonRol = _paket.Karakterler[konusan].Rol;
        var kaynakYon = _ters ? (yon == HikayeYon.Sol ? HikayeYon.Sag : HikayeYon.Sol) : yon;
        var krizler = SonKontrolu.Bul(_devlet).ToArray();
        _kararlar.Add(new(_kararlar.Count + 1, Dugum.Id, kartId, kaynakYon, yon,
            normal == null ? _paket.Manifest.ContentVersion :
                $"{_paket.Manifest.ContentVersion}/kart-v{_paket.Manifest.CardSchemaVersion}",
            devletFarki, iliskiFarki, Yerlestir(secenek.Sonuc), krizler, kimlik,
            _girdiler.Count + 1, kaynakYon == HikayeYon.Sol ? "A" : "B", new(secenek.DevletEtkisi), iliski));
        _girdiler.Add(new(yon == HikayeYon.Sol ? "sol" : "sag", kimlik));
        Asama = HikayeAsama.Sonuc;
        return true;
    }

    private static Dictionary<string, int> Farklar(Dictionary<string, int> onceki,
        IReadOnlyDictionary<string, int> etkiler, int alt, int ust) =>
        etkiler.ToDictionary(e => e.Key, e => (int)(Math.Clamp((long)onceki[e.Key] + e.Value, alt, ust) - onceki[e.Key]));

    public bool DevamEt(string kimlik)
    {
        if (kimlik != Kimlik || Asama is HikayeAsama.Kart or HikayeAsama.Bitti) return false;
        _girdiler.Add(new("devam", kimlik));
        if (Asama == HikayeAsama.Final)
        {
            if (++_finalKonum == _final.Length)
            {
                EtkileriUygula();
                Asama = HikayeAsama.Bitti;
            }
            return true;
        }
        if (Asama == HikayeAsama.Sonuc && Dugum.Tip == "card_block" && ++_konum < _plan.Length)
        {
            KartiAc();
            return true;
        }
        EtkileriUygula();
        Gir(Dugum.Sonraki);
        return true;
    }

    private void EtkileriUygula()
    {
        if (!_tamamlanan.Add(Dugum.Id)) throw new InvalidOperationException($"{Dugum.Id} zaten tamamlandı.");
        foreach (string bilgi in Dugum.BilgiAc)
            foreach (string aktor in _paket.Gunluk[bilgi].Alicilar) _aktorBilgileri[aktor].Add(bilgi);
        foreach (string bilgi in Dugum.ArasaBildirilir)
            if (OyuncuBilgisi.Contains(bilgi)) _aktorBilgileri[Oyuncu].Add(bilgi);
        _olaylar.UnionWith(Dugum.Olaylar);
        foreach (var (id, durum) in Dugum.DurumDegisimleri) _yasam[id] = durum;
    }

    private void Gir(string id)
    {
        for (;;)
        {
            Dugum = _paket.Dugumler[id];
            if (!Dugum.GerekliBilgi.All(OyuncuBilgisi.Contains) || !Dugum.GerekliDugum.All(_tamamlanan.Contains) ||
                !DurumUygun(Dugum.GerekliDurum) || !GecmisUygun(Dugum.GerekliGecmis))
                throw new FormatException($"{id}: düğümün anlatı giriş koşulları sağlanmadı.");
            _konum = 0;
            _ters = false;
            _plan = [];
            _blokKota.Clear();
            switch (Dugum.Tip)
            {
                case "gate":
                    var anlik = new Dictionary<string, int>(_iliski);
                    string hedef = HikayeKosulu.Hedef(Dugum, anlik, GecmisUygun);
                    _kapilar.Add(new(Dugum.Id, hedef, anlik));
                    if (Dugum.RotaKaydet) Rota = hedef;
                    EtkileriUygula();
                    id = hedef;
                    continue;
                case "card_block":
                    _plan = HikayePlanlayici.Planla(_paket, Dugum, HikayePlanlayici.Rastgele(ref _rastgele),
                        _gruplar, _sonRol, _yasam);
                    KartiAc();
                    return;
                case "story_card":
                    if (_yasam[AktifKonusan] != "canli")
                        throw new FormatException($"{id}: özel kartın konuşanı erişilebilir değil.");
                    Asama = HikayeAsama.Kart;
                    return;
                case "political_ending":
                    if (_siyasiSon != null) throw new FormatException($"{id}: siyasi son daha önce kesinleşti.");
                    _siyasiSon = SiyasiSonuSec(_paket.Finaller, FinalUygunluk(FinalYasami()));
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
                    _finalKonum = 0;
                    Asama = HikayeAsama.Final;
                    return;
                default:
                    Asama = HikayeAsama.Sahne;
                    return;
            }
        }
    }

    private void KartiAc()
    {
        _ters = (HikayePlanlayici.Rastgele(ref _rastgele) & 1) != 0;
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
