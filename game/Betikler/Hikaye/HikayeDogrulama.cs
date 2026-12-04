using System;
using System.Collections.Generic;
using System.Linq;

namespace Krallik.Hikaye;

public sealed partial class HikayePaketi
{
    private IReadOnlyList<string> Dogrula(IReadOnlySet<string> roller, Func<string, bool> varlikVar, bool yayin)
    {
        var uyarilar = new List<string>();
        Sart(Denge.Min < Denge.Max && Denge.Varsayilan >= Denge.Min && Denge.Varsayilan <= Denge.Max &&
            Denge.Istenen > 0 && Denge.Diger < 0 && Denge.Belirsiz == 0, "İlişki dengesi geçersiz.");
        if (Manifest.KrizPolitikasi == "kuyrukla")
        {
            SiyasiDengeyiDogrula(Denge.Siyasi);
        }
        Sart(roller.SetEquals(Roller.Keys), "Karakter kataloğu mevcut rollerin her birini kapsamalı.");
        Sart(Roller.Count == 23 && (!yayin || Karakterler.Count == 31) &&
            Karakterler.Values.Where(k => k.Rol == null).Select(k => k.Id).ToHashSet()
                .IsSupersetOf(new[] { "aras", "orhan", "narin", "togan", "ahu", "kutalmis", "batur", "eren" }) &&
            !Karakterler.ContainsKey("player") &&
            Karakterler["orhan"].BaslangicDurumu == "olu", "Hikâye kataloğunda 23 rol ve sekiz sabit kişi gerekli.");
        Sart(Manifest.Oyuncu == "aras" && Karakterler.TryGetValue(Manifest.Oyuncu, out var oyuncu) &&
            oyuncu.Rol == null && oyuncu.Isim == "Aras" && oyuncu.Cinsiyet == "Erkek" &&
            oyuncu.BaslangicDurumu == "canli", "Hikâye oyuncusu erkek Aras olmalı.");
        foreach (var (id, yol) in Varliklar)
        {
            Sart(Kart.GecerliKimlik(id) && yol != null && yol.StartsWith("res://", StringComparison.Ordinal) &&
                !yol[6..].Split('/').Any(p => p is "" or "." or ".."), $"Geçersiz varlık yolu: {id}");
            if (!varlikVar(yol))
            {
                Sart(!yayin, $"Varlık bulunamadı: {id} ({yol})");
                uyarilar.Add($"Varlık bulunamadı: {id} ({yol})");
            }
        }

        bool ortakKarakterler = Manifest.OrtakDosyalar?.Contains("karakterler.json") == true;
        foreach (var k in Karakterler.Values)
        {
            Sart(YasamDurumlari.Contains(k.BaslangicDurumu) && !string.IsNullOrWhiteSpace(k.Isim) &&
                k.Cinsiyet is "Erkek" or "Kadın" && k.BiyografiKayitlari != null &&
                (k.BaslangicIliskisi == null || k.BaslangicIliskisi >= Denge.Min && k.BaslangicIliskisi <= Denge.Max) &&
                (IliskiTutulur(k.Id) || k.BaslangicIliskisi == null), $"{k.Id}: karakter tanımı geçersiz.");
            Varlik(k.Portre, k.Id);
            foreach (string bilgi in k.BiyografiKayitlari)
                Sart(Kart.GecerliKimlik(bilgi) &&
                    (Gunluk.TryGetValue(bilgi, out var b) ? b.KarakterId == k.Id : ortakKarakterler),
                    $"{k.Id}: biyografi referansı geçersiz: {bilgi}");
        }
        foreach (var devlet in Devletler.Values)
            Sart(!string.IsNullOrWhiteSpace(devlet.Isim) &&
                (devlet.HukumdarId == null || Karakterler.ContainsKey(devlet.HukumdarId)),
                $"{devlet.Id}: devlet adı veya hükümdar referansı geçersiz.");
        var iliskiler = Karakterler.Keys.Where(IliskiTutulur).ToDictionary(id => id, _ => Denge.Varsayilan);
        foreach (var b in Gunluk.Values)
        {
            Sart(b.KarakterId == null || Karakterler.ContainsKey(b.KarakterId), $"{b.Id}: bilinmeyen kişi.");
            Sart(b.Seviye is "soylenti" or "taniklik" or "dogrulanmis" &&
                b.Sekme is "kimlik" or "gecmis" or "kisilik" or "baglar" &&
                !string.IsNullOrWhiteSpace(b.Baslik) && !string.IsNullOrWhiteSpace(b.Metin) &&
                (b.Aktorler == null || !b.YalnizOyuncu && b.Aktorler.Length > 0 &&
                    b.Aktorler.Distinct().Count() == b.Aktorler.Length &&
                    b.Aktorler.All(id => id != null && (id == "player" || Karakterler.ContainsKey(id)))) &&
                b.Dugum != null && Dugumler.TryGetValue(b.Dugum, out var acan) && acan.BilgiAc.Contains(b.Id),
                $"{b.Id}: bilgi veya açan düğüm geçersiz.");
            if (b.YerineGectigi != null)
                Sart(Gunluk.TryGetValue(b.YerineGectigi, out var eski) && eski.KarakterId == b.KarakterId &&
                    Seviye(eski.Seviye) < Seviye(b.Seviye), $"{b.Id}: değiştirilen bilgi geçersiz.");
        }
        foreach (var s in Sahneler.Values)
        {
            Varlik(s.Varlik, s.Id, bosOlabilir: true);
            Varlik(s.Muzik, s.Id, bosOlabilir: true);
            Sart(s.Satirlar is { Length: > 0 }, $"{s.Id}: en az bir altyazı/diyalog satırı gerekli.");
            foreach (var satir in s.Satirlar)
            {
                Sart(satir != null && !string.IsNullOrWhiteSpace(satir.Metin) &&
                    (satir.KonusanId == null || Karakterler.ContainsKey(satir.KonusanId)), $"{s.Id}: sahne satırı geçersiz.");
                Varlik(satir.Portre, s.Id, bosOlabilir: true);
                Varlik(satir.Mekan, s.Id, bosOlabilir: true);
                Varlik(satir.Muzik, s.Id, bosOlabilir: true);
                Sart(satir.Hareket is null or "sabit" or "giris" || s.Varlik != null && Kart.GecerliKimlik(satir.Hareket),
                    $"{s.Id}: özel animasyon anahtarı için sahne varlığı gerekli.");
            }
        }
        foreach (var h in Havuzlar.Values)
            Sart(h.Roller?.Length > 0 && h.Roller.All(r => r != null && roller.Contains(r)) &&
                h.Konular != null && h.Konular.Concat(h.KacinilanKonular ?? []).Concat(h.OncelikliKonular ?? [])
                    .All(Kart.GecerliKimlik), $"{h.Id}: havuz filtresi geçersiz.");

        Sart(Chapterlar.Count > 0 && Chapterlar.Keys.Order().SequenceEqual(Enumerable.Range(1, Chapterlar.Count)),
            "Chapter numaraları 1'den başlayarak sıralı olmalı.");
        foreach (var c in Chapterlar.Values)
            Sart(c.SureHedefSn > 0 && !string.IsNullOrWhiteSpace(c.Baslik) &&
                (Manifest.KrizPolitikasi != "kuyrukla" || c.AyBaslangic is >= 0 &&
                    c.AyBitis >= c.AyBaslangic && c.AyBitis <= 18) &&
                c.Giris != null && Dugumler.TryGetValue(c.Giris, out var giris) && giris.Chapter == c.Id,
                $"Chapter {c.Id}: başlık, süre veya giriş geçersiz.");
        Sart(Manifest.Baslangic == Chapterlar[1].Giris, "Manifest başlangıcı ilk chapter girişiyle uyuşmuyor.");

        Sart(Finaller.Siyasi != null && Finaller.Epilog != null && Finaller.RotaFallback != null, "Final listeleri eksik.");
        var finaller = Indeks(Finaller.Siyasi.Concat(Finaller.RotaFallback).Concat(Finaller.Epilog), f => f.Id, "final");
        var siyasiSonlar = Finaller.Siyasi.Concat(Finaller.RotaFallback).Select(f => f.Id).ToHashSet();

        var olaylar = new HashSet<string>(StringComparer.Ordinal);
        bool tamAnlati = Manifest.KrizPolitikasi == "kuyrukla";
        if (tamAnlati) olaylar.UnionWith(HikayeOturumu.AnlatiOlaylari);
        foreach (var kart in OzelKartlar.Values)
        {
            Sart(kart.Id.Length == 4 && kart.Id[0] == 'C' && kart.Id[1..].All(char.IsAsciiDigit) &&
                int.TryParse(kart.Id[1..], out int numara) && numara is >= 1 and <= 134 &&
                kart.Kind == (numara >= 127 ? "crisis" : "story") && !string.IsNullOrWhiteSpace(kart.SourceRef) &&
                kart.Speaker != null && Karakterler.ContainsKey(kart.Speaker) && !string.IsNullOrWhiteSpace(kart.Text) &&
                kart.Options is [{ Id: "A" }, { Id: "B" }] && kart.Options[0].Label != kart.Options[1].Label,
                $"{kart.Id}: özel kart kaynağı, türü, konuşanı veya A/B seçenekleri geçersiz.");
            foreach (var secenek in kart.Options)
            {
                SecenegiDogrula(secenek.Etki, kart.Id);
                olaylar.UnionWith(secenek.Events ?? []);
            }
        }
        if (Manifest.KrizPolitikasi == "kuyrukla")
            Sart(Enumerable.Range(127, 8).All(n => OzelKartlar.ContainsKey($"C{n}")), "Kriz kuyruğu sekiz kart gerektirir.");
        if (OncekiDenge is { } onceki)
        {
            bool GecerliOzet(string ozet) => ozet is { Length: 64 } && ozet != Manifest.ContentHash &&
                ozet.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
            var krizKimlikleri = OzelKartlar.Values.Where(k => k.Kind == "crisis").Select(k => k.Id).ToHashSet();
            Sart(tamAnlati && Kart.GecerliKimlik(onceki.ContentVersion) && onceki.ContentVersion != Manifest.ContentVersion &&
                GecerliOzet(onceki.ContentHash) && GecerliOzet(onceki.OncekiGorselHash) &&
                onceki.ContentHash != onceki.OncekiGorselHash && onceki.KrizSecenekleri != null &&
                krizKimlikleri.SetEquals(onceki.KrizSecenekleri.Keys), "Önceki denge paketinin sürümü, özeti veya kriz kartları geçersiz.");
            SiyasiDengeyiDogrula(onceki.Siyasi);
            foreach (var (id, secenekler) in onceki.KrizSecenekleri)
            {
                Sart(secenekler is [{ Id: "A" }, { Id: "B" }], $"{id}: önceki kriz seçenekleri geçersiz.");
                foreach (var secenek in secenekler) SecenegiDogrula(secenek.Etki, id);
            }
        }
        foreach (var d in Dugumler.Values)
        {
            Sart(d.SourceRef == null || Kart.GecerliKimlik(d.SourceRef), $"{d.Id}: kaynak referansı geçersiz.");
            Sart(new[] { d.GirisKurali, d.BitisKurali }.All(k => k == null ||
                    tamAnlati && HikayeOturumu.AnlatiKurallari.Contains(k)) &&
                (d.RotaAdi == null || tamAnlati && d.Tip == "route_entry" && d.RotaAdi is "divan" or "kilic" or "baris"),
                $"{d.Id}: anlatı kuralı veya rota kimliği geçersiz.");
            OlaylariDogrula(d.Olaylar, d.Id);
            olaylar.UnionWith(d.Olaylar ?? []);
            if (d.Tip != "story_card" || d.KartId != null) continue;
            foreach (var secenek in new[] { d.Sol, d.Sag })
            {
                OlaylariDogrula(secenek?.Olaylar, d.Id);
                olaylar.UnionWith(secenek?.Olaylar ?? []);
            }
        }

        foreach (var d in Dugumler.Values)
        {
            Sart(d.KartId == null || d.Tip == "story_card" && OzelKartlar.TryGetValue(d.KartId, out var ozel) &&
                ozel.Kind == "story" && d.Sol == null && d.Sag == null && d.KonusanId == null && d.Metin == null && d.Istedigi == null,
                $"{d.Id}: özel kart referansı geçersiz veya satır içi kartla birlikte tanımlanmış.");
            Sart(Chapterlar.ContainsKey(d.Chapter) && (d.SureHedefSn == null || d.SureHedefSn >= 0), $"{d.Id}: chapter veya süre geçersiz.");
            Sart(d.BilgiAc != null && d.BilgiAc.Distinct().Count() == d.BilgiAc.Length &&
                d.BilgiAc.All(id => id != null && Gunluk.TryGetValue(id, out var b) && b.Dugum == d.Id),
                $"{d.Id}: bilgi referansı geçersiz.");
            Sart(d.Olaylar != null && d.ArasaBildirilir != null &&
                d.ArasaBildirilir.Distinct().Count() == d.ArasaBildirilir.Length &&
                d.ArasaBildirilir.All(id => id != null && Gunluk.TryGetValue(id, out var b) &&
                    b.Alicilar.Contains("player") && !b.Alicilar.Contains(Manifest.Oyuncu)),
                $"{d.Id}: Aras’a aktarılan bilgi yalnız oyuncuya açılmış bir kayıt olmalı.");
            GecmisiDogrula(d.GerekliGecmis, olaylar, siyasiSonlar, d.Id);
            Sart(d.GerekliBilgi != null && d.GerekliBilgi.All(id => id != null && Gunluk.ContainsKey(id)) &&
                d.GerekliDugum != null && d.GerekliDugum.All(id => id != null && Dugumler.ContainsKey(id)) &&
                DurumlarGecerli(d.DurumDegisimleri) && DurumlarGecerli(d.GerekliDurum), $"{d.Id}: süreklilik referansı geçersiz.");
            Sart(d.Dallar != null && (d.Tip == "gate" || d.Dallar.Length == 0 && d.Fallback == null &&
                d.Strateji == null && !d.RotaKaydet), $"{d.Id}: dal alanları yalnızca kapıda geçerli.");
            if (d.Tip == "gate")
                Sart(d.Sonraki == null && d.Fallback != null && d.Dallar.Length > 0 &&
                    d.Strateji is "first_match" or "argmax", $"{d.Id}: kapı stratejisi/dalı/fallback eksik.");
            foreach (string hedef in Hedefler(d))
                Sart(hedef != null && Dugumler.TryGetValue(hedef, out var sonraki) &&
                    sonraki.Chapter >= d.Chapter && sonraki.Chapter <= d.Chapter + 1 &&
                    (sonraki.Chapter == d.Chapter || Chapterlar[sonraki.Chapter].Giris == hedef),
                    $"{d.Id}: geçersiz hedef veya chapter geçişi: {hedef}");
            if (d.SahneId != null)
                Sart(Sahneler.ContainsKey(d.SahneId), $"{d.Id}: sahne bulunamadı: {d.SahneId}");
            switch (d.Tip)
            {
                case "cinematic":
                case "dialogue":
                    Sart(d.SahneId != null && (d.Tip != "cinematic" || Sahneler[d.SahneId].Varlik != null),
                        $"{d.Id}: sahne tanımı eksik.");
                    break;
                case "reveal":
                    Sart(d.BilgiAc.Length > 0 && d.Sunum is null or "mektup" or "harita", $"{d.Id}: açılacak bilgi veya sunum geçersiz.");
                    break;
                case "story_card":
                    if (d.KartId != null) break;
                    Sart(d.KonusanId != null && Karakterler.ContainsKey(d.KonusanId) &&
                        !string.IsNullOrWhiteSpace(d.Metin) && d.Istedigi is null or "Sol" or "Sağ" or "Belirsiz",
                        $"{d.Id}: özel kart geçersiz.");
                    SecenegiDogrula(d.Sol, d.Id);
                    SecenegiDogrula(d.Sag, d.Id);
                    Sart(d.Sol.Etiket != d.Sag.Etiket, $"{d.Id}: seçenekler ayrı olmalı.");
                    break;
                case "card_block":
                    Sart(d.Havuz != null && Havuzlar.ContainsKey(d.Havuz) && d.KartSayisi > 0 && d.Kotalar != null &&
                        d.Kotalar.All(k => roller.Contains(k.Key) && k.Value > 0) &&
                        d.Kotalar.Values.Sum(k => (long)k) <= d.KartSayisi, $"{d.Id}: geçersiz kart bloğu veya kota.");
                    HikayePlanlayici.KaynakDogrula(this, d);
                    break;
                case "gate":
                    if (d.Strateji == "argmax")
                        Sart(d.Dallar.All(a => a != null) && d.Dallar.Select(a => a.Oncelik).Distinct().Count() == d.Dallar.Length,
                            $"{d.Id}: argmax için benzersiz eşitlik öncelikleri gerekli.");
                    foreach (var dal in d.Dallar)
                    {
                        Sart(dal != null && (d.Strateji != "first_match" || !HikayeKosulu.Bos(dal.Kosul) || dal.GerekliGecmis != null),
                            $"{d.Id}: dal koşulu eksik.");
                        GecmisiDogrula(dal.GerekliGecmis, olaylar, siyasiSonlar, $"{d.Id} → {dal.Hedef}");
                        if (!HikayeKosulu.Bos(dal.Kosul)) HikayeKosulu.Eslesir(dal.Kosul, iliskiler);
                        if (d.Strateji == "argmax")
                        {
                            HikayeKosulu.Puan(dal.Puan, iliskiler);
                            if (!HikayeKosulu.Bos(dal.EsitlikPuani)) HikayeKosulu.Puan(dal.EsitlikPuani, iliskiler);
                        }
                    }
                    if (d.Strateji == "first_match")
                    {
                        for (int i = 0; i < d.Dallar.Length; i++)
                        for (int j = i + 1; j < d.Dallar.Length; j++)
                        {
                            var ilk = d.Dallar[i];
                            var ikinci = d.Dallar[j];
                            if (ilk.GerekliGecmis?.BirlikteOlabilir(ikinci.GerekliGecmis) == false) continue;
                            var kesisim = HikayeKosulu.KesisimiBul(ilk.Kosul, ikinci.Kosul, iliskiler, Denge);
                            if (kesisim == HikayeKosulu.Kesisim.Ortak)
                                uyarilar.Add($"{d.Id}: {ilk.Hedef} ve {ikinci.Hedef} koşulları çakışıyor, öncelik uygulanır.");
                            else if (kesisim == HikayeKosulu.Kesisim.Belirsiz)
                                uyarilar.Add($"{d.Id}: {ilk.Hedef} ve {ikinci.Hedef} koşullarının çakışma analizi arama sınırına ulaştı.");
                        }
                    }
                    break;
                case "political_ending":
                    Sart(!Manifest.Kesit && d.SahneId == null, $"{d.Id}: siyasi sonun sahnesi final tanımından gelmeli.");
                    break;
                case "ending":
                    Sart(!Manifest.Kesit && d.Sonraki == null, $"{d.Id}: finalden sonra düğüm olamaz.");
                    break;
                case "slice_end":
                    Sart(Manifest.Kesit && d.Sonraki == null && d.SahneId == null,
                        $"{d.Id}: kesit bitişi yalnızca kesit paketinde terminal olabilir.");
                    break;
                case "route_entry":
                    Sart(tamAnlati && d.RotaAdi != null, $"{d.Id}: rota girişi bir rota kimliği gerektirir.");
                    break;
                default: throw new FormatException($"{d.Id}: bilinmeyen düğüm türü {d.Tip}");
            }
            if (d.Tip is not ("ending" or "slice_end" or "gate")) Sart(d.Sonraki != null, $"{d.Id}: sonraki düğüm eksik.");
        }
        foreach (var b in Gunluk.Values)
            GecmisiDogrula(b.GerekliGecmis, olaylar, siyasiSonlar, b.Id);

        var tamamlanan = new HashSet<string>();
        var ziyaretYolu = new HashSet<string>();
        void Gez(string id)
        {
            Sart(!ziyaretYolu.Contains(id), $"Hikâye grafiğinde döngü: {id}");
            if (!tamamlanan.Add(id)) return;
            ziyaretYolu.Add(id);
            foreach (string hedef in Hedefler(Dugumler[id])) Gez(hedef);
            ziyaretYolu.Remove(id);
        }
        Gez(Manifest.Baslangic);
        Sart(tamamlanan.Count == Dugumler.Count,
            $"Ulaşılamayan düğümler: {string.Join(", ", Dugumler.Keys.Except(tamamlanan))}");

        var siyasiYollar = new HashSet<(string Id, bool SiyasiSon)>();
        void SiyasiAkisiDogrula(string id, bool secildi)
        {
            if (!siyasiYollar.Add((id, secildi))) return;
            var dugum = Dugumler[id];
            Sart(!secildi || dugum.Tip is not ("political_ending" or "card_block"),
                $"{id}: siyasi son seçildikten sonra yeni siyasi son veya genel kart bloğu açılamaz.");
            foreach (string hedef in Hedefler(dugum))
                SiyasiAkisiDogrula(hedef, secildi || dugum.Tip == "political_ending");
        }
        if (Dugumler.Values.Any(d => d.Tip == "political_ending")) SiyasiAkisiDogrula(Manifest.Baslangic, false);

        foreach (var f in finaller.Values)
        {
            Sart(!string.IsNullOrWhiteSpace(f.Baslik) && f.SahneId != null && Sahneler.ContainsKey(f.SahneId) &&
                (f.GerekliDurum == null || DurumlarGecerli(f.GerekliDurum)) &&
                (f.Rota == null || Dugumler.ContainsKey(f.Rota)), $"{f.Id}: final veya epilog geçersiz.");
            GecmisiDogrula(f.GerekliGecmis, olaylar, siyasiSonlar, f.Id);
            Sart(!siyasiSonlar.Contains(f.Id) || f.GerekliGecmis?.SiyasiSonlar == null,
                $"{f.Id}: henüz seçilmemiş siyasi son kendi koşulu olamaz.");
            Sart(f.SiyasiSonlar == null || (!siyasiSonlar.Contains(f.Id) && f.SiyasiSonlar.Length > 0 &&
                f.SiyasiSonlar.Distinct().Count() == f.SiyasiSonlar.Length &&
                f.SiyasiSonlar.All(siyasiSonlar.Contains)), $"{f.Id}: epilog siyasi sonuç kısıtı geçersiz.");
            if (!HikayeKosulu.Bos(f.Kosul)) HikayeKosulu.Eslesir(f.Kosul, iliskiler);
        }
        foreach (var sahne in Sahneler.Values)
        foreach (var satir in sahne.Satirlar)
        {
            if (!HikayeKosulu.Bos(satir.Kosul)) HikayeKosulu.Eslesir(satir.Kosul, iliskiler);
            GecmisiDogrula(satir.GerekliGecmis, olaylar, siyasiSonlar, sahne.Id);
        }
        Sart(!tamAnlati || Finaller.SonSahne != null && Sahneler.ContainsKey(Finaller.SonSahne) &&
            Finaller.Siyasi.Length == 7 && Finaller.Epilog.Length == 6, "Tam senaryo siyasi ve kişisel kapanışları gerektirir.");
        var album = Indeks(EpilogAlbumu, e => e.KarakterId, "karakter epilogu");
        Sart(!tamAnlati || album.Keys.ToHashSet().SetEquals(Karakterler.Keys), "Epilog albümü tüm karakterleri kapsamalı.");
        foreach (var kayit in album.Values)
            Sart(Karakterler.ContainsKey(kayit.KarakterId) && kayit.Varyantlar is { Length: > 0 } &&
                kayit.Varyantlar.All(v => v != null && !string.IsNullOrWhiteSpace(v.Metin) &&
                    (v.Olay == null || olaylar.Contains(v.Olay))) &&
                kayit.Varyantlar.Select(v => v.Olay).Distinct().Count() == kayit.Varyantlar.Length,
                $"{kayit.KarakterId}: epilog albümü kaydı geçersiz.");
        var envanter = Indeks(VarlikEnvanteri, v => v.Id, "varlık envanteri");
        Sart(!tamAnlati || envanter.Keys.ToHashSet().SetEquals(Varliklar.Keys), "Varlık envanteri paket yollarını kapsamalı.");
        foreach (var kayit in envanter.Values)
            Sart(Varliklar.ContainsKey(kayit.Id) && kayit.Tip is "portre" or "mekan" or "sahne" or "ses" &&
                !string.IsNullOrWhiteSpace(kayit.Kaynak) && !string.IsNullOrWhiteSpace(kayit.Lisans) &&
                kayit.Sha256 is { Length: 64 } && kayit.Sha256.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f') &&
                (kayit.Fallback == null || kayit.Fallback != kayit.Id && envanter.ContainsKey(kayit.Fallback)),
                $"{kayit.Id}: varlık envanteri kaydı geçersiz.");
        Sart(Manifest.Kesit || tamAnlati || Finaller.SiyasiFallback != null && Finaller.EpilogFallback != null &&
            Finaller.Siyasi.Any(f => f.Id == Finaller.SiyasiFallback && VarsayilanFinal(f)) &&
            Finaller.Epilog.Any(f => f.Id == Finaller.EpilogFallback && VarsayilanFinal(f)),
            "Siyasi ve kişisel koşulsuz fallback gerekli.");
        return uyarilar.Distinct().ToArray();
    }

