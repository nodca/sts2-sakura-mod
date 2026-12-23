namespace SakuraMod.SakuraModCode.FourthAct.Fire;

public static class LibraEnemyAssets
{
    public const float CentralScale = 0.36f;
    public const float MoonScale = 0.46f;
    public const float SunScale = 0.42f;
    public const float MoonWidth = 968f;
    public const float MoonHeight = 1012f;
    public const float SunWidth = 1160f;
    public const float SunHeight = 1244f;

    // The crest and the beam, drawn live. The Pans are a rig of their own.
    public const string ScaleScene = "res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/scale.tscn";
}

internal static class LibraVisualLayout
{
    internal const float CentralY = 288f;
    internal const float BeamScaleY = 0.3f;
    internal const float CentralPulse = 1.10f;
    internal const float CentralBob = 4f;

    internal static float TiltDegrees(int left, int right) =>
        Math.Clamp((right - left) * 0.4f, -4f, 4f);

    internal const float NeutralPanCenterY = 554f;
    internal const float IdealStep = 19f;
    // How hard the beam is thrown off its balance, in radians a second.
    internal const float HitJolt = 0.12f;
    internal const float StrikeJolt = 0.35f;
    internal const float HeavyStrikeJolt = 0.9f;
    // The far end of the beam flies up without a pendant, so only the near one has to stay clear of the HUD.
    internal const float PanLostJolt = 0.95f;
    // A dead pan meets the deck: LAND in libra/actor.gd.
    internal const float PanFallSeconds = 8 / 24f;
    // The points sit on the dial over the upper half of the crest's ring, this far out and up.
    internal const float DialReach = 451.44f * LibraEnemyAssets.CentralScale + 14.5f;
    // The furthest it then swings, from the spring in libra/scale.gd.
    internal static float ThrowDegrees(float jolt) => jolt * 0.0816f * 180f / MathF.PI;

    internal const float SafeTop = 190f;
    internal const float SafeBottom = 918f;
    internal const float PanVisualCenterOffsetY = -40f;

    internal static float PanCenterY(int points, float scaledVisibleHeight)
    {
        var halfHeight = scaledVisibleHeight * 0.5f;
        var minimum = SafeTop + halfHeight;
        var maximum = SafeBottom - halfHeight;
        return Math.Clamp(
            NeutralPanCenterY + (Math.Clamp(points, 0, 10) - 5) * IdealStep,
            minimum,
            maximum);
    }

    internal static float CreatureY(int points, float scaledVisibleHeight) =>
        PanCenterY(points, scaledVisibleHeight) - PanVisualCenterOffsetY;
}
