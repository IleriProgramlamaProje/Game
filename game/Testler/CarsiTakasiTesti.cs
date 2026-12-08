using Godot;
using Krallik;
using Krallik.Hikaye;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

/// <summary>Çarşı takası: 10 ver 4 al, yılda bir, sınırı aşmaz, kayıttan geri yüklenir. Altın kaybı çarpanı da sınanır.</summary>
public partial class CarsiTakasiTesti : Node
{
    private int _kontrol;

    public override async void _Ready()
    {
        string dizin = ProjectSettings.GlobalizePath("user://test-takas-" + Guid.NewGuid().ToString("N"));
        try
        {
            await Dene(dizin);
            GD.Print($"ÇARŞI TAKASI TESTİ BAŞARILI: {_kontrol} kontrol.");
            GetTree().Quit();
        }
        catch (Exception hata)
        {
            GD.PushError(hata.ToString());
            GetTree().Quit(1);
        }
        finally
        {
            if (Directory.Exists(dizin))
            {
                foreach (string dosya in Directory.EnumerateFiles(dizin)) File.Delete(dosya);
                Directory.Delete(dizin);
            }
        }
    }

    private async Task Dene(string dizin)
    {
        var yumusak = HikayeOturumu.AltinKaybiniYumusat(new System.Collections.Generic.Dictionary<string, int> { ["para"] = -10, ["ordu"] = -10 });
        Dogrula(yumusak["para"] == -6 && yumusak["ordu"] == -10, "Altın kaybı 0,6 ile küçülmeli, diğerleri değişmemeli.");
        Dogrula(HikayeOturumu.AltinKaybiniYumusat(new System.Collections.Generic.Dictionary<string, int> { ["para"] = -5 })["para"] == -3, "-5 → -3 olmalı.");
        Dogrula(HikayeOturumu.AltinKaybiniYumusat(new System.Collections.Generic.Dictionary<string, int> { ["para"] = 10 })["para"] == 10, "Altın kazancı değişmemeli.");

        var depo = new OyunKayitDeposu(dizin);
        var tema = Tema.Oku(Godot.FileAccess.GetFileAsString("res://Veri/tema.json"));
        var ekran = GD.Load<PackedScene>("res://Sahneler/Oyun.tscn").Instantiate<OyunEkranlari>();
        ekran.Animasyonlar = false;
        ekran.KayitDeposu = depo;
        AddChild(ekran);
        await Bekle();
        ekran.GetNode<Button>("%TahtaCik").EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle();
        var oyun = ekran.Oyun;
        int para = oyun.Durum.Gostergeler.Degerler["para"], ordu = oyun.Durum.Gostergeler.Degerler["ordu"];

        Dogrula(oyun.TakasEngeli("ordu", "para") != null, "Listede olmayan takas reddedilmeli.");
        var carsi = ekran.Mekanlar.Single(m => m.Anahtar == "carsi");
        ekran.MekanaGir(carsi);
        await Bekle();
        var kutu = ekran.FindChild("TakasKutusu", true, false) as Control;
        Dogrula(kutu != null && kutu.Visible, "Çarşıda takas düğmeleri görünmeli.");
        var dugme = kutu.FindChild("Takas_para_ordu", true, false) as Button;
        Dogrula(!dugme.Disabled, "İlk takas açık olmalı.");
        dugme.EmitSignal(BaseButton.SignalName.Pressed);
        await Bekle();
        Dogrula(oyun.Durum.Gostergeler.Degerler["para"] == para - 10 && oyun.Durum.Gostergeler.Degerler["ordu"] == ordu + 4,
            "Takas 10 para alıp 4 ordu vermeli.");
        Dogrula(oyun.BuYilTakasYapildi, "Takas bu yıla yazılmalı.");
        Dogrula(dugme.Disabled, "Takastan sonra düğme kapanmalı.");
        Dogrula(!oyun.TakasYap("para", "halk"), "Aynı yıl ikinci takas olmamalı.");

        var kayit = depo.Listele(tema).Kayitlar.Single();
        Dogrula(kayit.Oyun.Takaslar?.Length == 1, "Takas kayda yazılmalı.");
        var roller = tema.Karakterler.Select(r => r.Anahtar).ToHashSet();
        var yeni = new OyunYoneticisi(new YedekDeste(Godot.FileAccess.GetFileAsString("res://Veri/yedek_deste.json"), roller));
        yeni.GeriYukle(kayit.Oyun, roller);
        Dogrula(yeni.Durum.Gostergeler.Degerler["para"] == para - 10 && yeni.BuYilTakasYapildi, "Kayıttan takas geri gelmeli.");

        ekran.MekanaGir(ekran.Mekanlar.Single(m => m.Anahtar == "hazine_odasi"));
        await Bekle();
        Dogrula(!kutu.Visible, "Takas yalnız çarşıda görünmeli.");

        // Yeni yılda hak geri gelir.
        ekran.TahtaDon();
        for (int i = 0; i < oyun.Durum.Zaman.KacKarardaBirYil && oyun.Asama != Asama.Son; i++)
        {
            if (oyun.Asama == Asama.Kart) oyun.KararVer(i % 2 == 0, oyun.KartKimligi);
            if (oyun.Asama == Asama.Sonuc) oyun.DevamEt();
        }
        if (oyun.Asama != Asama.Son)
            Dogrula(!oyun.BuYilTakasYapildi, "Yeni yılda takas hakkı geri gelmeli.");
        ekran.QueueFree();
    }

    private void Dogrula(bool kosul, string mesaj)
    {
        _kontrol++;
        if (!kosul) throw new Exception(mesaj);
    }

    private async Task Bekle()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
