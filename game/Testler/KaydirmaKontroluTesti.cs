using Godot;
using System;
using System.Linq;

public partial class KaydirmaKontroluTesti : Node
{
    public override async void _Ready()
    {
        try
        {
            var ekranlar = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn").Instantiate<OyunEkranlari>();
            ekranlar.DesteYolu = "res://Testler/Veri/ornek_deste.json"; // Etkileri bilinen örnek deste.
            ekranlar.Animasyonlar = false;
            AddChild(ekranlar);
            ekranlar.GetNode<Button>("%TahtaCik").EmitSignal(BaseButton.SignalName.Pressed);
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var kart = ekranlar.GetNode<DiyalogKutusu>("%DiyalogKutusu");
            if (!kart.Bitti || !kart.Etkin) throw new Exception("Söz bitince kart kaydırılabilmeli.");
            var metin = ekranlar.GetNode<Label>("%KararOnizleme");
            string anlatim = metin.Text;
            kart.SuruklemeyiBaslat(200);
            kart.SuruklemeyiGuncelle(200 - kart.Esik / 2);
            if (ekranlar.Oyun.Durum.KararSayisi != 0) throw new Exception("Önizleme durum değiştirmemeli.");
            if (kart.SuruklemeyiBitir(200 - kart.Esik / 2) != null || metin.Text != anlatim)
                throw new Exception("Eşik altı hareket iptal olmalı.");
            kart.SuruklemeyiBaslat(200);
            kart.SuruklemeyiGuncelle(200 - kart.Esik - 5);
            var etkiSatiri = ekranlar.FindChild("KararEtkileri", true, false).GetChildren().OfType<Label>().ToArray();
            string tum = metin.Text + " " + string.Join(" ", etkiSatiri.Select(l => l.Text));
            if (etkiSatiri.Any(l => l.GetThemeColor("font_color") != (l.Text.Contains("▲") ? OyunEkranlari.ArtisRengi : OyunEkranlari.AzalisRengi)))
                throw new Exception("Artan gösterge yeşil, azalan mavi olmalı.");
            if (!tum.Contains("▼") || !tum.Contains("▲") || tum.Contains("Para −10"))
                throw new Exception("Önizleme sayılar yerine etki oklarını göstermeli.");
            if (ekranlar.Oyun.Durum.Gostergeler.Degerler["para"] != 50) throw new Exception("Önizleme değerleri değiştirmemeli.");
            var taraf = kart.SuruklemeyiBitir(200 - kart.Esik - 5);
            await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
            if (taraf != KartTarafi.Sol || ekranlar.Oyun.Durum.KararSayisi != 1)
                throw new Exception("Eşik üstü hareket tek karar üretmeli.");
            if (kart.SuruklemeyiBitir(500) != null || ekranlar.Oyun.Durum.KararSayisi != 1)
                throw new Exception("İkinci bırakma etkisiz olmalı.");
            GD.Print("KAYDIRMA TESTİ BAŞARILI: eşik, önizleme ve tek karar.");
            GetTree().Quit();
        }
        catch (Exception hata) { GD.PushError(hata.ToString()); GetTree().Quit(1); }
    }
}
