using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Krallik.Hikaye;

public sealed record HikayeCheckpoint(
    int ChapterId, string NodeId, int Konum, int FinalKonum, HikayeAsama Asama, ulong HavuzKonumu,
    Dictionary<string, int> Devlet, Dictionary<string, int> Iliskiler, Dictionary<string, string> Yasam,
    Dictionary<string, string> Bilgiler, string[] Tamamlanan, string Rota, HikayeKapi[] Kapilar,
    string[] KullanilanKartlar, string[] OlayGruplari, Dictionary<string, int> BlokKota,
    string[] KartSirasi, bool Ters, string SonRol, HikayeKarar[] Kararlar, string[] Finaller,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[] Olaylar = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[] YalnizOyuncuBilgileri = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string SiyasiSon = null,
    string InstanceToken = null, Dictionary<string, Dictionary<string, string>> AktorBilgileri = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HikayeKrizAnligi Kriz = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HikayeIktidar? Iktidar = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string ModelKarti = null);
public sealed record HikayeKayit(
    int SchemaVersion, string ContentVersion, string Mod, ulong Seed, HikayeGirdi[] Girdiler,
    HikayeCheckpoint Checkpoint, string ContentHash, Guid RunId, int EventSeq);

internal sealed class HikayeKayitUyumsuz(string mesaj) : FormatException(mesaj);

public sealed partial class HikayeOturumu
{
    public const int KayitSurumu = 2;
    internal HikayePaketi Paket => _paket;

    public string KaydiAl() => JsonSerializer.Serialize(new HikayeKayit(
        KayitSurumu, IcerikSurumu, "hikaye", Seed, _girdiler.ToArray(), Checkpoint(),
        _oncekiDenge?.ContentHash ?? _paket.ContentHash, RunId, _girdiler.Count), HikayePaketi.Json);

