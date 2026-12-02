using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Earth.Models;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;

public sealed class ShadowEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(ShadowMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.EarthPenguinPark;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<ShadowMonster>().ToMutable(), "CENTER")];
}

public sealed class WoodEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(WoodMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.EarthPenguinPark;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<WoodMonster>().ToMutable(), "CENTER")];
}

public sealed class EarthyEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.EarthBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(EarthyMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("BOSS", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.EarthPenguinPark;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<EarthyMonster>().ToMutable(), "BOSS")];
}
