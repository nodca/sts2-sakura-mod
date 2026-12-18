using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Extensions;
using SakuraMod.SakuraModCode.Powers;
using STS2RitsuLib.Cards.DynamicVars;

namespace SakuraMod.SakuraModCode.Cards;

public class Blaze() : TransparentExtraEffectCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(BlazePhoenixVfx.AssetPaths);

    internal const int MaxCardsToExhaust = 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [SakuraKeywords.Fire];
    internal override IEnumerable<string> ReferencedStaticHoverTipKeys => [SakuraMemoryPile.PileId];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(30),
        new ExtraDamageVar(2),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(BlazeRules.ExhaustedCardMultiplier)
    ];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play, SakuraExtraEffectActivation activation)
    {
        await ExhaustSelectedFuel(choiceContext);

        var target = RequiredTarget(play);
        // Presentation input only: the exhaust pile is the bird's fuel, and the
        // extra effect makes it visibly stronger. Damage still reads the pile
        // through BlazeRules.ExhaustedCardMultiplier.
        var fuel = new BlazePhoenixVfx.Fuel(
            CardPile.Get(PileType.Exhaust, Owner)?.Cards.Count ?? 0,
            TransparentCard.UsesMagicChargeExtraEffect(this));
        await BlazePhoenixVfx.PlayOrResolveAsync(this, Owner.Creature, target, fuel, async cues =>
        {
            // Before the attack: the damage number belongs on the frame the bird
            // strikes, not after it.
            cues.Strike();
            await DealDamage(choiceContext, play, target, DynamicVars.CalculatedDamage);
            // The removal list is read at removal time, exactly as before; the cue
            // only wraps it so the pile can burn to ash where its button was.
            await cues.AshAsync(() => CardPileCmd.RemoveFromCombat(
                CardPile.Get(PileType.Exhaust, Owner)?.Cards.ToList() ?? [],
                skipVisuals: false));
        });
    }

    // Fuel comes from the hand and Memory. With an empty Memory the native hand
    // selection stays; otherwise one grid offers both, hand cards first.
    private async Task ExhaustSelectedFuel(PlayerChoiceContext choiceContext)
    {
        var hand = CardPile.GetCards(Owner, PileType.Hand)
            .Where(card => card != this)
            .ToList();
        var memory = (SakuraMemoryPile.Get(Owner)?.Cards ?? [])
            .Where(SakuraSourceCardRules.CanBeTargetedByClearCardEffects)
            .ToList();
        if (memory.Count == 0)
        {
            await ExhaustSelectedHandCards(choiceContext, hand);
            return;
        }

        List<CardModel> choices = [.. hand, .. memory];
        var maxSelect = Math.Min(MaxCardsToExhaust, choices.Count);
        var previews = choices.Select(card => card.CreateClone()).ToList();
        var picked = await CardSelectCmd.FromSimpleGrid(
            choiceContext,
            previews,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, maxSelect)
            {
                Cancelable = true
            });
        var selected = picked
            .Select(preview => previews.IndexOf(preview))
            .Where(index => index >= 0)
            .Select(index => choices[index])
            .ToList();
        foreach (var card in selected)
            await CardCmd.Exhaust(choiceContext, card);
    }

    private async Task ExhaustSelectedHandCards(PlayerChoiceContext choiceContext, List<CardModel> hand)
    {
        var maxSelect = Math.Min(MaxCardsToExhaust, hand.Count);
        if (maxSelect == 0)
            return;

        var selected = await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, maxSelect)
            {
                Cancelable = true
            },
            card => hand.Contains(card),
            this);
        foreach (var card in selected)
            await CardCmd.Exhaust(choiceContext, card);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(5);
        DynamicVars.ExtraDamage.UpgradeValueBy(1);
    }
}

internal static class BlazeRules
{
    public static decimal ExhaustedCardMultiplier(CardModel card, Creature? target) =>
        card.Owner is { } owner
            ? (CardPile.Get(PileType.Exhaust, owner)?.Cards.Count ?? 0)
                * (TransparentCard.UsesMagicChargeExtraEffect(card) ? 2 : 1)
            : 0;
}
