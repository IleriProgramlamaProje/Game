using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Krallik.Hikaye;

public partial class HikayeTesti
{
    /// <summary>
    /// Görsel doğrulama için sinematiklerin seçilen anlarını PNG olarak kaydeder (<c>-- --kareler ch01_s03:2,8,30 ...</c>).
    /// Replikler oyuncu hemen dokunmuş gibi kapanır; kareler <c>.godot/testler/kareler/</c> altına
    /// <c>&lt;sahne&gt;-&lt;saniye&gt;.png</c> adıyla yazılır. Pencere boyutu <c>--resolution 450x800</c> ile verilir.
    /// Olaya bağlı çekimler için sahne kimliğinin ardına olaylar eklenir: <c>ch03_s03+c010_a:33</c> sahneyi
    /// <c>c010_a</c> gerçekleşmiş gibi oynatır.
    /// </summary>
    private async Task SahneKareleri()
    {
        var argumanlar = OS.GetCmdlineUserArgs();
        var istekler = argumanlar.SkipWhile(a => a != "--kareler").Skip(1).TakeWhile(a => !a.StartsWith("--"));
        var paket = HikayePaketi.GodotYukle(HikayePaketi.SenaryoDizini, yayin: true);
        string klasor = ProjectSettings.GlobalizePath("res://.godot/testler/kareler");
        Directory.CreateDirectory(klasor);
        foreach (string istek in istekler)
        {
            string[] parca = istek.Split(':');
            string[] kimlik = parca[0].Split('+');
            string id = kimlik[0];
            var olaylar = kimlik.Skip(1).ToHashSet();
            var anlar = parca.Length > 1
                ? parca[1].Split(',').Select(a => float.Parse(a, System.Globalization.CultureInfo.InvariantCulture)).OrderBy(a => a).ToArray()
                : [2f];
            var sahne = paket.Sahneler[id];
            var sinematik = new HikayeAcilisSinematigi();
            sinematik.Kur(sahne, kimlik => paket.Karakterler[kimlik].Baslik,
                kimlik => GD.Load<Texture2D>(paket.Varliklar[paket.Karakterler[kimlik].Portre]),
                () => { }, () => 1000f, sahne, olaylar.Contains);
            AddChild(sinematik);
            await KareBekle();
            var replik = sinematik.GetNode<Label>("Replik");
            foreach (float an in anlar)
            {
                sinematik.Duraklat(false);
                for (int adim = 0; sinematik.Zaman < an - .001f && adim < 20000; adim++)
                {
                    sinematik._Process(Math.Min(1d / 30, an - sinematik.Zaman + .0005));
                    if (!replik.IsVisibleInTree()) continue;
                    if (replik.VisibleCharacters >= 0) sinematik.Ilerle();
                    sinematik.Ilerle();
                }
                sinematik.Duraklat(true);
                sinematik.QueueRedraw();
                await KareBekle();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                string ad = $"{parca[0]}-{an.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}.png";
                GetViewport().GetTexture().GetImage().SavePng(Path.Combine(klasor, ad));
                GD.Print($"KARE {ad}");
            }
            sinematik.Bitir();
            RemoveChild(sinematik);
            sinematik.QueueFree();
        }
    }

    private async Task KareBekle()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
