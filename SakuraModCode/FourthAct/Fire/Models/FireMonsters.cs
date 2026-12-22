using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Cards;
using SakuraMod.SakuraModCode.Extensions;
using SakuraMod.SakuraModCode.FourthAct.Fire.Cards;
using SakuraMod.SakuraModCode.FourthAct.Fire.Intents;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;
using SakuraMod.SakuraModCode.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Fire.Models;

public sealed class SwordMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove SlashMove = new("SLASH", new(FourthActElement.Blade, Cue.BladeSlash,
        Cue.SlashHit, Fx.SwordGlint, Fx.SwordSlash, RigClip: "Slash"));
    private static readonly FourthActMove DoubleCutMove = new("DOUBLE_CUT", new(FourthActElement.Blade,
        Cue.BladeDoubleCut, Cue.SlashHit, Fx.SwordGlint, ImpactCycle: [Fx.SwordCutDown, Fx.SwordCutUp], RigClip: "DoubleCut"));

    internal override FourthActElement Element => FourthActElement.Blade;
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/actor.tscn";
    internal override float DissolveDuration => 60 / 24f;
    internal override IReadOnlyList<FourthActMove> Moves => [SlashMove, DoubleCutMove];

    protected override int BaseInitialHp => FireEnemyRules.SwordHp; protected override int ToughInitialHp => FireEnemyRules.SwordToughHp;
    public override string? CustomVisualsPath => FireEnemyAssets.Sword;
    protected override string StandeeLabel => "The Sword";
    public override async Task AfterAddedToRoom() { await base.AfterAddedToRoom(); await PowerCmd.Apply<SwordBlockFeedingPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true); }

    // 锋芒: the edge burns brighter with every stored bonus until the next attack spends it.
    internal override float StandeeStateGlow =>
        Creature.GetPower<SwordBlockFeedingPower>()?.LargestBonus is > 0 and var bonus
            ? Math.Min(1f, 0.45f + 0.15f * bonus / FireEnemyRules.SwordBlockBonus)
            : 0f;
    internal override Color StandeeStateColor => new(1f, 0.42f, 0.18f);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = new MoveState(SlashMove.Id, Hit, new SingleAttackIntent(FireEnemyRules.SwordSlash));
        var cut = new MoveState(DoubleCutMove.Id, HitTwice, new MultiAttackIntent(FireEnemyRules.SwordDoubleCut, 2));
        slash.FollowUpState = cut; cut.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash, cut], slash);
    }
    private async Task Hit(IReadOnlyList<Creature> _)
    {
        try { await AttackAsync(DamageCmd.Attack(FireEnemyRules.SwordSlash).FromMonster(this)); }
        finally { Creature.GetPower<SwordBlockFeedingPower>()?.Reset(); }
    }
    private async Task HitTwice(IReadOnlyList<Creature> _)
    {
        try { await AttackAsync(DamageCmd.Attack(FireEnemyRules.SwordDoubleCut).FromMonster(this).WithHitCount(2)); }
        finally { Creature.GetPower<SwordBlockFeedingPower>()?.Reset(); }
    }
}

