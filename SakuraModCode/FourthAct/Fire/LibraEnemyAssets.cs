using SakuraMod.SakuraModCode.Extensions;

namespace SakuraMod.SakuraModCode.FourthAct.Fire;

public static class LibraEnemyAssets
{
    private const string Root = "monsters/fourth_act/libra";

    public const float CentralScale = 0.36f;
    public const float MoonScale = 0.46f;
    public const float SunScale = 0.42f;
    public const float MoonWidth = 968f;
    public const float MoonHeight = 1012f;
    public const float SunWidth = 1160f;
    public const float SunHeight = 1244f;
    // Transparent margin baked around the Pan art so the standee shader's outer glow fades out
    // before the texture edge instead of being clipped into a visible rectangle.
    public const int PanGlowPadding = 64;

    public static string Central => $"{Root}/central.png".ImagePath();
    public static string Beam => $"{Root}/beam.png".ImagePath();
    public static string Moon => $"{Root}/moon.png".ImagePath();
    public static string Sun => $"{Root}/sun.png".ImagePath();

    public static IReadOnlyList<string> All { get; } = [Central, Moon, Sun, Beam];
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
