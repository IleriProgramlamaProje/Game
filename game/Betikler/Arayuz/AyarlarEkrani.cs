using Godot;

/// <summary>Ana ses ve kanal düzeyleri, müzik, titreşim ve tam ekran seçeneklerini gerçek ayarlara bağlar.</summary>
public partial class AyarlarEkrani : AltEkran
{
	protected override void BaglantilariKur()
	{
		base.BaglantilariKur();
		var ses = GetNode<HSlider>("%Ses");
		var sesEtiketi = GetNode<Label>("%SesBaslik");
		ses.SetValueNoSignal(OyunAyarlari.SesDuzeyi);
		sesEtiketi.Text = SesMetni(OyunAyarlari.SesDuzeyi);
		ses.ValueChanged += deger =>
		{
			OyunAyarlari.SesiAyarla((int)deger);
			sesEtiketi.Text = SesMetni(OyunAyarlari.SesDuzeyi);
		};

		foreach (string kanal in OyunAyarlari.Kanallar)
		{
			var kaydirici = GetNode<HSlider>($"%{kanal}Duzeyi");
			var baslik = GetNode<Label>($"%{kanal}Baslik");
			kaydirici.SetValueNoSignal(OyunAyarlari.KanalDuzeyi(kanal));
			baslik.Text = KanalMetni(kanal, OyunAyarlari.KanalDuzeyi(kanal));
			string ad = kanal;
			kaydirici.ValueChanged += deger =>
			{
				OyunAyarlari.KanalDuzeyiniAyarla(ad, (int)deger);
				baslik.Text = KanalMetni(ad, OyunAyarlari.KanalDuzeyi(ad));
			};
		}

		var tamEkran = GetNode<Button>("%TamEkran");
		tamEkran.Visible = OyunAyarlari.TamEkranDesteklenir;
		tamEkran.SetPressedNoSignal(OyunAyarlari.TamEkran);
		tamEkran.Text = TamEkranMetni(OyunAyarlari.TamEkran);
		tamEkran.Toggled += acik =>
		{
			OyunAyarlari.TamEkraniAyarla(acik);
			tamEkran.Text = TamEkranMetni(acik);
		};

		var muzik = GetNode<Button>("%Muzik");
		muzik.SetPressedNoSignal(OyunAyarlari.Muzik);
		muzik.Text = MuzikMetni(OyunAyarlari.Muzik);
		muzik.Toggled += acik =>
		{
			OyunAyarlari.MuzigiAyarla(acik);
			muzik.Text = MuzikMetni(acik);
		};

		var titresim = GetNode<Button>("%Titresim");
		titresim.Visible = OyunAyarlari.TitresimDesteklenir;
		titresim.SetPressedNoSignal(OyunAyarlari.Titresim);
		titresim.Text = TitresimMetni(OyunAyarlari.Titresim);
		titresim.Toggled += acik =>
		{
			OyunAyarlari.TitresimiAyarla(acik);
			titresim.Text = TitresimMetni(acik);
			OyunAyarlari.Titret(60);
		};
	}

	public static string TamEkranMetni(bool acik) => acik ? "TAM EKRAN: AÇIK" : "TAM EKRAN: KAPALI";

	public static string MuzikMetni(bool acik) => acik ? "MÜZİK: AÇIK" : "MÜZİK: KAPALI";

	public static string TitresimMetni(bool acik) => acik ? "TİTREŞİM: AÇIK" : "TİTREŞİM: KAPALI";

	public static string KanalMetni(string kanal, int duzey)
	{
		string ad = kanal switch
		{
			OyunAyarlari.MuzikKanali => "Müzik",
			OyunAyarlari.OrtamKanali => "Rüzgâr ve yağmur",
			OyunAyarlari.YaziKanali => "Yazı sesi",
			_ => "Efektler",
		};
		return duzey == 0 ? $"{ad}: kapalı" : $"{ad}: %{duzey}";
	}

	public static string SesMetni(int duzey) => duzey == 0 ? "Ana ses: kapalı" : $"Ana ses: %{duzey}";
}
