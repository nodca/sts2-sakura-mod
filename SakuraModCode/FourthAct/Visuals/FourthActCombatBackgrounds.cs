using Godot;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals;

public static class FourthActCombatBackgrounds
{
    public const string MainScenePath =
        "res://scenes/backgrounds/glory/glory_background.tscn";
    public const string WindRooftopLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/rooftop/rooftop_base.tscn";
    public const string WindRooftopTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/rooftop/rooftop_base.png";
    public const string WaterAquariumLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/aquarium/aquarium_base.tscn";
    public const string WaterAquariumTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/aquarium/aquarium_base.png";
    public const string WaterAquariumVideoPath =
        "res://SakuraMod/videos/fourth_act/aquarium_tank.ogv";
    public const string WaterAquariumMaskPath =
        "res://SakuraMod/images/backgrounds/fourth_act/aquarium/aquarium_tank_mask.png";
    public const string WaterAquariumShaderPath =
        "res://SakuraMod/shaders/fourth_act/aquarium_video_mask.gdshader";
    public const string FireTokyoTowerLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/tokyo_tower/tokyo_tower_base.tscn";
    public const string FireTokyoTowerTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/tokyo_tower/tokyo_tower_base.png";
    public const string LightEternalDayLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/light_eternal_day/light_eternal_day_base.tscn";
    public const string LightEternalDayTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/light_eternal_day/light_eternal_day_base.png";
    public const string LightEternalDayEmpoweredPath =
        "res://SakuraMod/images/backgrounds/fourth_act/light_eternal_day/empowered.png";
    public const string LightEternalDayForegroundMaskPath =
        "res://SakuraMod/images/backgrounds/fourth_act/light_eternal_day/foreground_mask.png";
    public const string LightEternalDaySunPath =
        "res://SakuraMod/images/backgrounds/fourth_act/light_eternal_day/sun.png";
    public const string LightEternalDayShaderPath =
        "res://SakuraMod/shaders/fourth_act/light_eternal_day.gdshader";
    public const string LightEternalDaySunShaderPath =
        "res://SakuraMod/shaders/fourth_act/light_eternal_day_sun.gdshader";
    public const string EarthPenguinParkLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/penguin_park/penguin_park_base.tscn";
    public const string EarthPenguinParkTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/penguin_park/penguin_park_base.png";
    public const string EternalNightOverlayNodeName = "EternalNightOverlay";
    public const string EternalNightProgressParameterName = "night_progress";
    public const string DarkShrineLayerPath =
        "res://SakuraMod/scenes/backgrounds/fourth_act/tsukimine_shrine/eclipse.tscn";
    public const string EclipsePetalTexturePath =
        "res://SakuraMod/images/backgrounds/fourth_act/tsukimine_shrine/eclipse/petal.png";
    public const string EclipseShaderPath = "res://SakuraMod/shaders/fourth_act/tsukimine_eclipse.gdshader";
    public static IReadOnlyList<string> DarkShrineLayers { get; } = [DarkShrineLayerPath];

    public static IReadOnlyList<string> WindRooftopLayers { get; } = [WindRooftopLayerPath];
    public static IReadOnlyList<string> WaterAquariumLayers { get; } = [WaterAquariumLayerPath];
    public static IReadOnlyList<string> FireTokyoTowerLayers { get; } = [FireTokyoTowerLayerPath];
    public static IReadOnlyList<string> LightEternalDayLayers { get; } = [LightEternalDayLayerPath];
    public static IReadOnlyList<string> EarthPenguinParkLayers { get; } = [EarthPenguinParkLayerPath];

    internal static SakuraCombatBackground WindRooftop { get; } =
        new(WindRooftopLayers, StaticCombatBackgroundVisuals.RooftopPaintingNodeName, StaticCombatBackgroundVisuals.Attach)
        {
            EnemyOffset = new Vector2(80f, 110f),
            AllyOffset = new Vector2(0f, 110f)
        };

    internal static SakuraCombatBackground WaterAquarium { get; } =
        new(WaterAquariumLayers, WaterAquariumVisuals.PaintingNodeName, WaterAquariumVisuals.Attach);

    internal static SakuraCombatBackground FireTokyoTower { get; } =
        new(FireTokyoTowerLayers, StaticCombatBackgroundVisuals.FireTokyoTowerPaintingNodeName,
            static (painting, room, background) =>
            {
                StaticCombatBackgroundVisuals.Attach(painting, room, background);
                TokyoTowerPetalVisuals.Attach(painting);
            });

    internal static SakuraCombatBackground LightEternalDay { get; } =
        new(LightEternalDayLayers, StaticCombatBackgroundVisuals.LightPaintingNodeName,
            static (painting, room, background) =>
            {
                StaticCombatBackgroundVisuals.Attach(painting, room, background);
                LightEternalDayVisuals.Attach(painting, room);
            });

    internal static SakuraCombatBackground EarthPenguinPark { get; } =
        new(EarthPenguinParkLayers, StaticCombatBackgroundVisuals.EarthPenguinParkPaintingNodeName,
            StaticCombatBackgroundVisuals.Attach);

    // The eclipse overlay binds through FourthActCombatFeedbackVisuals; nothing mounts here.
    internal static SakuraCombatBackground DarkShrine { get; } = new(DarkShrineLayers);
}
