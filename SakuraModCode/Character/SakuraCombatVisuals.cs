using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using static SakuraMod.SakuraModCode.Character.SakuraStandeeVisuals;
using SakuraMod.SakuraModCode.Extensions;

namespace SakuraMod.SakuraModCode.Character;

internal static class SakuraCombatVisuals
{
    internal const string ChibiTextureFile = "charui/chibi_combat/sakura_clow_wand_body.png";
    internal const string RedCapeTextureFile = "charui/outfits/red_cape_standee.png";
    internal const string RedCapeChibiTextureFile = "charui/outfits/red_cape_chibi_standee.png";
    internal const string FrogRaincoatTextureFile = "charui/outfits/frog_raincoat_standee.png";
    internal const string FrogRaincoatChibiTextureFile =
        "charui/outfits/frog_raincoat_chibi_standee.png";
    internal const string PinkTransformationTextureFile = "charui/outfits/pink_transformation_standee.png";
    internal const string PinkTransformationChibiTextureFile =
        "charui/outfits/pink_transformation_chibi_standee.png";
    internal const string GrayTransformationTextureFile = "charui/outfits/gray_transformation_standee.png";
    internal const string GrayTransformationChibiTextureFile =
        "charui/outfits/gray_transformation_chibi_standee.png";

    private const float ChibiScale = 0.28f;
    private static readonly Vector2 ChibiVisualPosition = new(-10.56f, -174.08f);
    private static readonly Rect2 ChibiBounds = new(-132f, -353f, 264f, 354f);

    private const float RedCapeScale = 0.355f;
    private static readonly Vector2 RedCapeVisualPosition = new(0f, -208.25f);
    private static readonly Rect2 RedCapeBounds = new(-165.43f, -382.69f, 330.86f, 382.69f);

    private const float RedCapeChibiScale = 0.265f;
    private static readonly Vector2 RedCapeChibiVisualPosition = new(0f, -174.08f);
    private static readonly Rect2 RedCapeChibiBounds = new(-129.45f, -310.58f, 258.91f, 310.58f);

    private const float FrogRaincoatScale = 0.31f;
    private static readonly Vector2 FrogRaincoatVisualPosition = new(0f, -208.25f);
    private static readonly Rect2 FrogRaincoatBounds = new(-151.5f, -416.5f, 303f, 416.5f);

    private const float FrogRaincoatChibiScale = 0.265f;
    private static readonly Vector2 FrogRaincoatChibiVisualPosition = new(0f, -174.08f);
    private static readonly Rect2 FrogRaincoatChibiBounds =
        new(-122.19f, -325.16f, 244.38f, 325.16f);

    private const float PinkTransformationScale = 0.26f;
    private static readonly Vector2 PinkTransformationVisualPosition = new(0f, -208.25f);
    private static readonly Rect2 PinkTransformationBounds = new(-127.4f, -387.92f, 254.8f, 387.92f);

    private const float PinkTransformationChibiScale = 0.265f;
    private static readonly Vector2 PinkTransformationChibiVisualPosition = new(0f, -174.08f);
    private static readonly Rect2 PinkTransformationChibiBounds =
        new(-116.87f, -300.25f, 233.73f, 300.25f);

    internal static string ChibiVisualPath => ChibiTextureFile.ImagePath();
    internal static string RedCapeVisualPath => RedCapeTextureFile.ImagePath();
    internal static string RedCapeChibiVisualPath => RedCapeChibiTextureFile.ImagePath();
    internal static string FrogRaincoatVisualPath => FrogRaincoatTextureFile.ImagePath();
    internal static string FrogRaincoatChibiVisualPath => FrogRaincoatChibiTextureFile.ImagePath();
    internal static string PinkTransformationVisualPath => PinkTransformationTextureFile.ImagePath();
    internal static string PinkTransformationChibiVisualPath =>
        PinkTransformationChibiTextureFile.ImagePath();

    // Derive cosmetics without advancing gameplay RNG; saves and clients share the inputs.
    internal static bool UseGrayTransformation(string runSeed, ulong playerId) =>
        (StringHelper.GetDeterministicHashCode(
            FormattableString.Invariant($"sakura_costume_v1:{runSeed}:{playerId}")) & 1) == 0;