    private static bool VarsayilanFinal(HikayeFinal f) =>
        f.Rota == null && HikayeKosulu.Bos(f.Kosul) && f.GerekliGecmis == null && f.SiyasiSonlar == null &&
        f.GerekliDurum is null or { Count: 0 };

    private static void OlaylariDogrula(string[] olaylar, string sahip) =>
        Sart(olaylar == null || olaylar.All(Kart.GecerliKimlik) && olaylar.Distinct().Count() == olaylar.Length,
            $"{sahip}: olay kimliği geçersiz veya yinelenmiş.");

    private void GecmisiDogrula(HikayeGecmisKosulu gecmis, IReadOnlySet<string> olaylar,
        IReadOnlySet<string> siyasiSonlar, string sahip)
    {
        if (gecmis == null) return;
        bool BilgilerGecerli(string[] liste) => liste == null || liste.All(id => id != null && Gunluk.ContainsKey(id));
        var gerekli = gecmis.Olaylar ?? [];
        var yasak = gecmis.GerceklesmemisOlaylar ?? [];
        OlaylariDogrula(gerekli, sahip);
        OlaylariDogrula(yasak, sahip);
        Sart(gerekli.Concat(yasak).All(olaylar.Contains) && !gerekli.Intersect(yasak).Any() &&
            BilgilerGecerli(gecmis.OyuncuBilgileri) && BilgilerGecerli(gecmis.ArasBilgileri) &&
            (gecmis.KisiBilgileri == null || gecmis.KisiBilgileri.All(k =>
                Karakterler.ContainsKey(k.Key) && k.Value is { Length: > 0 } && BilgilerGecerli(k.Value))) &&
            (gecmis.SiyasiSonlar == null || gecmis.SiyasiSonlar.Length > 0 &&
                gecmis.SiyasiSonlar.Distinct().Count() == gecmis.SiyasiSonlar.Length &&
                gecmis.SiyasiSonlar.All(siyasiSonlar.Contains)) &&
            gerekli.Length + yasak.Length + (gecmis.OyuncuBilgileri?.Length ?? 0) +
                (gecmis.ArasBilgileri?.Length ?? 0) + (gecmis.SiyasiSonlar?.Length ?? 0) + (gecmis.KisiBilgileri?.Count ?? 0) > 0,
            $"{sahip}: geçmiş koşulu boş, çelişkili veya bilinmeyen bir olay/bilgi içeriyor.");
    }

