using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Character;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using STS2RitsuLib.Content;
using STS2RitsuLib.Models.Capabilities;

namespace SakuraMod.SakuraModCode.Cards;

public interface ISakuraForgottenImmune;

public sealed class SynchronizedCardPairModifier : SakuraCardStateCapability
{
    private static readonly HashSet<SynchronizedPairKey> ResolvingPairs = [];
    internal static IReadOnlyList<PileType> AutoPlayPileTypes { get; } =
        [PileType.Hand, PileType.Draw, PileType.Discard];
    private List<CardModel> _pairedCards = [];

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _pairedCards = [.. _pairedCards];
    }

    public void AddPairedCard(CardModel pairedCard)
    {
        if (Owner is null || pairedCard == Owner || _pairedCards.Contains(pairedCard))
            return;

        _pairedCards.Add(pairedCard);
    }

    protected override void ModifyDescriptionPost(Creature? target, ref string description)
    {
        if (Owner is not { } card)
            return;

        if (SakuraStateText.SynchronizedLine(card) is { } line)
            description += line;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay play)
    {
        if (play.Card != Owner || Owner is null)
            return;

        var card = Owner;
        var pairedCardsToConsume = _pairedCards.ToList();
        try
        {
            foreach (var pairedCard in pairedCardsToConsume)
            {
                if (!CanAutoPlay(pairedCard))
                    continue;

                var target = AutoPlayTarget(play, pairedCard);
                if (target is null)
                    continue;

                var pair = SynchronizedPairKey.Create(card, pairedCard);
                if (!ResolvingPairs.Add(pair))
                    continue;

                try
                {
                    await CardCmd.AutoPlay(choiceContext, pairedCard, target, AutoPlayType.Default, false, false);
                }
                finally
                {
                    ResolvingPairs.Remove(pair);
                }
            }
        }
        finally
        {
            ConsumePairs(card, pairedCardsToConsume);
        }
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Owner?.Owner?.Creature is { } ownerCreature
            && ownerCreature.Side == side
            && participants.Contains(ownerCreature))
            base.RemoveFromOwner();

        return Task.CompletedTask;
    }

    public IReadOnlyList<CardModel> AutoPlayPairedCards() =>
        _pairedCards
            .Where(CanAutoPlay)
            .ToList();

    private static void ConsumePairs(CardModel card, IReadOnlyList<CardModel> pairedCards)
    {
        foreach (var pairedCard in pairedCards)
        {
            RemovePairedCardReference(card, pairedCard);
            RemovePairedCardReference(pairedCard, card);
        }
    }

    private static void RemovePairedCardReference(CardModel card, CardModel pairedCard)
    {
        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<SynchronizedCardPairModifier>().ToArray())
            modifier.RemovePairedCard(pairedCard);
    }

    private void RemovePairedCard(CardModel pairedCard)
    {
        _pairedCards.RemoveAll(card => ReferenceEquals(card, pairedCard));
        if (_pairedCards.Count == 0 && Owner is not null)
            RemoveFromOwner();
    }

    private bool CanAutoPlay(CardModel pairedCard)
    {
        var owner = Owner?.Owner;
        return owner is not null
               && pairedCard.Owner == owner
               && IsInSynchronizedAutoPlayPile(pairedCard, owner);
    }

    private static bool IsInSynchronizedAutoPlayPile(CardModel card, Player owner) =>
        AutoPlayPileTypes.Any(pileType =>
            CardPile.Get(pileType, owner)?.Cards.Contains(card) == true);

    private Creature? AutoPlayTarget(CardPlay play, CardModel card)
    {
        return card.TargetType switch
        {
            TargetType.AnyEnemy or TargetType.AllEnemies => EnemyTarget(play, card),
            TargetType.RandomEnemy => RandomEnemyTarget(card),
            _ => card.Owner?.Creature
        };
    }

    private static Creature? EnemyTarget(CardPlay play, CardModel card) =>
        IsValidEnemyTarget(play.Target, card)
            ? play.Target
            : RandomEnemyTarget(card);

    private static Creature? RandomEnemyTarget(CardModel card)
    {
        var targets = card.CombatState?.HittableEnemies
            .Where(enemy => enemy.IsAlive)
            .ToList();
        return targets is { Count: > 0 }
            ? card.Owner?.RunState.Rng.CombatTargets.NextItem(targets)
            : null;
    }

    private static bool IsValidEnemyTarget(Creature? target, CardModel card) =>
        target is { IsAlive: true }
        && card.CombatState?.HittableEnemies.Contains(target) == true;

    private readonly struct SynchronizedPairKey : IEquatable<SynchronizedPairKey>
    {
        private readonly CardModel _first;
        private readonly CardModel _second;

        private SynchronizedPairKey(CardModel first, CardModel second)
        {
            _first = first;
            _second = second;
        }

        public static SynchronizedPairKey Create(CardModel first, CardModel second)
        {
            var firstHash = RuntimeHelpers.GetHashCode(first);
            var secondHash = RuntimeHelpers.GetHashCode(second);
            return firstHash <= secondHash
                ? new SynchronizedPairKey(first, second)
                : new SynchronizedPairKey(second, first);
        }

        public bool Equals(SynchronizedPairKey other) =>
            ReferenceEquals(_first, other._first) && ReferenceEquals(_second, other._second);

        public override bool Equals(object? obj) =>
            obj is SynchronizedPairKey other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(RuntimeHelpers.GetHashCode(_first), RuntimeHelpers.GetHashCode(_second));
    }
}

