using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Krallik.Hikaye;

public sealed record HikayeManifest(
    int SchemaVersion, string ContentVersion, string Baslangic, string Oyuncu,
    string KrizPolitikasi, string Deste, string[] DugumDosyalari, int CardSchemaVersion,
    string ContentHash, string OzelKartlar, bool Kesit = false, string[] OrtakDosyalar = null, string EpilogAlbumu = null,
    string VarlikEnvanteri = null, string OncekiGorselHash = null, string OncekiDenge = null,
    string[] EskiGorselHashleri = null)
{
    /// <summary>
    /// Yalnız görseli değişmiş eski paketlerin özetleri: <see cref="OncekiGorselHash"/> en son görsel
    /// değişiklikten önceki özettir, bu liste daha eskileridir. Bu özetlerle yazılmış kayıtlar açılır.
    /// </summary>
    public bool GorselOzetiTaniyor(string ozet) =>
        ozet == OncekiGorselHash || (EskiGorselHashleri?.Contains(ozet, StringComparer.Ordinal) ?? false);
}
public sealed record HikayeDenge(int Min, int Max, int Varsayilan, int Istenen, int Diger, int Belirsiz,
    HikayeSiyasiDenge Siyasi = null);
public sealed record HikayeSiyasiDenge(int IcToplam, int AskeriToplam, int AsgariYonetim, int AsgariOrdu,
    int AsgariPara, int AnlasmaGuveni, int IdealOrtak, int DuzenliDevirYonetimi, int? CekismeliDevirYonetimi = null);
internal sealed record HikayeOncekiDenge(string ContentVersion, string ContentHash, string OncekiGorselHash,
    HikayeSiyasiDenge Siyasi, Dictionary<string, HikayeOzelSecenek[]> KrizSecenekleri);
public sealed record HikayeKarakter(
    string Id, string Rol, string Isim, string Unvan, string Cinsiyet, string Portre,
    int? BaslangicIliskisi, string BaslangicDurumu, string[] BiyografiKayitlari, bool UnvanSonda)
{
    [JsonIgnore] public string Baslik => string.Join(" ", (UnvanSonda ? new[] { Isim, Unvan } : new[] { Unvan, Isim }).Where(s => !string.IsNullOrEmpty(s)));
}
public sealed record HikayeChapter(int Id, string Baslik, int SureHedefSn, string Giris,
    int? AyBaslangic = null, int? AyBitis = null);
public sealed record HikayeHavuz(string Id, string[] Roller, string[] Konular,
    string[] KacinilanKonular = null, string[] OncelikliKonular = null);
public sealed record HikayeSahne(string Id, string Varlik, HikayeSatir[] Satirlar, string Muzik, string SourceRef = null);
public sealed record HikayeSatir(string KonusanId, string Metin, string Portre, string Mekan, string Hareket, string Muzik,
    JsonElement Kosul = default, HikayeGecmisKosulu GerekliGecmis = null, bool Ani = false, string KonusanBasligi = null);
public sealed record HikayeDevlet(string Id, string Isim, string HukumdarId);
public sealed record HikayeBilgi(
    string Id, string KarakterId, string Baslik, string Metin, string Seviye,
    string Dugum, string YerineGectigi, string Sekme, bool YalnizOyuncu = false, string[] Aktorler = null,
    HikayeGecmisKosulu GerekliGecmis = null)
{
    internal string[] Alicilar => Aktorler ?? (YalnizOyuncu ? ["player"] : ["player", "aras"]);
}
public sealed record HikayeSecenek(
    string Etiket, Dictionary<string, int> IliskiEtkisi, Dictionary<string, int> DevletEtkisi, string Sonuc,
    string[] Olaylar = null);
public sealed record HikayeOzelSecenek(
    string Id, string Label, string Result, Dictionary<string, int> Relation,
    Dictionary<string, int> Gauge, string[] Events = null)
{
    internal HikayeSecenek Etki => new(Label, Relation, Gauge, Result, Events);
}
public sealed record HikayeOzelKart(
    string Id, string SourceRef, string Speaker, string Text, string Kind, HikayeOzelSecenek[] Options);
