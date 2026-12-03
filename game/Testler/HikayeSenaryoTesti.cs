using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Krallik.Hikaye;

public partial class HikayeTesti
{
    private readonly Dictionary<string, string> _bolumUcDalKayitlari = new();

    private void TamSenaryo()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        var beta = new HikayeBetaRaporu(paket);
        var krizKartlari = paket.OzelKartlar.Values.Count(c => c.Kind == "crisis");
        Kosul(paket.Chapterlar.Count == 6 && paket.OzelKartlar.Count == 134 && krizKartlari == 8,
            "Altı bölüm, 126 senaryo kartı ve sekiz kriz kartı bekleniyor.");
        var sonlar = new HashSet<string>();
        var rotalar = new HashSet<string>();
        var kisiselSonlar = new HashSet<string>();
        var tutumlar = new HashSet<(string, string)>();
        var elifKaderleri = new HashSet<string>();
        var krizler = new HashSet<string>();
        var darbeDurumlari = new HashSet<string>();
        var aciklikSonuclari = new HashSet<string>();
        var dalTohumlari = new SortedDictionary<string, ulong>(StringComparer.Ordinal);
        var sonTohumlari = new Dictionary<string, ulong>();
        var sahneKaynaklari = paket.Sahneler.Values.Select(s => s.SourceRef).ToHashSet();
        Kosul(sahneKaynaklari.Count == 65 && !sahneKaynaklari.Contains(null) && paket.EpilogAlbumu.Length == 31,
            "65 kaynak sahne ve 31 karakter albümü kayıtlı olmalı.");
        Kosul(paket.VarlikEnvanteri.All(v => !v.YerTutucu) &&
            paket.Karakterler.Values.Select(k => k.Portre).Distinct().Count() == 31 &&
            paket.VarlikEnvanteri.Where(v => v.Tip == "portre")
                .All(v => ResourceLoader.Exists(paket.Varliklar[v.Id], "Texture2D")),
            "Tam senaryo her karakter için ayrı bir portre ve geçerli yaş varyantları gerektirir.");
        RotaEsitlikleri(paket);
        BetaEsikleri();
        foreach (var (siyasi, beklenen) in new[] { ("altin_cag_ideal", "UKUUUU"), ("altin_cag_mutevazi", "UKUUUU"),
            ("demir_taht", "UKUUUU"), ("iki_sancak", "UUUUUU"), ("kirik_tac", "KKUUUK"), ("son_han", "XKUKKX"), ("sessiz_veda", "UUUUUX") })
            Kosul(new string(Enumerable.Range(1, 6).Select(g => HikayeOturumu.KapanisUyumu(siyasi, g)).ToArray()) == beklenen,
                $"{siyasi}: siyasi/kişisel uyum matrisi kaynakla tutarsız.");
        for (ulong seed = 0; seed < 96; seed++)
        {
            var oyun = new HikayeOturumu(paket, seed);
            var secim = new Random((int)seed);
            var normalGruplar = new HashSet<string>();
            var kaydaDeger = new HashSet<string>();
            string siyasiKilit = null;
            HikayeBetaRaporu.FinalOncesi finalOncesi = null;
            for (int adim = 0; adim < 800 && oyun.Asama != HikayeAsama.Bitti; adim++)
            {
                var onceki = oyun.Dugum;
                if (oyun.Asama == HikayeAsama.Sahne && onceki.Chapter == 3)
                {
                    string dal = onceki.Id switch
                    {
                        "ch03_s03" => oyun.OlayGerceklesti("c010_a") ? "hasat" : "susuz",
                        "ch03_s04" => oyun.OlayGerceklesti("c018_a") ? "han" : "kervan",
                        "ch03_s06_03" => HikayeOturumu.Aralik(oyun.Iliskiler["selcen"], "dusuk", "orta", "yakin"),
                        "ch03_s06_06" => oyun.OlayGerceklesti("ahu_karsilikli") ? "karsilikli" :
                            HikayeOturumu.Aralik(oyun.Iliskiler["ahu"], "dusuk", "orta", "dostluk"),
                        "ch03_s06_aciklik" => "aciklik",
                        _ when onceki.Id.Contains("_rota_", StringComparison.Ordinal) => "esitlik",
                        _ => null
                    };
                    if (dal != null && !_bolumUcDalKayitlari.ContainsKey($"{onceki.Id}~{dal}"))
                        _bolumUcDalKayitlari.Add($"{onceki.Id}~{dal}", oyun.KaydiAl());
                }
                try
                {
                    var finalAdayi = beta.FinalAdayi(oyun);
                    if (oyun.Asama == HikayeAsama.Kart)
                    {
                        beta.KartAcildi(oyun);
                        var kart = oyun.Kart;
                        string ozelId = oyun.AktifOzelKartId;
                        var yon = SenaryoSecimi(oyun, seed, secim);
                        if (ozelId != null && dalTohumlari.TryAdd(ozelId, seed))
                        {
                            foreach (var (taraf, secenek) in new[] { (HikayeYon.Sol, "A"), (HikayeYon.Sag, "B") })
                            {
                                var dal = oyun.KayitAdayi(kopya => kopya.KararVer(kart.Kimlik, taraf));
                                Kosul(dal?.SonKarar?.SourceOption == secenek && dal.SonKarar.KartId == ozelId &&
                                    dal.DevamEt(dal.Kimlik), $"{ozelId}/{secenek}: ulaşılmış durumdan kart dalı ilerlemedi.");
                            }
                        }
                        if (oyun.SiyasiSon != null)
                            Kosul(oyun.AktifOzelKartId is "C125" or "C126", "Siyasi finalden sonra genel veya kriz kartı açıldı.");
                        if (oyun.AktifNormalKart is { } normal)
                            Kosul(normalGruplar.Add(HikayePlanlayici.Grup(normal)), "Normal kartın olay grubu tekrarlandı.");
                        if (seed < 3 && oyun.AktifOzelKartId is { } id && kaydaDeger.Add(id) &&
                            (id is "C001" or "C063" or "C092" or "C125" or "C126" or "C127"))
                        {
                            var kayitAnligi = oyun.KaydiAl();
                            oyun = HikayeOturumu.Kayittan(paket, kayitAnligi);
                            Kosul(kayitAnligi == oyun.KaydiAl() && kart == oyun.Kart, "Aktif senaryo kartı kayıt sonrası değişti.");
                        }
                        if (kart.KonusanId != null)
                            Kosul(oyun.Yasam[kart.KonusanId] == "canli", "Erişilemez konuşan karar kartında açıldı.");
                        bool selcenBiliyor = oyun.OlayGerceklesti("selcen_yakinligi_biliyor");
                        Kosul(oyun.KararVer(kart.Kimlik, yon),
                            "Senaryo kararı kabul edilmedi.");
                        if (ozelId == "C091" && yon == HikayeYon.Sol)
                        {
                            Kosul(oyun.SonKarar.IstenenIliskiEtkisi.GetValueOrDefault("selcen") == (selcenBiliyor ? 5 : 0),
                                "C091, Selcen’in bilgisine göre ilişki etkilemeli.");
                            aciklikSonuclari.Add(selcenBiliyor ? "c091_biliniyor" : "c091_bilinmiyor");
                        }
                        if (ozelId == "C096" && yon == HikayeYon.Sol && oyun.OlayGerceklesti("ahu_karsilikli"))
                        {
                            Kosul(oyun.SonKarar.IstenenIliskiEtkisi["selcen"] == (selcenBiliyor ? 10 : 5),
                                "Gizleme sonucu yalnız ilk açıklamada uygulanmalı.");
                            aciklikSonuclari.Add(selcenBiliyor ? "c096_tekrar_yok" : "c096_gizleme");
                        }
                        if (ozelId == "C115")
                            Kosul(oyun.SonKarar.IstenenIliskiEtkisi.ContainsKey("elif") == (oyun.Yasam["elif"] != "olu"),
                                "C115 ölü Elif’in ilişkisini değiştirmemeli.");
                    }
                    else
                    {
                        if (oyun.Asama is HikayeAsama.Sahne or HikayeAsama.Final or HikayeAsama.SiyasiSon)
                            Kosul(oyun.Sahne?.Satirlar.Length > 0, $"Boş sahne: {oyun.Dugum.Id}.");
                        Kosul(oyun.DevamEt(oyun.Kimlik), "Senaryo devamı kabul edilmedi.");
                    }
                    if (oyun.SiyasiSon != null)
                    {
                        if (siyasiKilit == null)
                        {
                            finalOncesi = finalAdayi;
                            beta.SiyasiSonAcildi(oyun);
                        }
                        siyasiKilit ??= oyun.SiyasiSon;
                        Kosul(siyasiKilit == oyun.SiyasiSon, "Siyasi sonuç VI.07 sonrasında değişti.");
                    }
                }
                catch (Exception e) { throw new InvalidOperationException($"Seed {seed}, {onceki.Id} → {oyun.Dugum.Id}", e); }
            }
            Kosul(oyun.Asama == HikayeAsama.Bitti && oyun.OlayGerceklesti("aras_togani_korudu") &&
                oyun.OlayGerceklesti("eren_kurtarildi") && oyun.OlayGerceklesti("eren_kimligi"),
                $"Seed {seed}: altı bölüm ve sabit sahneler tamamlanmadı.");
            Kosul(oyun.Rota switch
            {
                "divan" => RotaKartlari(oyun, 64, 70),
                "kilic" => RotaKartlari(oyun, 71, 78),
                "baris" => RotaKartlari(oyun, 79, 85),
                _ => false
            }, $"Seed {seed}: IV. bölüm rota kartları karıştı.");
            string kayit = oyun.KaydiAl();
            if (seed == 0)
            {
                string eski = kayit.Replace(paket.ContentHash, paket.Manifest.OncekiGorselHash, StringComparison.Ordinal);
                Kosul(eski != kayit && HikayeOturumu.Kayittan(paket, eski).KaydiAl() == kayit,
                    "Beta oturumu yeni portre ve sahne paketiyle birebir açılmalı.");
                Hata(() => HikayeOturumu.Kayittan(paket,
                    eski.Replace("\"node_id\":\"" + oyun.Dugum.Id + "\"", "\"node_id\":\"olmayan\"", StringComparison.Ordinal)),
                    "checkpoint");
            }
            if (sonlar.Count < 7 && !sonlar.Contains(oyun.SiyasiSon) || seed < 3)
                Kosul(HikayeOturumu.Kayittan(paket, kayit).KaydiAl() == kayit, $"Seed {seed}: tam senaryo kaydı tekrarlanamadı.");
            rotalar.Add(oyun.Rota);
            sonlar.Add(oyun.SiyasiSon);
            sonTohumlari.TryAdd(oyun.SiyasiSon, seed);
            string romantik = Enumerable.Range(1, 6).Select(n => $"g{n}").Single(oyun.OlayGerceklesti);
            kisiselSonlar.Add(romantik);
            var togan = new[] { "togan_talip", "togan_muzakere", "togan_ret" }.Single(oyun.OlayGerceklesti);
            var timur = new[] { "timur_togan", "timur_tarafsiz", "timur_aras" }.Single(oyun.OlayGerceklesti);
            tutumlar.Add((togan, timur));
            string elif = new[] { "elif_olum", "elif_cekildi", "elif_tehlikeyi_atlatti", "elif_korundu", "elif_guvende" }
                .Single(oyun.OlayGerceklesti);
            elifKaderleri.Add(elif);
            beta.OturumBitti(oyun, finalOncesi, romantik, elif);
            darbeDurumlari.Add(new[] { "darbe_onlendi", "darbe_uzlasildi", "darbe_aktif" }.Single(oyun.OlayGerceklesti));
            Kosul(oyun.KarakterEpiloglari.Select(k => k.KarakterId).Distinct().Count() == 31 &&
                (elif != "elif_olum" || oyun.Yasam["elif"] == "olu" &&
                    oyun.KarakterEpiloglari.Single(k => k.KarakterId == "elif").Metin.Contains("suretlerle")),
                $"Seed {seed}: epilog veya Elif'in kalıcı kaderi hatalı.");
            foreach (var k in oyun.Kararlar)
                if (paket.OzelKartlar.TryGetValue(k.KartId, out var ozel) && ozel.Kind == "crisis")
                    krizler.Add(k.KartId);
            var oturumKrizleri = oyun.Kararlar.Where(k => paket.OzelKartlar.TryGetValue(k.KartId, out var ozel) &&
                ozel.Kind == "crisis");
            Kosul(oturumKrizleri.GroupBy(k => k.DugumId).All(g => g.Count() <= 2 && paket.Dugumler[g.Key].Tip == "card_block"),
                "Krizler güvenli kart bloklarında ve kota içinde kalmalı.");
            var bolumKararlari = oyun.Kararlar.GroupBy(k => paket.Dugumler[k.DugumId].Chapter).ToDictionary(g => g.Key, g => g.Count());
            Kosul(bolumKararlari[1] == 18 && bolumKararlari[2] == 28 && bolumKararlari[3] is >= 40 and <= 42 &&
                bolumKararlari[4] == 48 && bolumKararlari[5] == 43, $"Seed {seed}: bölüm kart kotaları bozuldu.");
            Kosul(oyun.Kararlar.Count is >= 180 and <= 220 &&
                (oyun.SiyasiSon != "son_han" || romantik is not ("g1" or "g6")) &&
                (oyun.SiyasiSon != "sessiz_veda" || romantik != "g6") &&
                (romantik != "g2" || oyun.OlayGerceklesti("evlilik_bitti") && oyun.OlayGerceklesti("ahu_karsilikli")),
                $"Seed {seed}: karar sayısı veya siyasi/kişisel uyum bozuldu.");
            if (seed < 24 || seed is 24 or 48 or 72) GD.Print(
                $"BUYRUK seed={seed}, rota={oyun.Rota}, son={oyun.SiyasiSon}, kişisel={romantik}, karar={oyun.Kararlar.Count}");
        }
        Kosul(rotalar.Count == 3, "Simülasyonda üç rota açılmalı.");
        Kosul(dalTohumlari.Count == 134, $"134 özel kartın iki dalı da denetlenmeli. Açılan kart: {dalTohumlari.Count}.");
        Kosul(aciklikSonuclari.Count == 4,
            $"C091 ve C096 için iki bilgi durumu da denenmeli. Açılanlar: {string.Join(", ", aciklikSonuclari.Order())}");
        Kosul(sonlar.Count == 7 && kisiselSonlar.Count == 6 && tutumlar.Count == 9 && elifKaderleri.Count == 5 &&
            krizler.Count == 8 && darbeDurumlari.Count == 3,
            $"Eksik kapsam: siyasi {sonlar.Count}/7, kişisel {kisiselSonlar.Count}/6, V.06 {tutumlar.Count}/9, " +
            $"Elif {elifKaderleri.Count}/5, kriz {krizler.Count}/8.");
        GD.Print($"BUYRUK ROTASI {string.Join(", ", rotalar.Order())} · SİYASİ SONLAR {string.Join(", ", sonlar.Order())}");
        GD.Print($"KİŞİSEL {string.Join(", ", kisiselSonlar.Order())} · V.06 {tutumlar.Count}/9 · ELİF {string.Join(", ", elifKaderleri.Order())} · KRİZ {string.Join(", ", krizler.Order())}");
        GD.Print($"FİNAL TOHUMLARI {string.Join(", ", sonTohumlari.OrderBy(s => s.Key).Select(s => $"{s.Key}={s.Value}"))}");
        beta.Yaz(dalTohumlari);
    }

    private void BetaEsikleri()
    {
        foreach (var (puan, beklenen) in new[] { (44, "düşük"), (45, "orta"), (64, "orta"), (65, "yüksek") })
            Kosul(HikayeOturumu.Aralik(puan, "düşük", "orta", "yüksek") == beklenen, $"IV.06 veya V.06 sınırı {puan} yanlış.");
        foreach (var (puan, beklenen) in new[] { (64, (string)null), (65, "selim_ima"), (79, "selim_ima"), (80, "selim_erken") })
            Kosul(HikayeOturumu.SelimItirafOlayi(puan) == beklenen, $"Selim'in IV.07 sınırı {puan} yanlış.");
        Kosul(!HikayeOturumu.AhuErkenItiraf(79) && HikayeOturumu.AhuErkenItiraf(80), "Ahu'nun IV.07 sınırı yanlış.");
        foreach (var (timur, elif, beklenen) in new[] { (34, 64, "elif_cekildi"), (34, 65, "elif_olum"),
            (35, 65, "elif_tehlikeyi_atlatti"), (64, 64, "elif_tehlikeyi_atlatti"), (65, 65, "elif_korundu") })
        {
            Kosul(HikayeOturumu.ElifKaderi(true, timur, elif) == beklenen, $"Elif kader sınırı {timur}/{elif} yanlış.");
            Kosul(HikayeOturumu.ElifKaderi(false, timur, elif) == "elif_guvende", "Engellenen darbe Elif'i tehlikeye atmamalı.");
        }
    }

    private void RotaEsitlikleri(HikayePaketi paket)
    {
        var dugum = paket.Dugumler["ch03_s07_rota"];
        var gruplar = new Dictionary<string, string[]>
        {
            ["divan"] = ["selim", "kemal", "elif"], ["kilic"] = ["timur", "alper", "sungur"],
            ["baris"] = ["suna", "savci", "batur"]
        };
        var kisiler = gruplar.Values.SelectMany(g => g).ToDictionary(k => k, _ => 50);
        string Hedef(params string[] yuksek)
        {
            foreach (var (rota, kisiler_) in gruplar)
                foreach (string kisi in kisiler_) kisiler[kisi] = yuksek.Contains(rota) ? 51 : 49;
            return HikayeKosulu.Hedef(dugum, kisiler);
        }
        foreach (string rota in gruplar.Keys)
            Kosul(Hedef(rota) == $"ch04_rota_{rota}", "Eşik koşulsuz en yüksek rota toplamı kazanmalı.");
        Kosul(Hedef("divan", "kilic").EndsWith("divan_kilic_gorusme") &&
            Hedef("divan", "baris").EndsWith("divan_baris_gorusme") &&
            Hedef("kilic", "baris").EndsWith("kilic_baris_gorusme") &&
            Hedef("divan", "kilic", "baris").EndsWith("divan_kilic_ilk_gorusme"),
            "İki ve üç grup eşitliği doğru temsilcileri açmalı.");
        foreach (var gruplar_ in new[] { new[] { "divan", "kilic" }, new[] { "divan", "baris" },
                     new[] { "kilic", "baris" }, new[] { "divan", "kilic", "baris" } })
        {
            string hedef = Hedef(gruplar_);
            Kosul(paket.Dugumler[hedef].SahneId is { } sahne && HikayeAcilisSinematigi.Destekler(sahne),
                $"{hedef} kaynak eşitliğinden açılan bir sinematik olmalı.");
        }
    }

    private static HikayeYon SenaryoSecimi(HikayeOturumu oyun, ulong seed, Random secim)
    {
        var varsayilan = secim.Next(2) == 0 ? HikayeYon.Sol : HikayeYon.Sag;
        if (seed < 24) return varsayilan;
        string id = oyun.AktifOzelKartId;
        if (seed == 49 && id is ("C091" or "C096")) return HikayeYon.Sol;
        if (seed < 48)
        {
            if (seed % 5 == 0 && id is ("C031" or "C032" or "C059" or "C060" or "C091" or "C096"))
                return HikayeYon.Sol;
            if (id is "C003" or "C004" or "C005" or "C006" or "C018" or "C019" or "C020" or "C028" or "C033" or
                "C034" or "C035" or "C038" or "C039" or "C040" or "C041" or "C042" or "C043" or "C045" or "C047" or "C048" or "C050" or "C058" or
                "C061" or "C062" or "C064" or "C065" or "C068" or "C089" or "C090" or "C093" or "C097" or
                "C099" or "C100" or "C101" or "C102" or "C103" or "C104" or "C105" or "C108" or "C117" or "C118" or "C119" or "C120" or
                "C121" or "C122" or "C125")
                return HikayeYon.Sol;
            if (id == "C124") return seed % 2 == 0 ? HikayeYon.Sol : HikayeYon.Sag;
            if (oyun.AktifNormalKart is { } kart && oyun.Devlet["para"] < 48)
            {
                var sol = kart.Sol.Etki.GetValueOrDefault("para");
                var sag = kart.Sag.Etki.GetValueOrDefault("para");
                if (sol != sag) return (sol > sag) != oyun.Kart.Ters ? HikayeYon.Sol : HikayeYon.Sag;
            }
            if (oyun.AktifNormalKart?.Konusan is "vezir" or "hazinedar" or "baskatip" or "saray_hatun")
                return Istek(oyun, varsayilan);
        }
        else
        {
            if (id is "C032" or "C059" or "C060" or "C089" or "C099" or "C100" or "C107" or "C108" or "C121" or "C122")
                return HikayeYon.Sol;
            if (id is "C007" or "C030" or "C031" or "C058" or "C090" or "C091" or "C096" or "C125")
                return seed % 4 == 2 && id == "C125" ? HikayeYon.Sol : HikayeYon.Sag;
            if (id == "C126") return seed % 2 == 0 ? HikayeYon.Sol : HikayeYon.Sag;
        }
        return varsayilan;
    }

    private static HikayeYon Istek(HikayeOturumu oyun, HikayeYon varsayilan) =>
        oyun.AktifNormalKart.Istedigi switch
        {
            "Sol" => oyun.Kart.Ters ? HikayeYon.Sag : HikayeYon.Sol,
            "Sağ" => oyun.Kart.Ters ? HikayeYon.Sol : HikayeYon.Sag,
            _ => varsayilan
        };

    private static bool RotaKartlari(HikayeOturumu oyun, int ilk, int son) =>
        oyun.Kararlar.Where(k => k.KartId.Length == 4 && k.KartId[0] == 'C' &&
            int.TryParse(k.KartId.AsSpan(1), out int n) && n is >= 64 and <= 85)
            .Select(k => int.Parse(k.KartId.AsSpan(1))).SequenceEqual(Enumerable.Range(ilk, son - ilk + 1));

    private async Task TamSenaryoArayuzu()
    {
        string klasor = Path.Combine(Path.GetTempPath(), $"buyruk-tam-{Guid.NewGuid():N}");
        Directory.CreateDirectory(klasor);
        var ekran = GD.Load<PackedScene>("res://Sahneler/Hikaye.tscn").Instantiate<HikayeEkrani>();
        ekran.SenaryoKayitYolu = Path.Combine(klasor, "oyun.json");
        ekran.ProfilYolu = Path.Combine(klasor, "profil.json");
        ekran.KayitYolu = Path.Combine(klasor, "demo.json");
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini);

        void Tikla(string metin) => ekran.FindChildren("*", "Button", true, false)
            .OfType<Button>().Single(b => b.IsVisibleInTree() && b.Text == metin).EmitSignal(BaseButton.SignalName.Pressed);
        string[] GorunenMetinler() => ekran.FindChildren("*", "Label", true, false)
            .OfType<Label>().Where(l => l.IsVisibleInTree()).Select(l => l.Text).ToArray();
        async Task Bekle()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        async Task GoruntuKaydet(string ad)
        {
            if (DisplayServer.GetName() == "headless") return;
            await Bekle();
            var boyut = GetWindow().Size;
            string bolum = ad switch
            {
                _ when ad.StartsWith("III-", StringComparison.Ordinal) || ad.StartsWith("ch03_", StringComparison.Ordinal) => "bolum_iii",
                _ when ad.StartsWith("II-", StringComparison.Ordinal) || ad.StartsWith("ch02_", StringComparison.Ordinal) => "bolum_ii",
                _ => "bolum_i"
            };
            string dizin = ProjectSettings.GlobalizePath($"res://.godot/testler/{bolum}/{boyut.X}x{boyut.Y}");
            Directory.CreateDirectory(dizin);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dizin, ad + ".png"));
        }

        try
        {
            AddChild(ekran);
            await Bekle();
            Tikla("Hikâyeyi Oyna");
            Kosul(!GorunenMetinler().Contains("Sinematik Provalar") &&
                !ekran.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Any(dugme => dugme.IsVisibleInTree() && dugme.Text == "Sinematik Provalar"),
                "Sinematikler normal hikâye içinde açılmalı.");
            Tikla("Keşifler");
            Kosul(GorunenMetinler().Contains("Henüz bir siyasi son keşfedilmedi."),
                "Keşifler açılmamış siyasi sonları göstermemeli.");
            Tikla("Geri Dön");
            Tikla("Yeni Hikâye");
            await Bekle();
            var giris = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(giris.Dugum.Id == "ch01_s01" && !File.Exists(ekran.KayitYolu),
                "Hikâye menüsü tam senaryoyu ayrı kayıt yuvasında açmalı.");
            HikayeAcilisSinematigi Sinematik() =>
                ekran.GetNode<Control>("%Sinematik").GetChildren().OfType<HikayeAcilisSinematigi>().Single();
            var kurulus = Sinematik();

            static void MenudenAc(HikayeAcilisSinematigi sahne) =>
                sahne.GetNode<Button>("SahneMenusu").EmitSignal(Button.SignalName.Pressed);

            static void RepligiGec(HikayeAcilisSinematigi sahne)
            {
                if (sahne.GetNode<Label>("Replik").VisibleCharacters >= 0) sahne.Ilerle();
                sahne.Ilerle();
            }

            void SahneyeTikla(HikayeAcilisSinematigi sahne)
            {
                Vector2 nokta = sahne.FilmAlani().GetCenter() + sahne.GlobalPosition;
                foreach (bool basili in new[] { true, false })
                    GetViewport().PushInput(new InputEventMouseButton
                    {
                        ButtonIndex = MouseButton.Left, Pressed = basili, Position = nokta, GlobalPosition = nokta
                    }, inLocalCoords: true);
            }

            void AltyaziyiDogrula(HikayeAcilisSinematigi sahne)
            {
                Rect2 kutu = sahne.AltyaziAlani;
                var altyazi = sahne.GetNode<Label>("Replik");
                var devam = sahne.GetNode<Button>("ReplikDevam");
                var menu = sahne.GetNode<Button>("SahneMenusu");
                Rect2 kadraj = sahne.FilmAlani();
                Kosul(kutu.HasArea() && Mathf.IsEqualApprox(kutu.End.Y, kadraj.End.Y) &&
                    kutu.Size.X == kadraj.Size.X && kutu.Position.X == kadraj.Position.X &&
                    altyazi.IsVisibleInTree() && devam.IsVisibleInTree() == (altyazi.VisibleCharacters < 0) &&
                    kutu.Encloses(new Rect2(altyazi.Position, altyazi.Size)) &&
                    kutu.Encloses(new Rect2(devam.Position, devam.Size)) &&
                    devam.Size.Y < 40 && devam.Position.X > kutu.GetCenter().X &&
                    Mathf.IsEqualApprox(devam.GetRect().End.Y, kutu.End.Y - 7) && menu.Position.Y < kutu.Position.Y &&
                    menu.Position.X >= sahne.Size.X - 65 && !ekran.GetNode<Control>("%Cerceve").IsVisibleInTree(),
                    $"Altyazı kadrajın altına bindirilmeli. Küçük devam düğmesi sağ altta ve menü sağ üstte kalmalı. " +
                    $"Ekran {sahne.Size}, kutu {kutu}, yazı {altyazi.GetRect()}, devam {devam.GetRect()}, " +
                    $"kadraj {sahne.FilmAlani()}, menü {menu.GetRect()}.");
            }

            kurulus._Process(2.1);
            Rect2 altyazisizKadraj = kurulus.FilmAlani();
            Kosul(!GorunenMetinler().Any(metin => metin.Contains("Kamera yükselir", StringComparison.Ordinal)),
                "İlk plan yalnız görüntü ve ortam sesi göstermeli.");
            await GoruntuKaydet("01-kilic");
            kurulus._Process(5.0);
            var denizAltyazisi = kurulus.GetNode<Label>("Replik");
            Kosul(denizAltyazisi.VisibleCharacters == 0, "Replik boş başlayıp kareler ilerledikçe açılmalı.");
            kurulus._Process(.18);
            string deniz = paket.Sahneler["ch01_s01"].Satirlar[1].Metin;
            Kosul(deniz.StartsWith(denizAltyazisi.Text, StringComparison.Ordinal) &&
                denizAltyazisi.VisibleCharacters > 0 && denizAltyazisi.VisibleCharacters < denizAltyazisi.Text.Length,
                "Yazı kademeli açılmalı ve senaryonun sözlerini kullanmalı.");
            AltyaziyiDogrula(kurulus);
            Kosul(kurulus.FilmAlani() == altyazisizKadraj, "Konuşma kutusunun görünmesi kadrajı değiştirmemeli.");
            float ilkKutuYuksekligi = kurulus.AltyaziAlani.Size.Y;
            int ilkReplikSatirlari = denizAltyazisi.GetLineCount();
            SahneyeTikla(kurulus);
            Kosul(denizAltyazisi.VisibleCharacters == -1, "İlk tıklama mevcut metni tamamlamalı.");
            AltyaziyiDogrula(kurulus);
            string ilkReplik = denizAltyazisi.Text;
            kurulus._Process(16);
            Kosul(denizAltyazisi.IsVisibleInTree() && denizAltyazisi.Text == ilkReplik && kurulus.Zaman < 10,
                "Tam yazı oyuncu devam edene kadar ekranda kalmalı.");
            await GoruntuKaydet("02-cinar");
            float bekleyenPlan = kurulus.Zaman;
            float ortamOnce = kurulus.OrtamZamani;
            kurulus._Process(.8);
            Kosul(kurulus.Zaman == bekleyenPlan && kurulus.OrtamZamani > ortamOnce &&
                kurulus.FilmAlani() == altyazisizKadraj, "Replik beklerken ortam hareketi ve sabit kadraj korunmalı.");
            await GoruntuKaydet("02-cinar-bekleme");
            kurulus.GetNode<Button>("ReplikDevam").EmitSignal(Button.SignalName.Pressed);
            Kosul(kurulus.FilmAlani() == altyazisizKadraj, "Replik kapanınca kadraj yerinden oynamamalı.");
            kurulus._Process(.5);
            Kosul(denizAltyazisi.Text != ilkReplik && kurulus.FilmAlani() == altyazisizKadraj,
                "İkinci giriş sonraki altyazıyı aynı kadrajda açmalı.");
            RepligiGec(kurulus);
            for (int i = 2; i <= 5; i++)
            {
                kurulus._Process(12);
                RepligiGec(kurulus);
            }
            do
            {
                kurulus._Process(.2);
                if (kurulus.Zaman is >= 30 and < 30.2f) await GoruntuKaydet("01-kilic-parcalari");
                if (kurulus.Zaman is >= 34 and < 34.2f) await GoruntuKaydet("01-cinar-centikleri");
            } while (kurulus.Zaman < 36.2f);
            kurulus._Process(2);
            AltyaziyiDogrula(kurulus);
            await GoruntuKaydet("03-kaleler");
            MenudenAc(kurulus);
            float duraklama = kurulus.Zaman;
            float ortamDuraklama = kurulus.OrtamZamani;
            kurulus._Process(3);
            Kosul(kurulus.Durakladi && kurulus.Zaman == duraklama && kurulus.OrtamZamani == ortamDuraklama,
                "Sahne menüsü iki saati de duraklatmalı.");
            Tikla("Oyuna Dön");
            File.WriteAllText(ekran.SenaryoKayitYolu, giris.KaydiAl().Replace(paket.ContentHash,
                paket.Manifest.OncekiGorselHash, StringComparison.Ordinal));
            RepligiGec(kurulus);
            await PlanKareleri(kurulus, "01-kurulus-son", [42.2f, 45f, 49.5f]);
            var atlandi = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(atlandi.Dugum.Id == "ch01_s02" && atlandi.Kararlar.Count == 0 &&
                File.ReadAllText(ekran.SenaryoKayitYolu).Contains(paket.ContentHash, StringComparison.Ordinal),
                "I.01 doğal bitişte I.02’ye geçmeli ve güncel özeti yazmalı.");
            var eyer = Sinematik();
            eyer._Process(1.4);
            await GoruntuKaydet("04-oda");
            Kosul(eyer.GecisKararmasi(7.1f) == 0 && eyer.GecisKararmasi(7.31f) is > 0 and < 1 &&
                Mathf.IsEqualApprox(eyer.GecisKararmasi(7.5f), 1) &&
                eyer.GecisKararmasi(7.69f) is > 0 and < 1 && eyer.GecisKararmasi(7.9f) == 0,
                "Oda ve avlu arasındaki kesim iki yönde yumuşak kararmalı.");
            eyer._Process(10);
            eyer._Process(2);
            AltyaziyiDogrula(eyer);
            float soruKutuYuksekligi = eyer.AltyaziAlani.Size.Y;
            int soruSatirlari = eyer.GetNode<Label>("Replik").GetLineCount();
            Kosul(soruKutuYuksekligi <= ilkKutuYuksekligi && (soruSatirlari >= ilkReplikSatirlari ||
                soruKutuYuksekligi < ilkKutuYuksekligi),
                "Kısa replik daha az satır kullandığında konuşma kutusu kısalmalı.");
            await GoruntuKaydet("05-avlu");
            RepligiGec(eyer);
            for (int i = 1; i < 7; i++)
            {
                eyer._Process(12);
                if (i == 4)
                {
                    eyer._Process(1);
                    AltyaziyiDogrula(eyer);
                    await GoruntuKaydet("06-yuzuk");
                }
                RepligiGec(eyer);
            }
            await PlanKareleri(eyer, "02-veda", [45.8f]);
            var bolumBir = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(bolumBir.Dugum.Id == "ch01_s03" && bolumBir.Kararlar.Count == 0,
                "I.02 doğal bitişte yas sahnesini açmalı.");

            var planlar = new Dictionary<string, float[]>
            {
                ["ch01_s03"] = [2.5f, 8.5f, 22, 35],
                ["ch01_s03_03"] = [4, 16, 28.1f],
                ["ch01_s04"] = [2.8f, 8, 24],
                ["ch01_s04_07"] = [2.5f],
                ["ch01_s05"] = [5, 17],
                ["ch01_s06"] = [6, 18],
                ["ch01_s07"] = [3.4f, 9.4f],
                ["ch01_s08"] = [5, 16],
                ["ch01_s08_03"] = [4, 10.5f],
                ["ch01_s09"] = [5, 16, 32, 36],
            };
            var gorulenSahneler = new HashSet<string>();
            var gorulenKartlar = new List<string>();
            int adim = 0;
            while (bolumBir.Chapter.Id == 1 && adim++ < 65)
            {
                string dugum = bolumBir.Dugum.Id;
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                if (bolumBir.Asama == HikayeAsama.Kart)
                {
                    gorulenKartlar.Add(bolumBir.Dugum.KartId);
                    if (bolumBir.Dugum.KartId == "C018")
                    {
                        var (sol, sag) = (ErenVedasi(HikayeYon.Sol), ErenVedasi(HikayeYon.Sag));
                        Kosul(sol.Length == 1 && sag.Length == 1 && sol[0] != sag[0],
                            "C018’in her seçimi aynı veda çekiminde kendi Eren repliğini açmalı.");
                    }
                    diyalog.Tamamla();
                    if (DisplayServer.GetName() != "headless" && ekran.GetNode<SahneGorunumu>("%Gorunum").Yuruyor)
                        await ToSignal(GetTree().CreateTimer(.75), SceneTreeTimer.SignalName.Timeout);
                    await GoruntuKaydet(bolumBir.Dugum.KartId);
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı oyuncu girişini kabul etmeli.");
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                }
                else if (bolumBir.Asama == HikayeAsama.Sonuc)
                {
                    diyalog.Tamamla();
                    Tikla("Devam Et");
                    await Bekle();
                }
                else
                {
                    Kosul(planlar.ContainsKey(dugum) && gorulenSahneler.Add(dugum),
                        $"Bölüm I’deki her konuşma düğümünün tek bir çekim planı olmalı: {dugum}.");
                    int replikAdedi = bolumBir.Sahne.Satirlar.Count(satir =>
                        satir.KonusanId != null || satir.KonusanBasligi != null);
                    await PlanKareleri(Sinematik(), dugum, planlar[dugum], replikAdedi);
                }
                bolumBir = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            }

            string[] ErenVedasi(HikayeYon yon)
            {
                var sonuc = bolumBir.KayitAdayi(oturum => oturum.KararVer(oturum.Kimlik, yon));
                var devam = sonuc.KayitAdayi(oturum => oturum.DevamEt(oturum.Kimlik));
                Kosul(devam.Dugum.Id == "ch01_s08_03", "C018 sonucu I.08’in veda planına dönmeli.");
                return devam.Sahne.Satirlar.Where(satir => satir.KonusanId == "eren").Select(satir => satir.Metin).ToArray();
            }

            var bitis = bolumBir;
            Kosul(gorulenSahneler.SetEquals(planlar.Keys) &&
                gorulenKartlar.SequenceEqual(Enumerable.Range(1, 18).Select(i => $"C{i:000}")) &&
                bitis.Kararlar.Count == 18 && bitis.Dugum.Id == "ch02_s01",
                $"Normal hikâye arayüzü Bölüm II’yi açmalı. Son düğüm {bitis.Dugum.Id}, " +
                $"sahneler {string.Join(", ", gorulenSahneler)}, kartlar {string.Join(", ", gorulenKartlar)}.");
            await GoruntuKaydet("bolum_iki_girisi");

            var bolumIki = await TekrarYukle(bitis);
            var bolumIkiPlanlari = new Dictionary<string, float[]>
            {
                ["ch02_s01"] = [5, 17, 41],
                ["ch02_s01_04"] = [4.5f],
                ["ch02_s02"] = [7.3f, 15.5f, 36.5f],
                ["ch02_s02_07"] = [9, 27.5f],
                ["ch02_s03"] = [9, 22, 33],
                ["ch02_s04"] = [7, 24, 37, 58, 86, 108.5f],
                ["ch02_s05"] = [7, 28, 44, 50, 54, 57, 64],
                ["ch02_s05_04"] = [7, 22],
                ["ch02_s06"] = [9, 24, 36.5f, 50, 60],
                ["ch02_s07"] = [10.5f, 21, 31],
                ["ch02_s08"] = [9.5f, 23, 33],
            };
            var bolumIkiSahneleri = new HashSet<string>();
            var bolumIkiKartlari = new List<string>();
            var havuzKotalari = new Dictionary<string, int>();
            bool sonucYuklendi = false;
            bool araSahneYuklendi = false;
            for (int i = 0; bolumIki.Chapter.Id == 2 && i < 110; i++)
            {
                string dugum = bolumIki.Dugum.Id;
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                if (bolumIki.Asama == HikayeAsama.Kart)
                {
                    if (bolumIki.Dugum.KartId is { } kartId) bolumIkiKartlari.Add(kartId);
                    else if (bolumIki.Dugum.Tip == "card_block")
                        havuzKotalari[dugum] = havuzKotalari.GetValueOrDefault(dugum) + 1;
                    diyalog.Tamamla();
                    await GoruntuKaydet($"II-kart-{bolumIki.Kararlar.Count + 1:00}");
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı girişi kabul etmeli.");
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                }
                else if (bolumIki.Asama == HikayeAsama.Sonuc)
                {
                    if (!sonucYuklendi)
                    {
                        string sonuc = bolumIki.SonKarar.Sonuc;
                        await TekrarYukle(bolumIki);
                        diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                        Kosul(diyalog.TamMetin == sonuc, "Bölüm II’de yeniden açılan kart aynı kararı göstermeli.");
                        sonucYuklendi = true;
                    }
                    diyalog.Tamamla();
                    Tikla("Devam Et");
                    await Bekle();
                }
                else
                {
                    Kosul(bolumIkiPlanlari.ContainsKey(dugum) && bolumIkiSahneleri.Add(dugum),
                        $"{dugum} için Bölüm II çekimi eksik veya tekrarlandı.");
                    if (dugum == "ch02_s04")
                    {
                        Sinematik()._Process(3);
                        await TekrarYukle(bolumIki);
                        Kosul(Sinematik().Zaman < 1, "Sahne ortasında yükleme aynı çekimin başından başlamalı.");
                        araSahneYuklendi = true;
                    }
                    await PlanKareleri(Sinematik(), dugum, bolumIkiPlanlari[dugum],
                        HikayeAcilisSinematigi.SahneReplikleri(bolumIki.Sahne).Length + (dugum switch
                        {
                            "ch02_s02_07" => 3,
                            "ch02_s01" or "ch02_s02" => 1,
                            _ => 0
                        }));
                }
                bolumIki = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            }

            Kosul(bolumIkiSahneleri.SetEquals(bolumIkiPlanlari.Keys) && bolumIki.Dugum.Id == "ch03_s01",
                $"Bölüm II çekimleri III.01'e ulaşmalı. Son düğüm {bolumIki.Dugum.Id}.");
            Kosul(bolumIkiKartlari.SequenceEqual(Enumerable.Range(19, 19).Select(i => $"C{i:000}")),
                $"Bölüm II kartları kaynak sırasını korumalı. Görülen kartlar: {string.Join(", ", bolumIkiKartlari)}.");
            Kosul(havuzKotalari.GetValueOrDefault("ch02_s02_10") == 4 && havuzKotalari.GetValueOrDefault("ch02_s07_06") == 5,
                $"Bölüm II havuzları kriz yuvaları dahil dört ve beş kart göstermeli. Görülenler: {string.Join(", ", havuzKotalari)}.");
            Kosul(araSahneYuklendi && sonucYuklendi, "Bölüm II çekim ve karar sonucu yükleme kontrolünden geçmeli.");
            Kosul(System.Text.Json.JsonSerializer.Serialize(bolumIki.Kararlar.Take(18)) ==
                System.Text.Json.JsonSerializer.Serialize(bitis.Kararlar),
                "Bölüm II sonunda Bölüm I’in 18 karar kaydı, etkileri ve sıralarıyla aynı kalmalı.");

            var bolumUc = await TekrarYukle(bolumIki);
            var goruntuAnlari = new Dictionary<string, float[]>
            {
                ["ch03_s01"] = [5, 23, 47],
                ["ch03_s02"] = [8, 27, 47],
                ["ch03_s03"] = [7, 21, 35, 46],
                ["ch03_s04"] = [2.5f, 9, 18],
                ["ch03_s05"] = [8, 26, 36, 52],
                ["ch03_s05_03"] = [9],
                ["ch03_s06"] = [9],
                ["ch03_s06_03"] = [7, 12, 27],
                ["ch03_s06_06"] = [5, 14],
                ["ch03_s06_aciklik"] = [6, 12],
                ["ch03_s07"] = [3, 7, 12, 18, 23],
                ["ch03_s07_05"] = [5.4f],
                ["ch03_s07_rota_divan_kilic_ilk_gorusme"] = [6, 11],
                ["ch03_s07_rota_divan_baris_gorusme"] = [6, 11],
                ["ch03_s07_rota_kilic_baris_gorusme"] = [6, 11],
                ["ch03_s07_rota_divan_kilic_gorusme"] = [6, 11],
            };
            var bolumUcSahneleri = new HashSet<string>();
            var bolumUcKartlari = new List<string>();
            var bolumUcHavuzlari = new Dictionary<string, int>();
            for (int i = 0; bolumUc.Chapter.Id == 3 && i < 120; i++)
            {
                string dugum = bolumUc.Dugum.Id;
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                if (bolumUc.Asama == HikayeAsama.Kart)
                {
                    if (bolumUc.Dugum.KartId is { } kartId) bolumUcKartlari.Add(kartId);
                    else if (bolumUc.Dugum.Tip == "card_block")
                        bolumUcHavuzlari[dugum] = bolumUcHavuzlari.GetValueOrDefault(dugum) + 1;
                    if (bolumUc.Dugum.KartId is "C038" or "C060" or "C063")
                    {
                        var kart = bolumUc.Kart;
                        await TekrarYukle(bolumUc);
                        Kosul(HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).Kart == kart,
                            $"{dugum} kartı normal yüklemede aynı seçenekleri göstermeli.");
                        diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                    }
                    diyalog.Tamamla();
                    await GoruntuKaydet($"III-kart-{bolumUc.Kararlar.Count + 1:00}");
                    var beklenen = bolumUc.KayitAdayi(oturum => oturum.KararVer(oturum.Kimlik, HikayeYon.Sol));
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı girişi kabul etmeli.");
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                    Kosul(beklenen.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl(),
                        $"{dugum} arayüz kararı, etkileri ve kayıt sırasıyla oturum kararıyla eşleşmeli.");
                }
                else if (bolumUc.Asama == HikayeAsama.Sonuc)
                {
                    if (bolumUc.Dugum.KartId == "C060")
                    {
                        await TekrarYukle(bolumUc);
                        diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                        Kosul(diyalog.TamMetin == bolumUc.SonKarar.Sonuc, "C060 sonucu yüklenince korunmalı.");
                    }
                    diyalog.Tamamla();
                    Tikla("Devam Et");
                    await Bekle();
                }
                else
                {
                    Kosul(goruntuAnlari.ContainsKey(dugum) && bolumUcSahneleri.Add(dugum),
                        $"{dugum} için Bölüm III çekimi eksik veya tekrarlandı.");
                    if (dugum is "ch03_s02" or "ch03_s06_03")
                    {
                        Sinematik()._Process(3);
                        await TekrarYukle(bolumUc);
                        Kosul(Sinematik().Zaman < 1, $"{dugum} yüklenince aynı çekimin başından açılmalı.");
                    }
                    await BolumUcCekiminiDogrula(bolumUc, dugum);
                }
                bolumUc = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            }
            Kosul(bolumUc.Chapter.Id == 4 && bolumUc.Rota is "divan" or "kilic" or "baris" &&
                bolumUc.Dugum.Id == $"ch04_rota_{bolumUc.Rota}_sahne",
                $"Bölüm III seçilen rotayla Bölüm IV’e geçmeli. Son düğüm {bolumUc.Dugum.Id}.");
            Kosul(goruntuAnlari.Keys.Where(ad => !ad.Contains("_rota_", StringComparison.Ordinal) && ad != "ch03_s06_aciklik")
                .All(bolumUcSahneleri.Contains) && bolumUcKartlari.SequenceEqual(Enumerable.Range(38, 26).Select(i => $"C{i:000}")),
                $"Bölüm III ana çekimleri ve C038–C063 kaynak sırasıyla açılmalı. Kartlar: {string.Join(", ", bolumUcKartlari)}.");
            Kosul(bolumUcHavuzlari.GetValueOrDefault("ch03_s01_05") == 5 &&
                bolumUcHavuzlari.GetValueOrDefault("ch03_s02_08") == 5 &&
                bolumUcHavuzlari.GetValueOrDefault("ch03_s06_07") == 4,
                $"Bölüm III havuzları 5+5+4 kart vermeli. Görülenler: {string.Join(", ", bolumUcHavuzlari)}.");
            Kosul(System.Text.Json.JsonSerializer.Serialize(bolumUc.Kararlar.Take(bolumIki.Kararlar.Count)) ==
                System.Text.Json.JsonSerializer.Serialize(bolumIki.Kararlar),
                "Bölüm III sonunda Bölüm I ve II’nin bütün karar ve etki kayıtları aynı kalmalı.");
            bolumUc = await TekrarYukle(bolumUc);
            GD.Print($"Bölüm III normal arayüz: {bolumUcSahneleri.Count} çekim, {bolumUcKartlari.Count} senaryo kartı, " +
                $"{bolumUcHavuzlari.Values.Sum()} havuz yuvası, {bolumUc.Rota} rotası, önceki {bolumIki.Kararlar.Count} karar aynı.");

            // Koşullu çekimleri gerçek karar geçmişlerinden oluşturulmuş kayıtlarla normal menüden aç.
            string normalKayit = bolumUc.KaydiAl();
            foreach (var (anahtar, kayit) in _bolumUcDalKayitlari)
            {
                var ayir = anahtar.Split('~');
                var oturum = HikayeOturumu.Kayittan(paket, kayit);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oturum);
                await TekrarYukle(oturum);
                await BolumUcCekiminiDogrula(oturum, ayir[0], $"{ayir[0]}-{ayir[1]}");
            }
            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, HikayeOturumu.Kayittan(paket, normalKayit));
            await TekrarYukle(bolumUc);
            GD.Print($"Bölüm III dal çekimleri: {string.Join(", ", _bolumUcDalKayitlari.Keys.Order())}.");

            async Task BolumUcCekiminiDogrula(HikayeOturumu oturum, string dugum, string etiket = null)
            {
                var sinematik = Sinematik();
                var kadraj = sinematik.FilmAlani();
                int kaynakSoz = HikayeAcilisSinematigi.SahneReplikleri(oturum.Sahne).Length;
                int beklenen = dugum switch
                {
                    "ch03_s01" => kaynakSoz + 4,
                    "ch03_s02" => kaynakSoz + 3,
                    "ch03_s03" => kaynakSoz + 2,
                    "ch03_s05" or "ch03_s06_aciklik" => kaynakSoz + 1,
                    "ch03_s06_03" => kaynakSoz + (oturum.Iliskiler["selcen"] >= 65 ? 4 : 0),
                    "ch03_s06_06" => kaynakSoz + (oturum.OlayGerceklesti("ahu_karsilikli") ? 2
                        : oturum.Iliskiler["ahu"] >= 65 ? 1 : 0),
                    _ => kaynakSoz
                };
                await PlanKareleri(sinematik, etiket ?? dugum, goruntuAnlari[dugum], beklenen, () =>
                {
                    AltyaziyiDogrula(sinematik);
                    Kosul(sinematik.FilmAlani() == kadraj &&
                        sinematik.AltyaziAlani.Position.Y >= kadraj.Position.Y + kadraj.Size.Y * .69f,
                        $"{dugum} altyazısı ana eylem alanına girdi. Kutu {sinematik.AltyaziAlani}, kadraj {kadraj}, yazı {sinematik.GetNode<Label>("Replik").Text}.");
                    string yazi = sinematik.GetNode<Label>("Replik").Text;
                    Kosul(!new[] { "Kamera", "ARAS:", "SELCEN:", "AHU:", "Selcen’e güven" }.Any(yazi.Contains),
                        $"{dugum} kaynak yönergesini altyazıya dönüştürmemeli: {yazi}.");
                });
            }

            async Task<HikayeOturumu> TekrarYukle(HikayeOturumu onceki)
            {
                var kayitYolu = ekran.SenaryoKayitYolu;
                string kayit = File.ReadAllText(kayitYolu);
                var eskiEkran = ekran;
                ekran = GD.Load<PackedScene>("res://Sahneler/Hikaye.tscn").Instantiate<HikayeEkrani>();
                ekran.SenaryoKayitYolu = kayitYolu;
                ekran.KayitYolu = eskiEkran.KayitYolu;
                ekran.ProfilYolu = eskiEkran.ProfilYolu;
                RemoveChild(eskiEkran);
                eskiEkran.QueueFree();
                AddChild(ekran);
                await Bekle();
                Tikla("Hikâyeyi Oyna");
                Tikla("Hikâyeye Devam Et");
                await Bekle();
                var yuklenen = HikayeKayitDeposu.Oku(kayitYolu, paket);
                Kosul(yuklenen.KaydiAl() == onceki.KaydiAl() && File.ReadAllText(kayitYolu) == kayit,
                    $"{onceki.Dugum.Id} için normal yükleme kararları veya kayıt dosyasını değiştirmemeli.");
                return yuklenen;
            }

            async Task PlanKareleri(HikayeAcilisSinematigi sahne, string ad, float[] anlar, int? beklenenReplik = null,
                Action replikKontrolu = null)
            {
                int an = 0;
                int kare = 0;
                int replikAdedi = 0;
                var replik = sahne.GetNode<Label>("Replik");
                while (sahne.IsInsideTree() && kare++ < 1000)
                {
                    sahne._Process(.22);
                    if (!sahne.IsInsideTree()) break;
                    if (an < anlar.Length && sahne.Zaman >= anlar[an])
                    {
                        if (replik.IsVisibleInTree() && replik.VisibleCharacters >= 0) sahne.Ilerle();
                        await GoruntuKaydet($"{ad}-{++an:00}");
                    }
                    if (replik.IsVisibleInTree())
                    {
                        replikAdedi++;
                        replikKontrolu?.Invoke();
                        RepligiGec(sahne);
                    }
                }
                Kosul(an == anlar.Length && !sahne.IsInsideTree(), $"{ad} çekimi bütün planları gösterip bitmeli.");
                if (beklenenReplik is { } n)
                    Kosul(replikAdedi == n, $"{ad} çekimi etkin {n} repliğin hepsini göstermeli, görünen {replikAdedi}.");
                await Bekle();
            }

            // Profil oturumdan ayrıdır. Açılan tek siyasi son, tekrar kayıt çağrısında çoğalmaz.
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            Kosul(HikayeKayitDeposu.KesifleriOku(ekran.ProfilYolu).SequenceEqual(new[] { "iki_sancak" }) &&
                HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl() == bolumUc.KaydiAl(),
                "Keşif kaydı oturumu değiştirmemeli.");
        }
        finally
        {
            ekran.QueueFree();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            Directory.Delete(klasor, recursive: true);
        }
    }
}