public sealed class TemporaryModifier : SakuraCardStateCapability
{
    private const string DelayedRemovalTurnsKey = "DelayedRemovalTurns";
    private const string ReturnsToMemoryKey = "ReturnsToMemory";
    // Player -> the PlayerCombatState.TurnNumber whose cleanup already ran. Every
    // Temporary card hears AfterSideTurnEnd; only the first one per turn cleans.
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<Player, int>> CleanupFinishedByCombat = new();
    private static readonly PileType[] CleanupPileOrder =
    [
        PileType.Hand,
        PileType.Play,
        PileType.Discard,
        PileType.Draw
    ];

    public int DelayedRemovalTurns { get; private set; }
    public bool ReturnsToMemory { get; private set; } = true;
    internal static IReadOnlyList<PileType> CleanupPileTypes => CleanupPileOrder;

    public void DelayRemoval(int turns)
    {
        if (turns <= 0)
            return;

        DelayedRemovalTurns += turns;
    }

    public void PreventMemoryReturn() => ReturnsToMemory = false;

    protected override JsonNode? SaveAdditionalState() =>
        new JsonObject
        {
            [DelayedRemovalTurnsKey] = DelayedRemovalTurns,
            [ReturnsToMemoryKey] = ReturnsToMemory
        };

    protected override void LoadAdditionalState(JsonNode? state, int schemaVersion)
    {
        DelayedRemovalTurns = state?[DelayedRemovalTurnsKey]?.GetValue<int>() ?? 0;
        ReturnsToMemory = state?[ReturnsToMemoryKey]?.GetValue<bool>() ?? true;
    }

    // Cards drawn by SakuraDescriptionRegion show Forgotten as a header projected from state;
    // every other card (e.g. a vanilla Status made Forgotten) carries it as a description line.
    protected override void ModifyDescriptionPost(Creature? target, ref string description)
    {
        if (Owner is { } card && !SakuraDescriptionRegion.AppliesTo(card))
            description += SakuraStateText.TemporaryLine();
    }

    protected override IEnumerable<string> HoverTipKeys(CardModel card) =>
        [SakuraCardHoverTips.TemporaryTipKey];

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        var player = Owner?.Owner;
        if (player?.Creature is not { } ownerCreature
            || ownerCreature.Side != side
            || !participants.Contains(ownerCreature))
            return;

