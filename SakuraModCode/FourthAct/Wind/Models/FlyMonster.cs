using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using SakuraMod.SakuraModCode.FourthAct.Visuals;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Models;

public sealed class FlyMonster : WindMonsterTemplate
{
    private static readonly FourthActMove HighAttackMove = new("HIGH_ATTACK", new(FourthActElement.Wind,
        Cue.WindAttack, Cue.SlashHit, Fx.WindGather, ImpactCycle: [Fx.WindBladeA, Fx.WindBladeB], RigClip: "HighAttack"));
    private static readonly FourthActMove DiveMove = new("DIVE", new(FourthActElement.Wind, Cue.HeavyWindAttack,
        Cue.HeavyHit, Fx.DiveSpiral, Fx.DiveImpact, ImpactAnchor: FourthActFxAnchor.Feet, Shake: ShakeStrength.Medium, RigClip: "Dive"));
    private static readonly FourthActMove TakeoffMove = new("TAKEOFF", new(FourthActElement.Wind, Cue.WindTakeoff,
        CastFx: Fx.UpdraftLift, Charge: false, CastAnchor: FourthActFxAnchor.Feet, RigClip: "Takeoff"));

    internal override FourthActElement Element => FourthActElement.Wind;
    internal override FourthActFxId? Ambient => FourthActFxId.SoarCurrents;
    internal override IReadOnlyList<FourthActMove> Moves => [HighAttackMove, DiveMove, TakeoffMove];

    public const int BaseHp = 300;
    public const int ToughHp = 320;
    public const int BaseHighAttackDamage = 8;
    public const int DeadlyHighAttackDamage = 9;
    public const int HighAttackHits = 3;
    public const int BaseDiveDamage = 36;
    public const int DeadlyDiveDamage = 42;

    protected override string StandeePath => WindEnemyAssets.FlyAirborne;
    protected override string StandeeLabel => "Fly";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/wind/fly/actor.tscn";
    internal override float DissolveDuration => 40 / 24f;

    // Only loaded by the sprite fallback if the rig cannot be attached.
    internal override IReadOnlyList<string> SwapTextures { get; } =
        [WindEnemyAssets.FlyGrounded, .. WindEnemyAssets.FlyTransitionFrames];
    protected override IEnumerable<AbstractIntent> DeclaredIntents =>
    [
        new MultiAttackIntent(BaseHighAttackDamage, HighAttackHits),
        new SingleAttackIntent(BaseDiveDamage),
        new BuffIntent()
    ];

    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;

    // The soaring currents show only while it is airborne.
    internal override float AmbientLevel => Creature.GetPower<SoarPower>() is null ? 0f : 1f;

    public int HighAttackDamage =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyHighAttackDamage, BaseHighAttackDamage);
    public int DiveDamage =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyDiveDamage, BaseDiveDamage);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<SoarPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var highAttack = new MoveState(
            HighAttackMove.Id,
            HighAttack,
            new MultiAttackIntent(HighAttackDamage, HighAttackHits));
        var dive = new MoveState(DiveMove.Id, Dive, new SingleAttackIntent(() => DiveDamage));
        var takeoff = new MoveState(TakeoffMove.Id, Takeoff, new BuffIntent());
        highAttack.FollowUpState = dive;
        dive.FollowUpState = takeoff;
        takeoff.FollowUpState = highAttack;
        return new MonsterMoveStateMachine([highAttack, dive, takeoff], highAttack);
    }

    private Task HighAttack(IReadOnlyList<Creature> targets) =>
        AttackAsync(
            DamageCmd.Attack(HighAttackDamage)
                .FromMonster(this)
                .WithHitCount(HighAttackHits));

    private async Task Dive(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(DiveDamage).FromMonster(this));
        FourthActEnemyAudio.Play(FourthActAudioCue.FlyLanding);
        if (FourthActRigActor.Find(Creature.GetCreatureNode()) is not null)
        {
            // From the beak strike to touchdown; instant mode skips the recovery wait.
            const float landing = (28 - 13) / 24f;
            await Cmd.CustomScaledWait(landing / 2, landing);
        }
        else
            await FourthActTextureSwapController.PlayFlyLandingAsync(Creature);
        await PowerCmd.Remove<SoarPower>(Creature);
    }

    private async Task Takeoff(IReadOnlyList<Creature> targets)
    {
        await PerformAsync(async () =>
        {
            await FourthActTextureSwapController.PlayFlyTakeoffAsync(Creature);
            await PowerCmd.Apply<SoarPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, false);
        });
    }
}
