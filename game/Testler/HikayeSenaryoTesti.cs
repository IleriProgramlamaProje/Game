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
    private readonly Dictionary<string, string> _bolumDortRotaKayitlari = new();
    private readonly Dictionary<string, string> _bolumDortDalKayitlari = new();
    private readonly Dictionary<string, string> _bolumBesDalKayitlari = new();
    private readonly Dictionary<string, string> _bolumAltiDalKayitlari = new();

    private void TamSenaryo()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        var beta = new HikayeBetaRaporu(paket);
        var krizKartlari = paket.OzelKartlar.Values.Count(c => c.Kind == "crisis");
        Kosul(paket.Chapterlar.Count == 6 && paket.OzelKartlar.Count == 134 && krizKartlari == 8,
            "Altı bölüm, 126 senaryo kartı ve sekiz kriz kartı bekleniyor.");
        var mimikKartlari = paket.OzelKartlar.Keys.Concat(paket.Dugumler.Values
            .Where(d => d.Tip == "story_card" && d.KartId == null).Select(d => d.Id)).ToHashSet();
        Kosul(mimikKartlari.Count == 138 && mimikKartlari.SetEquals(HikayeKartMimikPlani.Kartlar),
            "Tüm yazılı senaryo, rota eşitliği ve kriz kartlarının üç mimik anı olmalı.");
        Kosul(paket.Sahneler.Keys.All(HikayeAcilisSinematigi.Destekler),
            "Tek başına çekimsiz kalan bir senaryo diyalogu varsa mimik kapsamına alınmalı.");
        var sonlar = new HashSet<string>();
        var rotalar = new HashSet<string>();
        var kisiselSonlar = new HashSet<string>();
        var tutumlar = new HashSet<(string, string)>();
        var elifKaderleri = new HashSet<string>();
        var krizler = new HashSet<string>();
        var avansKosullari = new HashSet<bool>();
        var muttefikKosullari = new HashSet<bool>();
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
        OncekiDengeKayitlariniDogrula(paket);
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
            string rotaOncesi = null;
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
                if (oyun.Asama == HikayeAsama.Sahne && onceki.Id == "ch03_s07_05")
                    rotaOncesi = oyun.KaydiAl();
                if (oyun.Asama == HikayeAsama.Sahne && onceki.Chapter == 4)
                {
                    if (onceki.Id == $"ch04_rota_{oyun.Rota}_sahne" && rotaOncesi != null)
                        _bolumDortRotaKayitlari.TryAdd(oyun.Rota, rotaOncesi);
                    string dal = onceki.Id switch
                    {
                        "ch04_s01d_07" => HikayeOturumu.Aralik(oyun.Iliskiler["kemal"], "yavas", "sinirli", "destek"),
                        "ch04_s02d" => oyun.OlayGerceklesti("iade_basladi") ? "iade" : "bekleme",
                        "ch04_s02k" => oyun.OlayGerceklesti("sinir_ateskes") ? "ateskes" : "catisma",
                        "ch04_s02b" => oyun.OlayGerceklesti("gecit_hazir") ? "acik" : "kapali",
                        "ch04_s02b_04" => oyun.OlayGerceklesti("gecit_hazir") && oyun.OlayGerceklesti("c084_a") ? "anlasma" : "tas",
                        "ch04_s03" => $"{oyun.Rota}-{(oyun.OlayGerceklesti("c010_a") ? "hasat" : "susuz")}",
                        "ch04_s05" => oyun.OlayGerceklesti("selcen_yakinligi_biliyor") ? "biliyor" : "bilmiyor",
                        "ch04_s06" => oyun.OlayGerceklesti("selcen_erken") ? "erken"
                            : oyun.OlayGerceklesti("selcen_gec") ? "gec" : "dis-delil",
                        "ch04_s07_04" => (oyun.OlayGerceklesti("selim_erken") ? "itiraf"
                            : oyun.OlayGerceklesti("selim_ima") ? "ima" : "resmi") +
                            (oyun.OlayGerceklesti("ahu_erken") ? "-ahu" : ""),
                        _ => null
                    };
                    if (dal != null && !_bolumDortDalKayitlari.ContainsKey($"{onceki.Id}~{dal}"))
                        _bolumDortDalKayitlari.Add($"{onceki.Id}~{dal}", oyun.KaydiAl());
                }
                if (oyun.Asama == HikayeAsama.Sahne && onceki.Chapter == 5)
                    BesDaliKaydet(oyun);
                if (onceki.Chapter == 6)
                    AltiDaliKaydet(oyun);
                if (oyun is { Asama: HikayeAsama.Sonuc, AktifOzelKartId: "C110" } && !oyun.OlayGerceklesti("darbe_aktif"))
                {
                    string dal = oyun.OlayGerceklesti("darbe_onlendi") ? "onlendi" : "uzlasma";
                    string anahtar = $"ch05_s08_guvenlik~{dal}";
                    if (!_bolumBesDalKayitlari.ContainsKey(anahtar)) _bolumBesDalKayitlari.Add(anahtar, oyun.KaydiAl());
                }
                try
                {
                    beta.SunumuSay(oyun);
                    var finalAdayi = beta.FinalAdayi(oyun);
                    if (oyun.Asama == HikayeAsama.Kart)
                    {
                        beta.KartAcildi(oyun);
                        var kart = oyun.Kart;
                        string ozelId = oyun.AktifOzelKartId;
                        var yon = SenaryoSecimi(oyun, seed, secim);
                        if (ozelId == "C131" && paket.OncekiDenge != null)
                        {
                            bool savciDestekler = oyun.Iliskiler["savci"] >= 45;
                            if (avansKosullari.Add(savciDestekler))
                            {
                                var avans = oyun.KayitAdayi(o => o.KararVer(kart.Kimlik, HikayeYon.Sag));
                                Kosul(avans?.SonKarar.IstenenDevletEtkisi["para"] == (savciDestekler ? 20 : 10) &&
                                    avans.SonKarar.Sonuc.Contains("avans vermedi", StringComparison.Ordinal) != savciDestekler,
                                    "C131 B, tüccar desteği ve ödeme planını doğru etki ve sonuçla göstermeli.");
                                Kosul(HikayeKartMimikPlani.EtkinMimik(avans) is { Konusma: false } sonuc &&
                                    sonuc.KartSahibi == (savciDestekler ? HikayeAcilisSinematigi.YuzIfadesi.Endiseli :
                                    HikayeAcilisSinematigi.YuzIfadesi.Kederli),
                                    "C131 B, gösterilen konuşma ve ödeme takvimine uygun ifadeye dönmeli.");
                            }
                        }
                        if (ozelId == "C133" && muttefikKosullari.Count < 2)
                        {
                            var aday = oyun.KayitAdayi(o => o.KararVer(kart.Kimlik, HikayeYon.Sag));
                            bool destekVar = !aday.SonKarar.Sonuc.StartsWith("Destek verebilecek", StringComparison.Ordinal);
                            muttefikKosullari.Add(destekVar);
                            Kosul(HikayeKartMimikPlani.EtkinMimik(aday) is { Konusma: false } tepki &&
                                tepki.KartSahibi == (destekVar ? HikayeAcilisSinematigi.YuzIfadesi.Kararli :
                                    HikayeAcilisSinematigi.YuzIfadesi.Sefkatli),
                                "C133 B, askerî destek ve sivillerin korunması için kendi tepkilerini göstermeli.");
                        }
                        if (ozelId is "C076" or "C078" && !oyun.OlayGerceklesti("sinir_ateskes"))
                            Kosul(HikayeKartMimikPlani.EtkinMimik(oyun)?.KartSahibi ==
                                (ozelId == "C076" ? HikayeAcilisSinematigi.YuzIfadesi.Sefkatli :
                                    HikayeAcilisSinematigi.YuzIfadesi.Kararli),
                                $"{ozelId}: ateşkes yokken ana metnin ifadesi korunmalı.");
                        if (ozelId != null && dalTohumlari.TryAdd(ozelId, seed))
                        {
                            Kosul(HikayeKartMimikPlani.EtkinMimik(oyun) is { Konusma: true },
                                $"{ozelId} açılış metninin konuşma mimiği olmalı.");
                            foreach (var (taraf, secenek) in new[] { (HikayeYon.Sol, "A"), (HikayeYon.Sag, "B") })
                            {
                                var dal = oyun.KayitAdayi(kopya => kopya.KararVer(kart.Kimlik, taraf));
                                Kosul(dal?.SonKarar?.SourceOption == secenek && dal.SonKarar.KartId == ozelId &&
                                    HikayeKartMimikPlani.EtkinMimik(dal) is { Konusma: false } &&
                                    dal.DevamEt(dal.Kimlik), $"{ozelId}/{secenek}: ulaşılmış durumdan kart dalı ilerlemedi.");
                            }
                        }
                        if (oyun.SiyasiSon != null)
                            Kosul(oyun.AktifOzelKartId is "C125" or "C126", "Siyasi finalden sonra genel veya kriz kartı açıldı.");
                        if (oyun.AktifNormalKart is { } normal)
                            Kosul(normalGruplar.Add(HikayePlanlayici.Grup(normal)) && HikayeKartMimikPlani.EtkinMimik(oyun) == null,
                                "Normal havuz kartı tekrarlandı veya senaryo mimiği aldı.");
                        if (seed < 3 && oyun.AktifOzelKartId is { } id && kaydaDeger.Add(id) &&
                            (id is "C001" or "C063" or "C092" or "C125" or "C126" or "C127"))
                        {
                            var kayitAnligi = oyun.KaydiAl();
                            var mimik = HikayeKartMimikPlani.EtkinMimik(oyun);
                            oyun = HikayeOturumu.Kayittan(paket, kayitAnligi);
                            Kosul(kayitAnligi == oyun.KaydiAl() && kart == oyun.Kart && mimik == HikayeKartMimikPlani.EtkinMimik(oyun),
                                "Aktif senaryo kartı veya mimiği kayıt sonrası değişti.");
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
            if (paket.OncekiDenge != null && oyun.OlayGerceklesti("darbe_aktif") && oyun.Iktidar == HikayeIktidar.Aras)
                Kosul(oyun.OlayGerceklesti("savunma_zaferi") || oyun.OlayGerceklesti("v08_savunma") ||
                    oyun.OlayGerceklesti("dis_mudahale_bitti"),
                    $"Seed {seed}: çözülmemiş aktif kriz olumlu siyasi sona dönüşmemeli.");
            Kosul(oyun.Rota switch
            {
                "divan" => RotaKartlari(oyun, 64, 70),
                "kilic" => RotaKartlari(oyun, 71, 78),
                "baris" => RotaKartlari(oyun, 79, 85),
                _ => false
            }, $"Seed {seed}: IV. bölüm rota kartları karıştı.");
            string kayit = oyun.KaydiAl();
            if (seed == 0 && paket.Manifest.OncekiGorselHash is { } oncekiGorselHash)
            {
                string eski = kayit.Replace(paket.ContentHash, oncekiGorselHash, StringComparison.Ordinal);
                Kosul(eski != kayit && HikayeOturumu.Kayittan(paket, eski).KaydiAl() == kayit,
                    "Beta oturumu yeni portre ve sahne paketiyle birebir açılmalı.");
                foreach (string dahaEski in paket.Manifest.EskiGorselHashleri ?? [])
                    Kosul(HikayeOturumu.Kayittan(paket, kayit.Replace(paket.ContentHash, dahaEski, StringComparison.Ordinal)).KaydiAl() == kayit,
                        "Daha eski görsel paketle yazılmış kayıt da birebir açılmalı.");
                Hata(() => HikayeOturumu.Kayittan(paket, kayit.Replace(paket.ContentHash, new string('e', 64), StringComparison.Ordinal)),
                    "farklı");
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
        BolumDortAteskesKaydiniBul(paket);
        var ateskes = HikayeOturumu.Kayittan(paket, _bolumDortDalKayitlari["ch04_s02k~ateskes"]);
        var ateskesKartlari = new HashSet<string>();
        for (int i = 0; i < 12 && ateskesKartlari.Count < 2; i++)
        {
            if (ateskes.Asama == HikayeAsama.Kart)
            {
                if (ateskes.AktifOzelKartId is "C076" or "C078" && ateskesKartlari.Add(ateskes.AktifOzelKartId))
                    Kosul(HikayeKartMimikPlani.EtkinMimik(ateskes)?.KartSahibi == HikayeAcilisSinematigi.YuzIfadesi.Endiseli &&
                        HikayeEkrani.KartMetni(ateskes, ateskes.Kart.Metin) != ateskes.Kart.Metin,
                        "Geri çekilme metni ve koşullu konuşma mimiği birlikte açılmalı.");
                Kosul(ateskes.KararVer(ateskes.Kimlik, HikayeYon.Sol), "Ateşkes kartı oynanabilmeli.");
            }
            else Kosul(ateskes.DevamEt(ateskes.Kimlik), "Ateşkes kartları normal akışta açılabilmeli.");
        }
        Kosul(ateskesKartlari.SetEquals(["C076", "C078"]) && muttefikKosullari.Count == 2,
            "Geri çekilme girişleri ve askerî destek sonucunun iki biçimi sınanmalı.");
        RotaGorusmesiKayitlariniBul(paket);
        foreach (var dugum in paket.Dugumler.Values.Where(d => d.Tip == "story_card" && d.KartId == null))
        {
            var kayit = _bolumUcDalKayitlari[$"{dugum.Id}_gorusme~esitlik"];
            var oyun = HikayeOturumu.Kayittan(paket, kayit);
            Kosul(oyun.DevamEt(oyun.Kimlik) && oyun.Dugum.Id == dugum.Id &&
                HikayeKartMimikPlani.EtkinMimik(oyun) is { Konusma: true }, $"{dugum.Id}: rota kartının konuşma mimiği eksik.");
            foreach (var yon in new[] { HikayeYon.Sol, HikayeYon.Sag })
            {
                var dal = oyun.KayitAdayi(o => o.KararVer(o.Kimlik, yon));
                Kosul(dal?.SonKarar?.KartId == dugum.Id && HikayeKartMimikPlani.EtkinMimik(dal) is { Konusma: false },
                    $"{dugum.Id}: rota kartının {yon} sonucu mimik planına bağlanmalı.");
            }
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
        if (paket.OncekiDenge != null)
            Kosul(avansKosullari.Count == 2, "Denge koşuları tüccar desteğinin iki C131 sonucuna da erişmeli.");
        beta.Yaz(dalTohumlari);
    }

    private void BesDaliKaydet(HikayeOturumu oyun)
    {
        string Olay(params string[] olaylar) => olaylar.Single(oyun.OlayGerceklesti);
        string Aralik(string kisi) => HikayeOturumu.Aralik(oyun.Iliskiler[kisi], "dusuk", "orta", "yuksek");
        string Kriz() => oyun.OlayGerceklesti("v08_savunma") ? "savunma" :
            oyun.OlayGerceklesti("darbe_onlendi") ? "onlendi" :
            oyun.OlayGerceklesti("darbe_uzlasildi") ? "uzlasma" : "suruyor";

        string dal = oyun.Dugum.Id switch
        {
            "ch05_s01" => oyun.OlayGerceklesti("ahu_erken") ? "erken" : Aralik("ahu"),
            "ch05_s02_03" => Aralik("selcen"),
            "ch05_s03" => oyun.OlayGerceklesti("selim_erken") ? "erken" :
                oyun.OlayGerceklesti("selim_ima") ? "ima" : oyun.Iliskiler["selim"] >= 45 ? "kabul" : "inkar",
            "ch05_s04" => oyun.Iliskiler["kutalmis"] >= 65 ? "guvence" : "baski",
            "ch05_s06" => Olay("togan_talip", "togan_ret", "togan_muzakere") + "-" +
                Olay("timur_togan", "timur_aras", "timur_tarafsiz"),
            "ch05_s07" => Olay("elif_olum", "elif_guvende", "elif_cekildi", "elif_tehlikeyi_atlatti", "elif_korundu"),
            "ch05_s08" => (oyun.Iliskiler["selcen"] >= 65 ? "s" : "x") + (oyun.Iliskiler["ahu"] >= 65 ? "a" : "x"),
            "ch05_s08_guvenlik" => Kriz(),
            "ch05_s09" => (oyun.Iliskiler["cemal"] >= 60 ? "dost" : "mesafe") + "-" +
                (oyun.OlayGerceklesti("elif_olum") ? "kalem" : "kayit"),
            _ => null
        };
        if (dal == null) return;
        string anahtar = $"{oyun.Dugum.Id}~{dal}";
        if (!_bolumBesDalKayitlari.ContainsKey(anahtar)) _bolumBesDalKayitlari.Add(anahtar, oyun.KaydiAl());
        if (oyun.Dugum.Id == "ch05_s06")
        {
            string kriz = Olay("darbe_onlendi", "darbe_uzlasma_firsati", "darbe_aktif");
            anahtar = $"ch05_s06~{kriz}";
            if (!_bolumBesDalKayitlari.ContainsKey(anahtar)) _bolumBesDalKayitlari.Add(anahtar, oyun.KaydiAl());
        }
    }

    private void BolumDortAteskesKaydiniBul(HikayePaketi paket)
    {
        const string anahtar = "ch04_s02k~ateskes";
        for (ulong seed = 0; seed < 32 && !_bolumDortDalKayitlari.ContainsKey(anahtar); seed++)
        {
            var oyun = new HikayeOturumu(paket, seed);
            var rastgele = new Random((int)seed);
            while (oyun.Chapter.Id < 5)
            {
                if (oyun.Dugum.Id == "ch04_s02k" && oyun.OlayGerceklesti("sinir_ateskes"))
                {
                    _bolumDortDalKayitlari.Add(anahtar, oyun.KaydiAl());
                    break;
                }
                if (oyun.Chapter.Id == 4 && oyun.Rota != "kilic") break;
                if (oyun.Asama != HikayeAsama.Kart)
                {
                    Kosul(oyun.DevamEt(oyun.Kimlik), "Ateşkes örneğinde sahne ilerlemeli.");
                    continue;
                }
                var yon = oyun.AktifOzelKartId switch
                {
                    "C003" or "C008" or "C012" or "C014" or "C019" or "C020" or "C024" or "C025" or
                    "C028" or "C042" or "C043" or "C044" or "C053" or "C063" or "C075" => HikayeYon.Sol,
                    "C035" or "C041" or "C055" or "C061" => HikayeYon.Sag,
                    _ => SenaryoSecimi(oyun, seed, rastgele)
                };
                Kosul(oyun.KararVer(oyun.Kimlik, yon), "Ateşkes örneğinde kart ilerlemeli.");
            }
        }
        Kosul(_bolumDortDalKayitlari.ContainsKey(anahtar),
            "Kılıç rotasında diplomatik güvence ve C075-A ile geri çekilme oluşmalı.");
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

    private void OncekiDengeKayitlariniDogrula(HikayePaketi paket)
    {
        if (paket.OncekiDenge is not { } onceki) return;
        var baslangic = new HikayeOturumu(paket, 0).KaydiAl();
        string eskiBaslangic = baslangic.Replace(paket.ContentHash, onceki.OncekiGorselHash, StringComparison.Ordinal)
            .Replace(paket.Manifest.ContentVersion, onceki.ContentVersion, StringComparison.Ordinal);
        var eski = HikayeOturumu.Kayittan(paket, eskiBaslangic);
        Kosul(eski.KaydiAl() == eskiBaslangic.Replace(onceki.OncekiGorselHash, onceki.ContentHash, StringComparison.Ordinal),
            "Önceki görsel özet yalnız önceki denge paketinin özetine dönmeli.");
        var rastgele = new Random(0);
        for (int adim = 0; eski.Asama != HikayeAsama.Bitti && adim < 800; adim++)
        {
            var aday = eski.KayitAdayi(o => o.Asama == HikayeAsama.Kart
                ? o.KararVer(o.Kimlik, SenaryoSecimi(o, 0, rastgele)) : o.DevamEt(o.Kimlik));
            Kosul(aday != null, "Eski denge kopyası geçerli olayları işleyebilmeli.");
            eski = aday;
        }
        Kosul(eski.Asama == HikayeAsama.Bitti && eski.SiyasiSon == "kirik_tac" && eski.Kararlar.Count == 200 &&
            eski.Kararlar.Any(k => onceki.KrizSecenekleri.ContainsKey(k.KartId)) &&
            eski.Kararlar.All(k => k.KaynakSurum.StartsWith(onceki.ContentVersion, StringComparison.Ordinal)),
            "Önceki dengeyle devam eden oyun kriz etkilerini, karar sürümünü ve siyasi sonunu korumalı.");
        string eskiSon = eski.KaydiAl();
        Kosul(HikayeOturumu.Kayittan(paket, eskiSon).KaydiAl() == eskiSon, "Tamamlanan eski kayıt birebir yeniden açılmalı.");
        Hata(() => HikayeOturumu.Kayittan(paket, eskiSon.Replace("\"node_id\":\"" + eski.Dugum.Id + "\"",
            "\"node_id\":\"olmayan\"", StringComparison.Ordinal)), "checkpoint");

        const string onek = "--denge-eski-kayit=";
        foreach (string arg in OS.GetCmdlineUserArgs().Where(a => a.StartsWith(onek, StringComparison.Ordinal)))
        {
            string kaynak = File.ReadAllText(arg[onek.Length..]);
            var yuklenen = HikayeOturumu.Kayittan(paket, kaynak);
            Kosul(yuklenen.KaydiAl() == kaynak.Replace(onceki.OncekiGorselHash, onceki.ContentHash, StringComparison.Ordinal),
                "Denge güncellemesinden önce yazılan kayıt birebir açılmalı.");
            if (yuklenen.Asama != HikayeAsama.Bitti)
            {
                var ilerledi = yuklenen.KayitAdayi(o => o.Asama == HikayeAsama.Kart
                    ? o.KararVer(o.Kimlik, HikayeYon.Sol) : o.DevamEt(o.Kimlik));
                Kosul(ilerledi != null && HikayeOturumu.Kayittan(paket, ilerledi.KaydiAl()).KaydiAl() == ilerledi.KaydiAl(),
                    "Eski kayıt ilerletilince aynı dengeyle yeniden yüklenmeli.");
            }
            GD.Print($"Önceki denge kaydı doğrulandı: {Path.GetFileName(arg[onek.Length..])}");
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

    private void RotaGorusmesiKayitlariniBul(HikayePaketi paket)
    {
        // Bu tohumların C061 öncesindeki oynanışları mevcut ilişkilerle üç farklı eşitliğe ulaşabilir.
        (ulong Tohum, string Hedef)[] yollar =
        [
            (103, "ch03_s07_rota_divan_kilic_gorusme"),
            (121, "ch03_s07_rota_kilic_baris_gorusme"),
            (5812, "ch03_s07_rota_divan_kilic_ilk_gorusme")
        ];
        string[] rotaKartlari = ["C061", "C062", "C063"];
        var rotaKapisi = paket.Dugumler["ch03_s07_rota"];
        foreach (var (tohum, hedef) in yollar)
        {
            if (_bolumUcDalKayitlari.ContainsKey($"{hedef}~esitlik")) continue;
            var oturum = new HikayeOturumu(paket, tohum);
            var secim = new Random((int)tohum);
            int aday = -1;
            for (int adim = 0; adim < 430 && oturum.Chapter.Id <= 3 && oturum.Asama != HikayeAsama.Bitti; adim++)
            {
                if (oturum.Asama == HikayeAsama.Sahne && oturum.Dugum.Id == hedef)
                {
                    _bolumUcDalKayitlari.TryAdd($"{hedef}~esitlik", oturum.KaydiAl());
                    break;
                }
                if (oturum.Asama == HikayeAsama.Kart)
                {
                    int rotaKarti = Array.IndexOf(rotaKartlari, oturum.AktifOzelKartId);
                    if (rotaKarti == 0)
                    {
                        aday = EsitligeGidenSecimler(oturum.Iliskiler, hedef);
                        Kosul(aday >= 0, $"{hedef}: üç rota kartı eşitliğe ulaşabilmeli.");
                    }
                    bool sol = rotaKarti >= 0 ? ((aday & (1 << rotaKarti)) == 0) != oturum.Kart.Ters : secim.Next(2) == 0;
                    oturum.KararVer(oturum.Kimlik, sol ? HikayeYon.Sol : HikayeYon.Sag);
                }
                else oturum.DevamEt(oturum.Kimlik);
            }
            Kosul(_bolumUcDalKayitlari.ContainsKey($"{hedef}~esitlik"), $"{hedef} gerçek karar geçmişiyle açılmalı.");
        }

        int EsitligeGidenSecimler(IReadOnlyDictionary<string, int> mevcut, string hedef)
        {
            for (int aday = 0; aday < 1 << rotaKartlari.Length; aday++)
            {
                var tahmin = mevcut.ToDictionary(k => k.Key, k => k.Value);
                for (int i = 0; i < rotaKartlari.Length; i++)
                {
                    var secenek = paket.OzelKartlar[rotaKartlari[i]].Options[(aday >> i) & 1];
                    foreach (var (kisi, fark) in secenek.Relation)
                        tahmin[kisi] = Math.Clamp(tahmin[kisi] + fark, paket.Denge.Min, paket.Denge.Max);
                }
                if (HikayeKosulu.Hedef(rotaKapisi, tahmin) == hedef) return aday;
            }
            return -1;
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

    private void AltiDaliKaydet(HikayeOturumu oyun)
    {
        string anahtar = oyun.Asama switch
        {
            HikayeAsama.Kart when oyun.AktifOzelKartId is "C123" or "C124" => oyun.AktifOzelKartId,
            HikayeAsama.SiyasiSon => $"{oyun.Sahne.Id}~{oyun.SiyasiSon}",
            HikayeAsama.Final when oyun.Sahne.Id == "ch06_s10" => $"ch06_s10~{oyun.SiyasiSon}",
            HikayeAsama.Sahne or HikayeAsama.Final when oyun.Sahne is { } sahne => sahne.Id switch
            {
                "ch06_s01" => $"{sahne.Id}~{oyun.Yasam["elif"]}",
                "ch06_s02" => $"{sahne.Id}~{HikayeOturumu.Aralik(oyun.Iliskiler["eren"], "rakip", "bagimsiz", "muttefik")}",
                "ch06_s05" => $"{sahne.Id}~{(oyun.OlayGerceklesti("darbe_aktif") ? oyun.OlayGerceklesti("v08_savunma") ? "savunma" : "kriz" : "durgun")}",
                "ch06_s08" => $"{sahne.Id}~{oyun.SiyasiSon}",
                _ => sahne.Id
            },
            _ => null
        };
        if (anahtar != null && !_bolumAltiDalKayitlari.ContainsKey(anahtar))
            _bolumAltiDalKayitlari.Add(anahtar, oyun.KaydiAl());
    }

    private async Task TamSenaryoArayuzu(bool ilkIkiBolum = false, bool dorduncudeBitir = false,
        bool sonIkiCekim = false)
    {
        string klasor = Path.Combine(Path.GetTempPath(), $"buyruk-tam-{Guid.NewGuid():N}");
        Directory.CreateDirectory(klasor);
        HikayeEkrani ekran = null;
        var anaMenu = GD.Load<PackedScene>("res://Sahneler/AnaMenu.tscn").Instantiate<AnaMenu>();
        anaMenu.SahneGecisi = yol =>
        {
            Kosul(yol == "res://Sahneler/BuyrukYeniOyun.tscn", "Ana menünün Hikâye düğmesi normal hikâye ekranını açmalı.");
            ekran = GD.Load<PackedScene>(yol).Instantiate<HikayeEkrani>();
            ekran.ModelAdresi = "";
            ekran.SenaryoKayitYolu = Path.Combine(klasor, "oyun.json");
            ekran.ProfilYolu = Path.Combine(klasor, "profil.json");
            ekran.KayitYolu = Path.Combine(klasor, "demo.json");
            RemoveChild(anaMenu);
            anaMenu.QueueFree();
            AddChild(ekran);
        };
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
                _ when ad.StartsWith("VI-", StringComparison.Ordinal) => "bolum_vi",
                _ when ad.StartsWith("V-", StringComparison.Ordinal) => "bolum_v",
                _ when ad.StartsWith("IV-", StringComparison.Ordinal) => "bolum_iv",
                _ when ad.StartsWith("III-", StringComparison.Ordinal) || ad.StartsWith("ch03_", StringComparison.Ordinal) => "bolum_iii",
                _ when ad.StartsWith("II-", StringComparison.Ordinal) || ad.StartsWith("ch02_", StringComparison.Ordinal) => "bolum_ii",
                _ => "bolum_i"
            };
            if (dorduncudeBitir && bolum is "bolum_i" or "bolum_ii") return;
            if (sonIkiCekim && bolum is not ("bolum_v" or "bolum_vi")) return;
            string dizin = ProjectSettings.GlobalizePath($"res://.godot/testler/{bolum}/{boyut.X}x{boyut.Y}");
            Directory.CreateDirectory(dizin);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dizin, ad + ".png"));
        }

        try
        {
            AddChild(anaMenu);
            await Bekle();
            anaMenu.GetNode<Button>("%YeniOyun").EmitSignal(BaseButton.SignalName.Pressed);
            await Bekle();
            Kosul(!GorunenMetinler().Contains("Sinematik Provalar") &&
                !ekran.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Any(dugme => dugme.IsVisibleInTree() && dugme.Text == "Sinematik Provalar"),
                "Sinematikler normal hikâye içinde açılmalı.");
            var giris = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(giris.Dugum.Id == "ch01_s01" && !File.Exists(ekran.KayitYolu),
                "Hikâye menüsü tam senaryoyu ayrı kayıt yuvasında açmalı.");
            HikayeAcilisSinematigi Sinematik() =>
                ekran.GetNode<Control>("%Sinematik").GetChildren().OfType<HikayeAcilisSinematigi>().Single();
            var kurulus = Sinematik();
            var muzik = MuzikYonetmeni.Bul(this);
            Kosul(muzik.Sahne == "ch01_s01" && muzik.CalanVurgular.LastOrDefault() == "bolum_1" &&
                muzik.Yatak.SequenceEqual(["M01_cinarin_yemini"]),
                "Yeni hikâye bölüm açılışıyla başlamalı, ardından I.01'in müziği girmeli.");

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
                Kosul(kadraj == new Rect2(Vector2.Zero, sahne.Size) &&
                    kutu.HasArea() && Mathf.IsEqualApprox(kutu.End.Y, kadraj.End.Y) &&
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

            async Task MimikleriDogrula(HikayeAcilisSinematigi sahne, string ad, bool kareKaydet = true)
            {
                var portreler = sahne.HareketliPortreler.ToArray();
                Kosul(portreler.Length > 0, $"{ad}: hareketli portreler hazırlanmış olmalı.");
                var oyuncu = sahne.AktifOyuncu();
                if (oyuncu == null)
                {
                    Kosul(sahne.SahneId is "ch01_s01" or "ch04_s06",
                        $"{ad}: kadraj dışı anlatım yalnız açılış anlatıcısına ve Kutalmış'ın mektubuna ait olmalı.");
                    return;
                }
                Kosul(portreler.Contains(oyuncu), $"{ad}: {oyuncu} doğru yaşta ve rolde bir yüz kullanmalı.");
                var replik = sahne.GetNode<Label>("Replik");
                bool hareket = false;
                for (int i = 0; i < 24 && replik.VisibleCharacters >= 0; i++)
                {
                    sahne._Process(1d / 60);
                    Kosul(portreler.Where(id => id != oyuncu).All(id => sahne.DudakPozu(id).Aciklik == 0),
                        $"{ad}: {oyuncu} konuşurken dinleyenlerin ağzı kapalı kalmalı.");
                    if (sahne.DudakPozu(oyuncu).Aciklik < .7f) continue;
                    hareket = true;
                    if (kareKaydet) await GoruntuKaydet($"{ad}-acik");
                    break;
                }
                Kosul(hareket || replik.VisibleCharacters < 0 && replik.Text.All(c => !char.IsLetter(c)),
                    $"{ad}: {oyuncu} yazı akarken ağzını oynatmalı.");
                if (replik.VisibleCharacters >= 0) sahne.Ilerle();
                Kosul(replik.IsVisibleInTree() && replik.VisibleCharacters == -1 && sahne.DudakPozu(oyuncu).Aciklik == 0,
                    $"{ad}: dokunarak tamamlanan replikte {oyuncu} bekleme pozuna dönmeli.");
                if (kareKaydet) await GoruntuKaydet($"{ad}-kapali");
            }

            kurulus._Process(2.1);
            var ilkOrtam = kurulus.EtkinOrtamKatmanlari;
            Kosul(kurulus.GorunenDekor == "vadi" && ilkOrtam.ContainsKey("ruzgar_hafif") && ilkOrtam.ContainsKey("kus_safak") &&
                !ilkOrtam.ContainsKey("yagmur") && kurulus.CalanOlaySayisi >= 6 &&
                kurulus.SesOynaticilari.Where(o => o.Bus == "HikayeOrtam").Count() >= ilkOrtam.Count,
                $"I.01 vadinin ortam katmanlarıyla ve nefes, nal, kılıç işaretleriyle açılmalı: {string.Join(", ", ilkOrtam.Keys)}.");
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
            if (DisplayServer.GetName() != "headless")
            {
                using var kare = GetViewport().GetTexture().GetImage();
                var ust = kare.GetPixel(kare.GetWidth() / 2, 2);
                var alt = kare.GetPixel(kare.GetWidth() / 2, kare.GetHeight() - 3);
                Kosul(ust.B > .10f && alt.R > .6f && alt.G > .6f,
                    "Kuruluşta gökyüzü üst kenara, yarı saydam altyazı alt kenara kadar ulaşmalı.");
            }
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
                if (i >= 3) await MimikleriDogrula(kurulus, $"ch01_s01-replik-{i}");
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
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Kosul(kurulus.GorunenDekor == "kaleler", $"Ortam sesi görünen dekoru izlemeli: {kurulus.GorunenDekor}.");
            MenudenAc(kurulus);
            float duraklama = kurulus.Zaman;
            float ortamDuraklama = kurulus.OrtamZamani;
            kurulus._Process(3);
            Kosul(kurulus.Durakladi && kurulus.Zaman == duraklama && kurulus.OrtamZamani == ortamDuraklama &&
                kurulus.SesOynaticilari.All(o => !o.Playing) && kurulus.SesOynaticilari.Any(o => o.StreamPaused),
                "Sahne menüsü iki saati ve sesleri duraklatmalı.");
            Tikla("Oyuna Dön");
            if (paket.Manifest.OncekiGorselHash is { } oncekiGorselHash)
                File.WriteAllText(ekran.SenaryoKayitYolu, giris.KaydiAl().Replace(paket.ContentHash,
                    oncekiGorselHash, StringComparison.Ordinal));
            RepligiGec(kurulus);
            await PlanKareleri(kurulus, "01-kurulus-son", [42.2f, 45f, 49.5f]);
            var atlandi = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            Kosul(atlandi.Dugum.Id == "ch01_s02" && atlandi.Kararlar.Count == 0 &&
                File.ReadAllText(ekran.SenaryoKayitYolu).Contains(paket.ContentHash, StringComparison.Ordinal),
                "I.01 doğal bitişte I.02’ye geçmeli ve güncel özeti yazmalı.");
            var eyer = Sinematik();
            eyer._Process(1.4);
            Kosul(muzik.Sahne == "ch01_s02" && muzik.Yatak.Count == 0, "I.02 odası müziksiz açılmalı.");
            await GoruntuKaydet("04-oda");
            Kosul(eyer.GecisKararmasi(7.1f) == 0 && eyer.GecisKararmasi(7.31f) is > 0 and < 1 &&
                Mathf.IsEqualApprox(eyer.GecisKararmasi(7.5f), 1) &&
                eyer.GecisKararmasi(7.69f) is > 0 and < 1 && eyer.GecisKararmasi(7.9f) == 0,
                "Oda ve avlu arasındaki kesim iki yönde yumuşak kararmalı.");
            SahneyeTikla(eyer);
            Kosul(eyer.Zaman == 10 && eyer.GetNode<Label>("Replik") is { Visible: true, VisibleCharacters: 0 },
                "Sessiz oda planına dokununca avluya geçilip ilk replik aynı karede başlamalı.");
            await MimikleriDogrula(eyer, "ch01_s02-replik-1");
            eyer._Process(2);
            Kosul(muzik.Yatak.SequenceEqual(["M07_agit"]), "I.02'de eyersiz at görününce ağıt girmeli.");
            AltyaziyiDogrula(eyer);
            float soruKutuYuksekligi = eyer.AltyaziAlani.Size.Y;
            int soruSatirlari = eyer.GetNode<Label>("Replik").GetLineCount();
            Kosul(soruKutuYuksekligi <= ilkKutuYuksekligi && (soruSatirlari >= ilkReplikSatirlari ||
                soruKutuYuksekligi < ilkKutuYuksekligi),
                "Kısa replik daha az satır kullandığında konuşma kutusu kısalmalı.");
            await GoruntuKaydet("05-avlu");
            Kosul(eyer.AktifOyuncu() == "aras_genc", "Avluda konuşan Aras genç portresinin ağzını hareket ettirmeli.");
            RepligiGec(eyer);
            for (int i = 1; i < 7; i++)
            {
                eyer._Process(12);
                await MimikleriDogrula(eyer, $"ch01_s02-replik-{i + 1}");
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
                ["ch01_s06"] = [6, 13.8f, 15.6f, 16.15f, 16.85f, 17.55f, 21],
                ["ch01_s07"] = [3.4f, 9.4f],
                ["ch01_s08"] = [5, 16],
                ["ch01_s08_03"] = [4, 10.5f],
                ["ch01_s09"] = [5, 16, 32, 36],
            };
            var gorulenSahneler = new HashSet<string>();
            var gorulenKartlar = new List<string>();
            HikayeOturumu digerVeda = null;
            int adim = 0;
            while (bolumBir.Chapter.Id == 1 && adim++ < 65)
            {
                string dugum = bolumBir.Dugum.Id;
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                if (bolumBir.Asama == HikayeAsama.Kart)
                {
                    Kosul(muzik.DalgaAcik && muzik.DalgaAdaylari.Count == 1 &&
                        muzik.DalgaAdaylari[0] is "M04_saray_gunleri" or "M05_kandil_isiginda",
                        $"{bolumBir.Dugum.KartId}: Bölüm I kartlarında saray günleri ya da kandil fonu dalga dalga çalmalı.");
                    KartCiziminiDogrula(bolumBir);
                    gorulenKartlar.Add(bolumBir.Dugum.KartId);
                    if (bolumBir.Dugum.KartId == "C001")
                    {
                        await KartMimiginiDogrula(bolumBir, diyalog);
                        diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                    }
                    if (bolumBir.Dugum.KartId == "C018")
                    {
                        digerVeda = ErenVedasi(HikayeYon.Sag);
                        var (sol, sag) = (EreninSozu(ErenVedasi(HikayeYon.Sol)), EreninSozu(digerVeda));
                        Kosul(sol.Length == 1 && sag.Length == 1 && sol[0] != sag[0],
                            "C018’in her seçimi aynı veda çekiminde kendi Eren repliğini açmalı.");
                    }
                    if (DisplayServer.GetName() != "headless" && bolumBir.Dugum.KartId is "C009" or "C011")
                    {
                        await ToSignal(GetTree().CreateTimer(.85), SceneTreeTimer.SignalName.Timeout);
                        if (diyalog.Yaziyor) await GoruntuKaydet($"{bolumBir.Dugum.KartId}-yazi-akiyor");
                        if (diyalog.Yaziyor) diyalog.Ilerle();
                        await GoruntuKaydet($"{bolumBir.Dugum.KartId}-ilk-sayfa");
                    }
                    diyalog.Tamamla();
                    if (DisplayServer.GetName() != "headless" && ekran.GetNode<SahneGorunumu>("%Gorunum").Yuruyor)
                        await ToSignal(GetTree().CreateTimer(.75), SceneTreeTimer.SignalName.Timeout);
                    await GoruntuKaydet(bolumBir.Dugum.KartId);
                    string kartId = bolumBir.Dugum.KartId;
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı oyuncu girişini kabul etmeli.");
                    // Kart uçarken altında kalan sahne (karakterlerin bastığı zemin) görünür.
                    if (DisplayServer.GetName() != "headless")
                    {
                        await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
                        await GoruntuKaydet($"{kartId}-ucus");
                    }
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                }
                else if (bolumBir.Asama == HikayeAsama.Sonuc)
                {
                    KartCiziminiDogrula(bolumBir);
                    diyalog.Tamamla();
                    Tikla("Devam Et");
                    await Bekle();
                }
                else
                {
                    Kosul(planlar.ContainsKey(dugum) && gorulenSahneler.Add(dugum),
                        $"Bölüm I’deki her konuşma düğümünün tek bir çekim planı olmalı: {dugum}.");
                    Kosul(!ekran.GetNode<SahneGorunumu>("%Gorunum").OrtamSesi.Etkin,
                        $"{dugum}: sinematik açıkken kart ekranının ortamı susmalı.");
                    int replikAdedi = bolumBir.Sahne.Satirlar.Count(satir =>
                        satir.KonusanId != null || satir.KonusanBasligi != null);
                    var sahneSesi = Sinematik();
                    // Sinematik bitince oynatıcıları da serbest kalır; kanalları sahne sürerken topla.
                    var sesKanallari = new HashSet<string>();
                    void KanallariTopla() => sesKanallari.UnionWith(sahneSesi.SesOynaticilari.Select(o => o.Bus.ToString()));
                    void SesEklendi(Node dugumu)
                    {
                        if (dugumu is AudioStreamPlayer oynatici) sesKanallari.Add(oynatici.Bus.ToString());
                    }
                    KanallariTopla();
                    sahneSesi.ChildEnteredTree += SesEklendi;
                    await PlanKareleri(sahneSesi, dugum, planlar[dugum], replikAdedi, KanallariTopla);
                    if (GodotObject.IsInstanceValid(sahneSesi)) sahneSesi.ChildEnteredTree -= SesEklendi;
                    Kosul(sesKanallari.Count > 0 && sesKanallari.IsSubsetOf(new[] { "HikayeOrtam", "Efekt", "Yazi" }),
                        $"{dugum}: sinematik sesleri ayarlardaki ortam, efekt ve yazı kanallarında çalmalı: {string.Join(", ", sesKanallari)}.");
                }
                bolumBir = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
            }

            async Task KartMimiginiDogrula(HikayeOturumu oyun, DiyalogKutusu diyalog)
            {
                HikayeKartPortresi Yuz(string id) => ekran.GetNode<SahneGorunumu>("%Gorunum")
                    .FindChildren("KartMimigi", owned: false).OfType<HikayeKartPortresi>()
                    .Single(yuz => yuz.Kisi == id && yuz.IsVisibleInTree());
                await Bekle();
                var narin = Yuz("narin");
                var aras = Yuz("aras");
                for (int i = 0; i < 18 && narin.Dudak.Aciklik < 2.2f; i++) diyalog._Process(.022);
                Kosul(narin.Konusuyor && !aras.Konusuyor && narin.Dudak.Aciklik >= 2.2f && aras.Dudak.Aciklik == 0 &&
                    narin.Ifade == HikayeAcilisSinematigi.YuzIfadesi.Endiseli &&
                    aras.Ifade == HikayeAcilisSinematigi.YuzIfadesi.Kederli,
                    "C001 metni Narin’in dudaklarını ve Aras’ın sessiz yüz tepkisini yönetmeli.");
                diyalog.YaziyiDuraklat(true);
                await GoruntuKaydet("C001-mimik-konusma");
                diyalog.Tamamla();
                Kosul(narin.Dudak.Aciklik == 0 && aras.Dudak.Aciklik == 0,
                    "Yazı tamamlanınca ağızlar dinlenme pozuna dönmeli.");
                await GoruntuKaydet("C001-mimik-dinlenme");
                foreach (var (yon, ad) in new[] { (HikayeYon.Sol, "A"), (HikayeYon.Sag, "B") })
                {
                    var sonuc = oyun.KayitAdayi(o => o.KararVer(o.Kimlik, yon));
                    HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, sonuc);
                    await TekrarYukle(sonuc);
                    var tepki = Yuz("narin");
                    Kosul(!tepki.Konusuyor && tepki.Dudak.Aciklik == 0 &&
                        tepki.Ifade == HikayeKartMimikPlani.EtkinMimik(sonuc)?.KartSahibi,
                        $"C001 {ad} sonucu yüklenince anlatım, kapalı ağız ve doğru tepki geri gelmeli.");
                    ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").Tamamla();
                    await GoruntuKaydet($"C001-mimik-sonuc-{ad}");
                }
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oyun);
                await TekrarYukle(oyun);
            }

            HikayeOturumu ErenVedasi(HikayeYon yon)
            {
                var sonuc = bolumBir.KayitAdayi(oturum => oturum.KararVer(oturum.Kimlik, yon));
                var devam = sonuc.KayitAdayi(oturum => oturum.DevamEt(oturum.Kimlik));
                Kosul(devam.Dugum.Id == "ch01_s08_03", "C018 sonucu I.08’in veda planına dönmeli.");
                return devam;
            }

            static string[] EreninSozu(HikayeOturumu oturum) => oturum.Sahne.Satirlar
                .Where(satir => satir.KonusanId == "eren").Select(satir => satir.Metin).ToArray();

            var bitis = bolumBir;
            Kosul(gorulenSahneler.SetEquals(planlar.Keys) &&
                gorulenKartlar.SequenceEqual(Enumerable.Range(1, 18).Select(i => $"C{i:000}")) &&
                bitis.Kararlar.Count == 18 && bitis.Dugum.Id == "ch02_s01",
                $"Normal hikâye arayüzü Bölüm II’yi açmalı. Son düğüm {bitis.Dugum.Id}, " +
                $"sahneler {string.Join(", ", gorulenSahneler)}, kartlar {string.Join(", ", gorulenKartlar)}.");
            await GoruntuKaydet("bolum_iki_girisi");
            Kosul(muzik.CalanVurgular.LastOrDefault() == "bolum_2" && muzik.Sahne == "ch02_s01",
                "Bölüm II'ye geçince bölüm açılışı çalmalı.");
            int bolumIkiAcilislari = muzik.CalanVurgular.Count(v => v == "bolum_2");
            Kosul(digerVeda != null, "Her iki C018 seçiminin veda çekimi alınmalı.");
            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, digerVeda);
            await TekrarYukle(digerVeda);
            var veda = Sinematik();
            await PlanKareleri(veda, "ch01_s08_03-diger-karar", planlar[digerVeda.Dugum.Id], 1, () =>
                Kosul(veda.GetNode<Label>("Replik").Text == EreninSozu(digerVeda)[0],
                    "C018’in diğer kararı normal akışta kendi veda repliğini oynatmalı."));
            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, bitis);

            var bolumIki = await TekrarYukle(bitis);
            Kosul(muzik.CalanVurgular.Count(v => v == "bolum_2") == bolumIkiAcilislari,
                "Kayıttan açılınca bölüm açılışı yeniden çalmamalı.");
            var bolumIkiPlanlari = new Dictionary<string, float[]>
            {
                ["ch02_s01"] = [5, 17, 41],
                ["ch02_s01_04"] = [4.5f],
                ["ch02_s02"] = [7.3f, 15.5f, 36.5f],
                ["ch02_s02_07"] = [9, 27.5f],
                ["ch02_s03"] = [9, 22, 33],
                ["ch02_s04"] = [7, 19, 24, 37, 47.8f, 49.6f, 58, 75, 85.9f, 86.65f, 88.3f, 101.5f, 105, 108.5f],
                ["ch02_s05"] = [1.4f, 7, 28, 31.5f, 44, 50, 51.2f, 54, 57, 60.8f, 64],
                ["ch02_s05_04"] = [7, 22],
                ["ch02_s06"] = [3.75f, 4.5f, 9, 16.75f, 24, 33.25f, 34.7f, 36.5f, 50, 54, 55.5f, 60],
                ["ch02_s07"] = [10.5f, 21, 31],
                ["ch02_s08"] = [2.6f, 3.58f, 5.7f, 6.05f, 8f, 9.5f, 23, 33],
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
                    KartCiziminiDogrula(bolumIki);
                    if (bolumIki.Dugum.KartId is { } kartId) bolumIkiKartlari.Add(kartId);
                    else if (bolumIki.Dugum.Tip == "card_block")
                        havuzKotalari[dugum] = havuzKotalari.GetValueOrDefault(dugum) + 1;
                    diyalog.Tamamla();
                    string kareAdi = $"II-kart-{bolumIki.Kararlar.Count + 1:00}";
                    await GoruntuKaydet(kareAdi);
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı girişi kabul etmeli.");
                    if (DisplayServer.GetName() != "headless")
                    {
                        await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
                        await GoruntuKaydet($"{kareAdi}-ucus");
                    }
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                }
                else if (bolumIki.Asama == HikayeAsama.Sonuc)
                {
                    KartCiziminiDogrula(bolumIki);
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
            if (ilkIkiBolum)
            {
                Kosul(Sinematik().SahneId == "ch03_s01" && bolumUc.Kararlar.Count == 46,
                    "III.01 normal kayıt listesinden 46 kararla ve kendi çekimiyle açılmalı.");
                return;
            }
            var goruntuAnlari = new Dictionary<string, float[]>
            {
                ["ch03_s01"] = [2.7f, 4.45f, 6.5f, 23, 47],
                ["ch03_s02"] = [8, 15.7f, 24, 25.1f, 27, 47],
                ["ch03_s03"] = [7, 21, 35, 46],
                ["ch03_s04"] = [2.5f, 9, 18],
                ["ch03_s05"] = [8, 20, 22.5f, 23.45f, 24.8f, 26, 34.5f, 38.9f, 52],
                ["ch03_s05_03"] = [9],
                ["ch03_s06"] = [9],
                ["ch03_s06_03"] = [3.25f, 7, 10.7f, 12, 27],
                ["ch03_s06_06"] = [5, 10.8f, 12.4f, 14, 17],
                ["ch03_s06_aciklik"] = [6, 12],
                ["ch03_s07"] = [3, 7, 12, 18, 23],
                ["ch03_s07_05"] = [5.4f],
                ["ch03_s07_rota_divan_kilic_ilk_gorusme"] = [6, 11],
                ["ch03_s07_rota_divan_baris_gorusme"] = [6, 11],
                ["ch03_s07_rota_kilic_baris_gorusme"] = [6, 11],
                ["ch03_s07_rota_divan_kilic_gorusme"] = [6, 11],
            };
            var bolumUcSahneleri = new HashSet<string>();
            var dogrulananUcSahneleri = new HashSet<string>();
            var bolumUcKartlari = new List<string>();
            var bolumUcHavuzlari = new Dictionary<string, int>();
            for (int i = 0; bolumUc.Chapter.Id == 3 && i < 120; i++)
            {
                string dugum = bolumUc.Dugum.Id;
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                if (bolumUc.Asama == HikayeAsama.Kart)
                {
                    KartCiziminiDogrula(bolumUc);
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
                    string kareAdi = $"III-kart-{bolumUc.Kararlar.Count + 1:00}";
                    await GoruntuKaydet(kareAdi);
                    var beklenen = bolumUc.KayitAdayi(oturum => oturum.KararVer(oturum.Kimlik, HikayeYon.Sol));
                    diyalog.KlavyeyleYonel(KartTarafi.Sol);
                    Kosul(diyalog.KlavyeyleOnayla() == KartTarafi.Sol, $"{dugum} kartı girişi kabul etmeli.");
                    if (DisplayServer.GetName() != "headless")
                    {
                        await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
                        await GoruntuKaydet($"{kareAdi}-ucus");
                    }
                    await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                    await Bekle();
                    Kosul(beklenen.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl(),
                        $"{dugum} arayüz kararı, etkileri ve kayıt sırasıyla oturum kararıyla eşleşmeli.");
                }
                else if (bolumUc.Asama == HikayeAsama.Sonuc)
                {
                    KartCiziminiDogrula(bolumUc);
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
            RotaGorusmesiKayitlariniBul(paket);
            foreach (var (anahtar, kayit) in _bolumUcDalKayitlari)
            {
                var ayir = anahtar.Split('~');
                var oturum = HikayeOturumu.Kayittan(paket, kayit);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oturum);
                await TekrarYukle(oturum);
                await BolumUcCekiminiDogrula(oturum, ayir[0], $"{ayir[0]}-{ayir[1]}");
            }
            Kosul(dogrulananUcSahneleri.SetEquals(goruntuAnlari.Keys), "Bölüm III’ün 16 çekimi normal hikâyede açılıp oynatılmalı.");
            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, HikayeOturumu.Kayittan(paket, normalKayit));
            await TekrarYukle(bolumUc);
            GD.Print($"Bölüm III dal çekimleri: {string.Join(", ", _bolumUcDalKayitlari.Keys.Order())}.");

            async Task BolumUcCekiminiDogrula(HikayeOturumu oturum, string dugum, string etiket = null)
            {
                var sinematik = Sinematik();
                Kosul(sinematik.SahneId == dugum && sinematik.HareketliPortreler.Any(), $"{dugum}: hareketli portreler oyuna bağlı olmalı.");
                dogrulananUcSahneleri.Add(dugum);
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
                ekran = GD.Load<PackedScene>("res://Sahneler/BuyrukKayitlari.tscn").Instantiate<HikayeEkrani>();
                ekran.ModelAdresi = "";
                ekran.SenaryoKayitYolu = kayitYolu;
                ekran.KayitYolu = eskiEkran.KayitYolu;
                ekran.ProfilYolu = eskiEkran.ProfilYolu;
                RemoveChild(eskiEkran);
                eskiEkran.QueueFree();
                AddChild(ekran);
                await Bekle();
                Tikla($"Slot 1 · Bölüm {onceki.Chapter.Id} · {onceki.Kararlar.Count} karar");
                await Bekle();
                var yuklenen = HikayeKayitDeposu.Oku(kayitYolu, paket);
                Kosul(yuklenen.KaydiAl() == onceki.KaydiAl() && File.ReadAllText(kayitYolu) == kayit,
                    $"{onceki.Dugum.Id} için normal yükleme kararları veya kayıt dosyasını değiştirmemeli.");
                if (yuklenen.Asama != HikayeAsama.Kart || yuklenen.AktifOzelKartId is not ("C123" or "C124"))
                    KartCiziminiDogrula(yuklenen);
                return yuklenen;
            }

            void KartCiziminiDogrula(HikayeOturumu oturum)
            {
                if (oturum.Asama is not (HikayeAsama.Kart or HikayeAsama.Sonuc)) return;
                var ortam = ekran.GetNode<SahneGorunumu>("%Gorunum").OrtamSesi;
                Kosul(ortam.Etkin && HikayeAcilisSinematigi.Tarif(ortam.Ortam) != null && ortam.Hedefler.Count > 0,
                    $"{oturum.Dugum.Id}: kart ekranında görünen mekânın ortam sesi çalmalı ({ortam.Ortam ?? "yok"}).");
                if (ekran.GetNode<SahneGorunumu>("%Gorunum").Zemin is AtlasTexture)
                    Kosul(ortam.Durum.Vakit == ekran.KartOrtamDurumu().Vakit && ortam.Durum.Hava == ekran.KartOrtamDurumu().Hava,
                        $"{oturum.Dugum.Id}: kart, önceki sinematiğin vaktini ve havasını sürdürmeli.");
                var yuzler = ekran.GetNode<SahneGorunumu>("%Gorunum").FindChildren("KartMimigi", owned: false)
                    .OfType<HikayeKartPortresi>().Where(yuz => yuz.Kisi != null).ToArray();
                if (HikayeKartMimikPlani.EtkinMimik(oturum) is not { } mimik)
                {
                    Kosul(yuzler.Length == 0, "Normal havuz kartında önceki kartın mimiği kalmamalı.");
                    return;
                }
                string konusan = oturum.Asama == HikayeAsama.Kart ? oturum.Kart.KonusanId : oturum.AktifKonusan;
                bool ikiKisi = konusan != null && konusan != oturum.Oyuncu;
                Kosul(yuzler.Length == (ikiKisi ? 2 : 1) && yuzler.All(yuz =>
                    yuz.Ifade == (yuz.Kisi == konusan ? mimik.KartSahibi : mimik.Aras) &&
                    yuz.Konusuyor == (yuz.Kisi == konusan && mimik.Konusma) &&
                    (yuz.Konusuyor || yuz.Dudak.Aciklik == 0)) &&
                    yuzler.Any(yuz => yuz.Kisi == oturum.Oyuncu) && (!ikiKisi || yuzler.Any(yuz => yuz.Kisi == konusan)),
                    $"{oturum.Dugum.Id}: etkin konuşmacı ve dinleyenin kart mimiği yanlış.");
            }

            async Task PlanKareleri(HikayeAcilisSinematigi sahne, string ad, float[] anlar, int? beklenenReplik = null,
                Action replikKontrolu = null)
            {
                int an = 0;
                int kare = 0;
                int replikAdedi = 0;
                var replik = sahne.GetNode<Label>("Replik");
                var konusan = sahne.GetNode<Label>("Konusan");
                bool oyunculuk = sahne.HareketliPortreler.Any();
                bool ucDort = sahne.SahneId.StartsWith("ch03_", StringComparison.Ordinal) ||
                    sahne.SahneId.StartsWith("ch04_", StringComparison.Ordinal) || sahne.SahneId.StartsWith("rota_", StringComparison.Ordinal);
                bool besAlti = sahne.SahneId.StartsWith("ch05_", StringComparison.Ordinal) ||
                    sahne.SahneId.StartsWith("ch06_", StringComparison.Ordinal) || sahne.SahneId == "karakter_albumu";
                if (besAlti) Kosul(oyunculuk, $"{ad}: bölümün hareketli oyuncuları açılmalı.");
                // Sahneyi yalnız bu döngünün saati ilerletsin. Görüntü kaydı gerçek kareleri bekler; makine
                // yüklüyken o kareler uzar ve kısa bir repliği dudak denetiminden önce bitirebilirdi.
                sahne.SetProcess(false);
                var cekilenKonusanlar = new HashSet<string>();
                while (sahne.IsInsideTree() && kare++ < 1000)
                {
                    sahne._Process(.22);
                    if (!sahne.IsInsideTree()) break;
                    if (sahne.SahneId == "ch03_s05" && sahne.Zaman is >= 23.4f and <= 25.45f)
                    {
                        float aralik = sahne.YamacTutusAraligi();
                        Kosul(aralik <= 2.25f,
                            $"Yamaçta çekiş boyunca Togan'ın avucu Aras'ın bileğine değmeli. {sahne.Zaman:F2} sn, {aralik:F2} px.");
                    }
                    if (sahne.SahneId == "ch06_s05" && sahne.Zaman is >= 12.85f and < 16 or >= 19.55f and < 27 or >= 27 and <= 35.5f)
                    {
                        float aralik = sahne.AltiYamacTutusAraligi();
                        Kosul(aralik <= 2.25f,
                            $"VI.05: bugünkü çekiş ve anıda tutan avuç bilekten ayrılmamalı. {sahne.Zaman:F2} sn, {aralik:F2} px.");
                    }
                    if (an < anlar.Length && sahne.Zaman >= anlar[an])
                    {
                        if (!oyunculuk && replik.IsVisibleInTree() && replik.VisibleCharacters >= 0) sahne.Ilerle();
                        await GoruntuKaydet($"{ad}-{++an:00}");
                    }
                    if (replik.IsVisibleInTree())
                    {
                        replikAdedi++;
                        if (replik.Text.StartsWith("Önce ülkeni dinle.", StringComparison.Ordinal))
                            Kosul(konusan.Text == "Vezir Selim", $"{ad} sinematiği Vezir Selim’in unvanını göstermeli.");
                        replikKontrolu?.Invoke();
                        if (oyunculuk)
                            await MimikleriDogrula(sahne, $"{ad}-replik-{replikAdedi:00}", !(ucDort || besAlti) || cekilenKonusanlar.Add(sahne.AktifOyuncu()));
                        RepligiGec(sahne);
                    }
                }
                Kosul(an == anlar.Length && !sahne.IsInsideTree(), $"{ad} çekimi bütün planları gösterip bitmeli.");
                if (beklenenReplik is { } n)
                    Kosul(replikAdedi == n, $"{ad} çekimi etkin {n} repliğin hepsini göstermeli, görünen {replikAdedi}.");
                await Bekle();
            }

            var dortKareleri = new Dictionary<string, float[]>
            {
                ["rota_divan"] = [2.4f, 5.2f], ["rota_kilic"] = [2.4f, 5.2f], ["rota_baris"] = [2.3f, 3.25f, 5.2f],
                ["ch04_s01d"] = [3, 8.2f, 24], ["ch04_s01d_07"] = [6],
                ["ch04_s02d"] = [4, 11, 17.8f, 19.6f, 29, 36], ["ch04_s01k"] = [5.1f, 9.7f, 22, 26],
                ["ch04_s02k"] = [5, 14, 21, 31], ["ch04_s02k_05"] = [5.9f, 7.1f, 8.3f, 9.5f],
                ["ch04_s01b"] = [6, 18], ["ch04_s02b"] = [6, 12.2f, 20], ["ch04_s02b_04"] = [7],
                ["ch04_s03"] = [3, 8.1f, 10.1f, 18.6f, 24, 31], ["ch04_s03_04"] = [8.2f, 21, 22.7f, 24.6f],
                ["ch04_s04"] = [7.2f, 20, 31.25f, 34.9f, 36.4f, 38.8f], ["ch04_s05"] = [7, 20, 29.7f, 31.7f, 36],
                ["ch04_s06"] = [2.4f, 4.75f, 7.2f, 15, 26.4f, 31, 33.8f, 38], ["ch04_s07"] = [4, 9],
                ["ch04_s07_04"] = [6, 13.8f, 16, 26, 35, 38, 52]
            };
            var dortSahneleri = new HashSet<string>();
            Kosul(_bolumDortRotaKayitlari.Count == 3, "Üç rotanın Bölüm III sonunda geçerli kaydı olmalı.");
            var bolumBes = await BolumDortRotasiniOyna(bolumUc, bolumUc.Rota);
            foreach (string rota in new[] { "divan", "kilic", "baris" }.Where(rota => rota != bolumUc.Rota))
            {
                var rotaOncesi = HikayeOturumu.Kayittan(paket, _bolumDortRotaKayitlari[rota]);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, rotaOncesi);
                var dort = await TekrarYukle(rotaOncesi);
                for (int i = 0; dort.Chapter.Id == 3 && i < 10; i++)
                {
                    if (dort.Asama == HikayeAsama.Kart) await KartSec(KartTarafi.Sol);
                    else if (dort.Asama == HikayeAsama.Sonuc) await SonucuGec();
                    else await PlanKareleri(Sinematik(), dort.Dugum.Id, []);
                    dort = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                }
                Kosul(dort.Chapter.Id == 4 && dort.Rota == rota &&
                    KararOzeti(dort, rotaOncesi.Kararlar.Count) == KararOzeti(rotaOncesi, rotaOncesi.Kararlar.Count),
                    $"{rota}: normal Bölüm III geçişi önceki kararları koruyarak IV’ü açmalı.");
                await BolumDortRotasiniOyna(dort, rota);
            }
            Kosul(dortSahneleri.SetEquals(dortKareleri.Keys), "Bölüm IV’ün 19 çekiminin hepsi en az bir rotada oynatılmalı.");
            foreach (var (anahtar, kayit) in _bolumDortDalKayitlari)
            {
                var ayir = anahtar.Split('~');
                var oturum = HikayeOturumu.Kayittan(paket, kayit);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oturum);
                await TekrarYukle(oturum);
                await BolumDortCekiminiDogrula(oturum, ayir[0], $"IV-{ayir[0]}-{ayir[1]}");
                if (anahtar == "ch04_s02k~ateskes")
                    foreach (string kart in new[] { "C076", "C077", "C078" })
                    {
                        var etkin = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                        string metin = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin;
                        Kosul(etkin.Dugum.KartId == kart &&
                            (kart == "C077" || metin.Contains("Önceki sınır olayları", StringComparison.Ordinal)),
                            $"{kart} ateşkes sonrası kaynak sırayı ve önceki olay bağlamını korumalı.");
                        var beklenen = etkin.KayitAdayi(o => o.KararVer(o.Kimlik, HikayeYon.Sol));
                        await KartSec(KartTarafi.Sol);
                        Kosul(beklenen.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl(),
                            $"{kart} ateşkes sonrası kayıt etkilerini korumalı.");
                        await SonucuGec();
                    }
            }
            GD.Print($"Bölüm IV dal çekimleri: {string.Join(", ", _bolumDortDalKayitlari.Keys.Order())}.");
            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, bolumBes);
            if (dorduncudeBitir)
            {
                var cikis = await TekrarYukle(bolumBes);
                Kosul(Sinematik().SahneId == "ch05_s01" && cikis.Kararlar.Count == bolumUc.Kararlar.Count + 48,
                    "Bölüm IV’ün 48 kararı yükleme sonrası V.01’e taşınmalı.");
                return;
            }
            var bolumAlti = await BolumBesiniOyna(await TekrarYukle(bolumBes));

            string[] tutumlar = (from togan in new[] { "togan_talip", "togan_muzakere", "togan_ret" }
                from timur in new[] { "timur_togan", "timur_tarafsiz", "timur_aras" }
                select $"{togan}-{timur}").ToArray();
            foreach (var (sahne, dallar) in new (string, string[])[]
            {
                ("ch05_s01", ["erken", "dusuk", "orta", "yuksek"]),
                ("ch05_s02_03", ["dusuk", "orta", "yuksek"]),
                ("ch05_s03", ["erken", "ima", "kabul", "inkar"]),
                ("ch05_s04", ["guvence", "baski"]),
                ("ch05_s06", [..tutumlar, "darbe_onlendi", "darbe_uzlasma_firsati", "darbe_aktif"]),
                ("ch05_s07", ["elif_olum", "elif_guvende", "elif_cekildi", "elif_tehlikeyi_atlatti", "elif_korundu"]),
                ("ch05_s08", ["sa", "sx", "xa", "xx"]),
                ("ch05_s08_guvenlik", ["savunma", "onlendi", "uzlasma", "suruyor"]),
                ("ch05_s09", ["dost-kayit", "mesafe-kayit", "mesafe-kalem"])
            })
                Kosul(dallar.All(dal => _bolumBesDalKayitlari.ContainsKey($"{sahne}~{dal}")),
                    $"{sahne}: senaryo dallaşması için eksik kayıt {string.Join(", ", dallar.Where(dal => !_bolumBesDalKayitlari.ContainsKey($"{sahne}~{dal}")))}.");

            foreach (var (anahtar, kayit) in _bolumBesDalKayitlari)
            {
                var oturum = HikayeOturumu.Kayittan(paket, kayit);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oturum);
                await TekrarYukle(oturum);
                string sahneId = anahtar.Split('~')[0];
                if (oturum.Asama == HikayeAsama.Sonuc) await SonucuGec();
                await BolumBesCekiminiDogrula(oturum, sahneId, $"V-{anahtar.Replace('~', '-')}", false);
            }
            GD.Print($"Bölüm V dal çekimleri: {_bolumBesDalKayitlari.Count} gerçek kayıt, V.06 9/9 tutum, V.07 5/5 akıbet.");

            async Task<HikayeOturumu> BolumBesiniOyna(HikayeOturumu giris)
            {
                var bes = giris;
                var kartlar = new List<string>();
                var havuzlar = new List<string>();
                var sahneler = new HashSet<string>();
                for (int i = 0; bes.Chapter.Id == 5 && i < 120; i++)
                {
                    string dugum = bes.Dugum.Id;
                    if (bes.Asama == HikayeAsama.Kart)
                    {
                        KartCiziminiDogrula(bes);
                        if (bes.Dugum.KartId is { } kart)
                        {
                            kartlar.Add(kart);
                            if (kart is "C094" or "C096" or "C111") bes = await TekrarYukle(bes);
                        }
                        else havuzlar.Add(dugum);
                        if (DisplayServer.GetName() != "headless")
                        {
                            ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").Tamamla();
                            await GoruntuKaydet($"V-kart-{kartlar.Count + havuzlar.Count:00}");
                        }
                        var taraf = i % 2 == 0 ? KartTarafi.Sol : KartTarafi.Sag;
                        var yon = taraf == KartTarafi.Sol ? HikayeYon.Sol : HikayeYon.Sag;
                        var beklenen = bes.KayitAdayi(o => o.KararVer(o.Kimlik, yon));
                        var gorunum = ekran.GetNode<SahneGorunumu>("%Gorunum");
                        var kadraj = gorunum.CizimAlani;
                        await KartSec(taraf);
                        Kosul(beklenen.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl() &&
                            kadraj == gorunum.CizimAlani, $"{dugum}: karar etkileri ve sabit kadraj korunmalı.");
                    }
                    else if (bes.Asama == HikayeAsama.Sonuc)
                    {
                        KartCiziminiDogrula(bes);
                        if (bes.Dugum.KartId is "C094" or "C096" or "C111")
                        {
                            bes = await TekrarYukle(bes);
                            Kosul(ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin == bes.SonKarar.Sonuc,
                                $"{dugum}: kararı yeniden seçtirmeden sonuç açılmalı.");
                        }
                        await SonucuGec();
                        if (bes.Dugum.KartId == "C110" && !bes.OlayGerceklesti("darbe_aktif"))
                        {
                            const string guvenlik = "ch05_s08_guvenlik";
                            Kosul(sahneler.Add(guvenlik), "V.08 güvenlik çekimi ikinci defa açıldı.");
                            Kosul(bes.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl(),
                                "Sessiz güvenlik çekimi sonuç kaydını korumalı.");
                            await BolumBesCekiminiDogrula(bes, guvenlik, $"V-{guvenlik}", true);
                        }
                    }
                    else
                    {
                        Kosul(sahneler.Add(bes.Sahne.Id), $"{dugum}: çekim ikinci defa açıldı.");
                        if (bes.Sahne.Id is "ch05_s04" or "ch05_s07")
                        {
                            Sinematik()._Process(6);
                            await TekrarYukle(bes);
                            Kosul(Sinematik().Zaman < 1, $"{dugum}: yüklemede çekim başa dönmeli.");
                        }
                        await BolumBesCekiminiDogrula(bes, bes.Sahne.Id, $"V-{dugum}", true);
                    }
                    bes = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                }

                Kosul(sahneler.SetEquals(paket.Dugumler.Values.Where(d => d.Chapter == 5 && d.SahneId != null)
                    .Select(d => d.SahneId)) && sahneler.Count == 13, "V. bölümün bütün 13 çekimi normal akışta oynamalı.");
                Kosul(kartlar.SequenceEqual(Enumerable.Range(94, 18).Select(n => $"C{n:000}")) &&
                    havuzlar.GroupBy(id => id).Select(grup => grup.Count()).SequenceEqual(new[] { 7, 9, 9 }),
                    "C094–C111 ve üç havuzun 25 yuvası normal sırayla oynanmalı.");
                Kosul(bes.Chapter.Id == 6 && bes.Dugum.Id == "ch06_s01" && bes.Rota == giris.Rota &&
                    bes.Kararlar.Count == giris.Kararlar.Count + 43 &&
                    KararOzeti(bes, giris.Kararlar.Count) == KararOzeti(giris, giris.Kararlar.Count),
                    "VI.01’e geçiş 43 yeni kararı ve önceki bölümleri korumalı.");
                Kosul(BulunanAltinciBolum(), "VI.01 var olan hikâye arayüzünde açılmalı.");
                await TekrarYukle(bes);
                Kosul(BulunanAltinciBolum(), "VI.01 kayıt listesinden tekrar açılmalı.");
                GD.Print($"Bölüm V normal arayüz: {sahneler.Count} çekim, {kartlar.Count} özel kart, {havuzlar.Count} havuz yuvası, önceki {giris.Kararlar.Count} karar aynı, VI.01 açıldı.");
                return bes;

                bool BulunanAltinciBolum() => !ekran.GetNode<Control>("%Cerceve").IsVisibleInTree() &&
                    Sinematik().SahneId == "ch06_s01";
            }

            async Task BolumBesCekiminiDogrula(HikayeOturumu oturum, string sahneId, string etiket, bool tumPlanlar)
            {
                var sinematik = Sinematik();
                var kadraj = sinematik.FilmAlani();
                var altyazilar = new List<(string Konusan, string Yazı)>();
                float[] anlar = sahneId switch
                {
                    "ch05_s01" => [3.4f, 6, 9.5f, 15, 21.5f, 44],
                    "ch05_s02" => [4, 7],
                    "ch05_s02_03" => [7, 25.8f, 27.6f, 31.1f, 34],
                    "ch05_s03" => [4.6f, 7, 19.6f, 21, 23, 30, 51],
                    "ch05_s03_04" => [2, 4, 6],
                    "ch05_s04" => [6, 28.8f, 31.4f, 33.1f, 36.2f, 49, 79],
                    "ch05_s05" => [5, 10, 31, 33.4f, 39],
                    "ch05_s06" => [8, 13.5f, 14.8f, 22, 34, 40],
                    "ch05_s07" => [6, 15.8f, 24, 32.8f, 36, 41],
                    "ch05_s08" => [5, 12.5f, 14, 16, 20],
                    "ch05_s08_guvenlik" => [5, 7, 11],
                    "ch05_s09" => [2.5f, 6, 13, 18, 26],
                    "ch05_s09_03" => [3.7f, 5, 7, 14],
                    _ => throw new InvalidOperationException(sahneId)
                };
                await PlanKareleri(sinematik, etiket, tumPlanlar || sonIkiCekim ? anlar : [anlar[^1]], replikKontrolu: () =>
                {
                    string yazi = sinematik.GetNode<Label>("Replik").Text;
                    string konusan = sinematik.GetNode<Label>("Konusan").Text;
                    altyazilar.Add((konusan, yazi));
                    AltyaziyiDogrula(sinematik);
                    Kosul(kadraj == sinematik.FilmAlani() &&
                        sinematik.AltyaziAlani.Position.Y >= kadraj.Position.Y + kadraj.Size.Y * .69f &&
                        !System.Text.RegularExpressions.Regex.IsMatch(yazi, @"(?:Aras|Ahu|Selcen|Selim|Selİm|Kutalmış|Elif|Elİf|Timur|Tİmur):",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase),
                        $"{etiket}: altyazı ve konuşmacı ayrımı korunmalı. {yazi}");
                });
                string metin = string.Join(" ", altyazilar.Select(a => a.Yazı));
                bool Var(string parca) => metin.Contains(parca, StringComparison.Ordinal);
                if (sahneId == "ch05_s01")
                {
                    Kosul(Var("Bu kâğıt birinin") && Var("Bütün mektuplar bunlar.") == oturum.OlayGerceklesti("ahu_erken") &&
                        Var("O taşı on yıl taşıdım.") == oturum.OlayGerceklesti("ahu_karsilikli") &&
                        !Var("Aras, dostluğunu kaybetmek"), $"{etiket}: Ahu açıklaması bilgi ve ilişki geçmişini izlemeli.");
                }
                if (sahneId == "ch05_s03")
                    Kosul(altyazilar.Any(a => a.Konusan == "Vezir Selim") &&
                        Var("Ne zaman ne yazdığımı") == oturum.OlayGerceklesti("selim_erken") &&
                        Var("Sana önceki gün bir uyarıda") == oturum.OlayGerceklesti("selim_ima"),
                        $"{etiket}: Selim’in unvanı ve önceki ifşanın etkisi korunmalı.");
                if (sahneId == "ch05_s04")
                    Kosul(Var("benim de geri çekilebileceğim") == (oturum.Iliskiler["kutalmis"] >= 65) &&
                        Var("Korkuyorum diye hayatıma sen karar veremezsin."), $"{etiket}: Selcen’in yüzleşmesi ve Kutalmış’ın koşulu.");
                if (sahneId == "ch05_s06")
                    Kosul(Var("o tahta talibim.") == oturum.OlayGerceklesti("togan_talip") &&
                        Var("Bir meclis ve güvence istiyorum.") == oturum.OlayGerceklesti("togan_muzakere") &&
                        Var("Benden önce sana sormadıkları") == oturum.OlayGerceklesti("togan_ret") &&
                        Var("geçmesini desteklerim.") == oturum.OlayGerceklesti("timur_togan") &&
                        Var("birliklerimi tarafsız tutacağım.") == oturum.OlayGerceklesti("timur_tarafsiz") &&
                        Var("buyruğundayım.") == oturum.OlayGerceklesti("timur_aras"), $"{etiket}: tutumlar bağımsız oynatılmalı.");
                if (sahneId == "ch05_s07")
                {
                    Kosul(Var("Suretler... İdris'te.") == oturum.OlayGerceklesti("elif_olum") &&
                        Var("Bu gece ilk kez") == oturum.OlayGerceklesti("elif_guvende") &&
                        Var("Asılların tamamı burada kalabilir") == oturum.OlayGerceklesti("elif_cekildi") &&
                        Var("Bir emir daha gecikseydi") == oturum.OlayGerceklesti("elif_tehlikeyi_atlatti") &&
                        Var("Bugün yazılanlar") == oturum.OlayGerceklesti("elif_korundu"), $"{etiket}: Elif’in beş durumu birbirine karışmamalı.");
                    var sonraki = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                    Kosul(sonraki.Yasam["elif"] == (oturum.OlayGerceklesti("elif_olum") ? "olu" :
                        oturum.OlayGerceklesti("elif_cekildi") ? "ayrilmis" : "canli") &&
                        sonraki.OlayGerceklesti("arsiv_suretleri"), $"{etiket}: Elif’in durumu ve güvenli suretler kayda taşınmalı.");
                }
                if (sahneId == "ch05_s08")
                    Kosul(Var("Onu bana da okut.") == (oturum.Iliskiler["selcen"] >= 65 && oturum.Iliskiler["ahu"] >= 65),
                        $"{etiket}: Selcen ve Ahu yalnız iki geçmiş de uygunsa mektubu birlikte okumalı.");
                if (sahneId == "ch05_s08_guvenlik")
                    Kosul(Var("Bu gece iki ayrı emir gelmeyecek.") == oturum.OlayGerceklesti("v08_savunma"),
                        $"{etiket}: güvenlik repliği uygulanan savunma kararını izlemeli.");
                if (sahneId == "ch05_s09")
                    Kosul(Var("Bugün bir şakam yok.") == (oturum.Iliskiler["cemal"] >= 60) &&
                        Var("İhtiyacınız olursa") == (oturum.Iliskiler["cemal"] < 60), $"{etiket}: Cemal’in yakınlığı korunmalı.");
            }

            static string KararOzeti(HikayeOturumu oturum, int adet) =>
                System.Text.Json.JsonSerializer.Serialize(oturum.Kararlar.Take(adet));

            async Task KartSec(KartTarafi taraf)
            {
                var diyalog = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
                diyalog.Tamamla();
                diyalog.KlavyeyleYonel(taraf);
                Kosul(diyalog.KlavyeyleOnayla() == taraf, "Bölüm IV arayüzü kart kararını kabul etmeli.");
                await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
                await Bekle();
            }

            async Task SonucuGec()
            {
                ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").Tamamla();
                Tikla("Devam Et");
                await Bekle();
            }

            async Task<HikayeOturumu> BolumDortRotasiniOyna(HikayeOturumu giris, string rota)
            {
                Kosul(giris.Dugum.Id == $"ch04_rota_{rota}_sahne", $"{rota}: doğru IV.01 açılışı bekleniyor.");
                var dort = await TekrarYukle(giris);
                var kartlar = new List<string>();
                var havuzlar = new List<string>();
                var toplamSahne = 0;
                string ilkKart = rota switch { "divan" => "C064", "kilic" => "C071", _ => "C079" };
                for (int i = 0; dort.Chapter.Id == 4 && i < 135; i++)
                {
                    string dugum = dort.Dugum.Id;
                    if (dort.Asama == HikayeAsama.Kart)
                    {
                        KartCiziminiDogrula(dort);
                        if (dort.Dugum.KartId is { } kartId) kartlar.Add(kartId);
                        else if (dort.Dugum.Tip == "card_block") havuzlar.Add(dugum);
                        if (dort.Dugum.KartId == ilkKart || dort.Dugum.KartId == "C093")
                            await TekrarYukle(dort);
                        if (dort.Dugum.KartId != null)
                        {
                            ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").Tamamla();
                            await GoruntuKaydet($"IV-{rota}-{dort.Dugum.KartId}");
                        }
                        var beklenen = dort.KayitAdayi(o => o.KararVer(o.Kimlik, HikayeYon.Sol));
                        await KartSec(KartTarafi.Sol);
                        Kosul(beklenen.KaydiAl() == HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl(),
                            $"{dugum} sonucu ve etkileri senaryo oturumuyla bire bir eşleşmeli.");
                    }
                    else if (dort.Asama == HikayeAsama.Sonuc)
                    {
                        KartCiziminiDogrula(dort);
                        if (dort.Dugum.KartId == ilkKart || dort.Dugum.KartId == "C093")
                        {
                            await TekrarYukle(dort);
                            Kosul(ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin == dort.SonKarar.Sonuc,
                                $"{dugum} sonucu yeniden yüklemede görünmeli.");
                        }
                        await SonucuGec();
                    }
                    else
                    {
                        string sahneId = dort.Sahne.Id;
                        dortSahneleri.Add(sahneId);
                        toplamSahne++;
                        if (sahneId is "ch04_s02d" or "ch04_s02k" or "ch04_s02b" or "ch04_s07_04")
                        {
                            Sinematik()._Process(3);
                            await TekrarYukle(dort);
                            Kosul(Sinematik().Zaman < 1, $"{dugum} yüklenince aynı çekimin başından açılmalı.");
                        }
                        await BolumDortCekiminiDogrula(dort, sahneId, $"IV-{rota}-{sahneId}");
                    }
                    dort = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                }

                var (ilk, adet, ikinciHavuz) = rota switch { "divan" => (64, 7, 9), "kilic" => (71, 8, 8), _ => (79, 7, 9) };
                Kosul(kartlar.SequenceEqual(Enumerable.Range(ilk, adet).Concat(Enumerable.Range(86, 8))
                    .Select(n => $"C{n:000}")), $"{rota}: rota ve ortak bölüm kartları kaynak sırasını korumalı.");
                Kosul(havuzlar.GroupBy(id => id).Select(grup => grup.Count()).SequenceEqual(new[] { 16, ikinciHavuz, 8 }) &&
                    dort.Kararlar.Count == giris.Kararlar.Count + 48, $"{rota}: üç havuz ve toplam 48 IV kararı bekleniyor.");
                Kosul(dort.Chapter.Id == 5 && dort.Dugum.Id == "ch05_s01" && dort.Rota == rota &&
                    KararOzeti(dort, giris.Kararlar.Count) == KararOzeti(giris, giris.Kararlar.Count),
                    $"{rota}: oyun önceki kararları koruyarak V.01 kapısına ulaşmalı.");
                GD.Print($"Bölüm IV {rota}: {toplamSahne} çekim, {kartlar.Count} senaryo kartı, {havuzlar.Count} havuz yuvası, önceki {giris.Kararlar.Count} karar aynı.");
                return await TekrarYukle(dort);
            }

            async Task BolumDortCekiminiDogrula(HikayeOturumu oturum, string sahneId, string etiket)
            {
                var sinematik = Sinematik();
                Kosul(sinematik.SahneId == sahneId && sinematik.HareketliPortreler.Any(),
                    $"{sahneId}: hareketli portreler oyuna bağlı olmalı.");
                var kadraj = sinematik.FilmAlani();
                var metinler = new List<string>();
                await PlanKareleri(sinematik, etiket, dortKareleri[sahneId], replikKontrolu: () =>
                {
                    var yazi = sinematik.GetNode<Label>("Replik").Text;
                    metinler.Add(yazi);
                    AltyaziyiDogrula(sinematik);
                    Kosul(kadraj == sinematik.FilmAlani() &&
                        sinematik.AltyaziAlani.Position.Y >= kadraj.Position.Y + kadraj.Size.Y * .69f,
                        $"{sahneId} altyazısı ana eylem alanına girdi: {yazi}.");
                    Kosul(!new[] { "Kısa sinematik", "Kamera", "EREN:", "ARAS:", "AHU:", "SELİM:", "SELCEN:" }
                        .Any(yazi.Contains), $"{sahneId} sahne yönergesini altyazı olarak göstermemeli.");
                });
                string metin = string.Join(" ", metinler);
                var sonraki = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                switch (sahneId)
                {
                    case "ch04_s02d":
                        Kosul(metin.Contains("Kazınmamış") == oturum.OlayGerceklesti("iade_basladi") &&
                            metin.Contains("Yine beklememiz") != oturum.OlayGerceklesti("iade_basladi"),
                            "Eren'in iade ve bekleme sözleri aynı sahnede karışmamalı.");
                        break;
                    case "ch04_s02k":
                        Kosul(metin.Contains("Yaralı listesinde") == oturum.OlayGerceklesti("sinir_catisma") &&
                            metin.Contains("aynı defterdeydi"), "Geri çekilmede çatışma sonucu okunmamalı.");
                        break;
                    case "ch04_s02b":
                        Kosul(metin.Contains("Tekerlek") == oturum.OlayGerceklesti("gecit_hazir") &&
                            metin.Contains("Yükü bir kere daha") != oturum.OlayGerceklesti("gecit_hazir"),
                            "Kervanın geçişi ve geri çevrilmesi farklı sözlerle görünmeli.");
                        break;
                    case "ch04_s05":
                        Kosul(metin.Contains("Geçmişten fazlasını") == oturum.OlayGerceklesti("selcen_yakinligi_biliyor") &&
                            metin.Contains("Evlenmek ilk başta değildi"), "Selcen ve Ahu sahnesi uygun bilgiyle açılmalı.");
                        break;
                    case "ch04_s06":
                        Kosul(metin.Contains("Togan’ı destekleyen") &&
                            metin.Contains("Bugün öğrendim", StringComparison.OrdinalIgnoreCase) == oturum.OlayGerceklesti("selcen_erken") &&
                            metin.Contains("evimi yıkamazsın") == oturum.OlayGerceklesti("selcen_gec") &&
                            sonraki.Gunluk.Any(bilgi => bilgi.Id == "darbe_mektup") &&
                            sonraki.ArasBiliyor("darbe_mektup") == oturum.OlayGerceklesti("selcen_erken"),
                            "Mektubun içeriği ve Selcen’in açıklama zamanı kayda uymalı.");
                        break;
                    case "ch04_s07_04":
                        Kosul(metin.Contains("Kutalmış'a yıllar önce bilgi") == oturum.OlayGerceklesti("selim_erken") &&
                            metin.Contains("Geç gelen uyarılara") == oturum.OlayGerceklesti("selim_ima") &&
                            metin.Contains("Onu babam vermedi") == oturum.OlayGerceklesti("ahu_erken") &&
                            sonraki.ArasBiliyor("selim_itiraf") == oturum.OlayGerceklesti("selim_erken") &&
                            sonraki.ArasBiliyor("ahu_itiraf") == oturum.OlayGerceklesti("ahu_erken"),
                            "İtiraf ve ima yalnız açık oldukları dallarda okunmalı.");
                        break;
                }
            }

            HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, bolumAlti);
            await TekrarYukle(bolumAlti);
            // Profil oturumdan ayrıdır. Açılan tek siyasi son, tekrar kayıt çağrısında çoğalmaz.
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            HikayeKayitDeposu.KesifKaydet(ekran.ProfilYolu, "iki_sancak");
            Kosul(HikayeKayitDeposu.KesifleriOku(ekran.ProfilYolu).SequenceEqual(new[] { "iki_sancak" }) &&
                HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket).KaydiAl() == bolumAlti.KaydiAl(),
                "Keşif kaydı oturumu değiştirmemeli.");

            var alti = bolumAlti;
            var altiKartlari = new List<string>();
            var altiHavuzlari = new List<string>();
            var altiCekimleri = new HashSet<string>();
            for (int i = 0; alti.Asama != HikayeAsama.Bitti && i < 150; i++)
            {
                HikayeOturumu beklenen;
                if (alti.Asama == HikayeAsama.Kart)
                {
                    if (alti.Dugum.KartId is { } id)
                    {
                        altiKartlari.Add(id);
                        if (id is "C112" or "C125") await TekrarYukle(alti);
                        if (id is "C123" or "C124") await DevirCekiminiDogrula(alti);
                        ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").Tamamla();
                        await GoruntuKaydet($"VI-{id}");
                    }
                    else
                    {
                        Kosul(alti.SiyasiSon == null, "Siyasi sonuçtan sonra normal kart açılmamalı.");
                        altiHavuzlari.Add(alti.Dugum.Id);
                    }
                    KartCiziminiDogrula(alti);
                    var taraf = i % 2 == 0 ? KartTarafi.Sol : KartTarafi.Sag;
                    var yon = taraf == KartTarafi.Sol ? HikayeYon.Sol : HikayeYon.Sag;
                    beklenen = alti.KayitAdayi(o => o.KararVer(o.Kimlik, yon));
                    await KartSec(taraf);
                }
                else
                {
                    beklenen = alti.KayitAdayi(o => o.DevamEt(o.Kimlik));
                    if (alti.Asama == HikayeAsama.Sonuc)
                    {
                        KartCiziminiDogrula(alti);
                        if (alti.AktifOzelKartId == "C112")
                        {
                            await TekrarYukle(alti);
                            Kosul(ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin == alti.SonKarar.Sonuc,
                                "C112’nin kararı ve sonuç metni yüklemede aynı kalmalı.");
                        }
                        await SonucuGec();
                    }
                    else
                    {
                        if (alti.Asama == HikayeAsama.SiyasiSon || alti.Sahne.Id == "karakter_albumu")
                            await TekrarYukle(alti);
                        await AltiCekiminiDogrula(alti, $"VI-oynanis-{alti.Sahne.Id}");
                    }
                }
                alti = HikayeKayitDeposu.Oku(ekran.SenaryoKayitYolu, paket);
                Kosul(beklenen?.KaydiAl() == alti.KaydiAl(), $"{alti.Dugum.Id}: VI akışı kayıtla aynı sonucu vermeli.");
            }
            Kosul(alti.Asama == HikayeAsama.Bitti && alti.SiyasiSon != null &&
                KararOzeti(alti, bolumAlti.Kararlar.Count) == KararOzeti(bolumAlti, bolumAlti.Kararlar.Count),
                "Bölüm VI, Bölüm I–V kararlarını aynen taşıyarak hikâyeyi bitirmeli.");
            Kosul(Enumerable.Range(112, 11).Select(n => $"C{n:000}").SequenceEqual(altiKartlari.Take(11)) &&
                altiKartlari.Contains("C125") && altiHavuzlari.Distinct().Count() == 2,
                $"VI. bölümde kartlar ve havuzlar kaynak sırayla açılmalı. Kartlar: {string.Join(", ", altiKartlari)} / havuzlar: {string.Join(", ", altiHavuzlari)}.");
            await TekrarYukle(alti);
            Kosul(GorunenMetinler().Contains("Hikâyenin Sonu") &&
                HikayeKayitDeposu.KesifleriOku(ekran.ProfilYolu).ToHashSet().SetEquals(new[] { "iki_sancak", alti.SiyasiSon }),
                "Bitmiş slot finali ve yalnız keşfedilmiş siyasi sonları göstermeli.");
            Tikla("Son Hükümdarlık Kaydı");
            await Bekle();
            Kosul(GorunenMetinler().Contains("Son hükümdarlık kaydı") &&
                GorunenMetinler().Any(m => m.StartsWith($"{alti.Kararlar.Count} karar", StringComparison.Ordinal)) &&
                alti.KarakterEpiloglari.All(k => GorunenMetinler().Any(m => m.EndsWith(k.Metin, StringComparison.Ordinal))),
                "Son hükümdarlık kaydında tüm karakter akıbetleri ve karar özeti görülmeli.");
            await GoruntuKaydet("VI-son-hukumdarlik-kaydi");

            var siyasiDallar = new[] { "altin_cag_ideal", "altin_cag_mutevazi", "demir_taht", "iki_sancak", "kirik_tac", "son_han", "sessiz_veda" };
            Kosul(siyasiDallar.All(dal => _bolumAltiDalKayitlari.Keys.Any(k => k.StartsWith("ch06_s07", StringComparison.Ordinal) && k.EndsWith($"~{dal}", StringComparison.Ordinal))) &&
                Enumerable.Range(1, 6).All(g => _bolumAltiDalKayitlari.ContainsKey($"ch06_s09g{g}")) &&
                _bolumAltiDalKayitlari.ContainsKey("C123") && _bolumAltiDalKayitlari.ContainsKey("C124"),
                "Yedi siyasi sonuç, altı kişisel epilog ve iki devir kartı için gerçek kayıt bulunmalı.");
            foreach (var (anahtar, kayit) in _bolumAltiDalKayitlari)
            {
                var oturum = HikayeOturumu.Kayittan(paket, kayit);
                HikayeKayitDeposu.Yaz(ekran.SenaryoKayitYolu, oturum);
                await TekrarYukle(oturum);
                if (anahtar is "C123" or "C124") await DevirCekiminiDogrula(oturum);
                else await AltiCekiminiDogrula(oturum, $"VI-{anahtar.Replace('~', '-')}");
            }
            var beklenenCekimler = paket.Dugumler.Values.Where(d => d.Chapter == 6 && d.SahneId != null)
                .Select(d => d.SahneId).ToHashSet();
            beklenenCekimler.UnionWith(new[] { "ch06_s06_devir_zorunlu", "ch06_s06_devir_gonullu", "ch06_s10", "karakter_albumu" });
            for (char son = 'a'; son <= 'f'; son++) beklenenCekimler.Add($"ch06_s07{son}");
            for (int g = 1; g <= 6; g++) beklenenCekimler.Add($"ch06_s09g{g}");
            Kosul(altiCekimleri.SetEquals(beklenenCekimler) && altiCekimleri.Count == 30,
                $"VI. bölümün tüm çekimleri oynatılmalı. Eksik: {string.Join(", ", beklenenCekimler.Except(altiCekimleri))}, fazla: {string.Join(", ", altiCekimleri.Except(beklenenCekimler))}.");
            GD.Print($"Bölüm VI normal arayüz: {altiCekimleri.Count} çekim, {altiKartlari.Count} özel kart, {altiHavuzlari.Count} havuz yuvası, {bolumAlti.Kararlar.Count} önceki karar korundu. Dal kayıtları: {_bolumAltiDalKayitlari.Count}; 7/7 siyasi sonuç, 6/6 kişisel epilog.");

            async Task DevirCekiminiDogrula(HikayeOturumu oturum)
            {
                bool zorunlu = oturum.AktifOzelKartId == "C123";
                var sahne = Sinematik();
                altiCekimleri.Add(sahne.SahneId);
                Kosul(sahne.SahneId == (zorunlu ? "ch06_s06_devir_zorunlu" : "ch06_s06_devir_gonullu"),
                    "Gönüllü ve zorunlu devir görüşmeleri ayrı olmalı.");
                string kayit = File.ReadAllText(ekran.SenaryoKayitYolu);
                await PlanKareleri(sahne, $"VI-devir-{oturum.AktifOzelKartId}", [4, 6.4f, 8.3f, 11]);
                Kosul(File.ReadAllText(ekran.SenaryoKayitYolu) == kayit &&
                    ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin == oturum.Kart.Metin,
                    "Devir çekimi alttaki karar kartını ve kayıt dosyasını değiştirmemeli.");
            }

            async Task AltiCekiminiDogrula(HikayeOturumu oturum, string ad)
            {
                var sahne = Sinematik();
                string id = oturum.Sahne.Id;
                altiCekimleri.Add(id);
                Kosul(sahne.SahneId == id && !ekran.GetNode<Control>("%Cerceve").IsVisibleInTree(),
                    $"{id}: sahne normal hikâye girişinden sinematik olarak açılmalı.");
                float[] anlar = id switch
                {
                    "ch06_s01" => [6, 18, 26.3f, 29.7f, 43],
                    "ch06_s02" => [5.7f, 17.7f, 22, 27],
                    "ch06_s03" => [4.5f, 13, 18],
                    "ch06_s03_03" => [5, 9.8f, 14],
                    "ch06_s04" => [2.4f, 4.4f, 6.3f, 17],
                    "ch06_s05" => [7, 10.7f, 13.4f, 15.4f, 19.9f, 23.5f, 29.2f, 35, 39.3f, 46],
                    "ch06_s06" => [4.4f, 7, 12.6f],
                    "ch06_s06_04" => [6.8f, 14, 32.8f, 34.2f, 36.2f, 44],
                    "ch06_s06_son_meclis" => [6.8f, 12, 14, 18],
                    "ch06_s07a" => [12, 16.7f, 20, 32],
                    "ch06_s07b" => [5, 14, 21, 36, 51],
                    "ch06_s07c" => [6, 19, 35, 40],
                    "ch06_s07d" => [9, 22, 38],
                    "ch06_s07f" => [9, 16.5f, 18.9f, 20.1f, 22, 38, 47],
                    "ch06_s07e" => [9, 23, 26, 38],
                    "ch06_s08" => [3, 6, 9, 12],
                    "ch06_s09" or "ch06_s09_evlilik" or "ch06_s09_03" or "ch06_s09_ahu" => [4, 6.6f, 9.3f, 12],
                    "ch06_s09g1" => [4.5f, 6.6f, 7.9f, 10.5f, 25],
                    "ch06_s09g2" => [7, 18, 21.6f, 30],
                    "ch06_s09g3" => [8, 16, 21, 23],
                    "ch06_s09g4" => [3.2f, 9, 22],
                    "ch06_s09g5" => [7, 12, 14.6f, 18, 24],
                    "ch06_s09g6" => [7, 15.4f, 18.8f, 21.5f],
                    "ch06_s10" => [10, 24, 34, 41, 47, 58],
                    _ => [6]
                };
                var kadraj = sahne.FilmAlani();
                var konusanlar = new HashSet<string>();
                await PlanKareleri(sahne, ad, anlar, replikKontrolu: () =>
                {
                    AltyaziyiDogrula(sahne);
                    string soz = sahne.GetNode<Label>("Replik").Text;
                    konusanlar.Add(sahne.GetNode<Label>("Konusan").Text);
                    Kosul(kadraj == sahne.FilmAlani() && sahne.AltyaziAlani.Position.Y >= kadraj.Position.Y + kadraj.Size.Y * .69f &&
                        !soz.Contains("ARAS:") && !soz.Contains("ELİF:") && !soz.Contains("TOGAN:"),
                        $"{id}: çekim kadrajı ve konuşmacı ayrımı korunmalı.");
                });
                if (id == "karakter_albumu")
                    Kosul(konusanlar.Count == 8, "Jenerikte seçili sekiz karakterin akıbeti gösterilmeli.");
                if (id == "ch06_s01" && oturum.Yasam["elif"] == "olu")
                    Kosul(konusanlar.Contains(paket.Karakterler["idris"].Baslik) && !konusanlar.Contains(paket.Karakterler["elif"].Baslik),
                        "Elif’in ölümünden sonra arşivde İdris konuşmalı.");
            }
        }
        finally
        {
            if (GodotObject.IsInstanceValid(anaMenu)) anaMenu.QueueFree();
            ekran?.QueueFree();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            Directory.Delete(klasor, recursive: true);
        }
    }
}