public sealed record HikayeGecmisKosulu(
    string[] Olaylar = null, string[] GerceklesmemisOlaylar = null,
    string[] OyuncuBilgileri = null, string[] ArasBilgileri = null, string[] SiyasiSonlar = null,
    Dictionary<string, string[]> KisiBilgileri = null)
{
    internal bool BirlikteOlabilir(HikayeGecmisKosulu diger) => diger == null ||
        (!(Olaylar ?? []).Intersect(diger.GerceklesmemisOlaylar ?? []).Any() &&
         !(GerceklesmemisOlaylar ?? []).Intersect(diger.Olaylar ?? []).Any() &&
         (SiyasiSonlar == null || diger.SiyasiSonlar == null || SiyasiSonlar.Intersect(diger.SiyasiSonlar).Any()));
}
public sealed record HikayeDal(
    string Hedef, JsonElement Kosul, JsonElement Puan, JsonElement EsitlikPuani, int Oncelik,
    HikayeGecmisKosulu GerekliGecmis = null);
public sealed record HikayeDugum
{
    public string Id { get; init; }
    public string Tip { get; init; }
    public string SourceRef { get; init; }
    public string GirisKurali { get; init; }
    public string BitisKurali { get; init; }
    public string RotaAdi { get; init; }
    public int Chapter { get; init; }
    public int? SureHedefSn { get; init; }
    public string SahneId { get; init; }
    public string Sunum { get; init; }
    public string[] BilgiAc { get; init; } = [];
    public string[] ArasaBildirilir { get; init; } = [];
    public string[] Olaylar { get; init; } = [];
    public HikayeGecmisKosulu GerekliGecmis { get; init; }
    public Dictionary<string, string> DurumDegisimleri { get; init; } = new();
    public string[] GerekliBilgi { get; init; } = [];
    public string[] GerekliDugum { get; init; } = [];
    public Dictionary<string, string> GerekliDurum { get; init; } = new();
    public string Sonraki { get; init; }
    public string Strateji { get; init; }
    public HikayeDal[] Dallar { get; init; } = [];
    public string Fallback { get; init; }
    public bool RotaKaydet { get; init; }
    public string Havuz { get; init; }
    public int KartSayisi { get; init; }
    public Dictionary<string, int> Kotalar { get; init; } = new();
    public string KartId { get; init; }
    public string KonusanId { get; init; }
    public string Metin { get; init; }
    public string Istedigi { get; init; }
    public HikayeSecenek Sol { get; init; }
    public HikayeSecenek Sag { get; init; }
}
public sealed record HikayeFinal(
    string Id, string Baslik, string SahneId, JsonElement Kosul, string Rota,
    Dictionary<string, string> GerekliDurum, HikayeGecmisKosulu GerekliGecmis = null,
    string[] SiyasiSonlar = null);
public sealed record HikayeFinaller(HikayeFinal[] Siyasi, HikayeFinal[] RotaFallback, HikayeFinal[] Epilog,
    string SiyasiFallback, string EpilogFallback, string SonSahne = null);
public sealed record HikayeEpilogVaryanti(string Metin, string Olay);
public sealed record HikayeEpilogKaydi(string KarakterId, HikayeEpilogVaryanti[] Varyantlar);
public sealed record HikayeVarlikKaydi(string Id, string Tip, string Kaynak, string Lisans, string Sha256,
    string Fallback, bool YerTutucu, bool ExportZorunlu);

public sealed partial class HikayePaketi
{
    public const int SozlesmeSurumu = 2;
    public const string Dizin = "res://Veri/Hikaye/";
    public const string IlkBuyrukDizini = Dizin + "IlkBuyruk/";
    public const string SenaryoDizini = Dizin + "Senaryo/";
    private static readonly IReadOnlySet<string> PaylasilabilirDosyalar = new HashSet<string>(StringComparer.Ordinal)
    {
        "karakterler.json", "denge.json", "kart_havuzlari.json", "devletler.json", "varliklar.json", "kartlar.json"
    };
    public static readonly IReadOnlySet<string> YasamDurumlari =
        new HashSet<string> { "canli", "olu", "ayrilmis", "tanisilmadi" };
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public HikayeManifest Manifest { get; private init; }
    public string ContentHash { get; private set; }
    public HikayeDenge Denge { get; private init; }
    internal HikayeOncekiDenge OncekiDenge { get; private init; }
    public Dictionary<string, HikayeKarakter> Karakterler { get; private init; }
    public Dictionary<string, HikayeKarakter> Roller { get; private init; }
    public Dictionary<int, HikayeChapter> Chapterlar { get; private init; }
    public Dictionary<string, HikayeDugum> Dugumler { get; private init; }
    public Dictionary<string, HikayeSahne> Sahneler { get; private init; }
    public Dictionary<string, HikayeBilgi> Gunluk { get; private init; }
    public Dictionary<string, HikayeHavuz> Havuzlar { get; private init; }
    public Dictionary<string, HikayeDevlet> Devletler { get; private init; }
    public Dictionary<string, string> Varliklar { get; private init; }
    public HikayeFinaller Finaller { get; private init; }
    public Kart[] Kartlar { get; private init; }
    public IReadOnlyDictionary<string, HikayeOzelKart> OzelKartlar { get; private init; }
    public HikayeEpilogKaydi[] EpilogAlbumu { get; private init; }
    public HikayeVarlikKaydi[] VarlikEnvanteri { get; private init; }
    public IReadOnlyList<string> Uyarilar { get; private set; }
    internal static bool IliskiTutulur(string kimlik) => kimlik is not ("aras" or "orhan");
    internal HikayeOzelKart OzelKart(HikayeDugum dugum) => dugum.KartId == null ? null : OzelKartlar[dugum.KartId];

