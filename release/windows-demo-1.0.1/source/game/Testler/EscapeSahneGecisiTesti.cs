using Godot;
using System;

// Menü testlerindeki sahte geçiş callback'i yerine gerçek sahne sökümünü kullanır.
public partial class EscapeSahneGecisiTesti : Node
{
    public override async void _Ready()
    {
        var tree = GetTree();
        try
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            tree.CurrentScene = null; // Test sürücüsü gerçek sahne geçişlerinde ağaçta kalır.
            for (int i = 0; i < 3; i++)
            {
                if (tree.ChangeSceneToFile("res://Sahneler/Ayarlar.tscn") != Error.Ok)
                    throw new Exception("Ayarlar açılamadı.");
                for (int j = 0; j < 4; j++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (tree.CurrentScene is not AyarlarEkrani ayarlar) throw new Exception("Ayarlar yüklenmedi.");
                ayarlar._UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
                for (int j = 0; j < 4; j++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (tree.CurrentScene is not AnaMenu) throw new Exception("Escape ana menüye dönmedi.");
            }
            GD.Print("ESCAPE GERÇEK SAHNE TESTİ GEÇTİ: 3 geçiş, callback yok.");
            tree.Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); tree.Quit(1); }
    }
}
