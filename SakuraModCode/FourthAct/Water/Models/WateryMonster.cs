using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SakuraMod.SakuraModCode.Extensions;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.FourthAct.Water.Intents;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Character;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Water.Models;

public sealed class WateryMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove TidalDrawMove = new("TIDAL_DRAW", new(FourthActElement.Water, Cue.TidalPull,
        Cue.BluntHit, null, Fx.TidalDrain, RigClip: "TidalDraw"));
    private static readonly FourthActMove WaterDragonMove = new("WATER_DRAGON", new(FourthActElement.Water,
        Cue.WaterEruption, Cue.HeavyHit, null, Fx.DragonSplash,
        Shake: ShakeStrength.Medium, RigClip: "WaterDragon"));
    // The echo starts at the first hit: no second cast cue, no second charge.
    private static readonly FourthActMove DragonEchoMove = new("DRAGON_ECHO",
        WaterDragonMove.Presentation with { CastCue = null, Charge = false, RigClip = "DragonEcho" });
    private static readonly FourthActMove FloodMove = new("FLOOD", new(FourthActElement.Water, Cue.WaterStomp,
        Cue.HeavyHit, null, Fx.FloodSurge, ImpactAnchor: FourthActFxAnchor.Feet, Shake: ShakeStrength.Weak, RigClip: "Flood"));

    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/water/watery/actor.tscn";
    internal override float DissolveDuration => 64 / 24f;
    internal override FourthActElement Element => FourthActElement.Water;
    internal override FourthActFxId? Ambient => FourthActFxId.WaterSurface;
    internal override IReadOnlyList<FourthActMove> Moves => [TidalDrawMove, WaterDragonMove, DragonEchoMove, FloodMove];

    public const int BaseHp = 620, ToughHp = 655;
    public const int TidalMinimum = 14, TidalMaximum = 18, DeadlyTidalMinimum = 16, DeadlyTidalMaximum = 20;
    public const int DragonDamage = 27, DeadlyDragonDamage = 30, FloodDamage = 14, DeadlyFloodDamage = 17;
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    protected override string StandeeLabel => "The Watery";
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<WaterSovereigntyPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
        await PowerCmd.Apply<WaterReservoirPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var draw = new MoveState(TidalDrawMove.Id, TidalDraw, new TidalDrawIntent(() => CurrentTidal, () => TidalRange), new WaterBlockStealIntent());
        var dragon = new MoveState(WaterDragonMove.Id, WaterDragon, new SingleAttackIntent(() => CurrentDragon));
        var flood = new MoveState(FloodMove.Id, Flood, new SingleAttackIntent(() => CurrentFlood), new DefendIntent());
        draw.FollowUpState = dragon; dragon.FollowUpState = flood; flood.FollowUpState = draw;
        return new MonsterMoveStateMachine([draw, dragon, flood], draw);
    }
    private (int Minimum, int Maximum) TidalRange =>
        (CurrentTidalMinimum, CurrentTidalMaximum);
    private int CurrentTidalMinimum =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyTidalMinimum, TidalMinimum);
    private int CurrentTidalMaximum =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyTidalMaximum, TidalMaximum);
    private int CurrentTidal => WaterEnemyRules.RollTidalDamage(
        CombatState.RunState.Rng.Seed,
        Creature.CombatId ?? 0,
        CombatState.RoundNumber,
        TidalRange.Minimum,
        TidalRange.Maximum);
    private int CurrentDragon => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyDragonDamage, DragonDamage);
    private int CurrentFlood => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyFloodDamage, FloodDamage);
    // The reservoir is the dragon's follow-up damage: the water on the floor rises and the rim
    // brightens as it fills (full at 30 and 20 water). With none stored the floor is dry.
    internal override float AmbientLevel => Mathf.Min(1f, ReservoirTotal / 30f);
    internal override float StandeeStateGlow => Mathf.Min(1f, ReservoirTotal / 20f);
    private FourthActRigActor? Rig => FourthActRigActor.Find(Creature.GetCreatureNode());
    private int ReservoirTotal => Creature.GetPower<WaterReservoirPower>()?.Total ?? 0;
    private WaterReservoirPower Reservoir => Creature.GetPower<WaterReservoirPower>()
        ?? throw new InvalidOperationException("Watery requires its Reservoir power.");
    private async Task TidalDraw(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(CurrentTidal).FromMonster(this));
        foreach (var target in CombatState.Players.Select(static p => p.Creature).Where(static c => c.IsAlive))
        {
            var removed = target.Block;
            // The whirlpool goes home as a stream, thicker for the block it carries (full at 20).
            if (!TestMode.IsOn && target.GetCreatureNode() is { } struck)
                Rig?.Send("draw_back", struck.VfxSpawnPosition, Mathf.Min(1f, removed / 20f));
            await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), target, removed, Creature);
            Reservoir.Add(target, removed);
        }
    }

    private async Task WaterDragon(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(CurrentDragon).FromMonster(this));
        foreach (var target in CombatState.Players.Select(static p => p.Creature).Where(static c => c.IsAlive).ToList())
        {
            var water = Reservoir.For(target);
            if (water <= 0) continue;
            var command = DamageCmd.Attack(water).FromMonster(this).TargetingFiltered([target]);
            // The rig's next dragon is as big as the water it is made of (full at 20).
            if (!TestMode.IsOn)
                Rig?.Send("store", Mathf.Min(1f, water / 20f));
            await AttackAsync(DragonEchoMove.Id, command, aim: target);
            var unblocked = command.Results.SelectMany(static hit => hit).Sum(static result => result.UnblockedDamage);
            Reservoir.Consume(target, unblocked);
        }
    }

    private async Task Flood(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(CurrentFlood).FromMonster(this));
        // What she had stored rolls home and stands up around her (full at 30).
        var stored = CombatState.Players.Select(static p => p.Creature).Where(static c => c.IsAlive).Sum(Reservoir.For);
        if (!TestMode.IsOn && stored > 0)
            Rig?.Send("gather", Mathf.Min(1f, stored / 30f));
        foreach (var target in CombatState.Players.Select(static p => p.Creature).Where(static c => c.IsAlive).ToList())
        {
            var water = Reservoir.For(target);
            if (water <= 0) continue;
            await CreatureCmd.GainBlock(Creature, water, SakuraPowerValueProps.Block, null, false);
            Reservoir.Consume(target, water);
        }
    }
}
