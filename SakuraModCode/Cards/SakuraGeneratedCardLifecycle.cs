using Godot;
using MegaCrit.Sts2.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Extensions;
using SakuraMod.SakuraModCode.Powers;
using System.Runtime.CompilerServices;

namespace SakuraMod.SakuraModCode.Cards;

public readonly record struct GeneratedCardOptions
{
    public PileType? Pile { get; init; }
    public CardPilePosition? Position { get; init; }
    public bool AddTemporary { get; init; }
    public bool PreventTemporaryMemoryReturn { get; init; }
    public bool FreeThisTurn { get; init; }
}

internal static class SakuraGeneratedCardLifecycle
{
    private static readonly ConditionalWeakTable<CardModel, GeneratedTransparentHandVisualMarker> GeneratedTransparentHandVisualCards = new();

    public static async Task<CardModel?> AddTemporaryCopyToHand(
        CardModel card,
        bool freeThisTurn) =>
        await AddGeneratedCopyToHand(
            card,
            TemporaryCopyOptions(freeThisTurn));

    public static Task<CardModel> AddTemporaryGeneratedCardToHand(
        CardModel card,
        bool freeThisTurn) =>
        AddGeneratedCardToCombat(card, TemporaryCopyOptions(freeThisTurn));

    public static Task<CardModel> AddGeneratedCardToHand(
        CardModel card,
        CardPilePosition position = CardPilePosition.Random,
        bool refreshGeneratedTransparentHandVisual = true) =>
        AddGeneratedCardToCombat(
            card,
            GeneratedCardToHandOptions(position),
            refreshGeneratedTransparentHandVisual);

    public static async Task<CardModel> AddGeneratedCardToCombat(
        CardModel card,
        PileType pile,
        Player? creator,
        CardPilePosition position = CardPilePosition.Random)
    {
        await AddGeneratedCardToCombatWithResult(card, pile, creator, position);
        return card;
    }

    public static async Task<CardPileAddResult> AddGeneratedCardToCombatWithResult(
        CardModel card,
        PileType pile,
        Player? creator,
        CardPilePosition position = CardPilePosition.Random)
    {
        var result = await CardPileCmd.AddGeneratedCardToCombat(card, pile, creator, position);
        NotifyGeneratedPileAddFinished(card, pile);
        return result;
    }

    public static async Task<IReadOnlyList<CardPileAddResult>> AddGeneratedCardsToCombatWithResults(
        IEnumerable<CardModel> cards,
        PileType pile,
        Player? creator,
        CardPilePosition position = CardPilePosition.Random)
    {
        var list = cards.ToList();
        var results = await CardPileCmd.AddGeneratedCardsToCombat(list, pile, creator, position);
        foreach (var card in list)
            NotifyGeneratedPileAddFinished(card, pile);
        return results;
    }

    public static async Task<CardModel?> AddGeneratedCopyToHand(
        CardModel card,
        GeneratedCardOptions options) =>
        await AddGeneratedCopy(
            card,
            options with
            {
                Pile = PileType.Hand
            });

    public static async Task<CardModel?> AddGeneratedCopy(
        CardModel card,
        GeneratedCardOptions options)
    {
        var copy = card.CreateClone();
        // Copy-generated Clear Cards keep the native generated-card hand animation intact.
        await AddGeneratedCardToCombat(
            copy,
            options,
            refreshGeneratedTransparentHandVisual: false);
        return copy;
    }

    public static async Task<CardModel> AddGeneratedCardToCombat(
        CardModel card,
        GeneratedCardOptions options = default,
        bool refreshGeneratedTransparentHandVisual = true)
    {
        await AddGeneratedCardToCombatWithResult(card, options, refreshGeneratedTransparentHandVisual);
        return card;
    }

    public static async Task<CardPileAddResult> AddGeneratedCardToCombatWithResult(
        CardModel card,
        GeneratedCardOptions options = default,
        bool refreshGeneratedTransparentHandVisual = true)
    {
        ApplyGeneratedCardOptions(card, options);

        var destinationPile = options.Pile ?? PileType.Hand;
        TrackGeneratedTransparentHandVisualCard(card, destinationPile, refreshGeneratedTransparentHandVisual);
        var result = await AddGeneratedCardToCombatWithResult(
            card,
            destinationPile,
            card.Owner,
            options.Position ?? CardPilePosition.Random);

        if (refreshGeneratedTransparentHandVisual)
            RefreshGeneratedTransparentHandVisual(card);
        return result;
    }

    private static void ApplyGeneratedCardOptions(CardModel card, GeneratedCardOptions options)
    {
        if (options.AddTemporary)
            card.MakeTemporary(returnsToMemory: !options.PreventTemporaryMemoryReturn);

        if (options.FreeThisTurn)
            card.EnergyCost.SetThisTurnOrUntilPlayed(0, reduceOnly: true);
    }

    private static void NotifyGeneratedPileAddFinished(CardModel card, PileType requestedPile)
    {
        if (requestedPile == PileType.Hand
            || card.Pile?.Type != requestedPile
            || card.Pile is not { IsCombatPile: true } pile)
            return;

        pile.InvokeCardAddFinished();
    }

    private static void RefreshGeneratedTransparentHandVisual(CardModel card)
    {
        if (!SakuraTransparentCardCatalog.IsTransparentCard(card) || card.Pile?.Type != PileType.Hand)
            return;

        var node = NCard.FindOnTable(card, PileType.Hand);
        node?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        RefreshGeneratedTransparentHandLayout(card, node);
    }