        await CleanupTemporaryCards(choiceContext, player);
    }

    private static async Task CleanupTemporaryCards(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (player.Creature.CombatState is { } combatState
            && player.PlayerCombatState is { } playerCombat)
        {
            var cleanedTurns = CleanupFinishedByCombat.GetValue(combatState, _ => []);
            if (cleanedTurns.TryGetValue(player, out var cleanedTurn) && cleanedTurn == playerCombat.TurnNumber)
                return;

            cleanedTurns[player] = playerCombat.TurnNumber;
        }

        foreach (var card in TemporaryCardsInCleanupOrder(player))
        {
            if (card.Pile?.IsCombatPile != true || !card.IsTemporary())
                continue;
            if (ConsumeTemporaryRemovalDelay(card))
                continue;

            await RemoveTemporaryFromCombat(choiceContext, card);
        }
    }

    private static IEnumerable<CardModel> TemporaryCardsInCleanupOrder(MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        foreach (var pileType in CleanupPileOrder)
        {
            var pile = CardPile.Get(pileType, player);
            if (pile is null)
                continue;

            foreach (var card in pile.Cards.ToArray())
            {
                if (card.IsTemporary())
                    yield return card;
            }
        }
    }

    public static async Task RemoveTemporaryFromCombat(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (card.Pile?.IsCombatPile != true)
            return;

        if (card.ReturnsToMemoryAfterTemporary())
        {
            await SakuraMemoryPile.MoveTemporaryCardIntoMemory(card);
            return;
        }

        TemporaryDissolveVfx.Play(card);
        SakuraForgotten.NotifyCleared(card);
        await CardPileCmd.RemoveFromCombat(card, true);
    }

    private static bool ConsumeTemporaryRemovalDelay(CardModel card)
    {
        var delayed = false;
        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<TemporaryModifier>())
            delayed |= modifier.ConsumeRemovalDelay();

        return delayed;
    }

    private bool ConsumeRemovalDelay()
    {
        if (DelayedRemovalTurns <= 0)
            return false;

        DelayedRemovalTurns--;
        return true;
    }
}

public sealed class ReplayThisTurnModifier : SakuraCardStateCapability
{
    private const string AmountKey = "Amount";
    private bool _applied;

    public int Amount { get; private set; }

    public void SetAmount(int amount)
    {
        if (amount <= 0)
            return;

        Amount = amount;
    }

    protected override void OnAttach(CardModel owner)
    {
        base.OnAttach(owner);
        ApplyToOwner();
    }

    protected override JsonNode? SaveAdditionalState() =>
        new JsonObject { [AmountKey] = Amount };

    protected override void LoadAdditionalState(JsonNode? state, int schemaVersion)
    {
        Amount = state?[AmountKey]?.GetValue<int>() ?? 0;
        ApplyToOwner();
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Owner?.Owner?.Creature is { } ownerCreature
            && ownerCreature.Side == side
            && participants.Contains(ownerCreature))
            RemoveReplayStateFromOwner();

        return Task.CompletedTask;
    }

    private void RemoveReplayStateFromOwner()
    {
        if (Owner is not { } card)
            return;

        if (_applied)
        {
            card.BaseReplayCount = Math.Max(0, card.BaseReplayCount - Amount);
            _applied = false;
        }

        base.RemoveFromOwner();
    }

    private void ApplyToOwner()
    {
        if (_applied || Owner is null || Amount <= 0)
            return;

        Owner.BaseReplayCount += Amount;
        _applied = true;
    }
}

public abstract class SakuraCardStateCapability : CardCapability, ICardDescriptionContributor, ICardHoverTipContributor
{
    private const string DescriptionFragmentTable = "cards";
    private const string DescriptionFragmentKey = "SAKURAMOD-GENERIC.capabilityDescriptionFragment";

    public static IEnumerable<SakuraCardStateCapability> Modifiers(CardModel card) =>
        card.Capabilities().All.OfType<SakuraCardStateCapability>();

