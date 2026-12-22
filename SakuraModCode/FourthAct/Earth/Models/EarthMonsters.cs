using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Extensions;
using SakuraMod.SakuraModCode.FourthAct.Earth.Intents;
using SakuraMod.SakuraModCode.FourthAct.Earth.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Earth.Models;

public sealed class ShadowMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove ShadowEchoMove = new("SHADOW_ECHO", new(FourthActElement.Dark,
        Charge: false));
    private static readonly FourthActMove ShadowClawsMove = new("SHADOW_CLAWS", new(FourthActElement.Dark,
        Cue.ShadowClaws, Cue.SlashHit, Fx.ShadowClawGather, ImpactCycle: [Fx.ShadowRakeDown, Fx.ShadowRakeUp], RigClip: "ShadowClaws"));
    private static readonly FourthActMove ShadowBiteMove = new("SHADOW_BITE", new(FourthActElement.Dark,
        Cue.ShadowBite, Cue.BluntHit, Fx.ShadowEyes, Fx.ShadowFangs, CastAnchor: FourthActFxAnchor.Head, RigClip: "ShadowBite"));
    private static readonly FourthActMove ShadowVeilMove = new("SHADOW_VEIL", new(FourthActElement.Dark,
        Cue.ShadowVeil, ImpactFx: Fx.ShadowVeilMist, ImpactAnchor: FourthActFxAnchor.Feet, RigClip: "ShadowVeil"));
    private static readonly FourthActMove ShadowSurgeMove = new("SHADOW_SURGE", new(FourthActElement.Dark,
        Cue.ShadowSurge, ImpactFx: Fx.ShadowSurgeFlame, ImpactAnchor: FourthActFxAnchor.Feet, RigClip: "ShadowSurge"));

    internal override FourthActElement Element => FourthActElement.Dark;
    internal override FourthActFxId? Ambient => FourthActFxId.ShadowPool;
    internal override IReadOnlyList<FourthActMove> Moves => [ShadowEchoMove, ShadowClawsMove, ShadowBiteMove,
        ShadowVeilMove, ShadowSurgeMove];

    protected override int BaseInitialHp => EarthEnemyRules.ShadowHp;
    protected override int ToughInitialHp => EarthEnemyRules.ShadowToughHp;
    public override string? CustomVisualsPath => EarthEnemyAssets.Shadow;
    protected override IEnumerable<string> MonsterAssetPaths =>
        new AbstractIntent[] { new SingleAttackIntent(0), new DefendIntent(), new HealIntent(), new BuffIntent() }
            .SelectMany(static intent => intent.AssetPaths).Prepend(CustomVisualsPath!).Distinct();

    protected override string StandeeLabel => "Shadow";
    internal override float DissolveDuration => 86 / 24f;
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/actor.tscn";

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<ShadowEchoPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var echo = new MoveState(ShadowEchoMove.Id, EchoAct,
            new SingleAttackIntent(() => IsDeadly ? EarthEnemyRules.ShadowBiteA9Damage : EarthEnemyRules.ShadowBiteDamage))
            { FollowUpStateId = ShadowEchoMove.Id };
        return new MonsterMoveStateMachine([echo], echo);
    }

    internal void RefreshEchoIntent()
    {
        // Preserve temporary moves such as stun, and never replace a move during its execution.
        if (!Creature.IsAlive || IsPerformingMove || NextMove.Id != ShadowEchoMove.Id)
            return;

        var echo = Creature.GetPower<ShadowEchoPower>();
        var intents = BuildEchoIntents(
            CombatState.Players.Where(static player => player.Creature.IsAlive)
                .Select(player => (player.Creature, echo?.GetIntentCardType(player.Creature))),
            IsDeadly, IsTough);
        SetMoveImmediate(new MoveState(ShadowEchoMove.Id, EchoAct, intents.ToArray()) { FollowUpStateId = ShadowEchoMove.Id });
    }

    private static (int Damage, int Hits) EchoAttack(CardType? type, bool deadly) => type switch
    {
        CardType.Attack => (deadly ? EarthEnemyRules.ShadowClawsA9Damage : EarthEnemyRules.ShadowClawsDamage,
            EarthEnemyRules.ShadowClawsHits),
        CardType.Skill => (deadly ? EarthEnemyRules.ShadowVeilA9Damage : EarthEnemyRules.ShadowVeilDamage, 1),
        CardType.Power => (deadly ? EarthEnemyRules.ShadowSurgeA9Damage : EarthEnemyRules.ShadowSurgeDamage, 1),
        _ => (deadly ? EarthEnemyRules.ShadowBiteA9Damage : EarthEnemyRules.ShadowBiteDamage, 1)
    };

    internal static IReadOnlyList<AbstractIntent> BuildEchoIntents(
        IEnumerable<(Creature Target, CardType? CardType)> players, bool deadly, bool tough)
    {
        List<AbstractIntent> intents = [];
        var skills = 0;
        var powers = 0;
        foreach (var (target, cardType) in players)
        {
            var (damage, hits) = EchoAttack(cardType, deadly);
            intents.Add(new ShadowAttackIntent(target, damage, hits));
            if (cardType == CardType.Skill) skills++;
            if (cardType == CardType.Power) powers++;
        }

        if (powers > 0) intents.Add(new ShadowDefendIntent(
            tough ? EarthEnemyRules.ShadowSurgeA8Block : EarthEnemyRules.ShadowSurgeBlock, powers));
        if (skills > 0) intents.Add(new ShadowHealIntent(
            (deadly ? EarthEnemyRules.ShadowVeilA9Heal : EarthEnemyRules.ShadowVeilHeal) * skills));
        if (powers > 0) intents.Add(new ShadowStrengthIntent(
            (deadly ? EarthEnemyRules.ShadowSurgeA9Strength : EarthEnemyRules.ShadowSurgeStrength) * powers));
        return intents;
    }

    private async Task EchoAct(IReadOnlyList<Creature> _)
    {
        var echo = Creature.GetPower<ShadowEchoPower>();
        var players = CombatState.Players.Where(p => p.Creature.IsAlive).ToList();
        var skillCount = 0;
        var powerCount = 0;

        foreach (var player in players)
        {
            var lastCard = echo?.GetLastCardType(player.Creature);
            var (damage, hits) = EchoAttack(lastCard, IsDeadly);
            await AttackAsync(
                lastCard == CardType.Attack ? ShadowClawsMove.Id : ShadowBiteMove.Id,
                DamageCmd.Attack(damage).FromMonster(this).WithHitCount(hits).TargetingFiltered([player.Creature]));
            if (!Creature.IsAlive)
                return;

            if (lastCard == CardType.Skill) skillCount++;
            if (lastCard == CardType.Power) powerCount++;
        }

        // Finish every player's attack before applying this turn's Strength.
        if (skillCount > 0)
        {
            await PerformAsync(ShadowVeilMove.Id, async () =>
            {
                var heal = IsDeadly ? EarthEnemyRules.ShadowVeilA9Heal : EarthEnemyRules.ShadowVeilHeal;
                for (var i = 0; i < skillCount; i++)
                    await CreatureCmd.Heal(Creature, heal);
            }, [Creature]);
        }

        if (powerCount > 0)
        {
            await PerformAsync(ShadowSurgeMove.Id, async () =>
            {
                for (var i = 0; i < powerCount; i++)
                {
                    var str = IsDeadly ? EarthEnemyRules.ShadowSurgeA9Strength : EarthEnemyRules.ShadowSurgeStrength;
                    var block = IsTough ? EarthEnemyRules.ShadowSurgeA8Block : EarthEnemyRules.ShadowSurgeBlock;
                    await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, str, Creature, null, false);
                    await CreatureCmd.GainBlock(Creature, block, ValueProp.Move, null, false);
                }
            }, [Creature]);
        }
    }
}