    private HikayeCheckpoint Checkpoint() => new(
        Chapter.Id, Dugum.Id, _konum, _finalKonum, Asama, _rastgele,
        _devlet, _iliski, _yasam, BilgiAnligi(OyuncuBilgisi),
        _tamamlanan.Order(StringComparer.Ordinal).ToArray(), Rota, _kapilar.ToArray(),
        _kullanilanKartlar.Order(StringComparer.Ordinal).ToArray(), _gruplar.Order(StringComparer.Ordinal).ToArray(),
        _blokKota, _plan.Select(k => k.OlayKimligi).ToArray(), _ters, _sonRol, _kararlar.ToArray(), _final.Select(f => f.Id).ToArray(),
        _olaylar.Count == 0 ? null : _olaylar.Order(StringComparer.Ordinal).ToArray(),
        OyuncuBilgisi.SetEquals(_aktorBilgileri[Oyuncu]) ? null :
            OyuncuBilgisi.Except(_aktorBilgileri[Oyuncu]).Order(StringComparer.Ordinal).ToArray(),
        SiyasiSon, Asama == HikayeAsama.Bitti ? null : Kimlik,
        _aktorBilgileri.OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, k => BilgiAnligi(k.Value)),
        KrizKuyruguVar ? new(_sinirDonemleri, _bekleyenKrizler.ToArray(), _aktifKriz, _blokKrizSayisi, _oncekiKartKriz) : null,
        KrizKuyruguVar ? Iktidar : null,
        _modelKarti == null ? null : _girdiler.Last(girdi => girdi.Islem == "model").ModelKarti);

    private Dictionary<string, string> BilgiAnligi(IEnumerable<string> bilgiler) =>
        bilgiler.Order(StringComparer.Ordinal).ToDictionary(id => id, id => _paket.Gunluk[id].Seviye);

    private void GecmisiOynat(IEnumerable<HikayeGirdi> girdiler)
    {
        foreach (var girdi in girdiler)
        {
            bool gecerli = girdi?.Islem switch
            {
                "sol" => KararVer(girdi.Kimlik, HikayeYon.Sol),
                "sag" => KararVer(girdi.Kimlik, HikayeYon.Sag),
                "devam" => DevamEt(girdi.Kimlik),
                "model" => ModelKartiniSec(girdi.Kimlik, girdi.ModelKarti, gecmisten: true),
                _ => false
            };
            if (!gecerli) throw new FormatException("Hikâye olay geçmişi geçersiz.");
        }
    }

    /// <summary>Aynı tohumla hikâyeyi bu bölümün girişine kadar yeniden oynar; kurtulma hakları da o anki hâline döner.</summary>
    public HikayeOturumu BolumBasindan()
    {
        var oturum = new HikayeOturumu(_paket, Seed, RunId, _oncekiDenge);
        oturum.GecmisiOynat(_girdiler.Take(BolumBasiGirdisi).ToArray());
        return oturum;
    }

    public static HikayeOturumu Kayittan(HikayePaketi paket, string json)
    {
        var kayit = HikayePaketi.Coz<HikayeKayit>(json, "hikâye kaydı");
        if (kayit.SchemaVersion <= 0 || kayit.Mod == null)
            throw new FormatException("Hikâye kaydının biçim alanları eksik.");
        if (kayit.SchemaVersion != KayitSurumu || kayit.Mod != "hikaye")
            throw new HikayeKayitUyumsuz("Bu hikâye kayıt sürümü desteklenmiyor. Kayıt, oluşturulduğu sürümle açılmalı.");
        if (!Krallik.Kart.GecerliKimlik(kayit.ContentVersion) || kayit.ContentHash is not { Length: 64 } ||
            !kayit.ContentHash.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f') ||
            kayit.Checkpoint == null || kayit.Girdiler == null || kayit.RunId == Guid.Empty || kayit.EventSeq != kayit.Girdiler.Length)
            throw new FormatException("Hikâye kaydının içerik kimliği, checkpoint veya olay geçmişi geçersiz.");
        var onceki = paket.OncekiDenge;
        bool oncekiDenge = onceki != null && kayit.ContentVersion == onceki.ContentVersion &&
            (kayit.ContentHash == onceki.ContentHash || kayit.ContentHash == onceki.OncekiGorselHash);
        bool guncelDenge = kayit.ContentVersion == paket.Manifest.ContentVersion &&
            (kayit.ContentHash == paket.ContentHash || kayit.ContentHash == paket.Manifest.OncekiGorselHash);
        if (!guncelDenge && !oncekiDenge)
            throw new HikayeKayitUyumsuz($"Hikâye içeriği farklı ({kayit.ContentVersion}). Kayıt kendi içerik sürümü ve özetiyle açılmalı.");
        var oturum = new HikayeOturumu(paket, kayit.Seed, kayit.RunId, oncekiDenge ? onceki : null);
        oturum.GecmisiOynat(kayit.Girdiler);
        var beklenen = JsonSerializer.SerializeToElement(oturum.Checkpoint(), HikayePaketi.Json);
        var kaydedilen = JsonSerializer.SerializeToElement(kayit.Checkpoint, HikayePaketi.Json);
        if (!JsonElement.DeepEquals(beklenen, kaydedilen))
            throw new FormatException("Hikâye checkpoint’i olay geçmişiyle uyuşmuyor.");
        return oturum;
    }
}

public static class HikayeKayitDeposu
{
    private static readonly object YazmaKilidi = new();

    public static bool Var(string yol) => File.Exists(yol) || File.Exists(YedekYolu(yol));

    public static string[] KesifleriOku(string yol)
    {
        if (!File.Exists(yol)) return [];
        var kesifler = HikayePaketi.Coz<string[]>(File.ReadAllText(yol), "hikâye profili");
        if (kesifler.Any(k => !Kart.GecerliKimlik(k)))
            throw new FormatException("Hikâye profilindeki keşif kimliği geçersiz.");
        return kesifler;
    }

    public static void KesifKaydet(string yol, string son)
    {
        lock (YazmaKilidi)
        {
            using var kilit = SlotaYazmaKilidi(yol);
            var onceki = KesifleriOku(yol);
            if (!onceki.Contains(son))
                AtomikYaz(yol, JsonSerializer.Serialize(onceki.Append(son).Order(StringComparer.Ordinal)));
        }
    }

    public static HikayeOturumu Isle(string yol, HikayeOturumu oturum, Func<HikayeOturumu, bool> islem)
    {
        var aday = oturum.KayitAdayi(islem);
        if (aday == null) return oturum;
        lock (YazmaKilidi)
        {
            using var kilit = SlotaYazmaKilidi(yol);
            string onceki = oturum.KaydiAl();
            if (!AyniKayit(yol, onceki, oturum.Paket))
                throw new IOException("Hikâye kaydı başka bir işlemde ilerledi. Devam etmek için kaydı yeniden aç.");
            AtomikYaz(YedekYolu(yol), onceki);
            AtomikYaz(yol, aday.KaydiAl());
            return aday;
        }
    }

