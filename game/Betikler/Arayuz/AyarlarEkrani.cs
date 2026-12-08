using Godot;

/// <summary>Ses türlerinin düzeylerini ve tam ekran seçeneğini gerçek ayarlara bağlar.</summary>
public partial class AyarlarEkrani : AltEkran
{
	/// <summary>
	/// Kaydırıcı oynatılınca o türden çalan kısa örnek: olay sesi, rüzgârda rüzgâr katmanından bir parça. Müzikte kopuz
	/// ezgisi yalnız o an müzik çalmıyorsa çalar.
	/// </summary>
	private static string OrnekSes(SesTuru tur) => tur switch
	{
		SesTuru.Muzik => "res://Assets/muzik/kod/ozan_soran.ogg",
		SesTuru.Ortam => "res://Assets/hikaye/ses/olay/kus_karatavuk_1.ogg",
		SesTuru.Ruzgar => "res://Assets/hikaye/ses/katman/ruzgar_sert.ogg",
		SesTuru.Efekt => "res://Assets/hikaye/ses/olay/kapi_1.ogg",
		SesTuru.Yazi => "res://Assets/hikaye/ses/olay/yazi_1.ogg",
		_ => "res://Assets/hikaye/ses/olay/kopuz_1.ogg",
	};

	private const float RuzgarOrnegiSuresi = 2.5f;

	protected override void BaglantilariKur()
	{
		base.BaglantilariKur();
		GetNode<Button>("%HikayesizOyna").Pressed += () => SahneyeGit("res://Sahneler/Oyun.tscn");
		GetNode<Button>("%HikayesizKayitlar").Pressed += () => SahneyeGit("res://Sahneler/KayitliOyunlar.tscn");
		foreach (var tur in OyunAyarlari.SesTurleri)
		{
			string ad = tur == SesTuru.Genel ? "Ses" : tur + "Ses";
			GetNode<Label>($"%{ad}Aciklama").Text = OyunAyarlari.TurAciklamasi(tur);
			SesKaydiricisiniBagla(tur, GetNode<HSlider>($"%{ad}"), GetNode<Label>($"%{ad}Baslik"));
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
	}

	/// <summary>
	/// Kaydırıcıyı ses türünün kayıtlı düzeyine getirir; her değişiklikte düzeyi uygular, kaydeder, başlığı
	/// günceller ve o türün kanalında kısa bir örnek çalar. Rüzgâr örneği kaydırıcı oynadıkça sürer ve yeni düzeyle
	/// duyulur, bırakıldıktan kısa süre sonra susar. Oyun içi duraklatma menüsü de bunu kullanır.
	/// </summary>
	public static void SesKaydiricisiniBagla(SesTuru tur, HSlider kaydirici, Label baslik)
	{
		kaydirici.MinValue = 0;
		kaydirici.MaxValue = 100;
		kaydirici.Step = 5;
		kaydirici.SetValueNoSignal(OyunAyarlari.Duzey(tur));
		kaydirici.AccessibilityName = OyunAyarlari.TurAdi(tur);
		kaydirici.TooltipText = OyunAyarlari.TurAciklamasi(tur);
		baslik.Text = SesMetni(tur, OyunAyarlari.Duzey(tur));
		var ornek = new AudioStreamPlayer { Name = "Ornek", Bus = OyunAyarlari.KanaliKur(tur) };
		if (ResourceLoader.Exists(OrnekSes(tur))) ornek.Stream = GD.Load<AudioStream>(OrnekSes(tur));
		kaydirici.AddChild(ornek);
		ulong ruzgarBitisi = 0;
		kaydirici.ValueChanged += deger =>
		{
			OyunAyarlari.SesiAyarla(tur, (int)deger);
			baslik.Text = SesMetni(tur, OyunAyarlari.Duzey(tur));
			if (ornek.Stream == null) return;
			if (OyunAyarlari.Duzey(tur) == 0)
			{
				if (tur == SesTuru.Ruzgar) ornek.Stop();
				return;
			}
			if (tur != SesTuru.Ruzgar)
			{
				// Menü ya da sahne müziği çalıyorsa kaydırıcının etkisi onda duyulur; üstüne ikinci bir müzik çalmasın.
				if (tur == SesTuru.Muzik && MuzikYonetmeni.Duyuluyor) return;
				if (!ornek.Playing) ornek.Play();
				return;
			}
			ornek.VolumeDb = OyunAyarlari.RuzgarKazanciDb ?? -80;
			ruzgarBitisi = Time.GetTicksMsec() + (ulong)(RuzgarOrnegiSuresi * 1000);
			if (!ornek.Playing) ornek.Play((float)GD.RandRange(0, ornek.Stream.GetLength() - RuzgarOrnegiSuresi * 2));
			if (!kaydirici.IsInsideTree()) return;
			kaydirici.GetTree().CreateTimer(RuzgarOrnegiSuresi + .1f).Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(ornek) && Time.GetTicksMsec() >= ruzgarBitisi) ornek.Stop();
			};
		};
	}

	/// <summary>
	/// Yatay ve yeterince geniş ekranda ses kaydırıcıları ve hikâyesiz mod düğmeleri iki sütuna dizilir; masaüstünde
	/// ekran kaydırmadan sığar.
	/// </summary>
	protected override void YerlesimiUyarla(Vector2 alan)
	{
		bool ikiSutun = alan.X > alan.Y && alan.X - 32 >= 560;
		IcerikGenisligi = ikiSutun ? 720 : 420;
		GetNode<GridContainer>("%SesIzgarasi").Columns = ikiSutun ? 2 : 1;
		GetNode<GridContainer>("%HikayesizIzgara").Columns = ikiSutun ? 2 : 1;
	}

	public static string TamEkranMetni(bool acik) => acik ? "TAM EKRAN: AÇIK" : "TAM EKRAN: KAPALI";

	public static string SesMetni(SesTuru tur, int duzey) =>
		$"{OyunAyarlari.TurAdi(tur)}: " + (duzey == 0 ? "kapalı" : $"%{duzey}");
}