public sealed class WoodMonster : FourthActMonsterTemplate
{
    // Variant: 0/1/2 by the target's Rooted (exhausted) count.
    private static readonly FourthActMove TwiningStrikeMove = new("TWINING_STRIKE", new(FourthActElement.Wood,
        Cue.WoodLash, Cue.BluntHit, Fx.VineSprout, CastAnchor: FourthActFxAnchor.Feet,
        ImpactAnchor: FourthActFxAnchor.Feet, ImpactCycle: [Fx.VineSnareSmall, Fx.VineSnareMedium, Fx.VineSnareLarge],
        RigClip: "TwiningStrike"));
    private static readonly FourthActMove VitalSproutMove = new("VITAL_SPROUT", new(FourthActElement.Wood,
        Cue.WoodGrow, CastFx: Fx.LeafSwirl, ImpactFx: Fx.SproutBloom, ImpactAnchor: FourthActFxAnchor.Feet,
        RigClip: "VitalSprout"));

    internal override FourthActElement Element => FourthActElement.Wood;
    internal override FourthActFxId? Ambient => FourthActFxId.FallingLeaves;
    internal override IReadOnlyList<FourthActMove> Moves => [TwiningStrikeMove, VitalSproutMove];

    protected override int BaseInitialHp => EarthEnemyRules.WoodHp;
    protected override int ToughInitialHp => EarthEnemyRules.WoodToughHp;
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/earth/wood/actor.tscn";
    internal override float DissolveDuration => 64 / 24f;
    public override string? CustomVisualsPath => EarthEnemyAssets.Wood;