    internal static SakuraCombatVisualVariant ResolveVariant(
        bool useChibi, bool hasRedCape, bool hasFrogRaincoat, bool hasPinkTransformationCostume = false)
    {
        if (hasRedCape)
            return useChibi ? SakuraCombatVisualVariant.RedCapeChibi : SakuraCombatVisualVariant.RedCape;
        if (hasFrogRaincoat)
            return useChibi ? SakuraCombatVisualVariant.FrogRaincoatChibi : SakuraCombatVisualVariant.FrogRaincoat;
        if (hasPinkTransformationCostume)
            return useChibi ? SakuraCombatVisualVariant.PinkTransformationChibi : SakuraCombatVisualVariant.PinkTransformation;
        return useChibi ? SakuraCombatVisualVariant.Chibi : SakuraCombatVisualVariant.Standard;
    }

    internal static NCreatureVisuals CreateSelected(
        string standardVisualPath,
        bool useChibi,
        bool hasRedCape,
        bool hasFrogRaincoat,
        bool hasPinkTransformationCostume = false,
        bool useGrayTransformation = false) =>
        Create(SpecFor(ResolveVariant(useChibi, hasRedCape, hasFrogRaincoat, hasPinkTransformationCostume),
            standardVisualPath, useGrayTransformation));

    private static StandeeSpec SpecFor(SakuraCombatVisualVariant variant, string standardVisualPath, bool gray)
    {
        static StandeeSpec Outfit(string path, float scale, Vector2 position, Rect2 bounds, bool chibi) =>
            new(path, "Sakura costume", scale, position, bounds, position,
                new(0, chibi ? -393 : -456.5f), new(0, chibi ? -145 : -169), new(0, chibi ? -320 : -374));

        return variant switch
        {
            // The shoe soles are 698 source pixels below the rig origin.
            SakuraCombatVisualVariant.Standard => new(standardVisualPath, "Sakura Kinomoto", 0.25f,
                new(0, -22.56f - 698f * 0.25f), new(-100, -300, 200, 300), new(0, -160),
                new(0, -340), new(0, -130), new(0, -286), IdleMode.ClearDressRig),
            SakuraCombatVisualVariant.Chibi => new(ChibiVisualPath, "Sakura Kinomoto chibi", ChibiScale,
                ChibiVisualPosition, ChibiBounds, new(0, -176), new(0, -393), new(0, -145), new(0, -320), IdleMode.ChibiRig),
            SakuraCombatVisualVariant.RedCape => Outfit(
                RedCapeVisualPath,
                RedCapeScale, RedCapeVisualPosition, RedCapeBounds, chibi: false),
            SakuraCombatVisualVariant.RedCapeChibi => Outfit(
                RedCapeChibiVisualPath,
                RedCapeChibiScale, RedCapeChibiVisualPosition, RedCapeChibiBounds, chibi: true),
            SakuraCombatVisualVariant.FrogRaincoat => Outfit(
                FrogRaincoatVisualPath,
                FrogRaincoatScale, FrogRaincoatVisualPosition, FrogRaincoatBounds, chibi: false),
            SakuraCombatVisualVariant.FrogRaincoatChibi => Outfit(
                FrogRaincoatChibiVisualPath,
                FrogRaincoatChibiScale, FrogRaincoatChibiVisualPosition, FrogRaincoatChibiBounds, chibi: true),
            SakuraCombatVisualVariant.PinkTransformation => Outfit(
                gray ? GrayTransformationTextureFile.ImagePath() : PinkTransformationVisualPath,
                PinkTransformationScale, PinkTransformationVisualPosition, PinkTransformationBounds, chibi: false),
            SakuraCombatVisualVariant.PinkTransformationChibi => Outfit(
                gray ? GrayTransformationChibiTextureFile.ImagePath() : PinkTransformationChibiVisualPath,
                PinkTransformationChibiScale, PinkTransformationChibiVisualPosition, PinkTransformationChibiBounds, chibi: true),
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };
    }
}

internal enum SakuraCombatVisualVariant
{
    Standard,
    Chibi,
    RedCape,
    RedCapeChibi,
    FrogRaincoat,
    FrogRaincoatChibi,
    PinkTransformation,
    PinkTransformationChibi
}
