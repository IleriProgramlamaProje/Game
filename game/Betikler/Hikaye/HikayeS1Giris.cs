using Godot;

namespace Krallik.Hikaye;

public partial class HikayeS1Giris : Control
{
    private enum Motif { Cinar, Kapi, Yas, Gecit, Sancak, Mektup, Muhur, Yuzuk }
    private Motif _motif;
    private float _zaman;

    [Export]
    public float Zaman
    {
        get => _zaman;
        set { _zaman = value; QueueRedraw(); }
    }

    public void Kur(string kaynak)
    {
        _motif = kaynak switch
        {
            "I.01" or "II.04" or "VI.10" => Motif.Cinar,
            "I.02" or "IV.02D" => Motif.Kapi,
            "I.03" or "VI.07B" => Motif.Yas,
            "III.02" or "IV.02B" or "VI.07C" => Motif.Gecit,
            "IV.02K" or "VI.05" or "VI.07E" => Motif.Sancak,
            "III.05" or "V.04" => Motif.Mektup,
            "VI.07D" or "VI.07F" => Motif.Yuzuk,
            _ => Motif.Muhur
        };
    }

    public override void _Draw()
    {
        float gorunur = Mathf.SmoothStep(0f, .12f, _zaman) * (1f - Mathf.SmoothStep(.65f, 1f, _zaman));
        if (gorunur <= 0) return;
        var lacivert = new Color("111B2A") { A = .91f * gorunur };
        var altin = new Color("D2AB61") { A = gorunur };
        var golge = new Color("925134") { A = gorunur };
        DrawRect(new Rect2(Vector2.Zero, Size), lacivert);
        float olcek = Mathf.Min(Size.X / 260, Size.Y / 470);
        DrawSetTransform(new(Size.X / 2, Size.Y * .32f), 0, Vector2.One * (olcek * (.85f + .15f * _zaman)));
        DrawArc(Vector2.Zero, 87, 0, Mathf.Tau, 80, altin, 1.5f, true);
        DrawLine(new(-94, 76), new(94, 76), altin, 1, true);
        switch (_motif)
        {
            case Motif.Cinar:
                DrawColoredPolygon([new(-23, 65), new(-6, 44), new(-8, 10), new(5, 6), new(10, 43), new(25, 65)], golge);
                DrawCircle(new(-37, -12), 25, altin);
                DrawCircle(new(0, -33), 39, altin);
                DrawCircle(new(40, -11), 26, altin);
                break;
            case Motif.Kapi:
            case Motif.Gecit:
                if (_motif == Motif.Gecit)
                    DrawColoredPolygon([new(-82, 53), new(-50, -16), new(-15, 38), new(35, -25), new(82, 53)], golge);
                DrawRect(new(-34, -15, 68, 75), altin, false, 6);
                DrawArc(new(0, -15), 34, Mathf.Pi, Mathf.Tau, 36, altin, 6, true);
                DrawLine(new(1, 55), new(1, -40), altin, 2, true);
                DrawCircle(new(10, 21), 3, altin);
                break;
            case Motif.Yas:
            case Motif.Sancak:
                float sarkma = _motif == Motif.Yas ? 11 : 0;
                float ruzgar = 5 * Mathf.Sin(_zaman * Mathf.Tau);
                DrawLine(new(-41, -59), new(-41, 62), altin, 4, true);
                DrawColoredPolygon([new(-39, -50 + sarkma), new(44, -40 + ruzgar + sarkma),
                    new(29, 1 + ruzgar + sarkma), new(-39, -10 + sarkma)], golge);
                DrawArc(new(-3, -23 + sarkma), 11, -.8f, 4.5f, 32, altin, 3, true);
                break;
            case Motif.Mektup:
            case Motif.Muhur:
                DrawColoredPolygon([new(-49, -29), new(46, -38), new(53, 34), new(-40, 43)], altin);
                DrawLine(new(-29, -8), new(30, -14), golge, 2, true);
                DrawLine(new(-28, 2), new(21, -2), golge, 2, true);
                DrawCircle(new(21, 16), 13, golge);
                if (_motif == Motif.Muhur)
                {
                    DrawCircle(new(-24, 19), 9, golge);
                    DrawCircle(new(0, 18), 9, golge);
                }
                break;
            case Motif.Yuzuk:
                DrawArc(new(0, 12), 32, 0, Mathf.Tau, 48, altin, 7, true);
                DrawColoredPolygon([new(-16, -27), new(-9, -41), new(9, -41), new(16, -27), new(0, -17)], golge);
                break;
        }
    }
}
