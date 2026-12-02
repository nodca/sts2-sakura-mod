using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Water.Encounters;

public sealed class FreezeEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(FreezeMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450, 740))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WaterAquarium;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<FreezeMonster>().ToMutable(), "CENTER")];
}

public sealed class RainEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(RainMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450, 740))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WaterAquarium;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<RainMonster>().ToMutable(), "CENTER")];
}

public sealed class WateryEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.WaterBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(WateryMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("BOSS", new(1450, 710))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.WaterAquarium;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<WateryMonster>().ToMutable(), "BOSS")];
}
