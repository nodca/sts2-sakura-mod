using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;

public sealed class FlyEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(FlyMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450f, 740f))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WindRooftop;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<FlyMonster>().ToMutable(), "CENTER")];
}

public sealed class IllusionEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(IllusionMonster), typeof(IllusionProjectionMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout =>
    [
        ("LEFT", new(1120f, 740f)),
        ("CENTER", new(1420f, 700f)),
        ("RIGHT", new(1720f, 740f))
    ];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WindRooftop;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
    [
        (ModelDb.Monster<IllusionProjectionMonster>().ToMutable(), "LEFT"),
        (ModelDb.Monster<IllusionMonster>().ToMutable(), "CENTER"),
        (ModelDb.Monster<IllusionProjectionMonster>().ToMutable(), "RIGHT")
    ];
}

public sealed class WindyEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.WindBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes =>
        [typeof(WindyMonster), typeof(DashMonster), typeof(FloatMonster), typeof(SleepMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout =>
        [("ATTENDANT", new(1120f, 740f)), ("BOSS", new(1480f, 710f))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WindRooftop;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<WindyMonster>().ToMutable(), "BOSS")];
}