    public static HikayePaketi GodotYukle(string dizin = Dizin, bool yayin = false)
    {
        string manifest = GodotMetni(dizin + "manifest.json");
        var ortak = Coz<HikayeManifest>(manifest, "manifest.json").OrtakDosyalar ?? [];
        Sart(ortak.Distinct(StringComparer.Ordinal).Count() == ortak.Length &&
            ortak.All(PaylasilabilirDosyalar.Contains), "Manifest ortak dosya listesi geçersiz.");
        string Oku(string ad)
        {
            if (ad == "manifest.json") return manifest;
            return GodotMetni((ortak.Contains(ad, StringComparer.Ordinal) ? Dizin : dizin) + ad);
        }
        var tema = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json"));
        return Yukle(Oku, tema.Karakterler.Select(r => r.Anahtar).ToHashSet(), yol => Godot.ResourceLoader.Exists(yol), yayin);
    }

    private static string GodotMetni(string yol) => Godot.FileAccess.FileExists(yol)
        ? Godot.FileAccess.GetFileAsString(yol) : throw new FormatException($"Hikâye dosyası bulunamadı: {yol}");

    public static HikayePaketi Yukle(Func<string, string> oku, IReadOnlySet<string> roller,
        Func<string, bool> varlikVar, bool yayin = false) => Yukle(oku, roller, varlikVar, yayin, muhruDogrula: true);