    private static bool AyniKayit(string yol, string beklenen, HikayePaketi paket)
    {
        if (File.Exists(yol) && File.ReadAllText(yol) == beklenen) return true;
        return Oku(yol, paket).KaydiAl() == beklenen;
    }

    internal static string YeniSlot(string ilkSlot, HikayeOturumu oturum)
    {
        lock (YazmaKilidi)
        {
            using var kilit = SlotaYazmaKilidi(ilkSlot + ".slotlar");
            for (int no = 1; ; no++)
            {
                string yol = SlotYolu(ilkSlot, no);
                if (Var(yol)) continue;
                using var slotKilidi = SlotaYazmaKilidi(yol);
                if (Var(yol)) continue;
                AtomikYaz(yol, oturum.KaydiAl(), uzerineYaz: false);
                return yol;
            }
        }
    }

    internal static IEnumerable<(int No, string Yol)> SlotlariBul(string ilkSlot)
    {
        string dizin = Path.GetDirectoryName(ilkSlot);
        string ad = Path.GetFileNameWithoutExtension(ilkSlot);
        if (Var(ilkSlot)) yield return (1, ilkSlot);
        if (!Directory.Exists(dizin)) yield break;
        var numaralar = new SortedSet<int>();
        foreach (string yol in Directory.EnumerateFiles(dizin, $"{ad}.*.json*"))
        {
            string dosya = Path.GetFileName(yol);
            if (dosya.EndsWith(".bak", StringComparison.Ordinal)) dosya = dosya[..^4];
            if (dosya.StartsWith(ad + ".", StringComparison.Ordinal) && dosya.Length > ad.Length + 6 &&
                dosya.EndsWith(".json", StringComparison.Ordinal) && int.TryParse(dosya.AsSpan(ad.Length + 1, dosya.Length - ad.Length - 6), out int no) &&
                no >= 2 && dosya == Path.GetFileName(SlotYolu(ilkSlot, no))) numaralar.Add(no);
        }
        foreach (int no in numaralar.Reverse()) yield return (no, SlotYolu(ilkSlot, no));
    }

    private static string SlotYolu(string ilkSlot, int no) =>
        no == 1 ? ilkSlot : Path.ChangeExtension(ilkSlot, $".{no}.json");

    public static void Yaz(string yol, HikayeOturumu oturum)
    {
        lock (YazmaKilidi)
        {
            using var kilit = SlotaYazmaKilidi(yol);
            string onceki = null;
            if (File.Exists(yol))
            {
                try
                {
                    string metin = File.ReadAllText(yol);
                    HikayeOturumu.Kayittan(oturum.Paket, metin);
                    onceki = metin;
                }
                catch (FormatException) { } // Geçerli son yedeğin üzerine bozuk veya uyumsuz kayıt yazma.
            }
            if (onceki != null) AtomikYaz(YedekYolu(yol), onceki);
            AtomikYaz(yol, oturum.KaydiAl());
        }
    }

    private static void AtomikYaz(string yol, string metin, bool uzerineYaz = true)
    {
        string tamYol = Path.GetFullPath(yol);
        string gecici = $"{tamYol}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var akim = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                akim.Write(System.Text.Encoding.UTF8.GetBytes(metin));
                akim.Flush(flushToDisk: true);
            }
            File.Move(gecici, tamYol, overwrite: uzerineYaz);
        }
        finally { File.Delete(gecici); }
    }

    public static HikayeOturumu Oku(string yol, HikayePaketi paket)
    {
        try { return HikayeOturumu.Kayittan(paket, File.ReadAllText(yol)); }
        catch (Exception hata) when ((hata is IOException || hata is FormatException and not HikayeKayitUyumsuz) &&
            File.Exists(YedekYolu(yol)))
        {
            return HikayeOturumu.Kayittan(paket, File.ReadAllText(YedekYolu(yol)));
        }
    }

    private static string YedekYolu(string yol) => yol + ".bak";
    private static FileStream SlotaYazmaKilidi(string yol) => new(yol + ".lock", FileMode.OpenOrCreate,
        FileAccess.ReadWrite, FileShare.None);
}
