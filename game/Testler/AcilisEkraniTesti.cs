using Godot;
using Krallik;
using System;

public partial class AcilisEkraniTesti : Node
{
    public override async void _Ready()
    {
        try
        {
            var ekranlar = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn").Instantiate<OyunEkranlari>();
            ekranlar.DesteYolu = "res://Testler/Veri/ornek_deste.json"; // İlk kartın hitap içerdiği bilinen örnek deste.
            AddChild(ekranlar);
            if (ekranlar.AktifEkran != OyunEkranlari.Ekran.Acilis) throw new Exception("Önce açılış görünmeli.");
            var tahtaCik = ekranlar.GetNode<Button>("%TahtaCik");
            // Oyunun tek hükümdarı Aras Bey: açılışta Bey/Hatun seçimi yok, tek düğme var.
            if (tahtaCik.GetParent().GetChildCount() != 1 || !tahtaCik.Text.StartsWith("ARAS BEY") ||
                ekranlar.GetNodeOrNull("%Hatunum") != null || ekranlar.GetNodeOrNull("%Beyim") != null)
                throw new Exception("Açılışta yalnız Aras Bey'in Tahta Çık düğmesi olmalı.");
            tahtaCik.EmitSignal(BaseButton.SignalName.Pressed);
            if (ekranlar.AktifEkran != OyunEkranlari.Ekran.Oyun ||
                !ekranlar.GetNode<DiyalogKutusu>("%DiyalogKutusu").TamMetin.Contains(MetinYerlestirici.Hitap))
                throw new Exception("Tahta Çık oyunu açmalı, ilk kart Aras Bey'e Beyim diye seslenmeli.");
            // Telefonda bulunan hata: ilk kart, kutu henüz genişlik almadan açılır. Söz yine baştan,
            // harf harf akmalı; bitmiş sayılıp son sayfaya atlamamalı.
            var kart = ekranlar.GetNode<DiyalogKutusu>("%DiyalogKutusu");
            for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!kart.Yaziyor || kart.Bitti || kart.Etkin || kart.Sayfa != 0 ||
                ekranlar.GetNode<Label>("%DiyalogMetni").VisibleCharacters >= kart.Sayfalar[0].Length)
                throw new Exception($"İlk kartın sözü baştan harf harf akmalı (yazıyor={kart.Yaziyor}, bitti={kart.Bitti}, sayfa={kart.Sayfa}/{kart.SayfaSayisi}).");
            ekranlar.Free();
            GD.Print("AÇILIŞ TESTİ BAŞARILI: tek hükümdar (Aras Bey) düğmesi, oyun akışı ve ilk kartın harf harf akması.");
            GetTree().Quit();
        }
        catch (Exception hata) { GD.PushError(hata.ToString()); GetTree().Quit(1); }
    }
}
