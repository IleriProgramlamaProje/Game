using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Krallik.Hikaye;

public partial class HikayeTesti
{
    /// <summary>
    /// Müzik dengesi için sahne sahne ortam dökümü (<c>-- --ortam-dokumu</c>): her sinematiğin süresi ve ortam sesi
    /// veren her dekorunda iki saniyede bir çalan ortam katmanları ve düzeyleri. araclar/ses/muzik_dengele.py bu
    /// dökümle her sahnenin müziğini ortamına göre dengeler.
    /// </summary>
    private void OrtamDokumu()
    {
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        var cikti = new SortedDictionary<string, object>();
        foreach (var (id, sahne) in paket.Sahneler)
        {
            var sinematik = new HikayeAcilisSinematigi();
            sinematik.Kur(sahne, null, null, null, () => 55, sahne, _ => false);
            float sure = sinematik.OynatmaSuresi(_ => 0).Cekim;
            var dekorlar = sinematik.OrtamDekorlari.Distinct().ToArray();
            sinematik.Free();
            var ornekler = new List<Dictionary<string, float>>();
            foreach (string dekor in dekorlar)
                for (float an = .5f; an < sure; an += 2)
                    ornekler.Add(HikayeAcilisSinematigi.OrtamHedefleri(id, dekor, an));
            cikti[id] = new { sure, dekorlar, ornekler };
        }
        string yol = ProjectSettings.GlobalizePath("res://").TrimEnd('/') + "/../araclar/ses/ortam_dokumu.json";
        System.IO.File.WriteAllText(yol, JsonSerializer.Serialize(cikti));
        GD.Print($"ORTAM DÖKÜMÜ: {cikti.Count} sahne → {yol}");
    }
}
