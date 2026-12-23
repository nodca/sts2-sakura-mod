using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Events;
using SakuraMod.SakuraModCode.Events.Visuals;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using Godot;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.Events;

// Presented through the fourth-act template: she floats inside a sphere (the catalog's front
// ambient), every move leaves the sphere, hits ripple it instead of flashing her, and her
// death breaks the sphere before she fades.
public class ClassicTheNothingMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove StartVoidMove = new("START_VOID", new(FourthActElement.Nothing,
        Cue.NothingCast, Cue.NothingSeal, ImpactFx: Fx.NothingArcSeal, RigClip: "StartVoid"));
    private static readonly FourthActMove ThumpMove = new("THUMP", new(FourthActElement.Nothing, Cue.NothingHeavyCast,
        Cue.NothingErase, ImpactFx: Fx.NothingErase, Shake: ShakeStrength.Medium, RigClip: "Thump"));
    private static readonly FourthActMove BatterMove = new("BATTER", new(FourthActElement.Nothing, Cue.NothingCast,
        Cue.BluntHit, ImpactFx: Fx.NothingEraseSmall, Shake: ShakeStrength.VeryWeak, RigClip: "Batter"));
    private static readonly FourthActMove BatterFourMove = new("BATTER_FOUR",
        BatterMove.Presentation with { RigClip = "BatterFour" });
    private static readonly FourthActMove DestructionMove = new("DESTRUCTION", new(FourthActElement.Nothing,
        Cue.NothingHeavyCast, Cue.NothingErase, ImpactFx: Fx.NothingErase, Shake: ShakeStrength.Medium,
        RigClip: "Destruction"));
    private static readonly FourthActMove StrengthenMove = new("STRENGTHEN", new(FourthActElement.Nothing,
        Cue.NothingIntangible, RigClip: "Strengthen"));
    private static readonly FourthActMove WeakenMove = new("WEAKEN", new(FourthActElement.Nothing, Cue.NothingDebuff,
        ImpactFx: Fx.NothingBind, RigClip: "Weaken"));

    // Everything leaves her sphere. Her hands throw pieces of it (Thump, Batter and
    // Destruction, painted by the rig), its whole wall goes out over the room (StartVoid), a
    // strip of it is torn off (Weaken) or it is wrapped anew (Strengthen), and what it reaches
    // is swallowed for a beat.
    internal override FourthActElement Element => FourthActElement.Nothing;
    internal override FourthActFxId? Ambient => FourthActFxId.NothingSphere;
    internal override IReadOnlyList<FourthActFxId> PowerFx => [FourthActFxId.NothingRelease];
    internal override IReadOnlyList<FourthActMove> Moves => [StartVoidMove, ThumpMove, BatterMove, BatterFourMove,
        DestructionMove, StrengthenMove, WeakenMove];

    // Radius of her sphere in creature-visual pixels; the sphere scene draws the same.
    internal const float SphereRadius = 196f;
    private const float CardImpactStrength = 0.6f;

    private const int BaseHp = 187;
    private const int ToughHp = 214;

    private const int BaseStartVoid = 3;
    private const int DeadlyStartVoid = 5;
    private const int BaseThumpDamage = 32;
    private const int DeadlyThumpDamage = 44;
    private const int BaseBatterDamage = 7;
    private const int DeadlyBatterDamage = 9;
    private const int BaseBatterHits = 3;
    private const int DeadlyBatterHits = 4;
    private const int BaseDestructionDamage = 12;
    private const int DeadlyDestructionDamage = 19;
    private const int BaseDestructionVoid = 2;
    private const int DeadlyDestructionVoid = 3;
    private const int BaseDestructionExhaust = 1;
    private const int DeadlyDestructionExhaust = 2;
    private const int BaseStrengthen = 2;
    private const int DeadlyStrengthen = 4;
    private const int BaseWeaken = 3;
    private const int DeadlyWeaken = 4;

    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    protected override string StandeeLabel => "The Nothing";
    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/the_nothing/lacuna/actor.tscn";
    public override string? HurtSfx => null;
    internal override float StandeeStateGlow => Creature.GetPower<IntangiblePower>() is null ? 0f : 1f;
    internal override float DissolveDuration => 44 / 24f;
    internal override FourthActFxId? DeathFx => FourthActFxId.NothingRelease;
    // Her sphere stands until it breaks (nothing_sphere.gdshader takes it away then).
    internal override float AmbientHoldsUntil => 0.45f;

    protected override IEnumerable<string> MonsterAssetPaths =>
        GetIntentAssets().Concat(TheNothingCardTheftVfx.AssetPaths);

    private int StartVoidCount => DeadlyValue(DeadlyStartVoid, BaseStartVoid);
    private int ThumpDamage => DeadlyValue(DeadlyThumpDamage, BaseThumpDamage);
    private int BatterDamage => DeadlyValue(DeadlyBatterDamage, BaseBatterDamage);
    private int BatterHits => DeadlyValue(DeadlyBatterHits, BaseBatterHits);
    private int DestructionDamage => DeadlyValue(DeadlyDestructionDamage, BaseDestructionDamage);
    private int DestructionVoid => DeadlyValue(DeadlyDestructionVoid, BaseDestructionVoid);
    private int DestructionExhaust => DeadlyValue(DeadlyDestructionExhaust, BaseDestructionExhaust);
    private int Strengthen => DeadlyValue(DeadlyStrengthen, BaseStrengthen);
    private int Weaken => DeadlyValue(DeadlyWeaken, BaseWeaken);

    // A hit is stopped by the sphere: its surface ripples like water from the point struck, on
    // the side facing the players (harder while Intangible), and she does not flash.
    internal override bool TryPlayStandeeHit(NCreature node)
    {
        base.TryPlayStandeeHit(node);
        var at = new Vector2((float)GD.RandRange(-0.7, -0.3), (float)GD.RandRange(-0.45, 0.4));
        var strength = Creature.GetPower<IntangiblePower>() is null ? 1f : 1.6f;
        return FourthActStandeeMaterial.TryGet(node)?.Impact(at, strength) == true;
    }

    // A taken card going into the sphere: a smaller ripple where it went in (unit-disc point),
    // and what is left of it runs into the hole her hands hold open.
    internal void ReceiveCard(Vector2 at)
    {
        FourthActStandeeMaterial.TryGet(Creature)?.Impact(at, CardImpactStrength);
        if (Creature.GetCreatureNode() is { } node)
            FourthActRigActor.Find(node)?.Send("take_card",
                node.VfxSpawnPosition + at * SphereRadius * node.Visuals.GlobalScale.X);
    }

    // Her hands stay open while cards are on their way and close on the last one.
    internal void HoldForCards(bool coming) =>
        FourthActRigActor.Find(Creature.GetCreatureNode())?.Send("take_cards", coming);

    // Where she draws them to (canvas position), or null without her rig.
    internal Vector2? CardFocus => FourthActRigActor.Find(Creature.GetCreatureNode())?.Send("card_focus")
        is { VariantType: Variant.Type.Vector2 } point ? point.AsVector2() : null;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var start = new MoveState(StartVoidMove.Id, StartVoid, new DebuffIntent(strong: true), new StatusIntent(StartVoidCount))
        {
            FollowUpStateId = "ATTACK_BRANCH",
            MustPerformOnceBeforeTransitioning = true
        };
        var thump = new MoveState(ThumpMove.Id, ThumpAttack, new SingleAttackIntent(() => ThumpDamage))
        {
            FollowUpStateId = "NON_ATTACK_BRANCH"
        };
        var batter = new MoveState(BatterMove.Id, BatterAttack, new MultiAttackIntent(BatterDamage, () => BatterHits))
        {
            FollowUpStateId = "NON_ATTACK_BRANCH"
        };
        var destruction = new MoveState(DestructionMove.Id, Destruction, new SingleAttackIntent(() => DestructionDamage), new CardDebuffIntent(), new StatusIntent(DestructionVoid))
        {
            FollowUpStateId = "ATTACK_BRANCH"
        };
        var strengthen = new MoveState(StrengthenMove.Id, StrengthenSelf, new BuffIntent())
        {
            FollowUpStateId = "ATTACK_BRANCH"
        };
        var weaken = new MoveState(WeakenMove.Id, WeakenPlayers, new DebuffIntent())
        {
            FollowUpStateId = "ATTACK_BRANCH"
        };

        var attackBranch = new RandomBranchState("ATTACK_BRANCH");
        attackBranch.AddBranch(thump, MoveRepeatType.CanRepeatForever, 50f);
        attackBranch.AddBranch(batter, MoveRepeatType.CanRepeatForever, 50f);

        var nonAttackBranch = new RandomBranchState("NON_ATTACK_BRANCH");
        nonAttackBranch.AddBranch(destruction, MoveRepeatType.CanRepeatForever, 33f);
        nonAttackBranch.AddBranch(strengthen, MoveRepeatType.CanRepeatForever, 33f);
        nonAttackBranch.AddBranch(weaken, MoveRepeatType.CanRepeatForever, 34f);

        return new MonsterMoveStateMachine(
            [start, thump, batter, destruction, strengthen, weaken, attackBranch, nonAttackBranch],
            start);
    }

    private Task StartVoid(IReadOnlyList<Creature> targets) =>
        PerformAsync(async () =>
        {
            foreach (var target in targets)
            {
                await PowerCmd.Apply<ClassicNothingMonsterPower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null, false);
                await AddVoids(target, StartVoidCount);
            }
        }, targets);

    private Task ThumpAttack(IReadOnlyList<Creature> targets) =>
        AttackAsync(DamageCmd.Attack(ThumpDamage).FromMonster(this));

    private Task BatterAttack(IReadOnlyList<Creature> targets)
    {
        var hits = BatterHits;
        var move = hits == DeadlyBatterHits ? BatterFourMove : BatterMove;
        return AttackAsync(move.Id, DamageCmd.Attack(BatterDamage).FromMonster(this).WithHitCount(hits));
    }

    private async Task Destruction(IReadOnlyList<Creature> targets)
    {
        await AttackAsync(DamageCmd.Attack(DestructionDamage).FromMonster(this));

        foreach (var target in targets)
        {
            await PurgeRandomCombatCards(target, DestructionExhaust);
            await AddVoids(target, DestructionVoid);
        }
    }

    private Task StrengthenSelf(IReadOnlyList<Creature> targets) =>
        PerformAsync(async () =>
        {
            foreach (var power in Creature.Powers.ToList())
                await PowerCmd.Remove(power);

            // Native Intangible decrements at enemy turn end; 2 stacks cover the following player turn.
            await PowerCmd.Apply<IntangiblePower>(new ThrowingPlayerChoiceContext(), Creature, 2, Creature, null, false);
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, Strengthen, Creature, null, false);
        });

    private Task WeakenPlayers(IReadOnlyList<Creature> targets) =>
        PerformAsync(async () =>
        {
            foreach (var target in targets)
            {
                await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), target, Weaken, Creature, null, false);
                await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, Weaken, Creature, null, false);
                await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, Weaken, Creature, null, false);
            }
        }, targets);

    private static async Task AddVoids(Creature target, int count)
    {
        if (target.Player is not { } player || target.CombatState is not { } combatState)
            return;

        var cards = Enumerable.Range(0, count)
            .Select(_ => (CardModel)combatState.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Void>(player))
            .ToList();
        CardCmd.PreviewCardPileAdd(await SakuraGeneratedCardLifecycle.AddGeneratedCardsToCombatWithResults(
            cards,
            PileType.Discard,
            player,
            CardPilePosition.Bottom));
    }

    // The cards she takes drift into her sphere (TheNothingCardTheftVfx) instead of the native
    // removal smoke; the Voids follow once they are gone.
    private async Task PurgeRandomCombatCards(Creature target, int count)
    {
        if (target.Player is not { } player || count <= 0)
            return;

        var candidates = CardPile.GetCards(player, PileType.Hand, PileType.Draw, PileType.Discard).ToList();
        var removed = new List<CardModel>();
        for (var i = 0; i < count && candidates.Count > 0; i++)
        {
            var card = player.RunState.Rng.CombatCardSelection.NextItem(candidates);
            if (card is null)
                break;

            candidates.Remove(card);
            removed.Add(card);
        }

        if (removed.Count == 0)
            return;

        var theft = TheNothingCardTheftVfx.Begin(removed, Creature);
        await CardPileCmd.RemoveFromCombat(removed, skipVisuals: true);
        if (theft is not null)
            await theft.WaitAsync();
    }

    private static int DeadlyValue(int deadly, int normal) =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, deadly, normal);

    private static IEnumerable<string> GetIntentAssets()
    {
        AbstractIntent[] intents =
        [
            new DebuffIntent(strong: true),
            new StatusIntent(BaseStartVoid),
            new SingleAttackIntent(BaseThumpDamage),
            new MultiAttackIntent(BaseBatterDamage, BaseBatterHits),
            new CardDebuffIntent(),
            new BuffIntent(),
            new DebuffIntent()
        ];
        return intents.SelectMany(static intent => intent.AssetPaths).Distinct();
    }
}
