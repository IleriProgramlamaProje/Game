using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;

public partial class GercekModelBaglantisiTesti : Node
{
    public override async void _Ready()
    {
        try
        {
            var tema = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json"));
            var roller = tema.Karakterler.Select(r => r.Anahtar).ToHashSet();
            string kartDosyasi = System.Environment.GetEnvironmentVariable("KART_API_KART_DOSYASI");
            if (!string.IsNullOrEmpty(kartDosyasi))
            {
                using var belge = JsonDocument.Parse(System.IO.File.ReadAllText(kartDosyasi));
                int kabul = 0;
                foreach (var row in belge.RootElement.GetProperty("sonuclar").EnumerateArray())
                {
                    if (!row.GetProperty("basarili").GetBoolean()) continue;
                    var uretilen = YedekDeste.MetindenOlayYukle(row.GetProperty("kart").GetRawText(), roller);
                    if (uretilen.Kaynak != "model") throw new Exception("Gerçek CPU çıktısı model kaynağında olmalı.");
                    kabul++;
                }
                if (kabul == 0) throw new Exception("Doğrulanacak gerçek CPU kartı yok.");
                GD.Print($"KAYITLI GERÇEK CPU KARTLARI GODOT DOĞRULAMASI: {kabul}");
            }
            string adres = System.Environment.GetEnvironmentVariable("KART_API_TEST_URL");
            if (string.IsNullOrEmpty(adres))
            {
                if (string.IsNullOrEmpty(kartDosyasi)) throw new Exception("KART_API_TEST_URL gerekli.");
                GetTree().Quit(0);
                return;
            }
            var deste = new YedekDeste(Godot.FileAccess.GetFileAsString("res://Veri/yedek_deste.json"), roller);
            using var kaynak = new ModelKartKaynagi(deste, new PythonBaglantisi(adres), roller);
            var sonuclar = new List<object>();
            foreach (string rol in new[] { "elci", "ciftci", "kadi" })
            {
                int once = kaynak.Konum;
                var saat = Stopwatch.StartNew();
                await kaynak.HazirlaAsync(new Gostergeler(), "serbest", rol, CancellationToken.None);
                var kart = kaynak.Sonraki();
                saat.Stop();
                kart.Dogrula(roller);
                bool model = kaynak.Konum == once;
                if (model && (kart.Kaynak != "model" || kart.Konusan != rol))
                    throw new Exception("Model kartının kaynağı/rolü uyuşmuyor.");
                if (!model && kaynak.Konum != once + 1)
                    throw new Exception("Yedek deste tam bir kez ilerlemeli.");
                if (saat.Elapsed.TotalSeconds > 3.6)
                    throw new Exception("Üç saniyelik istemci bütçesi belirgin biçimde aşıldı.");
                var row = new { rol, toplam_ms = saat.Elapsed.TotalMilliseconds, model, kaynak = kart.Kaynak, kart = kart.Id };
                sonuclar.Add(row);
                GD.Print("MODEL_HTTP_OLCUM " + JsonSerializer.Serialize(row));
            }
            string yol = System.Environment.GetEnvironmentVariable("KART_API_TEST_RAPOR");
            if (!string.IsNullOrEmpty(yol))
                System.IO.File.WriteAllText(yol, JsonSerializer.Serialize(sonuclar, new JsonSerializerOptions { WriteIndented = true }));
            GD.Print("GERÇEK MODEL HTTP VE YEDEK AKIŞI ÖLÇÜLDÜ");
            GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
}