    internal static HikayePaketi Yukle(Func<string, string> oku, IReadOnlySet<string> roller,
        Func<string, bool> varlikVar, bool yayin, bool muhruDogrula)
    {
        var dosyaOzetleri = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void OzetEkle(string ad, string metin)
        {
            if (!dosyaOzetleri.TryAdd(ad, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)))))
                throw new FormatException($"Paket dosyası birden fazla kez kullanılmış: {ad}");
        }
        string Metin(string ad)
        {
            string metin = oku(ad);
            OzetEkle(ad, metin);
            return metin;
        }
        T Dosya<T>(string ad) => Coz<T>(Metin(ad), ad);
        const string manifestAdi = "manifest.json";
        string manifestMetni = oku(manifestAdi);
        var manifest = Coz<HikayeManifest>(manifestMetni, manifestAdi);
        if (manifest.SchemaVersion != SozlesmeSurumu || !Kart.GecerliKimlik(manifest.ContentVersion) ||
            manifest.CardSchemaVersion is not (1 or YedekDeste.SozlesmeSurumu) ||
            manifest.KrizPolitikasi is not ("raporla" or "kuyrukla") || manifest.DugumDosyalari is not { Length: > 0 })
            throw new FormatException("Hikâye manifesti, kart sürümü, kriz politikası veya düğüm dosyaları geçersiz.");
        if (manifest.OncekiGorselHash != null && (!Regex.IsMatch(manifest.OncekiGorselHash, @"\A[0-9a-f]{64}\z") ||
            manifest.OncekiGorselHash == manifest.ContentHash))
            throw new FormatException("Önceki görsel paket özeti geçersiz.");
        if (manifest.EskiGorselHashleri != null && (manifest.OncekiGorselHash == null || manifest.EskiGorselHashleri.Any(ozet =>
                ozet == null || !Regex.IsMatch(ozet, @"\A[0-9a-f]{64}\z") || ozet == manifest.ContentHash || ozet == manifest.OncekiGorselHash) ||
            manifest.EskiGorselHashleri.Distinct(StringComparer.Ordinal).Count() != manifest.EskiGorselHashleri.Length))
            throw new FormatException("Eski görsel paket özetleri geçersiz.");
        var hashAlani = Regex.Match(manifestMetni, @"""content_hash""\s*:\s*""([0-9a-f]{64})""");
        if (!hashAlani.Success || hashAlani.Groups[1].Value != manifest.ContentHash)
            throw new FormatException("Manifest content_hash alanı 64 küçük onaltılık karakter olmalı.");
        var hashDegeri = hashAlani.Groups[1];
        OzetEkle(manifestAdi, manifestMetni.Remove(hashDegeri.Index, hashDegeri.Length).Insert(hashDegeri.Index, new string('0', 64)));
        var katalog = Dosya<HikayeKarakter[]>("karakterler.json");
        var paket = new HikayePaketi
        {
            Manifest = manifest,
            Denge = Dosya<HikayeDenge>("denge.json"),
            OncekiDenge = manifest.OncekiDenge == null ? null : Dosya<HikayeOncekiDenge>(YerelYol(manifest.OncekiDenge)),
            Karakterler = Indeks(katalog, k => k.Id, "karakter"),
            Roller = Indeks(katalog.Where(k => k.Rol != null), k => k.Rol, "rol"),
            Chapterlar = Indeks(Dosya<HikayeChapter[]>("chapterlar.json"), c => c.Id, "chapter"),
            Dugumler = Indeks(manifest.DugumDosyalari.SelectMany(d => Dosya<HikayeDugum[]>(YerelYol(d))), d => d.Id, "düğüm"),
            Sahneler = Indeks(Dosya<HikayeSahne[]>("sahneler.json"), s => s.Id, "sahne"),
            Gunluk = Indeks(Dosya<HikayeBilgi[]>("gunluk.json"), b => b.Id, "bilgi"),
            Havuzlar = Indeks(Dosya<HikayeHavuz[]>("kart_havuzlari.json"), h => h.Id, "havuz"),
            Devletler = Indeks(Dosya<HikayeDevlet[]>("devletler.json"), d => d.Id, "devlet"),
            Varliklar = Dosya<Dictionary<string, string>>("varliklar.json"),
            Finaller = manifest.Kesit ? new([], [], [], null, null) : Dosya<HikayeFinaller>("finaller.json"),
            Kartlar = YedekDeste.MetindenYukle(Metin(YerelYol(manifest.Deste)), roller, beklenenSurum: manifest.CardSchemaVersion),
            OzelKartlar = manifest.OzelKartlar == null ? new Dictionary<string, HikayeOzelKart>() :
                Indeks(Dosya<HikayeOzelKart[]>(YerelYol(manifest.OzelKartlar)), k => k.Id, "özel kart"),
            EpilogAlbumu = manifest.EpilogAlbumu == null ? [] : Dosya<HikayeEpilogKaydi[]>(YerelYol(manifest.EpilogAlbumu)),
            VarlikEnvanteri = manifest.VarlikEnvanteri == null ? [] :
                Dosya<HikayeVarlikKaydi[]>(YerelYol(manifest.VarlikEnvanteri))
        };
        paket.Uyarilar = paket.Dogrula(roller, varlikVar, yayin);
        string dizinOzetleri = string.Concat(dosyaOzetleri.Select(dosya => $"{dosya.Key}\t{dosya.Value.ToLowerInvariant()}\n"));
        paket.ContentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dizinOzetleri))).ToLowerInvariant();
        if (muhruDogrula && paket.ContentHash != manifest.ContentHash)
            throw new FormatException("Hikâye paketi içerik özeti manifestteki content_hash ile uyuşmuyor.");
        return paket;
    }

    internal static T Coz<T>(string metin, string ad)
    {
        try
        {
            using var belge = JsonDocument.Parse(metin);
            YedekDeste.TekrarlananAlanlariDogrula(belge.RootElement);
            return belge.RootElement.Deserialize<T>(Json) ?? throw new FormatException($"{ad}: boş içerik.");
        }
        catch (JsonException hata) { throw new FormatException($"{ad}: {hata.Message}", hata); }
    }

    private static Dictionary<TAnahtar, T> Indeks<T, TAnahtar>(IEnumerable<T> ogeler, Func<T, TAnahtar> anahtar, string ad)
    {
        var sonuc = new Dictionary<TAnahtar, T>();
        foreach (var oge in ogeler)
        {
            if (oge == null) throw new FormatException($"Boş {ad} tanımı.");
            var id = anahtar(oge);
            if (id == null || id is string metin && !Kart.GecerliKimlik(metin) || !sonuc.TryAdd(id, oge))
                throw new FormatException($"Geçersiz veya yinelenen {ad}: {id}");
        }
        return sonuc;
    }

    private static string YerelYol(string yol) =>
        !string.IsNullOrEmpty(yol) && yol.EndsWith(".json", StringComparison.Ordinal) &&
        yol.Split('/').All(parca => parca.Length > 0 && parca.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.')
            && parca is not ("." or "..")) ? yol : throw new FormatException($"Geçersiz paket yolu: {yol}");
}