public sealed class LibraPanMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove WeighMove = new("WEIGH", new(FourthActElement.Light, Cue.LibraWeigh,
        Cue.HeavyHit, ImpactCycle: [Fx.LibraMoonWeight, Fx.LibraSunWeight], ImpactAnchor: FourthActFxAnchor.Head));

    // Variant 0 is the moon (left) pan, 1 the sun (right) pan.
    internal override FourthActElement Element => FourthActElement.Light;
    internal override IReadOnlyList<FourthActMove> Moves => [WeighMove];

    private const float ClickMargin = 12f;
    private bool IsLeftPan => Creature.SlotName == "LEFT";
    private string StandeePath => IsLeftPan ? LibraEnemyAssets.Moon : LibraEnemyAssets.Sun;
    private float StandeeScale => IsLeftPan ? LibraEnemyAssets.MoonScale : LibraEnemyAssets.SunScale;
    private Vector2 VisibleSize => IsLeftPan
        ? new Vector2(LibraEnemyAssets.MoonWidth, LibraEnemyAssets.MoonHeight)
        : new Vector2(LibraEnemyAssets.SunWidth, LibraEnemyAssets.SunHeight);

    protected override int BaseInitialHp => FireEnemyRules.LibraPanHp; protected override int ToughInitialHp => FireEnemyRules.LibraToughPanHp;
    public override string? CustomVisualsPath => LibraEnemyAssets.Moon;
    internal override Color StandeeAccent => IsLeftPan ? new Color(0.82f, 0.88f, 1f) : base.StandeeAccent;
    protected override IEnumerable<string> MonsterAssetPaths =>
        [.. LibraEnemyAssets.All, Fire.Visuals.LibraVisualController.VignetteShaderPath, Fire.Visuals.LibraHaloVisual.ShaderPath];

    protected override string StandeeLabel => IsLeftPan ? "Libra Moon Pan" : "Libra Sun Pan";
    protected override NCreatureVisuals? CreateStandee()
    {
        var scaledSize = VisibleSize * StandeeScale;
        var boundsSize = scaledSize + Vector2.One * ClickMargin * 2f;
        var center = new Vector2(0f, LibraVisualLayout.PanVisualCenterOffsetY);
        var bounds = new Rect2(center - boundsSize * 0.5f, boundsSize);
        return SakuraStandeeVisuals.CreateStatic(
            StandeePath,
            StandeeLabel,
            StandeeScale,
            center,
            bounds,
            center,
            new Vector2(IsLeftPan ? -118f : 156f, bounds.Position.Y - 42f),
            center,
            new Vector2(0f, bounds.Position.Y + 30f));
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<LibraPendulumPower>(new ThrowingPlayerChoiceContext(), Creature, 5, Creature, null, true);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new MoveState(WeighMove.Id, Weigh, new SingleAttackIntent(FireEnemyRules.LibraAttack));
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }
    private async Task Weigh(IReadOnlyList<Creature> _)
    {
        await AttackAsync(DamageCmd.Attack(FireEnemyRules.LibraAttack).FromMonster(this), variant: IsLeftPan ? 0 : 1);
    }
}

