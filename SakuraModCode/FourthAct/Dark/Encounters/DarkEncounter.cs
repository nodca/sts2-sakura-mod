using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Dark.Models;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;

public sealed class DarkEncounter() : FourthActEncounterTemplate(RoomType.Boss)
{
    public override EncounterAssetProfile AssetProfile => FourthActEncounterAssets.DarkBoss;
    public override string BossNodePath => AssetProfile.BossNodeSpinePath!;
    public override IReadOnlyList<Type> MonsterTypes => [typeof(DarkMonster)];
    protected override IReadOnlyList<(string Name, Vector2 Position)> SlotLayout => [("BOSS", new(1480f, 710f))];
    internal override SakuraCombatBackground CombatBackground => FourthActCombatBackgrounds.DarkShrine;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<DarkMonster>().ToMutable(), "BOSS")];
}