    public static void AddModifier(CardModel card, SakuraCardStateCapability modifier) =>
        card.AddCapability(modifier, allowMerge: false);

    public static void RemoveModifier(CardModel card, SakuraCardStateCapability modifier) =>
        card.Capabilities().Remove(modifier);

    public IEnumerable<CardDescriptionFragment> GetDescriptionFragments(CardDescriptionContext context)
    {
        var description = "";
        ModifyDescriptionPost(context.Target, ref description);
        if (string.IsNullOrEmpty(description))
            return [];

        var text = new LocString(DescriptionFragmentTable, DescriptionFragmentKey);
        text.Add("Text", description);
        return [new CardDescriptionFragment(text, CardDescriptionFragmentPlacement.AfterBase)];
    }

    protected virtual void ModifyDescriptionPost(Creature? target, ref string description)
    {
    }

    public IEnumerable<IHoverTip> GetHoverTips(CardModel card) =>
        HoverTipKeywords(card).Select(HoverTipFactory.FromKeyword)
            .Concat(HoverTipKeys(card).Select(key => (IHoverTip)SakuraCardHoverTips.StaticTip(key)))
            .Distinct();

    internal IEnumerable<CardKeyword> HoverTipKeywordDecisions(CardModel card) => HoverTipKeywords(card);

    internal IEnumerable<string> HoverTipKeyDecisions(CardModel card) => HoverTipKeys(card);

    protected virtual IEnumerable<CardKeyword> HoverTipKeywords(CardModel card) => [];

    protected virtual IEnumerable<string> HoverTipKeys(CardModel card) => [];
}

// Runtime-generated card text. Every word comes from the localization tables.
internal static class SakuraStateText
{
    public static string TemporaryLine() =>
        $"\n{new LocString("cards", "SAKURAMOD-GENERIC.forgottenLine").GetFormattedText()}";

    public static string TemporaryLabel() =>
        $"[red]{new LocString("static_hover_tips", $"{SakuraCardHoverTips.TemporaryTipKey}.title").GetFormattedText()}[/red]";

    public static string? SynchronizedLine(CardModel card)
    {
        var pairedNames = card.SynchronizedAutoPlayPairedCards()
            .Select(CardNameWithUpgrade)
            .ToList();
        if (pairedNames.Count == 0)
            return null;

        var separator = new LocString("cards", "SAKURAMOD-SYNCHRONIZED.cardSeparator").GetFormattedText();
        var line = new LocString("cards", "SAKURAMOD-SYNCHRONIZED.line");
        line.Add("Cards", string.Join(separator, pairedNames));
        return line.GetFormattedText();
    }

    private static string CardNameWithUpgrade(CardModel card)
    {
        var title = card.TitleLocString.GetFormattedText();
        return card.IsUpgraded ? $"{title}+" : title;
    }
}

public static class SakuraCardStates
{
    public static void Register()
    {
        var registry = ModContentRegistry.For(MainFile.ModId);
        registry.RegisterModelCapability<SynchronizedCardPairModifier>();
        registry.RegisterModelCapability<TemporaryModifier>();
        registry.RegisterModelCapability<ReplayThisTurnModifier>();
    }

    public static bool IsTemporary(this CardModel card) =>
        SakuraCardStateCapability.Modifiers(card).Any(modifier => modifier is TemporaryModifier);

    public static bool ReturnsToMemoryAfterTemporary(this CardModel card) =>
        SakuraCardStateCapability.Modifiers(card)
            .OfType<TemporaryModifier>()
            .Any(static modifier => modifier.ReturnsToMemory);

    public static bool DelayTemporaryRemoval(this CardModel card, int turns)
    {
        var temporary = SakuraCardStateCapability.Modifiers(card).OfType<TemporaryModifier>().FirstOrDefault();
        if (temporary is null)
            return false;

        temporary.DelayRemoval(turns);
        return true;
    }

