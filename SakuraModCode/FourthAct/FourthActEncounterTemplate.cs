using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct;

// Every fourth-act encounter: a rewardless room of the fourth act whose scene is a slot
// layout over a programmatic background. Each encounter declares its monster types (summons
// included), which feed AllPossibleMonsters and monster registration alike.
public abstract class FourthActEncounterTemplate(RoomType roomType) : ModEncounterTemplate, ISakuraCombatBackgroundOwner
{
    public abstract IReadOnlyList<Type> MonsterTypes { get; }
    protected abstract IReadOnlyList<(string Name, Vector2 Position)> SlotLayout { get; }
    internal abstract SakuraCombatBackground CombatBackground { get; }
    SakuraCombatBackground ISakuraCombatBackgroundOwner.CombatBackground => CombatBackground;

    public sealed override RoomType RoomType => roomType;
    public sealed override bool ShouldGiveRewards => false;
    public sealed override bool IsValidForAct(ActModel act) => act is SakuraFourthAct;
    public sealed override IReadOnlyList<string> Slots => SlotLayout.Select(static slot => slot.Name).ToArray();

    public sealed override IEnumerable<MonsterModel> AllPossibleMonsters =>
        MonsterTypes.Select(static type => ModelDb.GetById<MonsterModel>(ModelDb.GetId(type)));

    protected sealed override bool SuppliesEncounterCombatSceneFromFactory => true;
    protected sealed override bool UseProgrammaticCombatBackground => true;

    protected sealed override BackgroundAssets? BuildProgrammaticCombatBackground(ActModel parentAct, Rng rng) =>
        CombatBackground.Create();

    protected sealed override Control TryCreateEncounterCombatScene()
    {
        var root = new Control
        {
            Name = "FourthActEncounterSlots",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(1920f, 1080f)
        };
        foreach (var (name, position) in SlotLayout)
            root.AddChild(new Marker2D { Name = name, Position = position + CombatBackground.EnemyOffset });
        ConfigureEncounterScene(root);
        return root;
    }

    // Encounter-level visuals that outlive any one creature (ADR 0039: Libra's assembly).
    protected virtual void ConfigureEncounterScene(Control root) { }
}
