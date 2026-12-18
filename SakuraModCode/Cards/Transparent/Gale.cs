using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Extensions;

namespace SakuraMod.SakuraModCode.Cards;

public class Gale() : TransparentExtraEffectCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(GaleGustVfx.AssetPaths);

    public override IEnumerable<CardKeyword> CanonicalKeywords => [SakuraKeywords.Wind];
    internal override IEnumerable<string> ReferencedStaticHoverTipKeys =>
        [SakuraCardHoverTips.TemporaryTipKey];
    internal override bool UsesNativeAttackAnimation => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, ValueProp.Move),
        new GalePlaysUntilDrawVar(),
        new CardsVar("Cards", 2),
        new CardsVar("DrawRequirementIncrease", 1),
        new CardsVar("ExtraCopies", 2)
    ];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play, SakuraExtraEffectActivation activation)
    {
        var target = RequiredTarget(play);
        await GaleGustVfx.PlayOrResolveAsync(this, Owner.Creature, target, async cues =>
        {
            cues.Impact();
            await DealDamage(
                choiceContext,
                play,
                target,
                DynamicVars.Damage.IntValue,
                DynamicVars.Damage.Props);

            if (activation.IsActive)
                await ApplyExtraEffect(choiceContext);
        });
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await base.AfterCardPlayed(choiceContext, play);

        if (play.Card != this || !GaleRules.ShouldDrawAfterPlay(GaleRules.PlayedCount(Owner)))
            return;

        await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].IntValue, Owner, false);
    }

    private async Task ApplyExtraEffect(PlayerChoiceContext choiceContext)
    {
        for (var i = 0; i < DynamicVars["ExtraCopies"].IntValue; i++)
        {
            await SakuraGeneratedCardLifecycle.AddTemporaryCopyToHand(
                this,
                freeThisTurn: false,
                context: choiceContext);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

internal static class GaleRules
{
    internal const int InitialPlaysPerDraw = 2;

    internal static int PlayedCount(Player owner) =>
        SakuraCombatHistory.PlayedCardsThisCombat(owner, CountsAsGale);

    internal static bool CountsAsGale(CardModel card) => card is Gale;

    internal static bool ShouldDrawAfterPlay(int playedCount) =>
        playedCount > 0 && PlaysUntilNextDraw(playedCount - 1) == 1;

    internal static int PlaysUntilNextDraw(int playedCount)
    {
        var remainingPlays = Math.Max(0, playedCount);
        var requiredPlays = InitialPlaysPerDraw;
        while (remainingPlays >= requiredPlays)
        {
            remainingPlays -= requiredPlays;
            requiredPlays++;
        }

        return requiredPlays - remainingPlays;
    }
}

internal sealed class GalePlaysUntilDrawVar() : DynamicVar("PlaysUntilDraw", GaleRules.InitialPlaysPerDraw)
{
    public override void UpdateCardPreview(
        CardModel card,
        CardPreviewMode previewMode,
        Creature? target,
        bool runGlobalHooks)
    {
        var playedCount = card.IsMutable && card.CombatState is not null
            ? GaleRules.PlayedCount(card.Owner)
            : 0;
        PreviewValue = GaleRules.PlaysUntilNextDraw(playedCount);
    }
}
