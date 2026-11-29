using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Extensions;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Utils;
using CoreVoid = MegaCrit.Sts2.Core.Models.Cards.Void;

namespace SakuraMod.SakuraModCode.Relics;

public class ClassicGemBroochRelic : SakuraRelicModel
{
    private const int MaxRemovalsPerIdentity = 1;

    protected override string IconFileName => "gem_brooch.png";
    public override RelicRarity Rarity => RelicRarity.Shop;
    public override bool HasUponPickupEffect => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(MaxRemovalsPerIdentity)];

    public override async Task AfterObtained()
    {
        var plan = BuildDeckPlan(Owner.Deck.Cards);

        foreach (var duplicate in plan.Duplicates)
            await CardPileCmd.RemoveFromDeck(duplicate);
    }

    internal static SakuraGemBroochDeckPlan BuildDeckPlan(IEnumerable<CardModel> deckCards)
    {
        var cards = deckCards.ToList();
        List<CardModel> retainedCards = [];
        List<CardModel> duplicates = [];

        AddIdentityPlan(cards.OfType<ClowSword>(), retainedCards, duplicates);
        AddIdentityPlan(cards.OfType<ClowShield>(), retainedCards, duplicates);

        return new SakuraGemBroochDeckPlan(retainedCards, duplicates);
    }

    private static void AddIdentityPlan<TCard>(
        IEnumerable<TCard> cards,
        List<CardModel> retainedCards,
        List<CardModel> duplicates)
        where TCard : CardModel
    {
        var matching = cards.ToList();
        if (matching.Count == 0)
            return;

        if (matching.Count == 1)
        {
            retainedCards.Add(matching[0]);
            return;
        }

        var minUpgradeLevel = matching.Min(static card => card.CurrentUpgradeLevel);
        var duplicateToRemove = matching.Last(card => card.CurrentUpgradeLevel == minUpgradeLevel);
        duplicates.Add(duplicateToRemove);

        foreach (var card in matching)
        {
            if (!ReferenceEquals(card, duplicateToRemove))
                retainedCards.Add(card);
        }
    }
}

