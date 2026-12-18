using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Content;
using STS2RitsuLib.Models.Capabilities;

namespace SakuraMod.SakuraModCode.Cards;

/// <summary>
/// Shows a Source Card's live preview line (<see cref="SakuraSourceCard.PreviewDescription"/>).
/// Hover tips come from <see cref="SakuraCardHoverTipCapability"/>; this entry keeps its
/// registered id for compatibility.
/// </summary>
internal sealed class SakuraSourceCardTextCapability :
    CardCapability,
    ICardDescriptionContributor
{
    public static readonly string CapabilityIdValue =
        ModContentRegistry.GetQualifiedModelCapabilityId(MainFile.ModId, "CLASSIC_SAKURA_CARD_TEXT");

    public override string CapabilityId => CapabilityIdValue;
    public override bool ShouldReceiveOwnerHooks => false;

    public IEnumerable<CardDescriptionFragment> GetDescriptionFragments(CardDescriptionContext context)
    {
        // Fragments sort by ascending Order across capabilities; the Extra line
        // (SakuraExtraEffectTextCapability) uses the default 0, so the preview sits above it.
        if (context.Card is SakuraSourceCard card && card.PreviewDescription(context.Target) is { } preview)
            yield return new CardDescriptionFragment(preview, CardDescriptionFragmentPlacement.AfterBase, -100);
    }
}

internal static class SakuraSourceCardTextCapabilities
{
    public static void Register() =>
        ModContentRegistry.For(MainFile.ModId)
            .RegisterModelCapability<SakuraSourceCardTextCapability>(
                ModelPublicEntryOptions.FromStem("CLASSIC_SAKURA_CARD_TEXT"));
}
