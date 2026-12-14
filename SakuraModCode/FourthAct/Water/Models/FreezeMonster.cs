using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Powers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using SakuraMod.SakuraModCode.Character;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Water.Models;

public sealed class FreezeMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove HeavyStrikeMove = new("HEAVY_STRIKE", new(FourthActElement.Ice,
        Cue.FrostCast, Cue.HeavyHit, Fx.IceGather, ImpactCycle: [Fx.IceSpikeA, Fx.IceSpikeB]));
    private static readonly FourthActMove ColdBlowMove = new("COLD_BLOW", new(FourthActElement.Ice, Cue.FrostCast,
        Cue.BluntHit, Fx.FrostGather, Fx.FrostBlast));
    private static readonly FourthActMove IceFormationMove = new("ICE_FORMATION", new(FourthActElement.Ice,
        Cue.IceForm, ImpactFx: Fx.IceWall, ImpactAnchor: FourthActFxAnchor.Feet));

    internal override FourthActElement Element => FourthActElement.Ice;
    internal override FourthActFxId? Ambient => FourthActFxId.FrostMist;
    internal override IReadOnlyList<FourthActMove> Moves => [HeavyStrikeMove, ColdBlowMove, IceFormationMove];

    private bool _isHeavyStriking;

    public const int BaseHp = 350, ToughHp = 370, HeavyDamage = 7, DeadlyHeavyDamage = 8, HeavyHits = 4;
    public const int ColdDamage = 14, DeadlyColdDamage = 16, ColdBlock = 8, IceBlock = 18, DeadlyIceBlock = 20;
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    public override string? CustomVisualsPath => WaterEnemyAssets.Freeze;
    // Vanilla's stone-bodied Skulking Colony pairs this hurt cry with the same Stone impact.
    public override string? HurtSfx => "event:/sfx/enemy/enemy_attacks/skulking_colony/skulking_colony_hurt";
    protected override string StandeeLabel => "The Freeze";
    protected override IEnumerable<string> MonsterAssetPaths => [WaterEnemyAssets.Freeze, FreezeActor.Scene];
    internal override float DissolveDuration => (60 - 6) / 24f;

    protected override NCreatureVisuals? CreateStandee()
    {
        var visuals = base.CreateStandee();
        if (visuals is not null)
            FreezeActor.Attach(visuals);
        return visuals;
    }

    internal override bool TryPlayStandeeHit(NCreature node)
    {
        FreezeActor.Find(node)?.Begin("Hit");
        return false; // Keep the element flash, even during a retaliatory hit.
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var heavy = new MoveState(HeavyStrikeMove.Id, Heavy, new MultiAttackIntent(CurrentHeavyDamage, HeavyHits), new DebuffIntent());
        var cold = new MoveState(ColdBlowMove.Id, Cold, new SingleAttackIntent(() => CurrentColdDamage), new DefendIntent());
        var ice = new MoveState(IceFormationMove.Id, Ice, new DefendIntent(), new DebuffIntent());
        heavy.FollowUpState = cold; cold.FollowUpState = ice; ice.FollowUpState = heavy;
        return new MonsterMoveStateMachine([heavy, cold, ice], heavy);
    }
    private int CurrentHeavyDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyHeavyDamage, HeavyDamage);
    private int CurrentColdDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyColdDamage, ColdDamage);
    private async Task Heavy(IReadOnlyList<Creature> targets)
    {
        _isHeavyStriking = true;
        try
        {
            await AttackAsync(DamageCmd.Attack(CurrentHeavyDamage).FromMonster(this).WithHitCount(HeavyHits));
        }
        finally
        {
            _isHeavyStriking = false;
        }
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (_isHeavyStriking && dealer == Creature && target.IsPlayer && result.UnblockedDamage > 0)
            await PowerCmd.Apply<SakuraFrostbitePower>(choiceContext, target, 1, Creature, null, false);
    }
    private async Task Cold(IReadOnlyList<Creature> targets) { await AttackAsync(DamageCmd.Attack(CurrentColdDamage).FromMonster(this)); await CreatureCmd.GainBlock(Creature, ColdBlock, ValueProp.Move, null, false); }
    private Task Ice(IReadOnlyList<Creature> targets) => PerformAsync(async () =>
    {
        await CreatureCmd.GainBlock(Creature, AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyIceBlock, IceBlock), ValueProp.Move, null, false);
        await PowerCmd.Apply<SakuraFrostbitePower>(
            new ThrowingPlayerChoiceContext(),
            CombatState.Players.Where(static player => player.Creature.IsAlive).Select(static player => player.Creature),
            1,
            Creature,
            null,
            false);
    }, [Creature]);
}
