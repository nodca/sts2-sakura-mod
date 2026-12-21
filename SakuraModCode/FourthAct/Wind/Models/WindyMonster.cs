using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Wind.Intents;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Models;

public sealed class WindyMonster : WindMonsterTemplate
{
    // The first and second light attacks look the same.
    private static readonly FourthActMovePresentation Gusts = new FourthActMovePresentation(FourthActElement.Wind,
        Cue.WindAttack, Cue.SlashHit, Fx.GaleGather, ImpactCycle: [Fx.WindBladeA, Fx.WindBladeB], RigClip: "WindBlades");
    private static readonly FourthActMovePresentation Gust = new FourthActMovePresentation(FourthActElement.Wind,
        Cue.WindAttack, Cue.BluntHit, Fx.GaleGather, Fx.GustBurst, TravelFx: Fx.GustBolt, RigClip: "Gust");
    private static readonly FourthActMove FirstGustsMove = new("FIRST_GUSTS", Gusts);
    private static readonly FourthActMove FirstGustMove = new("FIRST_GUST", Gust);
    private static readonly FourthActMove SecondGustsMove = new("SECOND_GUSTS", Gusts);
    private static readonly FourthActMove SecondGustMove = new("SECOND_GUST", Gust);
    private static readonly FourthActMove SummonAttendantMove = new("SUMMON_ATTENDANT", new(FourthActElement.Wind,
        Cue.WindySummon, CastFx: Fx.SummonSwirl, RigClip: "Summon"));
    private static readonly FourthActMove HeavyGaleMove = new("HEAVY_GALE", new(FourthActElement.Wind,
        Cue.HeavyWindAttack, Cue.HeavyHit, Fx.TornadoForm, Fx.TornadoHit, TravelFx: Fx.TornadoTravel,
        CastAnchor: FourthActFxAnchor.Feet, ImpactAnchor: FourthActFxAnchor.Feet, Shake: ShakeStrength.Strong, HitStop: true,
        RigClip: "HeavyGale"));

    internal override FourthActElement Element => FourthActElement.Wind;
    internal override FourthActFxId? Ambient => FourthActFxId.GaleStreaks;
    internal override IReadOnlyList<FourthActFxId> PowerFx => [FourthActFxId.BindCoil, FourthActFxId.BindReturn,
        FourthActFxId.WindWallShield, FourthActFxId.WindWallDeflect];
    internal override IReadOnlyList<FourthActMove> Moves => [FirstGustsMove, FirstGustMove, SecondGustsMove,
        SecondGustMove, SummonAttendantMove, HeavyGaleMove];

    public const int BaseHp = 600;
    public const int ToughHp = 635;
    public const int BaseMultiDamage = 5;
    public const int DeadlyMultiDamage = 6;
    public const int MultiHits = 5;
    public const int BaseSingleDamage = 20;
    public const int DeadlySingleDamage = 24;
    public const int BaseHeavyDamage = 30;
    public const int DeadlyHeavyDamage = 36;

    private readonly List<Type> _attendantBag = [];
    private Type? _preparedAttendant;