    public static void MakeTemporary(this CardModel card, bool returnsToMemory = true)
    {
        if (card is ISakuraForgottenImmune)
            return;

        var modifier = SakuraCardStateCapability.Modifiers(card)
            .OfType<TemporaryModifier>()
            .FirstOrDefault();
        if (modifier is null)
        {
            modifier = NewModifier<TemporaryModifier>();
            SakuraCardStateCapability.AddModifier(card, modifier);
        }

        if (!returnsToMemory)
            modifier.PreventMemoryReturn();
    }

    public static IReadOnlyList<CardModel> SynchronizedAutoPlayPairedCards(this CardModel card)
    {
        List<CardModel> pairedCards = [];
        HashSet<CardModel> seen = new(ReferenceEqualityComparer.Instance);
        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<SynchronizedCardPairModifier>())
        {
            foreach (var pairedCard in modifier.AutoPlayPairedCards())
            {
                if (ReferenceEquals(pairedCard, card))
                    continue;

                if (seen.Add(pairedCard))
                    pairedCards.Add(pairedCard);
            }
        }

        return pairedCards;
    }

    public static async Task Stabilize(this CardModel card, PlayerChoiceContext choiceContext)
    {
        if (!card.RemoveTemporaryForStabilize())
            return;

        await SakuraForgotten.NotifyStabilized(choiceContext, card);
    }

    public static void StabilizeWithoutTrigger(this CardModel card)
    {
        card.RemoveTemporaryForStabilize();
        SakuraForgotten.NotifyCleared(card);
    }

    public static void SynchronizeWith(this CardModel first, CardModel second)
    {
        if (first == second)
            return;

        GetOrAddSynchronizedCardPairModifier(first).AddPairedCard(second);
        GetOrAddSynchronizedCardPairModifier(second).AddPairedCard(first);
    }

    public static void RemoveTemporaryForExchange(this CardModel card)
    {
        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<TemporaryModifier>().ToArray())
            SakuraCardStateCapability.RemoveModifier(card, modifier);
        SakuraForgotten.NotifyCleared(card);
    }

    private static bool RemoveTemporaryForStabilize(this CardModel card)
    {
        var removed = false;
        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<TemporaryModifier>().ToArray())
        {
            SakuraCardStateCapability.RemoveModifier(card, modifier);
            removed = true;
        }

        return removed;
    }

    public static void RemovePlaybackState(this CardModel card)
    {
        card.RemoveTemporaryForExchange();

        foreach (var modifier in SakuraCardStateCapability.Modifiers(card)
                     .Where(modifier => modifier is SynchronizedCardPairModifier)
                     .ToArray())
            SakuraCardStateCapability.RemoveModifier(card, modifier);

        foreach (var modifier in SakuraCardStateCapability.Modifiers(card).OfType<ReplayThisTurnModifier>().ToArray())
        {
            card.BaseReplayCount = Math.Max(0, card.BaseReplayCount - modifier.Amount);
            SakuraCardStateCapability.RemoveModifier(card, modifier);
        }
    }

    public static void AddReplayThisTurn(this CardModel card, int amount)
    {
        if (amount <= 0)
            return;

        var modifier = NewModifier<ReplayThisTurnModifier>();
        modifier.SetAmount(amount);
        SakuraCardStateCapability.AddModifier(card, modifier);
    }

    private static T NewModifier<T>() where T : SakuraCardStateCapability =>
        ModelCapabilityRegistry.Create<T>();

    private static SynchronizedCardPairModifier GetOrAddSynchronizedCardPairModifier(CardModel card)
    {
        var modifier = SakuraCardStateCapability.Modifiers(card).OfType<SynchronizedCardPairModifier>().FirstOrDefault();
        if (modifier is not null)
            return modifier;

        modifier = NewModifier<SynchronizedCardPairModifier>();
        SakuraCardStateCapability.AddModifier(card, modifier);
        return modifier;
    }

}