    private int RootedCount
    {
        get
        {
            var players = CombatState?.Players.Where(p => p.Creature.IsAlive).ToList();
            return players is { Count: > 0 } ? players.Max(WoodRootedPower.GetRootedCount) : 0;
        }
    }

    protected override string StandeeLabel => "Wood";

    protected override NCreatureVisuals? CreateStandee()
    {
        var visuals = base.CreateStandee();
        // Leave room for both intent icons above the raised leaf crown during Vital Sprout.
        if (visuals?.GetNodeOrNull<Marker2D>("%IntentPos") is { } intent)
            intent.Position += Vector2.Up * 64f;
        return visuals;
    }

    // Falling leaves thicken as the players' exhaust piles grow.
    internal override float AmbientLevel => 0.3f + 0.7f * Mathf.Min(1f, RootedCount / 8f);

    internal static int SnareTier(int rooted) => rooted >= 8 ? 2 : rooted >= 4 ? 1 : 0;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<WoodRootedPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new MoveState(TwiningStrikeMove.Id, Strike, new SingleAttackIntent(() => EarthEnemyRules.WoodStrikeDamage(RootedCount, IsDeadly)));
        var sprout = new MoveState(VitalSproutMove.Id, Sprout, new DefendIntent(), new BuffIntent());
        strike.FollowUpState = sprout;
        sprout.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, sprout], strike);
    }

    private async Task Strike(IReadOnlyList<Creature> _)
    {
        var players = CombatState.Players.Where(p => p.Creature.IsAlive).ToList();
        foreach (var player in players)
        {
            var count = WoodRootedPower.GetRootedCount(player);
            var damage = EarthEnemyRules.WoodStrikeDamage(count, IsDeadly);
            await AttackAsync(
                DamageCmd.Attack(damage)
                    .FromMonster(this)
                    .TargetingFiltered([player.Creature]),
                SnareTier(count));
        }
    }

    private Task Sprout(IReadOnlyList<Creature> _) => PerformAsync(async () =>
    {
        var block = EarthEnemyRules.WoodSproutBlock(RootedCount, IsTough);
        var str = IsDeadly ? EarthEnemyRules.WoodSproutA9Strength : EarthEnemyRules.WoodSproutStrength;
        await CreatureCmd.GainBlock(Creature, block, ValueProp.Move, null, false);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, str, Creature, null, false);
    }, [Creature]);
}

public sealed class EarthyMonster : FourthActMonsterTemplate
{
    // Variant: 0/1/2 by the target's Sediment.
    private static readonly FourthActMove TremorMove = new("TREMOR", new(FourthActElement.Earth, Cue.EarthStomp,
        Cue.HeavyHit, Fx.GroundShock, CastAnchor: FourthActFxAnchor.Feet, ImpactAnchor: FourthActFxAnchor.Feet,
        Shake: ShakeStrength.Weak, ImpactCycle: [Fx.FissureSmall, Fx.FissureMedium, Fx.FissureLarge], RigClip: "Tremor"));
    private static readonly FourthActMove RockfallMove = new("ROCKFALL", new(FourthActElement.Earth, Cue.RockAttack,
        Cue.BluntHit, Fx.DebrisLift, Shake: ShakeStrength.VeryWeak, ImpactCycle: [Fx.RockDropA, Fx.RockDropB],
        RigClip: "Rockfall"));
    private static readonly FourthActMove RockfallChargeMove = new("ROCKFALL_CHARGE", new(FourthActElement.Earth,
        Cue.EarthCharge, ImpactFx: Fx.EarthArmor, Charge: false, RigClip: "RockfallCharge"));
    private static readonly FourthActMove LandslideMove = new("LANDSLIDE", new(FourthActElement.Earth, Cue.EarthPlow,
        Cue.LandslideSlam, Fx.DustChurn, Fx.LandslideBurst, TravelFx: Fx.LandslideWave,
        CastAnchor: FourthActFxAnchor.Feet, ImpactAnchor: FourthActFxAnchor.Feet, Shake: ShakeStrength.Strong,
        HitStop: true, RigClip: "Landslide"));

    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/actor.tscn";
    internal override float DissolveDuration => 64 / 24f;
    internal override FourthActElement Element => FourthActElement.Earth;
    internal override FourthActFxId? Ambient => FourthActFxId.SovereignDust;
    internal override IReadOnlyList<FourthActMove> Moves => [TremorMove, RockfallMove, RockfallChargeMove,
        LandslideMove];

