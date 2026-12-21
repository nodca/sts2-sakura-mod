using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Models;

public abstract class WindAttendantMonster : WindMonsterTemplate
{
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }
}

public sealed class DashMonster : WindAttendantMonster
{
    private static readonly FourthActMove DashMove = new("DASH", new(FourthActElement.Wind, Cue.WindAttack,
        Cue.SlashHit, Fx.DashAfterimage, Fx.DashSlash, RigClip: "Pounce"));

    internal override FourthActElement Element => FourthActElement.Wind;
    internal override IReadOnlyList<FourthActMove> Moves => [DashMove];

    public const int BaseHp = 90;
    public const int ToughHp = 95;
    public const int BaseDamage = 8;
    public const int DeadlyDamage = 10;
    public const int BaseGrowth = 3;
    public const int DeadlyGrowth = 4;
    private int _growth;

    protected override string StandeePath => WindEnemyAssets.Dash;
    protected override string StandeeLabel => "Dash";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/wind/dash/actor.tscn";
    internal override float DissolveDuration => 36 / 24f;
    protected override IEnumerable<AbstractIntent> DeclaredIntents => [new SingleAttackIntent(BaseDamage)];
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    public int Damage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyDamage, BaseDamage) + _growth;
    public int Growth => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyGrowth, BaseGrowth);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var dash = new MoveState(DashMove.Id, Attack, new SingleAttackIntent(() => Damage));
        dash.FollowUpState = dash;
        return new MonsterMoveStateMachine([dash], dash);
    }

    private async Task Attack(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(Damage).FromMonster(this));
        _growth += Growth;
    }
}

public sealed class FloatMonster : WindAttendantMonster
{
    private static readonly FourthActMove FloatMove = new("FLOAT", new(FourthActElement.Wind, Cue.Buff,
        ImpactFx: Fx.FloatGuard, TravelFx: Fx.FloatUpdraft, RigClip: "Updraft"));

    // Float passes Windy as the target: the updraft flies there and the guard lands on it.
    internal override FourthActElement Element => FourthActElement.Wind;
    internal override IReadOnlyList<FourthActMove> Moves => [FloatMove];

    public const int BaseHp = 85;
    public const int ToughHp = 90;
    public const int BlockPerDraw = 2;

    protected override string StandeePath => WindEnemyAssets.Float;
    protected override string StandeeLabel => "Float";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/wind/float/actor.tscn";
    internal override float DissolveDuration => 36 / 24f;
    protected override IEnumerable<AbstractIntent> DeclaredIntents => [new DefendIntent()];
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<FloatDrawCounterPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var floatMove = new MoveState(FloatMove.Id, GrantBlock, new DefendIntent());
        floatMove.FollowUpState = floatMove;
        return new MonsterMoveStateMachine([floatMove], floatMove);
    }

    private async Task GrantBlock(IReadOnlyList<Creature> targets)
    {
        var counter = Creature.GetPower<FloatDrawCounterPower>();
        var windy = CombatState.Enemies.FirstOrDefault(static enemy => enemy.IsAlive && enemy.Monster is WindyMonster);
        if (counter is null || windy is null)
            return;

        await PerformAsync(async () =>
        {
            await CreatureCmd.GainBlock(windy, counter.DrawCount * BlockPerDraw, ValueProp.Move, null, false);
            counter.Reset();
        }, [windy]);
    }
}

public sealed class SleepMonster : WindAttendantMonster
{
    private static readonly FourthActMove SleepMove = new("SLEEP", new(FourthActElement.Wind, Cue.SleepCast,
        CastFx: Fx.SleepDust, RigClip: "Lullaby"));

    internal override FourthActElement Element => FourthActElement.Wind;
    internal override IReadOnlyList<FourthActFxId> PowerFx => [FourthActFxId.SleepPowder];
    internal override IReadOnlyList<FourthActMove> Moves => [SleepMove];

    public const int BaseHp = 75;
    public const int ToughHp = 80;

    protected override string StandeePath => WindEnemyAssets.Sleep;
    protected override string StandeeLabel => "Sleep";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/actor.tscn";
    internal override float DissolveDuration => 48 / 24f;
    protected override IEnumerable<AbstractIntent> DeclaredIntents => [new CardDebuffIntent()];
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var sleep = new MoveState(SleepMove.Id, ArmSleep, new CardDebuffIntent());
        sleep.FollowUpState = sleep;
        return new MonsterMoveStateMachine([sleep], sleep);
    }

    private async Task ArmSleep(IReadOnlyList<Creature> targets)
    {
        await PerformAsync(async () =>
        {
            foreach (var target in targets.Where(static target => target.IsAlive))
                await PowerCmd.Apply<WindSleepSelectionPower>(
                    new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
        });
    }
}