public sealed class FireyMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove FlameBreathMove = new("FLAME_BREATH", new(FourthActElement.Fire,
        Cue.FlameBreath, CastFx: Fx.FireCore, TravelFx: Fx.FlameStream, RigClip: "FlameBreath"));
    private static readonly FourthActMove ArsonMove = new("ARSON", new(FourthActElement.Fire, Cue.FireCast,
        CastFx: Fx.FireCore, ImpactFx: Fx.FireImpact, TravelFx: Fx.Firebrand, RigClip: "Arson"));
    private static readonly FourthActMove BreathKindleMove = new("BREATH_KINDLE", new(FourthActElement.Fire, Cue.Buff,
        CastFx: Fx.FireRing, ImpactFx: Fx.EmberRise, Charge: false, ImpactAnchor: FourthActFxAnchor.Feet,
        RigClip: "BreathKindle"));
    // Variant: 0/1/2 by the target's Burn count.
    private static readonly FourthActMove FireballMove = new("FIREBALL", new(FourthActElement.Fire, Cue.FireballCast,
        Cue.FireImpact, Fx.FireballCharge, TravelFx: Fx.FireballShot, CastAnchor: FourthActFxAnchor.Head,
        ImpactCycle: [Fx.FireballBlastSmall, Fx.FireballBlastMedium, Fx.FireballBlastLarge], RigClip: "Fireball"));

    internal override FourthActElement Element => FourthActElement.Fire;
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/actor.tscn";
    internal override float DissolveDuration => 54 / 24f;
    internal override FourthActFxId? Ambient => FourthActFxId.FireHeatHaze;
    internal override IReadOnlyList<FourthActMove> Moves => [FlameBreathMove, ArsonMove, BreathKindleMove,
        FireballMove];

    private const int FlameBreathBaseHits = 2, ArsonBurns = 2;
    private bool _isAttacking;
    // Like Test Subject's Multi Claw, every Flame Breath permanently adds a hit.
    private int _breathHits = FlameBreathBaseHits;
    protected override int BaseInitialHp => FireEnemyRules.FireyHp; protected override int ToughInitialHp => FireEnemyRules.FireyToughHp;
    public override string? CustomVisualsPath => FireEnemyAssets.Firey;
    protected override string StandeeLabel => "Firey";
    public override async Task AfterAddedToRoom() { await base.AfterAddedToRoom(); await PowerCmd.Apply<FireSovereigntyPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, true); }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var breath = new MoveState(FlameBreathMove.Id, Breath, new MultiAttackIntent(FireEnemyRules.FlameBreath, () => _breathHits), new GrowingStatusIntent(() => _breathHits), new BuffIntent());
        var arson = new MoveState(ArsonMove.Id, Arson, new SingleAttackIntent(FireEnemyRules.ArsonAttack), new StatusIntent(ArsonBurns));
        var ball = new MoveState(FireballMove.Id, Ball, new SingleAttackIntent(() => FireEnemyRules.FireballDamage(
            FourthActCombatRules.PreviewPlayer(CombatState) is { } player ? BurnDamageTotal(player) : 0)));
        arson.FollowUpState = breath; breath.FollowUpState = ball; ball.FollowUpState = arson;
        return new MonsterMoveStateMachine([arson, breath, ball], arson);
    }
    // Breathe first so the Burns these hits add are kindled too; Blaze then levels every Burn.
    private async Task Breath(IReadOnlyList<Creature> _)
    {
        await WithBurningHits(() => AttackAsync(DamageCmd.Attack(FireEnemyRules.FlameBreath).FromMonster(this).WithHitCount(_breathHits)));
        _breathHits++;
        await PerformAsync(BreathKindleMove.Id,
            () => PowerCmd.Apply<FireyBlazePower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null, false),
            CombatState.Players.Select(static p => p.Creature).Where(static c => c.IsAlive).ToList());
    }
    private async Task Arson(IReadOnlyList<Creature> _)
    {
        await WithBurningHits(() => AttackAsync(DamageCmd.Attack(FireEnemyRules.ArsonAttack).FromMonster(this)));
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive)) for (var i = 0; i < ArsonBurns; i++) await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Burn>(player), PileType.Discard, player, CardPilePosition.Random);
    }
    // Unblocked hits from any of Firey's attacks shuffle a Burn into the target's discard pile.
    private async Task WithBurningHits(Func<Task> attack) { _isAttacking = true; try { await attack(); } finally { _isAttacking = false; } }
    private async Task Ball(IReadOnlyList<Creature> _) { foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive)) { var burns = CountBurns(player); var burnDamage = BurnDamageTotal(player); await WithBurningHits(() => AttackAsync(DamageCmd.Attack(FireEnemyRules.FireballDamage(burnDamage)).FromMonster(this).TargetingFiltered([player.Creature]), FireballTier(burns), player.Creature)); } }
    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result, MegaCrit.Sts2.Core.ValueProps.ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_isAttacking && dealer == Creature && target.Player is { } player && result.UnblockedDamage > 0)
            await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Burn>(player), PileType.Discard, player);
    }

    // Presentation only: the blast grows at 3 and 6 Burns.
    private static int FireballTier(int burns) => burns >= 6 ? 2 : burns >= 3 ? 1 : 0;

    internal static int CountBurns(Player player) =>
        CardPile.GetCards(player, PileType.Draw, PileType.Hand, PileType.Discard).Count(static card => card is MegaCrit.Sts2.Core.Models.Cards.Burn);

    // Fireball cashes in both growth axes: how many Burns there are and how hot Blaze has made them.
    internal static int BurnDamageTotal(Player player) =>
        (int)CardPile.GetCards(player, PileType.Draw, PileType.Hand, PileType.Discard)
            .OfType<MegaCrit.Sts2.Core.Models.Cards.Burn>()
            .Sum(static burn => burn.DynamicVars.Damage.BaseValue);
}

