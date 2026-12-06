using Godot;
using Krallik;
using System;

/// <summary>Sonsuz modun açılış paneli. Hükümdar seçimi yoktur; tahta her zaman Bey çıkar.</summary>
public partial class AcilisEkrani : VBoxContainer
{
	public event Action<Hukumdar> TahtaCikildi;

	public override void _Ready()
	{
		GetNode<Button>("%TahtaCik").Pressed += () => TahtaCikildi?.Invoke(Hukumdar.Bey);
	}

	public void EtkinligiAyarla(bool etkin) => GetNode<Button>("%TahtaCik").Disabled = !etkin;
}
