using Godot;
using Krallik;
using Krallik.Hikaye;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Asıl hikâyede 0'a düşen her gösterge için toplam üç kurtulma hakkı; dördüncüsünde hükümdarlık çöker.
/// 100 oyunu bitirmez. Çöküşten sonra bölüm başından yeniden denenebilir.
/// </summary>
public partial class HikayeTesti
{
    private void Kurtulma()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        HikayeOturumu.YenilgiAcik = true;
        try
        {
            int yenilgi = 0, tamamlanan = 0;
            var bolumler = new System.Collections.Generic.SortedDictionary<int, int>();
            HikayeOturumu ornek = null;
            for (ulong seed = 0; seed < 32; seed++)
            {
                var oyun = new HikayeOturumu(paket, seed);
                var secim = new Random((int)seed);
                for (int adim = 0; adim < 4000 && oyun.Asama is not (HikayeAsama.Bitti or HikayeAsama.Yenilgi); adim++)
                    Kosul(oyun.Asama == HikayeAsama.Kart
                        ? oyun.KararVer(oyun.Kimlik, secim.Next(2) == 0 ? HikayeYon.Sol : HikayeYon.Sag)
                        : oyun.DevamEt(oyun.Kimlik), $"Seed {seed}: hikâye ilerleyemedi.");
                if (oyun.Asama == HikayeAsama.Bitti) { tamamlanan++; continue; }
                Kosul(oyun.Asama == HikayeAsama.Yenilgi, $"Seed {seed}: oyun sonlanmadı.");
                yenilgi++;
                bolumler[oyun.Chapter.Id] = bolumler.GetValueOrDefault(oyun.Chapter.Id) + 1;
                string g = oyun.YenilgiGostergesi;
                Kosul(g != null && oyun.Devlet[g] == 0 && oyun.KalanKurtulma(g) == 0,
                    $"Seed {seed}: çöküş yalnız hakları bitmiş ve 0'daki göstergeyle olmalı.");
                Kosul(!oyun.DevamEt(oyun.Kimlik) && !oyun.KararVer(oyun.Kimlik, HikayeYon.Sol), "Çöküşten sonra oyun ilerlememeli.");
                ornek ??= oyun;
            }
            GD.Print($"KURTULMA: 32 rastgele oyunun {yenilgi}'i çöktü, {tamamlanan}'i bitti; çöküş bölümleri: " +
                string.Join(", ", bolumler.Select(b => $"{b.Key}:{b.Value}")));
            Kosul(ornek != null, "Rastgele oyunlardan en az biri çökmeli ki kural sınansın.");

            var yuklenen = HikayeOturumu.Kayittan(paket, ornek.KaydiAl());
            Kosul(yuklenen.Asama == HikayeAsama.Yenilgi && yuklenen.YenilgiGostergesi == ornek.YenilgiGostergesi,
                "Çöküş kaydı açılınca aynı çöküşe dönmeli.");
            var bolumBasi = ornek.BolumBasindan();
            Kosul(bolumBasi.Asama != HikayeAsama.Yenilgi && bolumBasi.YenilgiGostergesi == null &&
                bolumBasi.Chapter.Id == ornek.Chapter.Id && bolumBasi.KaydiAl() is { } k &&
                HikayeOturumu.Kayittan(paket, k).Chapter.Id == ornek.Chapter.Id,
                "Bölüm başından deneme aynı bölümün girişine dönmeli ve kaydedilebilmeli.");
        }
        finally { HikayeOturumu.YenilgiAcik = false; }
    }
}