public sealed class LightMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove RadianceMove = new("RADIANCE", new(FourthActElement.Light, Cue.LightCast,
        Cue.BluntHit, Fx.LightHalo, Fx.LightBurst, CastAnchor: FourthActFxAnchor.Head, RigClip: "Radiance"));
    private static readonly FourthActMove BenedictionMove = new("BENEDICTION", new(FourthActElement.Light,
        Cue.LightCast, Cue.BluntHit, Fx.LightHalo, Fx.LightBurst, CastAnchor: FourthActFxAnchor.Head, RigClip: "Benediction"));
    private static readonly FourthActMove BenedictionHealMove = new("BENEDICTION_HEAL", new(FourthActElement.Light,
        Cue.LightHeal, ImpactFx: Fx.LightPillar, Charge: false, ImpactAnchor: FourthActFxAnchor.Feet, RigClip: "BenedictionHeal"));
    // Variant: 0/1/2 by the target's hand size.
    private static readonly FourthActMove JudgmentMove = new("JUDGMENT", new(FourthActElement.Light, Cue.LightBeam,
        Cue.HeavyHit, ImpactAnchor: FourthActFxAnchor.Feet, ImpactCycle: [Fx.JudgmentBeamNarrow, Fx.JudgmentBeamWide,
        Fx.JudgmentBeamFull], RigClip: "Judgment"));

    internal override FourthActElement Element => FourthActElement.Light;
    internal override FourthActFxId? Ambient => FourthActFxId.LightRays;
    internal override IReadOnlyList<FourthActMove> Moves => [RadianceMove, BenedictionMove, BenedictionHealMove,
        JudgmentMove];

    protected override int BaseInitialHp => FireEnemyRules.LightHp; protected override int ToughInitialHp => FireEnemyRules.LightToughHp;
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/actor.tscn";
    internal override float DissolveDuration => 72 / 24f;
    public override string? CustomVisualsPath => FireEnemyAssets.Light;
    protected override string StandeeLabel => "Light";
    private bool IsEmpowered => FireEnemyRules.IsLightEmpowered(Creature.CurrentHp, Creature.MaxHp);
    internal override float StandeeStateGlow => IsEmpowered ? 0.7f : 0f;
    internal override float AmbientLevel => IsEmpowered ? 1f : 0f;
    public override async Task AfterAddedToRoom() { await base.AfterAddedToRoom(); var context = new ThrowingPlayerChoiceContext(); await PowerCmd.Apply<LightSovereigntyPower>(context, Creature, 1, Creature, null, true); await PowerCmd.Apply<LightBattlePower>(context, Creature, 1, Creature, null, true); }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var radiance = new MoveState(RadianceMove.Id, Hit, new SingleAttackIntent(FireEnemyRules.Radiance), new StatusIntent(FireEnemyRules.GlarePerMove));
        var blessing = new MoveState(BenedictionMove.Id, Bless, new SingleAttackIntent(FireEnemyRules.Benediction), new StatusIntent(FireEnemyRules.GlarePerMove), new HealIntent());
        var judgment = new MoveState(JudgmentMove.Id, Judge, new SingleAttackIntent(() => FireEnemyRules.JudgmentDamage(
            FourthActCombatRules.PreviewPlayer(CombatState) is { } player ? CardPile.GetCards(player, PileType.Hand).Count() : 0,
            IsEmpowered)));
        radiance.FollowUpState = blessing; blessing.FollowUpState = judgment; judgment.FollowUpState = radiance;
        return new MonsterMoveStateMachine([radiance, blessing, judgment], radiance);
    }
    private async Task Hit(IReadOnlyList<Creature> _)
    {
        await AttackAsync(DamageCmd.Attack(FireEnemyRules.Radiance).FromMonster(this));
        await AddGlare();
    }

    // Glare is retained under Light's trial, so every unpaid copy swells the next Judgment.
    private async Task AddGlare()
    {
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive))
            for (var i = 0; i < FireEnemyRules.GlarePerMove; i++)
                await SakuraGeneratedCardLifecycle.AddGeneratedCardToHand(CombatState.CreateCard<Glare>(player));
    }

    // Presentation only: the beam widens at 4 and 8 cards in hand.
    private static int JudgmentTier(int hand) => hand >= 8 ? 2 : hand >= 4 ? 1 : 0;
    private async Task Bless(IReadOnlyList<Creature> _)
    {
        await AttackAsync(DamageCmd.Attack(FireEnemyRules.Benediction).FromMonster(this));
        await AddGlare();
        await PerformAsync(BenedictionHealMove.Id, async () =>
        {
            foreach (var power in Creature.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff).ToList()) await PowerCmd.Remove(power);
            await CreatureCmd.Heal(Creature, IsEmpowered ? FireEnemyRules.EmpoweredBenedictionHeal : FireEnemyRules.BenedictionHeal);
        }, [Creature]);
    }
    private async Task Judge(IReadOnlyList<Creature> _)
    {
        LightEternalDayVisuals.For(Creature)?.BeginJudgment();
        try
        {
            foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive))
            {
                var hand = CardPile.GetCards(player, PileType.Hand).Count();
                await AttackAsync(DamageCmd.Attack(FireEnemyRules.JudgmentDamage(hand, IsEmpowered))
                    .FromMonster(this)
                    .TargetingFiltered([player.Creature]), JudgmentTier(hand), player.Creature,
                    onContact: () => LightEternalDayVisuals.For(Creature)?.ReleaseJudgment());
            }
        }
        finally
        {
            LightEternalDayVisuals.For(Creature)?.CancelJudgmentCharge();
        }
    }
}