    internal static int Seviye(string seviye) => seviye switch { "soylenti" => 1, "taniklik" => 2, "dogrulanmis" => 3, _ => 0 };

    private static void SiyasiDengeyiDogrula(HikayeSiyasiDenge siyasi) =>
        Sart(siyasi != null && siyasi.IcToplam is >= 0 and <= 300 && siyasi.AskeriToplam is >= 0 and <= 300 &&
            new[] { siyasi.AsgariYonetim, siyasi.AsgariOrdu, siyasi.AsgariPara, siyasi.AnlasmaGuveni,
                siyasi.IdealOrtak, siyasi.DuzenliDevirYonetimi }.All(n => n is >= 0 and <= 100) &&
            (siyasi.CekismeliDevirYonetimi == null || siyasi.CekismeliDevirYonetimi >= siyasi.DuzenliDevirYonetimi &&
                siyasi.CekismeliDevirYonetimi <= 100), "Siyasi denge eşikleri geçersiz.");

    private void Varlik(string id, string sahip, bool bosOlabilir = false) =>
        Sart(id == null ? bosOlabilir : Varliklar.ContainsKey(id), $"{sahip}: bilinmeyen varlık {id}");

    private bool DurumlarGecerli(Dictionary<string, string> durumlar) =>
        durumlar != null && durumlar.All(d => Karakterler.ContainsKey(d.Key) && YasamDurumlari.Contains(d.Value) &&
            (d.Key != Manifest.Oyuncu || d.Value == "canli") && (d.Key != "orhan" || d.Value == "olu"));

    internal void SecenegiDogrula(HikayeSecenek s, string id)
    {
        OlaylariDogrula(s?.Olaylar, id);
        Sart(s != null && !string.IsNullOrWhiteSpace(s.Etiket) && !string.IsNullOrWhiteSpace(s.Sonuc) &&
            s.DevletEtkisi != null && s.DevletEtkisi.All(e => Gostergeler.Siralama.Contains(e.Key) && e.Value is >= -100 and <= 100) &&
            s.IliskiEtkisi != null && s.IliskiEtkisi.All(e => IliskiTutulur(e.Key) && Karakterler.ContainsKey(e.Key)),
            $"{id}: özel kart etkisi veya seçeneği geçersiz.");
    }

    private static IEnumerable<string> Hedefler(HikayeDugum d) =>
        d.Tip is "ending" or "slice_end" ? [] : d.Tip == "gate" ?
            (d.Dallar ?? []).Select(a => a?.Hedef).Append(d.Fallback) : [d.Sonraki];

    internal static void Sart(bool kosul, string mesaj)
    {
        if (!kosul) throw new FormatException(mesaj);
    }
}
