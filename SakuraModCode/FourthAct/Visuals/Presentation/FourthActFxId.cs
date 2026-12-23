using System.Text;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

// One scene per id under scenes/vfx/fourth_act/<group>/. Element impacts are the floor every
// attack falls back to; route tasks add their own ids (casts, signature moves) beside them.
internal enum FourthActFxId
{
    WindImpact,
    WaterImpact,
    IceImpact,
    LightImpact,
    BladeImpact,
    EarthImpact,
    WoodImpact,
    DarkImpact,

    // Fire / Light route.
    SwordSlash,
    SwordCutDown,
    SwordCutUp,
    LibraMoonReap,
    LibraSunPierce,
    BreathLash,
    ArsonKindling,
    FireballBlastSmall,
    FireballBlastMedium,
    FireballBlastLarge,
    FireHeatHaze,
    Dazzle,
    Grace,
    Illumination,

    // Earth route.
    ShadowClaw,
    ShadowMaw,
    ShadowPool,
    RootSnare,
    FallingLeaves,
    Fissure,
    RockShatter,
    LandslideCrush,
    CardBurial,
    SovereignVeins,

    // Water route.
    IceLance,
    FrostBloom,
    FrostGround,
    DownpourSplash,
    Drench,
    FloodCrash,
    RainFall,
    TidalDrain,
    DragonSplash,
    FloodSurge,
    WaterSurface,

    // Wind route.
    GaleCutDown,
    GaleCutUp,
    GaleCutSpin,
    FeatherCutDown,
    FeatherCutUp,
    FeatherCutCross,
    DiveImpact,
    MirageMirror,
    MirageShatter,
    LureFloor,
    LureCollapse,
    GustBurst,
    TornadoHit,
    BindCoil,
    BindReturn,
    WindWallShield,
    WindWallDeflect,
    GaleStreaks,
    DashSlash,
    FloatUpdraft,
    FloatGuard,
    SleepDust,
    SleepPowder,

    // Dark route.
    ShadowChains,
    NightCrescent,
    Totality,
    MicroLightMote,

    // The Nothing (Events/ClassicTheNothingMonster).
    NothingSphere,
    NothingRelease,
    NothingArcSeal,
    NothingErase,
    NothingEraseSmall,
    NothingBind
}

// Where on a creature an effect is placed.
internal enum FourthActFxAnchor
{
    Center,
    Head,
    Feet
}

internal static class FourthActFxScenes
{
    private const string Root = MainFile.ResPath + "/scenes/vfx/fourth_act";

    internal static string PathFor(FourthActFxId id) => $"{Root}/{GroupOf(id)}/{SnakeCase(id)}.tscn";

    private static string GroupOf(FourthActFxId id) => id switch
    {
        <= FourthActFxId.DarkImpact => "common",
        <= FourthActFxId.Illumination => "fire_light",
        <= FourthActFxId.SovereignVeins => "earth",
        <= FourthActFxId.WaterSurface => "water",
        <= FourthActFxId.SleepPowder => "wind",
        <= FourthActFxId.MicroLightMote => "dark",
        <= FourthActFxId.NothingBind => "the_nothing",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static string SnakeCase(FourthActFxId id)
    {
        var name = id.ToString();
        var builder = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            if (char.IsUpper(name[index]) && index > 0)
                builder.Append('_');
            builder.Append(char.ToLowerInvariant(name[index]));
        }

        return builder.ToString();
    }
}
