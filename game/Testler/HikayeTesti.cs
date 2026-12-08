using Godot;
using Krallik;
using Krallik.Hikaye;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

public partial class HikayeTesti : Node
{
    private int _kontrol;

    public override async void _Ready()
    {
        try
        {
            if (OS.GetCmdlineUserArgs().Contains("--bes-alti-cekim"))
            {
                TamSenaryo();
                await TamSenaryoArayuzu(sonIkiCekim: true);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GD.Print($"BÖLÜM V–VI ÇEKİMLERİ BAŞARILI ({_kontrol} kontrol)");
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--uc-dort-cekim"))
            {
                TamSenaryo();
                await TamSenaryoArayuzu(dorduncudeBitir: true);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GD.Print($"BÖLÜM III–IV ÇEKİMLERİ BAŞARILI ({_kontrol} kontrol)");
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--ilk-iki-cekim"))
            {
                await TamSenaryoArayuzu(ilkIkiBolum: true);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GD.Print($"BÖLÜM I–II ÇEKİMLERİ BAŞARILI ({_kontrol} kontrol)");
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--kart-arayuzu"))
            {
                await Arayuz();
                await IlkBuyrukArayuzu();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GD.Print($"HİKÂYE KART ARAYÜZÜ TESTLERİ BAŞARILI ({_kontrol} kontrol)");
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--kareler"))
            {
                await SahneKareleri();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--ortam-dokumu"))
            {
                OrtamDokumu();
                GetTree().Quit();
                return;
            }
            var demo = HikayePaketi.GodotYukle(yayin: true);
            if (OS.GetCmdlineUserArgs().Contains("--senaryo"))
            {
                TamSenaryo();
                GetTree().Quit();
                return;
            }
            var tam = Paket(fixture: true);
            Sozlesme(demo);
            Kararlar(demo);
            MuhurVeKayit(demo);
            OzelKartVeAktorBilgisi();
            IlkBuyruk();
            TamSenaryo();
            Demo(demo);
            AnlatiSurekliligi(demo);
            KapilarVeFinaller(tam);
            Altibolum(tam);
            IliskiUclari(tam);
            Grafik();
            YazarDali();
            OrtamSesi();
            Muzik();
            await Arayuz();
            await IlkBuyrukArayuzu();
            await TamSenaryoArayuzu();
            GD.Print($"HİKÂYE TESTLERİ BAŞARILI ({_kontrol} kontrol)");
            GetTree().Quit();
        }
        catch (Exception hata)
        {
            GD.PushError(hata.ToString());
            GetTree().Quit(1);
        }
    }

    private static string Oku(string yol) => Godot.FileAccess.GetFileAsString(yol);

    private void IlkBuyruk()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.IlkBuyrukDizini, yayin: true);
        var konusanlar = new[] { "umay", "timur", "kemal", "elif", "selim" };
        var kartIds = new[] { "C002", "C003", "C004", "C005", "C006" };
        var devletA = new (string, int)[][] {
            [("halk", 10), ("yonetim", -5)], [("ordu", 10), ("para", -10)], [("para", 5), ("yonetim", -5)],
            [("yonetim", 5), ("para", -5)], [("yonetim", 10), ("halk", -5)]
        };
        var devletB = new (string, int)[][] {
            [("ordu", 5), ("para", -5)], [("para", 5), ("ordu", -5)], [("yonetim", 5), ("para", -5)],
            [("para", 5), ("halk", -5)], [("halk", 5), ("yonetim", -5)]
        };
        int[] iliskiA = [0, 10, 5, 10, 5], iliskiB = [0, -10, -5, -5, -5];
        Kosul(paket.Dugumler["ch01_s04"].SourceRef == "I.04" &&
            paket.Sahneler["ilk_buyruk_divan"].Satirlar.Length == 9 &&
            paket.OzelKartlar.Keys.ToHashSet().SetEquals(kartIds), "I.04 sahne ve kaynak kart envanteri hatalı.");

        for (int secimler = 0; secimler < 32; secimler++)
        {
            var oyun = new HikayeOturumu(paket, 19);
            Kosul(oyun.Asama == HikayeAsama.Sahne && oyun.Kart == null &&
                !oyun.KararVer(oyun.Kimlik, HikayeYon.Sol), "Divan diyaloğu karta geçmeden bitmeli.");
            oyun.DevamEt(oyun.Kimlik);
            var beklenenDevlet = oyun.Devlet.ToDictionary();
            for (int i = 0; i < kartIds.Length; i++)
            {
                bool b = (secimler & (1 << i)) != 0;
                var yon = b ? HikayeYon.Sag : HikayeYon.Sol;
                var kart = oyun.Kart;
                var ozel = paket.OzelKartlar[kartIds[i]];
                var secenek = ozel.Options[(int)yon];
                Kosul(oyun.Dugum.KartId == kartIds[i] && kart is { Ters: false } && kart.KonusanId == konusanlar[i] &&
                    kart.Sol == ozel.Options[0].Label && kart.Sag == ozel.Options[1].Label, "Sıralı I.04 kartı veya sabit A/B gösterimi hatalı.");
                Kosul(oyun.KararVer(kart.Kimlik, yon) && !oyun.KararVer(kart.Kimlik, yon), "I.04 kararı tek kez alınmalı.");
                var fark = b ? devletB[i] : devletA[i];
                foreach (var (key, delta) in fark) beklenenDevlet[key] += delta;
                int iliski = b ? iliskiB[i] : iliskiA[i];
                var sonuc = oyun.SonKarar;
                Kosul(sonuc.KartId == kartIds[i] && sonuc.SourceOption == (b ? "B" : "A") &&
                    sonuc.Sonuc == secenek.Result && sonuc.DevletFarki.Count == fark.Length &&
                    fark.All(e => sonuc.DevletFarki.GetValueOrDefault(e.Item1) == e.Item2) &&
                    sonuc.IliskiFarki.Count == (iliski == 0 ? 0 : 1) &&
                    oyun.Iliskiler[konusanlar[i]] == 50 + iliski && oyun.Devlet.All(e => beklenenDevlet[e.Key] == e.Value),
                    $"{kartIds[i]} anlatı sonucu veya etkisi hatalı.");
                oyun.DevamEt(oyun.Kimlik);
            }
            bool degisim = (secimler & 16) != 0;
            string hedef = degisim ? "ch01_s04_kapanis_degisim" : "ch01_s04_kapanis_duzen";
            Kosul(oyun.Kapilar is [{ DugumId: "ch01_s04_kapi" }] && oyun.Kapilar[0].Hedef == hedef &&
                oyun.Kapilar[0].Iliskiler["selim"] == (degisim ? 45 : 55) &&
                oyun.Sahne.Id == "ilk_buyruk_kapanis", "Selim'in ilişki anlığı doğru kapanış checkpoint'ini seçmedi.");
            string kayit = oyun.KaydiAl();
            oyun = HikayeOturumu.Kayittan(paket, kayit);
            Kosul(oyun.KaydiAl() == kayit && oyun.Dugum.Id == hedef && oyun.DevamEt(oyun.Kimlik) &&
                oyun.Asama == HikayeAsama.Bitti && oyun.SiyasiSon == null && oyun.FinalBasliklari.Count == 0,
                "Kesit kaydı, kapanış veya terminal durum hatalı.");
        }
    }
    private static HikayePaketi Paket(bool fixture = false, Func<string, string, string> degistir = null,
        Func<string, bool> varlik = null, bool yayin = true, bool? muhruDogrula = null)
    {
        var roller = Tema.Oku(Oku("res://Veri/tema.json")).Karakterler.Select(k => k.Anahtar).ToHashSet();
        return HikayePaketi.Yukle(ad =>
        {
            string test = "res://Testler/Veri/Hikaye/" + ad;
            string metin = Oku(fixture && Godot.FileAccess.FileExists(test) ? test : HikayePaketi.Dizin + ad);
            return degistir?.Invoke(ad, metin) ?? metin;
        }, roller, varlik ?? (yol => ResourceLoader.Exists(yol)), yayin, muhruDogrula: muhruDogrula ?? degistir == null);
    }

    private static string Degistir(string ad, string metin, string hedef, Action<JsonNode> yama)
    {
        if (ad != hedef) return metin;
        var json = JsonNode.Parse(metin);
        yama(json);
        return json.ToJsonString();
    }

    private void Kosul(bool sonuc, string mesaj)
    {
        if (!sonuc) throw new InvalidOperationException(mesaj);
        _kontrol++;
    }

    private void Hata(Action islem, string aranan)
    {
        try { islem(); }
        catch (FormatException e)
        {
            Kosul(e.Message.Contains(aranan, StringComparison.OrdinalIgnoreCase), $"Beklenen: {aranan}. Alınan: {e.Message}");
            return;
        }
        throw new InvalidOperationException($"Doğrulama hatası bekleniyordu: {aranan}");
    }

    private void Sozlesme(HikayePaketi paket)
    {
        string ornek = Oku("res://Testler/Veri/kart_sozlesmesi_v2.json");
        var roller = paket.Roller.Keys.ToHashSet();
        var kartlar = YedekDeste.MetindenYukle(ornek, roller, surumlu: true);
        Kosul(kartlar.Select(k => k.Istedigi).SequenceEqual(new[] { "Sol", "Sağ", "Belirsiz", null }),
            "Ortak AI/Game fixture etiketleri okunmalı.");
        Kosul(kartlar[0].Sol.Etki["halk"] == 10 && kartlar[0].Kaynak == "altin_set" &&
            kartlar[0].Lisans == "sadece_ders" && kartlar[0].OlayGrubu == "test_otlak", "Kart meta verisi kayboldu.");
        int eskiAdet = YedekDeste.MetindenYukle(Oku("res://Veri/yedek_deste.json"), roller).Length;
        Kosul(eskiAdet == 600, $"600 eski kart bekleniyor: {eskiAdet}");
        Hata(() => YedekDeste.MetindenYukle(ornek.Replace("\"Sol\"", "\"sol\""), roller), "tercih etiketi");
        Kosul(YedekDeste.MetindenYukle(ornek.Replace("schema_version\": 2", "schema_version\": 1"), roller).Length == kartlar.Length,
            "Sürümlü eski kart paketi okunmalı.");
        Hata(() => YedekDeste.MetindenYukle(ornek.Replace("schema_version\": 2", "schema_version\": 3"), roller), "sürümü");
        Kosul(paket.Roller.Count == 23 && paket.Karakterler.Count == 31 && paket.Roller["saray_hatun"].Id == "selcen" &&
            paket.Karakterler.Values.Count(k => k.Isim == "Selcen") == 1 &&
            paket.Karakterler["aras"].Baslik == "Aras Han" && paket.Karakterler["orhan"].BaslangicDurumu == "olu" &&
            paket.Karakterler["kutalmis"].Baslik == "Kutalmış Han" && paket.Devletler["karasu"].HukumdarId == "batur" &&
            paket.Karakterler["eren"].BaslangicDurumu == "tanisilmadi",
            "Kimlik kataloğu hatalı.");
        var ters = kartlar[0].TaraflariTersCevir();
        Kosul(ters.Istedigi == "Sağ" && ters.Id == kartlar[0].Id &&
            ters.Sag.Etki.SequenceEqual(kartlar[0].Sol.Etki) && ters.Sag.Sonuc == kartlar[0].Sol.Sonuc,
            "Seçenek ters çevrilirken bağlam değişti.");
        Kosul(paket.Kartlar.GroupBy(k => k.Konusan).Count() == 23 &&
            paket.Kartlar.Where(k => k.BelirliTercih).GroupBy(k => k.Konusan).Count() == 10,
            "Deste 23 rolü ve 10 belirli tercih havuzunu kapsamalı.");
        foreach (var gr in paket.Kartlar.GroupBy(k => k.Konusan))
            Kosul(gr.Count(k => k.Istedigi == "Sol") == gr.Count(k => k.Istedigi == "Sağ"), "Tercih yönleri dengeli olmalı.");
    }

    private static void Ilerle(HikayeOturumu oturum)
    {
        for (int i = 0; i < 10 && oturum.Asama != HikayeAsama.Kart; i++) oturum.DevamEt(oturum.Kimlik);
    }

    private void Kararlar(HikayePaketi paket)
    {
        for (ulong seed = 0; seed < 8; seed++)
        {
            var oturum = new HikayeOturumu(paket, seed);
            Ilerle(oturum);
            var kart = oturum.Kart;
            var kaynak = paket.Kartlar.Single(k => k.OlayKimligi == oturum.KaydiKartId());
            var yon = kaynak.Istedigi == "Sol" ^ kart.Ters ? HikayeYon.Sol : HikayeYon.Sag;
            if (seed % 2 == 1) yon = yon == HikayeYon.Sol ? HikayeYon.Sag : HikayeYon.Sol;
            Kosul(oturum.KararVer(kart.Kimlik, yon), "Karar kabul edilmeli.");
            Kosul(oturum.Iliskiler[kart.KonusanId] == (seed % 2 == 0 ? 52 : 48), "Standart ilişki farkı hatalı.");
            var kaynakYon = kart.Ters ? (yon == HikayeYon.Sol ? HikayeYon.Sag : HikayeYon.Sol) : yon;
            Kosul(oturum.SonKarar.KaynakYon == kaynakYon && oturum.SonKarar.GosterilenYon == yon &&
                oturum.SonKarar.SourceOption == (kaynakYon == HikayeYon.Sol ? "A" : "B"),
                "Ters gösterim kaynak yönü yanlış.");
            Kosul(!oturum.KararVer(kart.Kimlik, yon) && oturum.Kararlar.Count == 1, "Aynı karar iki defa uygulandı.");
            var yuklenen = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
            Kosul(yuklenen.Asama == HikayeAsama.Sonuc && yuklenen.KaydiAl() == oturum.KaydiAl(), "Sonuç checkpoint’i korunmadı.");
            oturum.DevamEt(oturum.Kimlik);
            yuklenen.DevamEt(yuklenen.Kimlik);
            Kosul(oturum.Kart == yuklenen.Kart, "Kayıt sonrası sonraki kart değişti.");
        }

        var belirsiz = Paket(degistir: (ad, metin) =>
        {
            if (ad == "kartlar.json") return Degistir(ad, metin, ad, j =>
            {
                foreach (var k in j["kartlar"].AsArray()) k["istedigi"] = k["konusan"].GetValue<string>() == "vezir" ? "Belirsiz" : null;
            });
            if (ad == "dugumler/01.json") return Degistir(ad, metin, ad, j => j[2]["kotalar"] = new JsonObject());
            return metin;
        });
        var etkisiz = new HikayeOturumu(belirsiz, 11);
        Ilerle(etkisiz);
        for (int i = 0; i < 3; i++)
        {
            string konusan = etkisiz.Kart.KonusanId;
            etkisiz.KararVer(etkisiz.Kimlik, HikayeYon.Sol);
            Kosul(etkisiz.Iliskiler[konusan] == 50 && etkisiz.SonKarar.IliskiFarki.Count == 0, "Belirsiz/etiketsiz kart ilişkiyi oynattı.");
            etkisiz.DevamEt(etkisiz.Kimlik);
        }

        var ozel = Paket(degistir: (ad, metin) =>
        {
            if (ad == "karakterler.json")
                return Degistir(ad, metin, ad, j =>
                {
                    j.AsArray().Single(k => k["id"].GetValue<string>() == "togan")["baslangic_iliskisi"] = 99;
                    j.AsArray().Single(k => k["id"].GetValue<string>() == "ahu")["baslangic_iliskisi"] = 1;
                });
            return Degistir(ad, metin, "dugumler/01.json", j =>
            {
                j[4]["istedigi"] = "Sol";
                j[4]["sol"]["iliski_etkisi"]["ahu"] = -5;
            });
        });
        var sinir = OzelKartaGit(ozel);
        var secenek = sinir.Dugum.Sol.IliskiEtkisi;
        secenek["olmayan"] = 1;
        string once = sinir.KaydiAl();
        Hata(() => sinir.KararVer(sinir.Kimlik, HikayeYon.Sol), "geçersiz");
        Kosul(once == sinir.KaydiAl(), "Hatalı etki durumu değiştirdi.");
        secenek.Remove("olmayan");
        sinir.KararVer(sinir.Kimlik, HikayeYon.Sol);
        Kosul(sinir.Iliskiler["togan"] == 100 && sinir.SonKarar.IliskiFarki["togan"] == 1 &&
            sinir.SonKarar.IstenenIliskiEtkisi["togan"] > 1 && sinir.SonKarar.IstenenIliskiEtkisi["ahu"] == -5 &&
            sinir.Iliskiler["ahu"] == 0 && sinir.SonKarar.IliskiFarki["ahu"] == -1 && sinir.SonKarar.DevletFarki.Count == 0,
            "Sınırdaki gerçekleşen farklar hatalı.");
        var cift = OzelKartaGit(ozel);
        ozel.Dugumler["demo_togan_1"].Sol.IliskiEtkisi["togan"] = -5;
        cift.KararVer(cift.Kimlik, HikayeYon.Sol);
        Kosul(cift.SonKarar.IliskiFarki["togan"] == -5, "Özel ve standart etki aynı kişiye eklenmemeli.");
    }

    private static HikayeOturumu OzelKartaGit(HikayePaketi paket)
    {
        var oturum = new HikayeOturumu(paket, 4);
        while (oturum.Dugum.Id != "demo_togan_1")
        {
            if (oturum.Asama == HikayeAsama.Kart) oturum.KararVer(oturum.Kimlik, HikayeYon.Sol);
            else oturum.DevamEt(oturum.Kimlik);
        }
        return oturum;
    }

    private void MuhurVeKayit(HikayePaketi paket)
    {
        static string PaketiDegistir(string ad, string metin) => ad == "denge.json" ? metin + "\n" : metin;
        Hata(() => Paket(degistir: PaketiDegistir, muhruDogrula: true), "içerik özeti");
        var degisen = Paket(degistir: PaketiDegistir);
        var oturum = OzelKartaGit(paket);
        string once = oturum.KaydiAl();
        string token = oturum.Kimlik;
        Hata(() => HikayeOturumu.Kayittan(degisen, once), "içeriği farklı");
        Kosul(!OzelKartaGit(paket).KararVer(token, HikayeYon.Sol) && !oturum.Iliskiler.ContainsKey("orhan") &&
            !oturum.Iliskiler.ContainsKey("aras"), "Başka oturumun token'ı veya ilişkisiz kişi kabul edildi.");
        string klasor = Path.Combine(Path.GetTempPath(), $"buyruk-m0-{Guid.NewGuid():N}");
        Directory.CreateDirectory(klasor);
        string yol = Path.Combine(klasor, "hikaye.json");
        try
        {
            HikayeKayitDeposu.Yaz(yol, oturum);
            Directory.CreateDirectory(yol + ".bak");
            bool hataAlindi = false;
            try { HikayeKayitDeposu.Isle(yol, oturum, a => a.KararVer(token, HikayeYon.Sol)); }
            catch (Exception hata) when (hata is IOException or UnauthorizedAccessException) { hataAlindi = true; }
            Kosul(hataAlindi && oturum.KaydiAl() == once && File.ReadAllText(yol) == once,
                "Kayıt başarısızken puan veya aktif checkpoint değişti.");
            Directory.Delete(yol + ".bak");
            var sonuc = HikayeKayitDeposu.Isle(yol, oturum, a => a.KararVer(token, HikayeYon.Sol));
            Kosul(sonuc.Asama == HikayeAsama.Sonuc && oturum.Asama == HikayeAsama.Kart &&
                sonuc.Kararlar.Count == oturum.Kararlar.Count + 1 && sonuc.SonKarar.InstanceToken == token &&
                sonuc.SonKarar.EventSeq > 0 && sonuc.SonKarar.SourceOption == "A" &&
                sonuc.SonKarar.IstenenIliskiEtkisi["togan"] == sonuc.SonKarar.IliskiFarki["togan"],
                "Karar bir kez ve kaynak seçeneğiyle kayda geçmeli.");
            Kosul(ReferenceEquals(sonuc, HikayeKayitDeposu.Isle(yol, sonuc, a => a.KararVer(token, HikayeYon.Sol))),
                "Çift karar sonucu değiştirdi.");
            hataAlindi = false;
            try { HikayeKayitDeposu.Isle(yol, oturum, a => a.KararVer(token, HikayeYon.Sag)); }
            catch (IOException) { hataAlindi = true; }
            Kosul(hataAlindi && HikayeKayitDeposu.Oku(yol, paket).KaydiAl() == sonuc.KaydiAl(),
                "Eski oturum durumu yeni sonucu ezdi.");

            File.WriteAllText(yol, sonuc.KaydiAl().Replace(paket.Manifest.ContentVersion, "baska-icerik"));
            Hata(() => HikayeKayitDeposu.Oku(yol, paket), "içeriği farklı");
            var bozuk = JsonNode.Parse(sonuc.KaydiAl()).AsObject();
            bozuk.Remove("content_hash");
            File.WriteAllText(yol, bozuk.ToJsonString());
            var kurtarilan = HikayeKayitDeposu.Oku(yol, paket);
            Kosul(kurtarilan.KaydiAl() == once, "Geçerli yedekten kart girişine dönülemedi.");
            var tekrar = HikayeKayitDeposu.Isle(yol, kurtarilan, a => a.KararVer(token, HikayeYon.Sol));
            Kosul(tekrar.KaydiAl() == sonuc.KaydiAl() && File.ReadAllText(yol) == sonuc.KaydiAl(),
                "Yedekten aynı kararı sürdürmek aynı kayıt ve sonucu üretmeli.");
        }
        finally { Directory.Delete(klasor, recursive: true); }
    }

    private void OzelKartVeAktorBilgisi()
    {
        const string kartDosyasi = "ozel_kartlar.json";
        string VeriyiDegistir(string ad, string metin) => ad switch
        {
            kartDosyasi => """
                [{"id":"C002","source_ref":"I.04","speaker":"umay","text":"Yaralıların bir kısmı kışlaya sığmadı.",
                  "kind":"story","options":[
                    {"id":"A","label":"Odaları aç","result":"Sedyeler içeri taşındı.","relation":{},"gauge":{"halk":10,"yonetim":-5}},
                    {"id":"B","label":"Kışlayı genişlet","result":"Umay ek çadır istedi.","relation":{},"gauge":{"ordu":5,"para":-5}}]}]
                """,
            "manifest.json" => Degistir(ad, metin, ad, j => j["ozel_kartlar"] = kartDosyasi),
            "gunluk.json" => Degistir(ad, metin, ad, j => j[0]["aktorler"] =
                new JsonArray(JsonValue.Create("player"), JsonValue.Create("selcen"))),
            "dugumler/01.json" => Degistir(ad, metin, ad, j =>
            {
                var dugum = j.AsArray().Single(d => d["id"].GetValue<string>() == "demo_togan_1").AsObject();
                foreach (string alan in new[] { "konusan_id", "metin", "sol", "sag", "istedigi" }) dugum.Remove(alan);
                dugum["kart_id"] = "C002";
                dugum["gerekli_gecmis"] = JsonNode.Parse("""{"kisi_bilgileri":{"selcen":["togan_soylenti"]}}""");
            }),
            _ => metin
        };
        var paket = Paket(degistir: VeriyiDegistir);
        var oyun = OzelKartaGit(paket);
        Kosul(oyun.Biliyor("player", "togan_soylenti") && oyun.Biliyor("selcen", "togan_soylenti") &&
            !oyun.ArasBiliyor("togan_soylenti") && !oyun.Biliyor("umay", "togan_soylenti") &&
            oyun.Kart.KonusanId == "umay" && oyun.Kart.Sag == "Kışlayı genişlet", "Kart veya bakış açısı çözümlenemedi.");
        oyun.KararVer(oyun.Kimlik, HikayeYon.Sag);
        Kosul(oyun.SonKarar.KartId == "C002" && oyun.SonKarar.SourceOption == "B" &&
            oyun.SonKarar.IstenenDevletEtkisi["ordu"] == 5 && oyun.SonKarar.IliskiFarki.Count == 0 &&
            HikayeOturumu.Kayittan(paket, oyun.KaydiAl()).Biliyor("selcen", "togan_soylenti"),
            "A/B veya kişi bilgisi kayıttan yeniden kurulamadı.");
        Hata(() => Paket(degistir: (ad, metin) => ad == kartDosyasi
            ? VeriyiDegistir(ad, metin).Replace("\"B\"", "\"A\"") : VeriyiDegistir(ad, metin)), "A/B");
    }

    private void Demo(HikayePaketi paket)
    {
        foreach (var (ilk, ikinci, dal) in new[] { (HikayeYon.Sol, HikayeYon.Sol, "demo_sadik"),
            (HikayeYon.Sol, HikayeYon.Sag, "demo_muzakere"), (HikayeYon.Sag, HikayeYon.Sag, "demo_rakip") })
        {
            var oturum = OzelKartaGit(paket);
            Kosul(oturum.Gunluk.Single().Id == "togan_soylenti", "Sonraki bilgi erken göründü.");
            oturum.KararVer(oturum.Kimlik, ilk);
            oturum.DevamEt(oturum.Kimlik);
            oturum.KararVer(oturum.Kimlik, ikinci);
            oturum = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
            oturum.DevamEt(oturum.Kimlik);
            Kosul(oturum.Chapter.Id == 2 && oturum.Dugum.Id == dal && oturum.Kapilar.Single().Hedef == dal,
                "Demo yanlış dala geçti.");
            oturum = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
            oturum.DevamEt(oturum.Kimlik);
            string kimlik = oturum.Kimlik;
            Kosul(oturum.Dugum.Id == "demo_koruma" && oturum.DevamEt(kimlik) && !oturum.DevamEt(kimlik),
                "Kardeşi koruma veya tekil sahne bitişi bozuldu.");
            Kosul(oturum.Gunluk.Single().Id == "togan_taniklik" && oturum.Asama == HikayeAsama.Final, "Bilgi yükseltme veya final eksik.");
            oturum.DevamEt(oturum.Kimlik);
            oturum.DevamEt(oturum.Kimlik);
            var son = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
            Kosul(son.Asama == HikayeAsama.Bitti && son.FinalBasliklari[0] == (dal == "demo_sadik" ? "Dayanışma" : "Ayrı Yollar"),
                "Final/epilog kaydı hatalı.");
            Hata(() => HikayeOturumu.Kayittan(paket, oturum.KaydiAl().Replace("demo-0.2.0", "demo-99")), "içeriği farklı");
            string yol = Path.Combine(Path.GetTempPath(), $"buyruk-{Guid.NewGuid():N}.json");
            try
            {
                HikayeKayitDeposu.Yaz(yol, oturum);
                Kosul(HikayeKayitDeposu.Oku(yol, paket).KaydiAl() == oturum.KaydiAl(), "Atomik dosya turu hatalı.");
            }
            finally
            {
                File.Delete(yol);
                File.Delete(yol + ".lock");
            }
        }
    }

    private void AnlatiSurekliligi(HikayePaketi demo)
    {
        string TestVerisi(string ad, string metin) => ad switch
        {
            "gunluk.json" => Degistir(ad, metin, ad, j => j[0]["yalniz_oyuncu"] = true),
            "dugumler/01.json" => Degistir(ad, metin, ad, j =>
                j[4]["sol"]["olaylar"] = new JsonArray(JsonValue.Create("deneme_sozu"))),
            "dugumler/02.json" => Degistir(ad, metin, ad, j =>
            {
                var ilkDal = j[0]["dallar"][0];
                ilkDal.AsObject().Remove("kosul");
                ilkDal["gerekli_gecmis"] = JsonNode.Parse("""
                    {"olaylar":["deneme_sozu"],"oyuncu_bilgileri":["togan_soylenti"]}
                    """);
                var ikinciDal = j[0]["dallar"][1];
                ikinciDal.AsObject().Remove("kosul");
                ikinciDal["gerekli_gecmis"] = JsonNode.Parse("""{"gerceklesmemis_olaylar":["deneme_sozu"]}""");
                j[1]["arasa_bildirilir"] = new JsonArray(JsonValue.Create("togan_soylenti"));
                j[4]["gerekli_gecmis"] = JsonNode.Parse("""{"oyuncu_bilgileri":["togan_soylenti"]}""");
                j[5]["tip"] = "political_ending";
                j[5]["sonraki"] = "deneme_kisisel";
                j.AsArray().Add(JsonNode.Parse("""
                    {"id":"deneme_kisisel","tip":"story_card","chapter":2,"konusan_id":"togan",
                     "metin":"Örnek kişisel karar.","sonraki":"deneme_epilog",
                     "gerekli_gecmis":{"siyasi_sonlar":["dayanisma","ayri"]},
                     "sol":{"etiket":"Konuş","iliski_etkisi":{"togan":-40},"devlet_etkisi":{},"sonuc":"Konu kapandı."},
                     "sag":{"etiket":"Dinle","iliski_etkisi":{},"devlet_etkisi":{},"sonuc":"Konu ertelendi."}}
                    """));
                j.AsArray().Add(JsonNode.Parse("""{"id":"deneme_epilog","tip":"ending","chapter":2}"""));
            }),
            "finaller.json" => Degistir(ad, metin, ad, j =>
            {
                j["siyasi"][0].AsObject().Remove("kosul");
                j["siyasi"][0]["gerekli_gecmis"] = JsonNode.Parse("""
                    {"olaylar":["deneme_sozu"],"aras_bilgileri":["togan_soylenti"]}
                    """);
                j["epilog"][0].AsObject().Remove("kosul");
                j["epilog"][0]["siyasi_sonlar"] = new JsonArray(JsonValue.Create("ayri"));
            }),
            _ => metin
        };
        var paket = Paket(degistir: TestVerisi);
        var oturum = OzelKartaGit(paket);
        Kosul(oturum.Gunluk.Single().Id == "togan_soylenti" && !oturum.ArasBiliyor("togan_soylenti"),
            "Oyuncunun gördüğü özel bilgi Aras’a sızdı.");
        var kimlik = oturum.Kimlik;
        Kosul(oturum.KararVer(kimlik, HikayeYon.Sol) && !oturum.KararVer(kimlik, HikayeYon.Sol) &&
            oturum.OlayGerceklesti("deneme_sozu"), "Karar olayı güvenli ve tek sefer kaydedilmeli.");
        var kayit = oturum.KaydiAl();
        oturum = HikayeOturumu.Kayittan(paket, kayit);
        Kosul(oturum.OlayGerceklesti("deneme_sozu") && !oturum.ArasBiliyor("togan_soylenti"),
            "Özel bilgi ve olay yeniden yüklenince değişti.");
        Hata(() => HikayeOturumu.Kayittan(paket, kayit.Replace("deneme_sozu", "uydurma_olay")), "checkpoint");
        oturum.DevamEt(oturum.Kimlik);
        oturum.KararVer(oturum.Kimlik, HikayeYon.Sag);
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.Dugum.Id == "demo_sadik" && !oturum.ArasBiliyor("togan_soylenti"),
            "Geçmiş seçimi puan değişince unutuldu veya bilgi erken aktarıldı.");
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.ArasBiliyor("togan_soylenti"), "Açıklamanın ardından Aras’ın bilgisi güncellenmedi.");
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.Asama == HikayeAsama.SiyasiSon && oturum.SiyasiSon == "dayanisma",
            "Siyasi sonuç kaydedilmiş olay ve bilgiye göre önceden kesinleşmeli.");
        oturum = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.Dugum.Id == "deneme_kisisel" && oturum.Asama == HikayeAsama.Kart,
            "Siyasi sonun ardından kişisel karar açılmalı.");
        oturum.KararVer(oturum.Kimlik, HikayeYon.Sol);
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.SiyasiSon == "dayanisma" && oturum.Iliskiler["togan"] < 45 &&
            oturum.FinalBasliklari.SequenceEqual(new[] { "Dayanışma", "Ertesi Gün" }),
            "Kişisel karar siyasi sonucu yeniden seçmemeli ve uyumsuz epilog açmamalı.");
        oturum = HikayeOturumu.Kayittan(paket, oturum.KaydiAl());
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.Asama == HikayeAsama.Bitti, "Eski iki sahne akışından farklı olarak yalnız epilog kaldı.");

        var digerOynanis = OzelKartaGit(paket);
        digerOynanis.KararVer(digerOynanis.Kimlik, HikayeYon.Sag);
        digerOynanis.DevamEt(digerOynanis.Kimlik);
        digerOynanis.KararVer(digerOynanis.Kimlik, HikayeYon.Sol);
        digerOynanis.DevamEt(digerOynanis.Kimlik);
        Kosul(digerOynanis.Dugum.Id == "demo_muzakere" && !digerOynanis.OlayGerceklesti("deneme_sozu"),
            "Alınmayan seçenek geçmiş olayı olarak kaydedilmemeli.");
        digerOynanis.DevamEt(digerOynanis.Kimlik);
        Kosul(!digerOynanis.ArasBiliyor("togan_soylenti"), "Açıklama sahnesi oynanmadıysa Aras bilgiyi edinmemeli.");

        var standart = OzelKartaGit(demo);
        var checkpoint = JsonNode.Parse(standart.KaydiAl())["checkpoint"].AsObject();
        Kosul(standart.ArasBiliyor("togan_soylenti") && !checkpoint.ContainsKey("yalniz_oyuncu_bilgileri") &&
            !checkpoint.ContainsKey("olaylar") && !checkpoint.ContainsKey("siyasi_son"),
            "Mevcut demo kayıt sözleşmesi geriye uyumlu kalmalı.");

        Hata(() => Paket(degistir: (ad, metin) => TestVerisi(ad, metin).Replace(
            "deneme_sozu", ad == "dugumler/02.json" ? "hatali_olay" : "deneme_sozu")), "bilinmeyen");
        Hata(() => Paket(degistir: (ad, metin) => Degistir(ad, TestVerisi(ad, metin), "finaller.json",
            j => j["epilog"][0]["siyasi_sonlar"] = new JsonArray(JsonValue.Create("hatali_son")))), "sonuç kısıtı");
        Hata(() => Paket(degistir: (ad, metin) => Degistir(ad, TestVerisi(ad, metin), "dugumler/02.json", j =>
            j[6] = JsonNode.Parse("""
                {"id":"deneme_kisisel","tip":"card_block","chapter":2,"havuz":"tum_roller","kart_sayisi":1,
                 "sonraki":"deneme_epilog"}
                """))), "genel kart bloğu");
    }

    private void KapilarVeFinaller(HikayePaketi paket)
    {
        var p = paket.Karakterler.Keys.Where(k => k != "aras").ToDictionary(k => k, _ => 50);
        var yasam = p.Keys.ToDictionary(k => k, _ => "canli");
        foreach (var (ad, kisi) in new[] { ("c4_demir_gate", "kutalmis"), ("c5_togan_gate", "togan"),
            ("c5_ahu_gate", "ahu"), ("c5_selcen_gate", "selcen"), ("c6_demir_gate", "kutalmis") })
        {
            var kapı = paket.Dugumler[ad];
            int alt = ad == "c6_demir_gate" ? 40 : 45;
            int ust = ad == "c6_demir_gate" ? 70 : 65;
            foreach (var (puan, dal) in new[] { (alt - 1, "dusuk"), (alt, "orta"), (ust - 1, "orta"), (ust, "yuksek") })
            {
                p[kisi] = puan;
                Kosul(HikayeKosulu.Hedef(kapı, p) == $"{ad}_{dal}", $"{ad}/{puan}: eşik doğru değil.");
            }
        }
        void Puanla(params (string, int)[] degerler)
        {
            foreach (string id in p.Keys.ToArray()) p[id] = 50;
            foreach (var (id, deger) in degerler) p[id] = deger;
        }
        var rota = paket.Dugumler["c3_rota"];
        Puanla();
        Kosul(HikayeKosulu.Hedef(rota, p) == "c3_divan", "Eşitlik Divan lehine kırılmalı.");
        Puanla(("selim", 71), ("kemal", 49), ("suna", 60), ("savci", 60));
        Kosul(HikayeKosulu.Hedef(rota, p) == "c3_baris", "Minimum eşitlik kırıcı çalışmalı.");
        Puanla(("selim", 60), ("kemal", 61), ("suna", 60), ("savci", 60));
        Kosul(HikayeKosulu.Hedef(rota, p) == "c3_divan", "Ortalama yarım puan yuvarlanmamalı.");
        foreach (var (id, durum) in new (string, (string, int)[])[]
        {
            ("son_han", [("togan",40),("selim",40),("kemal",40),("alper",40),("sungur",40),("suna",40),("savci",40)]),
            ("kirik_tac", [("togan",44)]),
            ("sessiz_veda", [("togan",65)]),
            ("altin_cag", [("togan",65),("selim",70),("kemal",70),("kutalmis",65)]),
            ("iki_sancak", [("suna",65),("savci",65),("kutalmis",55)]),
            ("demir_taht", [("alper",65),("sungur",65),("kutalmis",39)])
        })
        {
            foreach (string epilog in new[] { "selcen", "ahu", "yalnizlik" })
            {
                Puanla(durum);
                p["selcen"] = epilog is "selcen" or "yalnizlik" ? 70 : 50;
                p["ahu"] = epilog is "ahu" or "yalnizlik" ? 70 : 50;
                var finaller = HikayeOturumu.FinalSec(paket.Finaller, "c3_divan", p, yasam);
                Kosul(finaller[0].Id == id && finaller[1].Id == epilog, $"Beklenen final {id}/{epilog}, alınan {finaller[0].Id}/{finaller[1].Id}.");
            }
        }
        Puanla(("selcen", 70), ("ahu", 50));
        yasam["selcen"] = "ayrilmis";
        Kosul(HikayeOturumu.FinalSec(paket.Finaller, "c3_baris", p, yasam)[1].Id == "yalnizlik",
            "Ayrılmış kişiyle epilog oynatılamaz.");
    }

    private void Altibolum(HikayePaketi paket)
    {
        var oturum = new HikayeOturumu(paket, 72);
        var chapterlar = new HashSet<int>();
        var dugumler = new HashSet<string>();
        string onceki = null;
        int sinir = 0;
        while (oturum.Asama != HikayeAsama.Bitti && sinir++ < 300)
        {
            chapterlar.Add(oturum.Chapter.Id);
            dugumler.Add(oturum.Dugum.Id);
            if (oturum.Asama == HikayeAsama.Kart)
            {
                if (oturum.Dugum.Tip == "card_block")
                {
                    Kosul(onceki != oturum.Kart.Rol, "Aynı rol art arda geldi.");
                    onceki = oturum.Kart.Rol;
                }
                oturum.KararVer(oturum.Kimlik, HikayeYon.Sol);
            }
            else oturum.DevamEt(oturum.Kimlik);
        }
        Kosul(chapterlar.Count == 6 && oturum.Asama == HikayeAsama.Bitti &&
            dugumler.IsSupersetOf(new[] { "c2_ifsa", "c5_ahu_ifsa", "c5_darbe", "c6_koruma" }),
            "Altı bölüm veya sabit olay devamlılığı eksik.");
        var normal = oturum.Kararlar.Where(k => k.DugumId == "c3_kartlar").ToArray();
        Kosul(normal.Length == 54 && normal.Select(k => k.KartId).Distinct().Count() == 54, "Kart bloğu eksik veya tekrar var.");
        var kartlar = paket.Kartlar.ToDictionary(k => k.OlayKimligi);
        foreach (var (rol, adet) in paket.Dugumler["c3_kartlar"].Kotalar)
            Kosul(normal.Count(k => kartlar[k.KartId].Konusan == rol && kartlar[k.KartId].BelirliTercih) >= adet,
                $"{rol}: belirli tercih kotası karşılanmadı.");
        Kosul(oturum.Kararlar.Any(k => k.Krizler.Length > 0), "Devlet krizi oluşmalı ve hikâyeyi kesmemeli.");
        var yasam = paket.Karakterler.ToDictionary(k => k.Key, k => k.Value.BaslangicDurumu);
        yasam["selim"] = "olu";
        yasam["sungur"] = "ayrilmis";
        var blok = paket.Dugumler["c3_kartlar"] with { KartSayisi = 5, Kotalar = new() };
        var kartlarCanli = HikayePlanlayici.Planla(paket, blok, 4, new HashSet<string>(), null, yasam);
        Kosul(kartlarCanli.All(k => k.Konusan is not ("vezir" or "kale_kumandani")), "Erişilemeyen kişi seçildi.");
        Hata(() => HikayePlanlayici.Planla(paket, paket.Dugumler["c3_kartlar"], 4, new HashSet<string>(), null, yasam),
            "sağlanamadı");
    }

    private void IliskiUclari(HikayePaketi paket)
    {
        var kaynakKartlar = paket.Kartlar.ToDictionary(k => k.OlayKimligi);
        foreach (bool destek in new[] { true, false })
        {
            var oturum = new HikayeOturumu(paket, 72);
            for (int adim = 0; adim < 300 && oturum.Asama != HikayeAsama.Bitti; adim++)
            {
                if (oturum.Asama == HikayeAsama.Kart)
                {
                    bool destekSola = true;
                    if (oturum.Dugum.Tip == "card_block")
                    {
                        var kaynak = kaynakKartlar[oturum.KaydiKartId()];
                        destekSola = (kaynak.Istedigi == "Sol") != oturum.Kart.Ters;
                    }
                    oturum.KararVer(oturum.Kimlik, destek == destekSola ? HikayeYon.Sol : HikayeYon.Sag);
                }
                else oturum.DevamEt(oturum.Kimlik);
            }
            Kosul(oturum.Asama == HikayeAsama.Bitti, "İlişki ucu oynanışı tamamlanmadı.");
            foreach (var (dugum, kisi, olumlu, olumsuz) in new[]
            {
                ("c4_demir_gate", "kutalmis", 65, 35),
                ("c5_selcen_gate", "selcen", 65, 35),
                ("c5_togan_gate", "togan", 65, 35),
                ("c5_ahu_gate", "ahu", 65, 35),
                ("c6_demir_gate", "kutalmis", 70, 30)
            })
            {
                var karar = oturum.Kapilar.Single(k => k.DugumId == dugum);
                int puan = karar.Iliskiler[kisi];
                string hedef = dugum + (destek ? "_yuksek" : "_dusuk");
                Kosul(karar.Hedef == hedef && (destek ? puan >= olumlu : puan <= olumsuz),
                    $"{dugum}: {puan} puanla {hedef} dalına gerçek seçimlerle ulaşılamadı.");
            }
            var yakinlik = oturum.Kapilar.Single(k => k.DugumId == "c6_yakinlik");
            Kosul(yakinlik.Hedef == (destek ? "c6_ek_selcen" : "c6_final"),
                "İki güçlü ve birbirine yakın bağ ek özel kart fırsatı açmalı.");
        }
    }

    private void Grafik()
    {
        Hata(() => Paket(varlik: _ => false), "Varlık bulunamadı");
        Kosul(Paket(varlik: _ => false, yayin: false).Uyarilar.Any(u => u.Contains("Varlık bulunamadı")),
            "Geliştirme modu yer tutucu uyarısı eksik.");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "karakterler.json", j => j.AsArray().RemoveAt(0))), "roller");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/01.json", j => j[0]["sonraki"] = "olmayan")), "geçersiz hedef");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/01.json", j => j[1]["id"] = "demo_acilis")), "yinelenen");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/01.json", j => j[1]["sonraki"] = "demo_acilis")), "döngü");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/01.json", j => j[0]["sonraki"] = "demo_kartlar")), "Ulaşılamayan");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/02.json", j => j[0].AsObject().Remove("fallback"))), "fallback");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/02.json", j => j[0]["dallar"][0]["kosul"]["relationship"] = "olmayan")),
            "Bilinmeyen ilişki");
        Hata(() => Paket(degistir: (a, m) => Degistir(a, m, "dugumler/01.json", j => j[2]["kotalar"]["vezir"] = 3)), "kota");
        var celisen = Paket(degistir: (a, m) => Degistir(a, m, "dugumler/02.json", j =>
        {
            j[0]["dallar"][0]["kosul"] = JsonNode.Parse("""
                {"all":[{"relationship":"togan","gte":65},{"relationship":"togan","lte":85}]}
                """);
            j[0]["dallar"][1]["kosul"] = JsonNode.Parse("""
                {"all":[{"relationship":"togan","gte":70},{"relationship":"togan","lt":90}]}
                """);
        }));
        Kosul(celisen.Uyarilar.Any(u => u.Contains("çakışıyor")), "Çakışan koşul raporlanmadı.");

        using var cokKisili = System.Text.Json.JsonDocument.Parse("""
            {"all":[{"relationship":"togan","eq":68},{"relationship":"selcen","eq":72},
                    {"not":{"relationship":"ahu","lte":85}}]}
            """);
        using var ortak = System.Text.Json.JsonDocument.Parse("""
            {"all":[{"relationship_average":["togan","selcen"],"eq":70},
                    {"subtract":[{"relationship":"ahu"},{"relationship_min":["togan","selcen"]}],"gte":20}]}
            """);
        using var ayrik = System.Text.Json.JsonDocument.Parse("""
            {"any":[{"relationship_average":["togan","selcen"],"lt":70},{"relationship":"ahu","eq":85}]}
            """);
        var degerler = new Dictionary<string, int> { ["togan"] = 50, ["selcen"] = 50, ["ahu"] = 50 };
        var denge = new HikayeDenge(0, 100, 50, 2, -2, 0);
        Kosul(HikayeKosulu.KesisimiBul(cokKisili.RootElement, ortak.RootElement, degerler, denge) ==
            HikayeKosulu.Kesisim.Ortak, "Farklı puan gerektiren çok kişili koşulların çakışması atlandı.");
        Kosul(HikayeKosulu.KesisimiBul(cokKisili.RootElement, ayrik.RootElement, degerler, denge) ==
            HikayeKosulu.Kesisim.Ayrik, "Ayrık koşullar çakışıyor gibi raporlanmamalı.");
    }

    private void YazarDali()
    {
        string PaketDuzenle(string ad, string metin) => ad switch
        {
            "karakterler.json" => Degistir(ad, metin, ad, j => j.AsArray().Add(JsonNode.Parse("""
                {"id":"yazar_tanigi","isim":"Deneme Tanığı","unvan":"","cinsiyet":"Kadın",
                 "portre":"portre_placeholder","baslangic_durumu":"canli","biyografi_kayitlari":[]}
                """))),
            "sahneler.json" => Degistir(ad, metin, ad, j => j.AsArray().Add(JsonNode.Parse("""
                {"id":"yazar_sahnesi","satirlar":[{"konusan_id":"yazar_tanigi","metin":"Yazarın yeni diyaloğu."}]}
                """))),
            "dugumler/02.json" => Degistir(ad, metin, ad, j =>
            {
                j[2]["sonraki"] = "yazar_dugumu";
                j.AsArray().Add(JsonNode.Parse("""
                    {"id":"yazar_dugumu","tip":"dialogue","chapter":2,"sahne_id":"yazar_sahnesi","sonraki":"demo_koruma"}
                    """));
            }),
            _ => metin
        };
        var yeni = Paket(degistir: PaketDuzenle, yayin: false);
        var oturum = OzelKartaGit(yeni);
        oturum.KararVer(oturum.Kimlik, HikayeYon.Sol);
        oturum.DevamEt(oturum.Kimlik);
        oturum.KararVer(oturum.Kimlik, HikayeYon.Sag);
        oturum.DevamEt(oturum.Kimlik);
        oturum.DevamEt(oturum.Kimlik);
        Kosul(oturum.Dugum.Id == "yazar_dugumu" && oturum.Sahne.Satirlar.Single().KonusanId == "yazar_tanigi",
            "Yazarın veri üzerinden eklediği kişi/sahne/dal oynatılamadı.");
    }

    private async System.Threading.Tasks.Task Arayuz()
    {
        string yol = Path.Combine(Path.GetTempPath(), $"buyruk-ui-{Guid.NewGuid():N}.json");
        var ekran = GD.Load<PackedScene>("res://Sahneler/Hikaye.tscn").Instantiate<HikayeEkrani>();
        ekran.KayitYolu = yol;
        Button Dugme(string metin) => ekran.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(b => b.IsVisibleInTree() && b.Text == metin);
        void Tikla(string metin) => Dugme(metin).EmitSignal(BaseButton.SignalName.Pressed);
        string Dugum() => JsonNode.Parse(File.ReadAllText(yol))["checkpoint"]["node_id"].GetValue<string>();
        void EkranaTikla(Vector2 nokta)
        {
            foreach (bool basili in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Pressed = basili, Position = nokta
                }, inLocalCoords: true);
        }
        async System.Threading.Tasks.Task Kare()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async System.Threading.Tasks.Task Goruntu(string ad)
        {
            await Kare();
            if (DisplayServer.GetName() == "headless") return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string klasor = ProjectSettings.GlobalizePath("res://.godot/testler/hikaye");
            Directory.CreateDirectory(klasor);
            var ekranBoyutu = GetViewport().GetVisibleRect().Size;
            string hedef = Path.Combine(klasor, $"{GetWindow().Size.X}x{GetWindow().Size.Y}-{ad}.png");
            Kosul(GetViewport().GetTexture().GetImage().SavePng(hedef) == Error.Ok, "Ekran görüntüsü yazılamadı.");
            var kart = ekran.GetNode<Control>("%DiyalogKutusu");
            if (kart.IsVisibleInTree())
            {
                var sinir = kart.GetGlobalRect();
                Kosul(sinir.Position.X >= -1 && sinir.End.Y <= ekranBoyutu.Y + 1 &&
                    sinir.End.X <= ekranBoyutu.X + 1, $"Kart ekranı aşıyor: {sinir} / {ekranBoyutu}");
            }
        }
        try
        {
            AddChild(ekran);
            await Kare();
            Kosul(Dugme("Yeni Hikâye") != null && Dugme("Ana Menü") != null, "Hikâye giriş ekranı eksik.");
            Tikla("Yeni Hikâye");
            await Kare();
            var kutu = ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
            kutu.Aninda = true;
            kutu.Tamamla();
            var animasyon = ekran.GetNode<AnimationPlayer>("%Sinematik/HikayeAcilis/AnimationPlayer");
            Kosul(animasyon.IsPlaying() && Dugum() == "demo_acilis", "S1 animasyonu başlamadı.");
            var cubuk = ekran.GetNode<HBoxContainer>("%UstCubuk");
            var duraklat = ekran.GetNode<Button>("%Duraklat");
            var harita = ekran.GetNode<Button>("%Harita");
            var gunluk = ekran.GetNode<Button>("%Gunluk");
            var degerler = new[] { "yonetim", "halk", "para", "ordu" }
                .Select(id => ekran.GetNode<Label>($"%Deger_{id}")).ToArray();
            var cubukAlani = cubuk.GetGlobalRect();
            Kosul(ekran.GetNodeOrNull<Control>("%Chapter") == null && cubukAlani.Size.Y <= 46 &&
                degerler.All(d => int.TryParse(d.Text, out _) && d.GetParent().GetNode<TextureRect>("Simge").Texture != null &&
                    Mathf.IsEqualApprox(d.GetGlobalRect().GetCenter().Y, cubukAlani.GetCenter().Y)) &&
                degerler[^1].GetGlobalRect().End.X <= harita.GetGlobalRect().Position.X &&
                new[] { harita, gunluk, duraklat }.All(d => d.GetParent() == cubuk && d.Icon != null &&
                    d.Size.X >= 44 && d.Size.Y >= 44 && cubukAlani.Encloses(d.GetGlobalRect())) &&
                cubukAlani.End.X <= GetViewport().GetVisibleRect().End.X &&
                gunluk.Text == "Günlük" && harita.Text == "" && duraklat.Text == "",
                $"Göstergeler ve araçlar aynı sıraya sığmalı. Üst çubuk: {cubukAlani}.");
            duraklat.EmitSignal(BaseButton.SignalName.Pressed);
            Kosul(ekran.FindChildren("*", "Label", true, false).OfType<Label>().Any(l =>
                l.IsVisibleInTree() && l.Text.StartsWith("Bölüm ", StringComparison.Ordinal)),
                "Bölüm bilgisi duraklatma menüsünde görülmeli.");
            var etiketler = ekran.FindChildren("*", "Label", true, false).OfType<Label>()
                .Where(l => l.IsVisibleInTree()).Select(l => l.Text).ToHashSet();
            Kosul(OyunAyarlari.SesTurleri.All(tur => ekran.FindChild($"{tur}Ses", true, false) is HSlider kaydirici &&
                    kaydirici.IsVisibleInTree() && (int)kaydirici.Value == OyunAyarlari.Duzey(tur) &&
                    kaydirici.GetNode<AudioStreamPlayer>("Ornek").Bus == OyunAyarlari.Kanal(tur) &&
                    etiketler.Contains(AyarlarEkrani.SesMetni(tur, OyunAyarlari.Duzey(tur)))),
                "Duraklatma menüsünde dört ses türünün kayıtlı düzeyli, kendi kanallı kaydırıcısı olmalı.");
            Kosul(animasyon.SpeedScale == 0 && !kutu.Etkin, "Duraklatma S1 veya kart girişini durdurmadı.");
            Tikla("Oyuna Dön");
            Kosul(animasyon.SpeedScale == 1, "S1 devam etmedi.");
            await Goruntu("acilis");
            duraklat.EmitSignal(BaseButton.SignalName.Pressed);
            Tikla("Sahneyi Atla");
            Kosul(Dugum() == "demo_diyalog", "S1 atlaması checkpoint ilerletmedi.");
            await Kare();
            string s2Kayit = File.ReadAllText(yol);
            EkranaTikla(harita.GetGlobalRect().GetCenter());
            await Kare();
            KrallikHaritasi Harita() => ekran.FindChild("KrallikHaritasi", true, false) as KrallikHaritasi;
            var gezinti = Harita();
            Kosul(gezinti?.Isaretler.Count == 6 &&
                gezinti.GetNode<TextureRect>("Cizim").Texture.ResourcePath == KarakterGorselleri.HaritaYolu,
                "Üst sıradaki harita düğmesi altı hedefi olan krallık haritasını açmalı.");
            await Goruntu("gezilebilir-harita");
            EkranaTikla(gezinti.Isaretler["carsi"].GetGlobalRect().GetCenter());
            await Kare();
            var ziyaret = ekran.FindChild("ZiyaretGorunumu", true, false) as SahneGorunumu;
            Kosul(ziyaret?.Zemin.ResourcePath == KarakterGorselleri.MekanCizimi("carsi") &&
                ekran.FindChildren("*", "Label", true, false).OfType<Label>().Any(l =>
                    l.IsVisibleInTree() && l.Text.Contains("esnaf", StringComparison.OrdinalIgnoreCase)),
                "İşarete dokununca çarşı ve hazine durumuna göre konuşma açılmalı.");
            await Goruntu("carsiya-ziyaret");
            Tikla("Haritaya Dön");
            await Kare();
            Kosul(Harita().Secili?.Anahtar == "carsi", "Harita son ziyaret edilen mekânı hatırlamalı.");
            EkranaTikla(Harita().Isaretler["taht_salonu"].GetGlobalRect().GetCenter());
            await Kare();
            Kosul(Harita() == null && File.ReadAllText(yol) == s2Kayit,
                "Taht salonu ziyaretin ardından aynı hikâye kaydına dönmeli.");
            Tikla("Günlük");
            Kosul(File.ReadAllText(yol) == s2Kayit && !kutu.Etkin, "S2 günlüğü açılınca hikâye ilerledi.");
            await Goruntu("gunluk");
            Tikla("Oyuna Dön");
            kutu.Tamamla();
            var sahneGorunumu = ekran.GetNode<SahneGorunumu>("%Gorunum");
            Vector2 sahneNoktasi = sahneGorunumu.GlobalPosition + sahneGorunumu.GorunurAlan.GetCenter();
            EkranaTikla(sahneNoktasi);
            await Kare();
            Kosul(Dugum() == "demo_kartlar", "S2’de sahneye dokununca normal karta geçilmeli.");
            kutu.Tamamla();
            await Goruntu("kart");
            kutu.KlavyeyleYonel(KartTarafi.Sol);
            kutu.KlavyeyleOnayla();
            await Kare();
            Kosul(JsonNode.Parse(File.ReadAllText(yol))["checkpoint"]["kararlar"].AsArray().Count == 1,
                "Arayüzde karar kaydı eksik veya çift kaydedildi.");
            await Goruntu("sonuc");
            string kayit = File.ReadAllText(yol);
            var gorunum = ekran.GetNode<SahneGorunumu>("%Gorunum");
            var beklenenZemin = gorunum.Zemin.ResourcePath;
            var beklenenPortre = gorunum.Ziyaretci.ResourcePath;
            var yeniden = GD.Load<PackedScene>("res://Sahneler/Hikaye.tscn").Instantiate<HikayeEkrani>();
            yeniden.KayitYolu = yol;
            AddChild(yeniden);
            await Kare();
            var yukle = yeniden.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(b => b.IsVisibleInTree() && b.Text == "Hikâyeye Devam Et");
            yukle.EmitSignal(BaseButton.SignalName.Pressed);
            await Kare();
            var yuklenenGorunum = yeniden.GetNode<SahneGorunumu>("%Gorunum");
            Kosul(beklenenZemin == yuklenenGorunum.Zemin.ResourcePath &&
                beklenenPortre == yuklenenGorunum.Ziyaretci.ResourcePath && kayit == File.ReadAllText(yol),
                "Yüklenen sonuç ekranı kartın mekânını ve portresini korumalı.");
            yeniden.QueueFree();
            await Kare();

            kutu.Aninda = false;
            kutu.Kaydirilabilir = true;
            kutu.Goster("Vezir Selim", string.Join(" ", Enumerable.Repeat(
                "Yeni çırakları sınamak için bir şenlik düzenleyelim. Ustalar mallarını getirecek.", 7)));
            await Kare();
            var yardim = ekran.GetNode<Label>("%SayfaYardimi");
            Kosul(kutu.SayfaSayisi > 1 && !yardim.IsVisibleInTree() && !kutu.Etkin &&
                ekran.GetNodeOrNull<Label>("%DevamIsareti") == null,
                "Yazı akarken sayfalama yönergesi gizli kalmalı.");
            var metin = ekran.GetNode<Label>("%DiyalogMetni");
            string ilkSayfa = metin.Text;
            metin.Text = $"{ilkSayfa} {kutu.Sayfalar[1].Split(' ')[0]}";
            Kosul(metin.GetLineCount() > kutu.SatirSiniri, "Sonraki sayfaya yalnızca metin alanına sığmayan söz geçmeli.");
            metin.Text = ilkSayfa;
            Vector2 kutuBoyu = kutu.Size;
            var kadraj = gorunum.CizimAlani;
            EkranaTikla(metin.GetGlobalRect().GetCenter());
            Kosul(kutu.Sayfa == 0 && !kutu.Yaziyor && yardim.Text.EndsWith("Devamı için karta dokun"),
                "İlk dokunuş geçerli sayfayı tamamlayıp sayfa değiştirme yönergesini göstermeli.");
            await Goruntu("sayfali-kart");
            EkranaTikla(yardim.GetGlobalRect().GetCenter());
            await Kare();
            Kosul(kutu.Sayfa == 1 && kutu.Size == kutuBoyu && gorunum.CizimAlani == kadraj && !kutu.Etkin,
                "Yönergeye dokununca sonraki sayfa açılmalı, kutu ve kadraj değişmemeli.");
            kutu.Tamamla();
            Kosul(!yardim.Visible && kutu.Etkin, "Son sayfa tamamlanınca yönerge kapanıp kaydırma açılmalı.");
            foreach (var deger in degerler) deger.Text = "100";
            await Kare();
            Kosul(duraklat.GetGlobalRect().End.X <= GetViewport().GetVisibleRect().End.X &&
                cubuk.GetGlobalRect().End.X <= GetViewport().GetVisibleRect().End.X,
                $"Dört gösterge üç basamaklıyken üst sıra taşmamalı. Çubuk: {cubuk.GetGlobalRect()}.");
        }
        finally
        {
            ekran.QueueFree();
            File.Delete(yol);
            File.Delete(yol + ".bak");
            File.Delete(yol + ".lock");
        }
    }

    private async System.Threading.Tasks.Task IlkBuyrukArayuzu()
    {
        string klasor = Path.Combine(Path.GetTempPath(), $"buyruk-i04-{Guid.NewGuid():N}");
        Directory.CreateDirectory(klasor);
        string demoYolu = Path.Combine(klasor, "demo.json");
        string kesitYolu = Path.Combine(klasor, "ilk-buyruk.json");
        var sahne = GD.Load<PackedScene>("res://Sahneler/Hikaye.tscn");
        var paket = HikayePaketi.GodotYukle(HikayePaketi.IlkBuyrukDizini);
        HikayeEkrani ekran = null;

        HikayeEkrani EkranAc()
        {
            var yeni = sahne.Instantiate<HikayeEkrani>();
            yeni.KayitYolu = demoYolu;
            yeni.KesitKayitYolu = kesitYolu;
            AddChild(yeni);
            return yeni;
        }
        Button Dugme(string metin) => ekran.FindChildren("*", "Button", true, false).OfType<Button>()
            .Single(b => b.IsVisibleInTree() && b.Text == metin);
        void Tikla(string metin) => Dugme(metin).EmitSignal(BaseButton.SignalName.Pressed);
        DiyalogKutusu Kutu() => ekran.GetNode<DiyalogKutusu>("%DiyalogKutusu");
        string Diyalog() => Kutu().TamMetin;
        HikayeOturumu Kayit() => HikayeKayitDeposu.Oku(kesitYolu, paket);
        async System.Threading.Tasks.Task Kare()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async System.Threading.Tasks.Task DiyaloguGec()
        {
            Kutu().Tamamla();
            if (Dugme("Devam Et").Disabled) throw new InvalidOperationException("I.04 satırı ilerlemiyor.");
            Tikla("Devam Et");
            await Kare();
        }
        async System.Threading.Tasks.Task YenidenAc()
        {
            ekran?.QueueFree();
            await Kare();
            ekran = EkranAc();
            await Kare();
            Tikla("İlk buyruk");
            Tikla("Hikâyeye Devam Et");
            await Kare();
            Kutu().Aninda = true;
        }

        try
        {
            ekran = EkranAc();
            await Kare();
            Tikla("İlk buyruk");
            Tikla("Yeni Hikâye");
            await Kare();
            Kutu().Aninda = true;
            Kosul(Kayit().Dugum.Id == "ch01_s04" && Diyalog().StartsWith("Kapılar açılır.") &&
                !Kutu().Kaydirilabilir && !File.Exists(demoYolu), "Menü yanlış sahneye veya kayıt yuvasına geçti.");
            var cerceve = Kutu().GetGlobalRect();
            var gorunen = GetViewport().GetVisibleRect();
            Kosul(cerceve.Position.X >= 0 && cerceve.End.X <= gorunen.Size.X && cerceve.End.Y <= gorunen.Size.Y,
                "I.04 açılış diyaloğu ekrandan taşıyor.");
            int satirSayisi = paket.Sahneler["ilk_buyruk_divan"].Satirlar.Length;
            for (int i = 0; i < satirSayisi; i++) await DiyaloguGec();
            Kosul(Kayit().Dugum.KartId == "C002" && Kutu().Kaydirilabilir, "S2 sonunda Umay'ın kartı açılmadı.");
            await YenidenAc();
            Kosul(Kayit().Dugum.KartId == "C002" && Diyalog().StartsWith("Sınırdan dönen yaralıların"), "Kart girişinde devam bozuldu.");
            for (int i = 0; i < 5; i++)
            {
                Kutu().Tamamla();
                await Kare();
                var gorunum = ekran.GetNode<SahneGorunumu>("%Gorunum");
                Rect2 kararKadraj = gorunum.CizimAlani;
                if (i == 0)
                {
                    var baslangic = Kutu().GetGlobalRect().GetCenter();
                    var bitis = baslangic - new Vector2(155, 0);
                    var goruntuleme = GetViewport();
                    goruntuleme.PushInput(new InputEventScreenTouch { Index = 0, Pressed = true, Position = baslangic }, true);
                    goruntuleme.PushInput(new InputEventScreenDrag { Index = 0, Position = bitis }, true);
                    goruntuleme.PushInput(new InputEventScreenTouch { Index = 0, Pressed = false, Position = bitis }, true);
                    await ToSignal(GetTree().CreateTimer(0.4), SceneTreeTimer.SignalName.Timeout);
                }
                else
                {
                    Kutu().KlavyeyleYonel(i == 4 ? KartTarafi.Sag : KartTarafi.Sol);
                    Kutu().KlavyeyleOnayla();
                }
                await Kare();
                var sonuc = Kayit();
                Kosul(sonuc.Asama == HikayeAsama.Sonuc && sonuc.Kararlar.Count == i + 1 && !Kutu().Kaydirilabilir,
                    "Karar sonucu ekrandan bir kez kayda yazılmalı.");
                Kutu().Tamamla();
                await Kare();
                Kosul(kararKadraj.HasArea() && gorunum.CizimAlani == kararKadraj,
                    "Karar metni, kaydırma ve sonuç eylemleri arasında taht salonu ölçeği veya konumu değişti.");
                if (i == 0)
                {
                    string portre = ekran.GetNode<SahneGorunumu>("%Gorunum").Ziyaretci.ResourcePath;
                    string beklenen = sonuc.KaydiAl();
                    await YenidenAc();
                    Kosul(Kayit().KaydiAl() == beklenen && Diyalog().StartsWith("Umay, sedyelerin") &&
                        portre.EndsWith("/bas_hekim_kadin.svg") &&
                        ekran.GetNode<SahneGorunumu>("%Gorunum").Ziyaretci.ResourcePath == portre,
                        "Karar sonucu, metni veya hazır portresiyle yeniden açılmadı.");
                }
                await DiyaloguGec();
            }
            Kosul(Kayit().Kapilar.Single().Hedef == "ch01_s04_kapanis_degisim" &&
                Diyalog().StartsWith("Togan, kapıya"), "Kapı sonrası kaynak kapanış sahnesi eksik.");
            await YenidenAc();
            Kosul(Kayit().Dugum.Id == "ch01_s04_kapanis_degisim", "Kapı sonrası kayıt başka dala döndü.");
            await DiyaloguGec();
            Kosul(Kayit().Asama == HikayeAsama.Bitti && Dugme("Ana Menü") != null, "Kesit bitişi menüye çıkış sunmalı.");
        }
        finally
        {
            ekran?.QueueFree();
            Directory.Delete(klasor, recursive: true);
        }
    }

}

internal static class HikayeTestiUzantilari
{
    internal static string KaydiKartId(this HikayeOturumu oturum)
    {
        var checkpoint = JsonNode.Parse(oturum.KaydiAl())["checkpoint"];
        return checkpoint["kart_sirasi"][oturum.BlokKonumu].GetValue<string>();
    }
}
