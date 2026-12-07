using Godot;
using Krallik;
using System;

public partial class AcilisEkrani : VBoxContainer
{
	/// <summary>Aras Bey tahta çıktığında; oyunun tek hükümdarı odur.</summary>
	public event Action TahtaCikildi;

	public override void _Ready() =>
		GetNode<Button>("%TahtaCik").Pressed += () => TahtaCikildi?.Invoke();

	public void EtkinligiAyarla(bool etkin) => GetNode<Button>("%TahtaCik").Disabled = !etkin;
}
