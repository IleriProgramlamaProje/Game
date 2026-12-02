using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Krallik.Hikaye;

public partial class HikayeTesti
{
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

        try
        {
            AddChild(ekran);
            await Bekle();
            Tikla("Hikâyeyi Oyna");
            Tikla("Keşifler");
            Kosul(GorunenMetinler().Contains("Henüz bir siyasi son keşfedilmedi.") &&
                !GorunenMetinler().Any(t => paket.Finaller.Siyasi.Any(f => f.Baslik == t)),
                "Keşifler açılmamış siyasi sonları göstermemeli.");
            Tikla("Geri Dön");
            Tikla("Yeni Hikâye");
            await Bekle();
            var giris = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(giris.Dugum.Id == "ch01_s01" && giris.Sahne.SourceRef == "I.01" &&
                !File.Exists(ekran.KayitYolu), "Hikâye menüsü tam senaryoyu ayrı kayıt yuvasında açmalı.");
            var s1 = ekran.GetNode<Control>("%Sinematik").GetChildren().OfType<HikayeS1Giris>().Single();
            s1.GetNode<AnimationPlayer>("AnimationPlayer").Advance(.8);
            Kosul(s1.Zaman is > 0 and < 1, "Tam senaryo kendi S1 animasyonunda ilerlemeli.");
            Tikla("Duraklat");
            Kosul(s1.GetNode<AnimationPlayer>("AnimationPlayer").SpeedScale == 0, "S1 duraklatılabilmeli.");
            Tikla("Oyuna Dön");
            File.WriteAllText(ekran.SenaryoKayitYolu, giris.KaydiAl().Replace(paket.ContentHash,
                paket.Manifest.OncekiGorselHash, StringComparison.Ordinal));
            Tikla("Sahneyi Atla");
            await Bekle();
            var atlandi = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(atlandi.Dugum.Id == "ch01_s02" && atlandi.Kararlar.Count == 0 &&
                File.ReadAllText(ekran.SenaryoKayitYolu).Contains(paket.ContentHash, StringComparison.Ordinal),
                "S1 atlaması sonraki sahneye geçmeli ve güncel özeti yazmalı.");

            // Profil oturumdan ayrıdır. Açılan tek siyasi son, tekrar kayıt çağrısında çoğalmaz.
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            Kosul(HikayeKayitDeposu.KesifleriOku(ekran.ProfilYolu).SequenceEqual(new[] { "iki_sancak" }) &&
                HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl() == atlandi.KaydiAl(),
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
