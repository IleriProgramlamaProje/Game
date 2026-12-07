using Godot;
using Krallik;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.Json.Nodes;

/// <summary>Her rolün portresi ve mekânı var; harita verisi geçerli; bozuk mekân verisi reddedilir.</summary>
public partial class GorselVeriTesti : Node
{
    private int _kontrol;
    private void Dogrula(bool kosul, string mesaj)
    {
        _kontrol++;
        if (!kosul) throw new InvalidOperationException(mesaj);
    }
    private void HataBekle(string json, System.Collections.Generic.IReadOnlySet<string> roller)
    {
        try { MekanListesi.Oku(json, roller); }
        catch (FormatException) { _kontrol++; return; }
        throw new InvalidOperationException("Bozuk mekân verisi kabul edildi.");
    }
    public override void _Ready()
    {
        try
        {
            var tema = Tema.Oku(FileAccess.GetFileAsString("res://Veri/tema.json"));
            var roller = tema.Karakterler.Select(r => r.Anahtar).ToHashSet();
            foreach (var rol in roller)
            {
                Dogrula(ResourceLoader.Exists(KarakterGorselleri.PortreYolu(rol)), $"{rol} rolünün portresi yok.");
                Dogrula(KarakterGorselleri.Mekanlar.ContainsKey(rol) && ResourceLoader.Exists(KarakterGorselleri.MekanYolu(rol)), $"{rol} rolünün mekânı yok.");
            }
            var ciftRoller = tema.Karakterler.Where(r => r.Cinsiyet == "Çift").Select(r => r.Anahtar).ToHashSet();
            Dogrula(KarakterGorselleri.Portreler.Keys.All(k => roller.Contains(k) ||
                    k.EndsWith("_kadin", StringComparison.Ordinal) && ciftRoller.Contains(k[..^"_kadin".Length])),
                "Portre eşlemesinde temada olmayan rol ya da çift olmayan role kadın çizimi var.");
            foreach (var rol in ciftRoller)
            {
                string kadin = KarakterGorselleri.PortreYolu(rol, rol + "_kadin");
                Dogrula(ResourceLoader.Exists(kadin) && kadin != KarakterGorselleri.PortreYolu(rol, rol + "_erkek"),
                    $"{rol}: çift rolün ayrı kadın çizimi yok.");
            }
            int tamBoy = 0;
            foreach (var yol in KarakterGorselleri.Portreler.Values.Select(ad => KarakterGorselleri.KarakterKlasoru + ad + ".svg")
                         .Append(KarakterGorselleri.HukumdarYolu).Distinct())
            {
                Dogrula(TamBoy(yol), $"{yol}: çizim tam boy değil, ayakları yok.");
                tamBoy++;
            }
            tamBoy += HikayeKadrosunuDogrula(roller, ciftRoller);
            Dogrula(ResourceLoader.Exists(KarakterGorselleri.HukumdarYolu), "Aras Bey'in tahtta oturan çizimi yok.");
            Dogrula(!ResourceLoader.Exists(KarakterGorselleri.KarakterKlasoru + "hukumdar_hatun.svg"),
                "Oyunun tek hükümdarı Aras Bey; Hatun hükümdar çizimi kalmamalı.");
            Dogrula(ResourceLoader.Exists(KarakterGorselleri.HaritaYolu), "Harita çizimi yok.");

            string json = FileAccess.GetFileAsString("res://Veri/mekanlar.json");
            var mekanlar = MekanListesi.Oku(json, roller);
            var yasak = System.Text.Json.Nodes.JsonNode.Parse(FileAccess.GetFileAsString("res://Veri/tema.json"))["yasak_kelimeler"]
                .AsArray().Select(k => (string)k).ToArray();
            Dogrula(mekanlar.Length == 6 && mekanlar.Count(m => m.TahtSalonu) == 1, "Haritada altı mekân, bir taht salonu olmalı.");
            foreach (var m in mekanlar)
            {
                Dogrula(ResourceLoader.Exists(KarakterGorselleri.MekanCizimi(m.Anahtar)), $"{m.Anahtar} çizimi yok.");
                if (m.TahtSalonu) continue;
                Dogrula(KarakterGorselleri.Sakinler(m.Anahtar, m.Sozcu)[0] == m.Sozcu, $"{m.Anahtar}: sözcü önde durmalı.");
                Dogrula(m.Durumlar.All(d => !yasak.Any(y => d.Contains(y, StringComparison.OrdinalIgnoreCase))),
                    $"{m.Anahtar}: durum cümlesinde yasak kelime var.");
            }
            Dogrula(Gostergeler.Siralama.All(g => mekanlar.Any(m => m.Gosterge == g)),
                "Her gösterge en az bir mekânda anlatılmalı.");
            Dogrula(new[] { 0, 15, 16, 35, 36, 64, 65, 84, 85, 100 }.Select(Mekan.Aralik).SequenceEqual(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4 }) &&
                Mekan.Aralik(-5) == 0 && Mekan.Aralik(130) == 4, "Durum aralıkları yanlış.");
            Dogrula(Mekan.Tehlikede(10) && Mekan.Tehlikede(90) && !Mekan.Tehlikede(50), "Uç değerler tehlikeli sayılmalı.");

            HataBekle("{", roller);
            HataBekle("{\"mekanlar\": []}", roller);
            HataBekle(json.Replace("\"sozcu\": \"hazinedar\"", "\"sozcu\": \"yok\""), roller);
            HataBekle(json.Replace("\"gosterge\": \"ordu\"", "\"gosterge\": \"sans\""), roller);
            HataBekle(json.Replace("\"anahtar\": \"taht_salonu\"", "\"anahtar\": \"carsi\""), roller);
            HataBekle(json.Replace("[0.5, 0.25]", "[0.5, 1.25]"), roller);
            GD.Print($"GÖRSEL VE VERİ TESTİ BAŞARILI: {_kontrol} kontrol; 23 rol, {ciftRoller.Count} kadın çizimi, " +
                $"{tamBoy} tam boy çizim, tek hükümdar (Aras Bey), harita ve mekân verisi.");
            GetTree().Quit();
        }
        catch (Exception hata) { GD.PushError(hata.ToString()); GetTree().Quit(1); }
    }

    /// <summary>Çizim ayaklarıyla birlikte tam boy: iki ayak tabanı yerde (y 104–106).</summary>
    private static bool TamBoy(string yol)
    {
        string svg = FileAccess.GetFileAsString(yol);
        return Regex.IsMatch(svg, @"<ellipse cx=""-1[0-2]"" cy=""10[4-6]""") && Regex.IsMatch(svg, @"<ellipse cx=""1[0-2]"" cy=""10[4-6]""");
    }

    /// <summary>
    /// Senaryo kadrosu: her kişinin ve sahneye özgü kıyafetin çizimi tam boy; kadın kişi çift rolün erkek çizimini almaz;
    /// rol çizimi dışında bir çizim yalnızca senaryoya özgü (senaryo_*) olabilir.
    /// </summary>
    private int HikayeKadrosunuDogrula(System.Collections.Generic.IReadOnlySet<string> roller,
        System.Collections.Generic.IReadOnlySet<string> ciftRoller)
    {
        const string dizin = "res://Veri/Hikaye/Senaryo/";
        var varliklar = JsonNode.Parse(FileAccess.GetFileAsString(dizin + "varliklar.json")).AsObject();
        var kisiler = JsonNode.Parse(FileAccess.GetFileAsString(dizin + "karakterler.json")).AsArray();
        var portreler = new System.Collections.Generic.HashSet<string>();
        foreach (var kisi in kisiler)
        {
            string id = (string)kisi["id"], rol = (string)kisi["rol"], cinsiyet = (string)kisi["cinsiyet"];
            string yol = (string)varliklar[(string)kisi["portre"]];
            portreler.Add(yol);
            if (rol == null) continue;
            Dogrula(roller.Contains(rol), $"{id}: senaryo rolü temada yok.");
            if (cinsiyet == "Kadın" && ciftRoller.Contains(rol))
                Dogrula(yol == KarakterGorselleri.PortreYolu(rol, rol + "_kadin"), $"{id}: kadın karakter rolün kadın çizimini almalı.");
            else
                Dogrula(yol == KarakterGorselleri.PortreYolu(rol) || yol.Contains("/senaryo_", StringComparison.Ordinal),
                    $"{id}: rol çizimi dışındaki portre senaryoya özgü olmalı.");
        }
        foreach (var sahne in JsonNode.Parse(FileAccess.GetFileAsString(dizin + "sahneler.json")).AsArray())
            foreach (var satir in sahne["satirlar"].AsArray())
                if ((string)satir["portre"] is { } portre)
                    portreler.Add((string)varliklar[portre]);
        foreach (var yol in portreler)
            Dogrula(ResourceLoader.Exists(yol) && TamBoy(yol), $"{yol}: senaryo portresi tam boy değil.");
        return portreler.Count;
    }
}
