using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Fire.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;

public sealed class SwordEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override IReadOnlyList<Type> MonsterTypes => [typeof(SwordMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("CENTER", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.FireTokyoTower;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<SwordMonster>().ToMutable(), "CENTER")];
}

public sealed class LibraEncounter() : FourthActEncounterTemplate(RoomType.Elite)
{
    public override bool FullyCenterPlayers => true;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(LibraPanMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout =>
        [("LEFT", new(400, 700)), ("RIGHT", new(1464, 700))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.FireTokyoTower;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<LibraPanMonster>().ToMutable(), "LEFT"), (ModelDb.Monster<LibraPanMonster>().ToMutable(), "RIGHT")];
    protected override void ConfigureEncounterScene(Control root) =>
        root.AddChild(new LibraVisualController());
}

public sealed class FireyEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.FireBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(FireyMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("BOSS", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.FireTokyoTower;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<FireyMonster>().ToMutable(), "BOSS")];
}

public sealed class LightEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.LightBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(LightMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("BOSS", new(1450, 720))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.LightEternalDay;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<LightMonster>().ToMutable(), "BOSS")];
}