    protected override int BaseInitialHp => EarthEnemyRules.EarthyHp;
    protected override int ToughInitialHp => EarthEnemyRules.EarthyToughHp;
    public override string? CustomVisualsPath => EarthEnemyAssets.Earthy;

    private int SedimentCount
    {
        get
        {
            var sedimentPower = Creature.GetPower<EarthySedimentPower>();
            var players = CombatState?.Players.Where(p => p.Creature.IsAlive).ToList();
            return players is { Count: > 0 } ? players.Max(p => sedimentPower?.GetSediment(p.Creature) ?? 0) : 0;
        }
    }

    protected override string StandeeLabel => "Earthy";

    protected override NCreatureVisuals? CreateStandee()
    {
        var visuals = base.CreateStandee();
        // Clear the high crown and the raised stones even with all three Rockfall intents.
        if (visuals?.GetNodeOrNull<Marker2D>("%IntentPos") is { } intent)
            intent.Position += Vector2.Up * 64f;
        return visuals;
    }

    // The rim reads as the coming Tremor: full at 6 Sediment.
    internal override float StandeeStateGlow => Mathf.Min(1f, SedimentCount / 6f);

    internal static int FissureTier(int sediment) => sediment >= 6 ? 2 : sediment >= 3 ? 1 : 0;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<EarthSovereigntyPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
        await PowerCmd.Apply<EarthySedimentPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true);
    }


    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tremor = new MoveState(TremorMove.Id, Tremor, new SingleAttackIntent(() => EarthEnemyRules.EarthyTremorDamage(SedimentCount, IsDeadly)));
        var rockfall = new MoveState(RockfallMove.Id, Rockfall, new MultiAttackIntent(IsDeadly ? EarthEnemyRules.EarthyRockfallA9Damage : EarthEnemyRules.EarthyRockfallDamage, EarthEnemyRules.EarthyRockfallHits), new BuffIntent(), new DefendIntent());
        var landslide = new MoveState(LandslideMove.Id, Landslide, new SingleAttackIntent(IsDeadly ? EarthEnemyRules.EarthyLandslideA9Damage : EarthEnemyRules.EarthyLandslideDamage), new CardDebuffIntent());

        tremor.FollowUpState = rockfall;
        rockfall.FollowUpState = landslide;
        landslide.FollowUpState = tremor;

        return new MonsterMoveStateMachine([tremor, rockfall, landslide], tremor);
    }

    private async Task Tremor(IReadOnlyList<Creature> _)
    {
        var sedimentPower = Creature.GetPower<EarthySedimentPower>();
        var players = CombatState.Players.Where(p => p.Creature.IsAlive).ToList();
        foreach (var player in players)
        {
            var sediment = sedimentPower?.GetSediment(player.Creature) ?? 0;
            var damage = EarthEnemyRules.EarthyTremorDamage(sediment, IsDeadly);
            await AttackAsync(
                DamageCmd.Attack(damage)
                    .FromMonster(this)
                    .TargetingFiltered([player.Creature]),
                FissureTier(sediment));
        }
    }

    // Strike first, then charge: the Strength lands on Landslide and the next Tremor.
    private async Task Rockfall(IReadOnlyList<Creature> _)
    {
        var damage = IsDeadly ? EarthEnemyRules.EarthyRockfallA9Damage : EarthEnemyRules.EarthyRockfallDamage;
        await AttackAsync(DamageCmd.Attack(damage).FromMonster(this).WithHitCount(EarthEnemyRules.EarthyRockfallHits));
        await PerformAsync(RockfallChargeMove.Id, async () =>
        {
            var str = IsDeadly ? EarthEnemyRules.EarthyChargeA9Strength : EarthEnemyRules.EarthyChargeStrength;
            var block = IsTough ? EarthEnemyRules.EarthyChargeA8Block : EarthEnemyRules.EarthyChargeBlock;
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, str, Creature, null, false);
            await CreatureCmd.GainBlock(Creature, block, ValueProp.Move, null, false);
        }, [Creature]);
    }

    private async Task Landslide(IReadOnlyList<Creature> _)
    {
        var damage = IsDeadly ? EarthEnemyRules.EarthyLandslideA9Damage : EarthEnemyRules.EarthyLandslideDamage;
        await AttackAsync(DamageCmd.Attack(damage).FromMonster(this));

        var players = CombatState.Players.Where(p => p.Creature.IsAlive).ToList();
        foreach (var player in players)
        {
            var discard = CardPile.Get(PileType.Discard, player);
            if (discard?.Cards.LastOrDefault() is { } topCard)
            {
                await EarthCombatRules.MarkBuried(topCard);
            }
        }
    }
}