    private static void RefreshGeneratedTransparentHandLayout(CardModel card, NCard? node)
    {
        if (node is null || NCombatRoom.Instance?.Ui?.Hand is not { } hand)
            return;

        var holder = hand.GetCardHolder(card) as NHandCardHolder;
        if (holder is null || !ReferenceEquals(holder.CardNode, node))
            return;

        hand.ForceRefreshCardIndices();
        SettleGeneratedTransparentHandHolder(hand, holder, node);
    }

    internal static bool IsGeneratedTransparentHandVisualCard(CardModel? card) =>
        card is not null
        && SakuraTransparentCardCatalog.IsTransparentCard(card)
        && GeneratedTransparentHandVisualCards.TryGetValue(card, out _);

    internal static void BeforeGeneratedTransparentHandHolderSetCard(NCard card)
    {
        if (!IsGeneratedTransparentHandVisualCard(card.Model) || card.Scale == Vector2.One)
            return;

        card.Scale = Vector2.One;
    }

    private static void SettleGeneratedTransparentHandHolder(NPlayerHand hand, NHandCardHolder holder, NCard card)
    {
        var activeHolders = hand.ActiveHolders;
        var active = false;
        for (var i = 0; i < activeHolders.Count; i++)
        {
            if (!ReferenceEquals(activeHolders[i], holder))
                continue;

            active = true;
            break;
        }

        if (!active)
            return;

        holder.Position = holder.TargetPosition;
        holder.SetAngleInstantly(holder.TargetAngle);
        holder.SetScaleInstantly(HandPosHelper.GetScale(activeHolders.Count));

        if (card.Position != Vector2.Zero)
            card.Position = Vector2.Zero;
        if (card.Scale != Vector2.One)
            card.Scale = Vector2.One;
    }

    private static void TrackGeneratedTransparentHandVisualCard(
        CardModel card,
        PileType destinationPile,
        bool refreshGeneratedTransparentHandVisual)
    {
        if (!refreshGeneratedTransparentHandVisual
            || destinationPile != PileType.Hand
            || !SakuraTransparentCardCatalog.IsTransparentCard(card))
            return;

        GeneratedTransparentHandVisualCards.GetOrCreateValue(card);
    }

    private sealed class GeneratedTransparentHandVisualMarker;

    public static CardModel CreateManifestChoice(Player owner, CardModel source)
    {
        var copy = source.IsCanonical
            ? CreateCombatCardFromTemplate(owner, source)
            : CloneToUpgradeLevel(source, source.CurrentUpgradeLevel);
        UpgradeToLevel(copy, source.CurrentUpgradeLevel);
        return copy;
    }

    public static Task<CardModel> AddManifestChoiceToCombat(
        CardModel card,
        bool addTemporary = true,
        bool freeThisTurn = false) =>
        AddGeneratedCardToCombat(
            card,
            ManifestChoiceOptions(addTemporary, card.Owner.Creature.GetPower<KindnessPower>() is not null, freeThisTurn),
            refreshGeneratedTransparentHandVisual: false);

    public static CardModel CreateCombatCardFromTemplate(Player owner, CardModel source)
    {
        var scope = owner.Creature.CombatState
            ?? throw new InvalidOperationException($"Cannot create manifest choice {source.Id.Entry} outside combat.");
        return scope.CreateCard(source, owner);
    }

    public static CardModel CreateGeneratedChoice(SakuraCardModel source, CardModel card, bool upgraded)
    {
        var targetUpgradeLevel = upgraded
            ? Math.Max(1, card.CurrentUpgradeLevel)
            : card.CurrentUpgradeLevel;
        var choice = card.IsCanonical
            ? CreateCardFromTemplate(source, card)
            : CloneToUpgradeLevel(card, targetUpgradeLevel);
        UpgradeToLevel(choice, targetUpgradeLevel);
        return choice;
    }

    public static CardModel CloneToUpgradeLevel(CardModel source, int upgradeLevel)
    {
        var copy = source.CreateClone();
        UpgradeToLevel(copy, upgradeLevel);
        return copy;
    }

    public static void UpgradeToLevel(CardModel card, int upgradeLevel)
    {
        while (card.CurrentUpgradeLevel < upgradeLevel && card.IsUpgradable)
            card.UpgradeInternal();
    }

    public static void RemoveDetachedGeneratedChoices(IEnumerable<CardModel> choices)
    {
        foreach (var choice in choices)
        {
            if (choice.Pile is not null)
                continue;

            choice.CardScope?.RemoveCard(choice);
        }
    }

    internal static GeneratedCardOptions TemporaryCopyOptions(bool freeThisTurn) =>
        new()
        {
            AddTemporary = true,
            FreeThisTurn = freeThisTurn
        };

    internal static GeneratedCardOptions ManifestChoiceOptions(bool addTemporary, bool hasKindness, bool freeThisTurn) =>
        new()
        {
            AddTemporary = addTemporary && !hasKindness,
            FreeThisTurn = freeThisTurn
        };

    private static GeneratedCardOptions GeneratedCardToHandOptions(CardPilePosition position) =>
        new()
        {
            Pile = PileType.Hand,
            Position = position
        };

    private static CardModel CreateCardFromTemplate(SakuraCardModel source, CardModel card)
    {
        var scope = source.CardScope
            ?? throw new InvalidOperationException($"Cannot create generated {card.Id.Entry} without a card scope.");
        return scope.CreateCard(card, source.Owner);
    }
}
