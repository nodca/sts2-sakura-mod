using Godot;

namespace SakuraMod.SakuraModCode.FourthAct.Fire.Visuals;

// The points and the line anchors at the tips of the beam, which libra/scale.gd draws. Origin: the ruby.
internal sealed partial class LibraBeamVisual : Node2D
{
    private readonly LibraPendantVisual _left;
    private readonly LibraPendantVisual _right;

    public LibraBeamVisual()
    {
        Name = "WingBeam";
        _left = new LibraPendantVisual(moon: true) { Position = new Vector2(-621f, -372f * LibraVisualLayout.BeamScaleY) };
        _right = new LibraPendantVisual(moon: false) { Position = new Vector2(595f, -372f * LibraVisualLayout.BeamScaleY) };
        AddChild(_left);
        AddChild(_right);
    }

    internal Vector2 LineAnchorGlobal(bool left) => (left ? _left : _right).LineAnchorGlobal;

    internal void SetPoints(int left, int right)
    {
        _left.SetPoints(left);
        _right.SetPoints(right);
    }

    internal void SetTension(string? side, float tension)
    {
        _left.SetTension(side == "LEFT" ? tension : 0f);
        _right.SetTension(side == "RIGHT" ? tension : 0f);
    }

    internal void Sway(float time)
    {
        _left.Sway(Mathf.DegToRad(2.5f) * Mathf.Sin(time * 1.3f));
        _right.Sway(Mathf.DegToRad(2.5f) * Mathf.Sin(time * 1.3f + 1.7f));
    }

    internal void DropPendant(bool left) => (left ? _left : _right).Drop();
}

// A pendant hung from a beam tip: a gold medallion framed by a crescent or sun rays, showing
// that Pan's points. Its bottom is where the suspension line starts.
internal sealed partial class LibraPendantVisual : Node2D
{
    private const float Radius = 21f;
    private static readonly Color Outline = new("533724");
    private static readonly Color Gold = new("e8b94f");
    private static readonly Color HighlightGold = new("fff2b0");
    private static readonly Color Silver = new("dfe6f7");
    private static readonly Color Warning = new("ff765e");

    private readonly bool _moon;
    private readonly Label _label;
    private float _tension;
    private bool _dropped;

    public LibraPendantVisual(bool moon)
    {
        _moon = moon;
        Name = moon ? "MoonPendant" : "SunPendant";
        _label = new Label
        {
            Name = "Points",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Size = new Vector2(60f, 44f),
            Position = new Vector2(-30f, -22f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _label.AddThemeFontSizeOverride("font_size", 28);
        _label.AddThemeColorOverride("font_outline_color", new Color("1e120a"));
        _label.AddThemeConstantOverride("outline_size", 8);
        AddChild(_label);
        SetPoints(5);
    }

    internal Vector2 LineAnchorGlobal => ToGlobal(new Vector2(0f, Radius + 2f));

    internal void Sway(float angle)
    {
        if (!_dropped)
            Rotation = angle;
    }

    // Its Pan is gone: it comes off the beam and is lost in the dark. The tween is its own, so it also
    // ends when the combat does.
    internal void Drop()
    {
        if (_dropped)
            return;
        _dropped = true;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "position:y", Position.Y + 330f, 0.62f)
            .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad).SetDelay(0.1f);
        tween.TweenProperty(this, "rotation", _moon ? -1.9f : 1.9f, 0.62f).SetDelay(0.1f);
        tween.TweenProperty(this, "modulate:a", 0f, 0.3f).SetDelay(0.42f);
    }

    internal void SetPoints(int points) => _label.Text = points.ToString();

    internal void SetTension(float tension)
    {
        if (Mathf.IsEqualApprox(tension, _tension) && _label.HasThemeColorOverride("font_color"))
            return;
        _tension = tension;
        _label.AddThemeColorOverride("font_color", HighlightGold.Lerp(Warning, tension));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var center = Vector2.Zero;
        if (_moon)
            DrawCrescent(center);
        else
            DrawRays(center);

        var rim = Gold.Lerp(Warning, _tension * 0.7f);
        DrawCircle(center, Radius + 2.5f, Outline);
        DrawCircle(center, Radius, rim);
        DrawArc(center, Radius - 1.5f, Mathf.Pi * 1.1f, Mathf.Pi * 1.7f, 12, HighlightGold, 2f, antialiased: true);
        DrawCircle(center, Radius - 4.5f, _moon ? new Color("1d2a4a") : new Color("4a160c"));
    }

    private void DrawCrescent(Vector2 center)
    {
        const int Steps = 20;
        var points = new List<Vector2>();
        for (var i = 0; i <= Steps; i++)
            points.Add(center + Vector2.FromAngle(Mathf.Lerp(Mathf.Pi * 0.55f, Mathf.Pi * 1.45f, (float)i / Steps)) * (Radius + 11f));
        var inner = center + new Vector2(5f, 0f);
        for (var i = Steps; i >= 0; i--)
            points.Add(inner + Vector2.FromAngle(Mathf.Lerp(Mathf.Pi * 0.6f, Mathf.Pi * 1.4f, (float)i / Steps)) * (Radius + 2f));
        var shape = points.ToArray();
        DrawPolyline([.. shape, shape[0]], Outline, 3f, antialiased: true);
        DrawColoredPolygon(shape, Silver);
    }

    private void DrawRays(Vector2 center)
    {
        for (var i = 0; i < 12; i++)
        {
            var angle = Mathf.Tau * i / 12f + Mathf.Pi / 12f;
            var length = i % 2 == 0 ? 14f : 8f;
            var direction = Vector2.FromAngle(angle);
            var normal = new Vector2(-direction.Y, direction.X);
            var baseCenter = center + direction * (Radius - 1f);
            Vector2[] ray = [baseCenter + normal * 4.5f, center + direction * (Radius + length), baseCenter - normal * 4.5f];
            Vector2[] rayOutline = [baseCenter + normal * 6.5f, center + direction * (Radius + length + 2.5f), baseCenter - normal * 6.5f];
            DrawColoredPolygon(rayOutline, Outline);
            DrawColoredPolygon(ray, Gold.Lightened(0.15f));
        }
    }
}