    protected override string StandeePath => WindEnemyAssets.Windy;
    protected override string StandeeLabel => "Windy";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/wind/windy/actor.tscn";
    internal override float DissolveDuration => 54 / 24f;
    protected override IEnumerable<string> AdditionalAssetPaths =>
        ModelDb.Monster<DashMonster>().AssetPaths
            .Concat(ModelDb.Monster<FloatMonster>().AssetPaths)
            .Concat(ModelDb.Monster<SleepMonster>().AssetPaths);
    protected override IEnumerable<AbstractIntent> DeclaredIntents =>
    [
        new MultiAttackIntent(BaseMultiDamage, MultiHits),
        new SingleAttackIntent(BaseSingleDamage),
        new SingleAttackIntent(BaseHeavyDamage),
        new SummonIntent(),
        new DebuffIntent(strong: true)
    ];

    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    public int MultiDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyMultiDamage, BaseMultiDamage);
    public int SingleDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlySingleDamage, BaseSingleDamage);
    public int HeavyDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyHeavyDamage, BaseHeavyDamage);

    private bool HasAttendant => CombatState.Enemies.Any(
        static creature => creature.IsAlive && creature.Monster is DashMonster or FloatMonster or SleepMonster);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<WindSovereigntyPower>(context, Creature, 1, Creature, null, true);
        await PowerCmd.Apply<WindyBattlePower>(context, Creature, 1, Creature, null, true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var firstMulti = new MoveState(FirstGustsMove.Id, targets => MultiAttack(targets, WindyAction.FirstGusts),
            new MultiAttackIntent(MultiDamage, MultiHits), new DebuffIntent(strong: true));
        var firstSingle = new MoveState(FirstGustMove.Id, targets => SingleAttack(targets, WindyAction.FirstGust),
            new SingleAttackIntent(() => SingleDamage), new DebuffIntent(strong: true));
        var secondMulti = new MoveState(SecondGustsMove.Id, targets => MultiAttack(targets, WindyAction.SecondGusts),
            new MultiAttackIntent(MultiDamage, MultiHits), new DebuffIntent(strong: true));
        var secondSingle = new MoveState(SecondGustMove.Id, targets => SingleAttack(targets, WindyAction.SecondGust),
            new SingleAttackIntent(() => SingleDamage), new DebuffIntent(strong: true));
        var summon = new MoveState(
            SummonAttendantMove.Id,
            targets => SummonAttendant(targets, WindyAction.SummonAttendant),
            new WindAttendantSummonIntent(() => _preparedAttendant),
            new DebuffIntent(strong: true));
        var heavy = new MoveState(HeavyGaleMove.Id, targets => HeavyAttack(targets, WindyAction.HeavyGale),
            new SingleAttackIntent(() => HeavyDamage), new DebuffIntent(strong: true));
        var firstLight = new RandomBranchState("FIRST_LIGHT_BRANCH");
        var attendantCheck = new ConditionalBranchState("ATTENDANT_CHECK");
        var secondLight = new RandomBranchState("SECOND_LIGHT_BRANCH");

        firstLight.AddBranch(firstMulti, MoveRepeatType.CanRepeatForever, 70f);
        firstLight.AddBranch(firstSingle, MoveRepeatType.CanRepeatForever, 30f);
        secondLight.AddBranch(secondMulti, MoveRepeatType.CanRepeatForever, 70f);
        secondLight.AddBranch(secondSingle, MoveRepeatType.CanRepeatForever, 30f);
        firstMulti.FollowUpState = attendantCheck;
        firstSingle.FollowUpState = attendantCheck;
        attendantCheck.AddState(secondLight, () => HasAttendant);
        attendantCheck.AddState(summon, PrepareAttendant);
        secondMulti.FollowUpState = heavy;
        secondSingle.FollowUpState = heavy;
        summon.FollowUpState = heavy;
        heavy.FollowUpState = firstLight;

        return new MonsterMoveStateMachine(
            [firstMulti, firstSingle, secondMulti, secondSingle, summon, heavy, firstLight, attendantCheck, secondLight],
            firstLight);
    }

    private async Task MultiAttack(IReadOnlyList<Creature> targets, WindyAction action)
    {
        await AttackAsync(DamageCmd.Attack(MultiDamage).FromMonster(this).WithHitCount(MultiHits));
        await ApplyWindBind(action);
    }

    private async Task SingleAttack(IReadOnlyList<Creature> targets, WindyAction action)
    {
        await AttackAsync(DamageCmd.Attack(SingleDamage).FromMonster(this));
        await ApplyWindBind(action);
    }

    private async Task HeavyAttack(IReadOnlyList<Creature> targets, WindyAction action)
    {
        await AttackAsync(DamageCmd.Attack(HeavyDamage).FromMonster(this));
        await ApplyWindBind(action);
    }

    private async Task SummonAttendant(IReadOnlyList<Creature> targets, WindyAction action)
    {
        await PerformAsync(async () =>
        {
            if (!HasAttendant)
            {
                var selected = _preparedAttendant ?? SelectAttendant();
                _preparedAttendant = null;
                _attendantBag.Remove(selected);
                if (selected == typeof(DashMonster))
                    await CreatureCmd.Add<DashMonster>(CombatState, "ATTENDANT");
                else if (selected == typeof(FloatMonster))
                    await CreatureCmd.Add<FloatMonster>(CombatState, "ATTENDANT");
                else
                    await CreatureCmd.Add<SleepMonster>(CombatState, "ATTENDANT");
            }
        });

        await ApplyWindBind(action);
    }

    private async Task ApplyWindBind(WindyAction action)
    {
        var players = CombatState.Players.Where(static player => player.Creature.IsAlive).Select(static player => player.Creature).ToList();
        await PowerCmd.Apply<WindBindPower>(
            new ThrowingPlayerChoiceContext(),
            players,
            WindEnemyRules.WindBindForAction(action),
            Creature,
            null,
            silent: false);
        foreach (var player in players)
            FourthActFxPlayer.SpawnAt(FourthActFxId.BindCoil, player);
    }

    private bool PrepareAttendant()
    {
        if (HasAttendant)
            return false;

        _preparedAttendant ??= SelectAttendant();
        return true;
    }

    private Type SelectAttendant()
    {
        if (_attendantBag.Count == 0)
            _attendantBag.AddRange([typeof(DashMonster), typeof(FloatMonster), typeof(SleepMonster)]);

        return Rng.NextItem(_attendantBag)
            ?? throw new InvalidOperationException("Windy attendant bag unexpectedly returned no model type.");
    }
}
