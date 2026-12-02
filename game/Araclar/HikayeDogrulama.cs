using System;
using System.Linq;
using Godot;
using Krallik.Hikaye;

public partial class HikayeDogrulama : Node
{
    public override void _Ready()
    {
        var argumanlar = OS.GetCmdlineUserArgs();
        bool yayin = argumanlar.Contains("--yayin");
        string dizin = argumanlar.FirstOrDefault(a => a.StartsWith("--paket=", StringComparison.Ordinal))?[8..];
        try
        {
            var paket = HikayePaketi.GodotYukle(dizin == null ? HikayePaketi.Dizin : dizin.TrimEnd('/') + "/", yayin);
            foreach (string uyari in paket.Uyarilar) GD.Print($"UYARI · {uyari}");
            GD.Print($"Hikâye geçerli · {paket.Manifest.ContentVersion} · {paket.Chapterlar.Count} bölüm · " +
                $"{paket.Dugumler.Count} düğüm · {paket.Kartlar.Length} normal kart · {paket.OzelKartlar.Count} özel kart");
            GetTree().Quit();
        }
        catch (FormatException hata)
        {
            GD.PrintErr(hata.Message);
            GetTree().Quit(1);
        }
    }
}
