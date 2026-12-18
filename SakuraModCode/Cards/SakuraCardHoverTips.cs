using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;

namespace SakuraMod.SakuraModCode.Cards;

/// <summary>
/// The one resolver behind every Sakura card's hover tips. A card declares what its own text
/// references (<see cref="SakuraCardModel.ReferencedCardTypes"/>, <see cref="SakuraCardModel.ReferencedPowerTypes"/>,
/// <see cref="SakuraCardModel.ReferencedKeywords"/>, <see cref="SakuraCardModel.ReferencedStaticHoverTipKeys"/>),
/// as vanilla cards declare <c>ExtraHoverTips</c>. This module adds the tips the catalog implies
/// (the Sakura form of a Clow Card, the Void a Sakura Card adds, Spell Card, element and element-state
/// tips) and the tips a referenced tip depends on. <see cref="Plan"/> is pure, so fast tests read it
/// without <see cref="ModelDb"/>.
/// </summary>
internal static class SakuraCardHoverTips
{
    internal const string TemporaryTipKey = "SAKURAMOD-TEMPORARY";
    internal const string ReflectionTipKey = "SAKURAMOD-REFLECTION";
    internal const string LabyrinthTipKey = "SAKURAMOD-ENTER_LABYRINTH";
    internal const string RemindTipKey = "SAKURAMOD-REMIND";
    internal const string DebuffTipKey = "SAKURAMOD-DEBUFF";
    internal const string BubblesBuffTipKey = "SAKURAMOD-BUBBLES_BUFF";
    internal const string BubblesBasicBuffTipKey = "SAKURAMOD-BUBBLES_BASIC_BUFF";
    internal const string MistDefenseTipKey = "SAKURAMOD-MIST_DEFENSE";
    internal const string ReleaseTipKey = "SAKURAMOD-RELEASE";
    private const string SpellCardTipKey = "SAKURAMOD-SPELL_CARD";

    /// <summary>The tips of one card by kind, each kind in display order; <see cref="HoverTips"/> orders the kinds.</summary>
    internal sealed record TipPlan(
        IReadOnlyList<Type> Cards,
        IReadOnlyList<Type> Powers,
        IReadOnlyList<string> StaticKeys,
        IReadOnlyList<CardKeyword> Keywords,
        IReadOnlyList<Type> DependentPowers);

    internal static IEnumerable<IHoverTip> HoverTips(CardModel card)
    {
        var plan = Plan(card);
        var statics = plan.StaticKeys.Select(static key => (IHoverTip)StaticTip(key));
        var keywords = plan.Keywords.Select(HoverTipFactory.FromKeyword)
            .Concat(plan.DependentPowers.Select(PowerTip));
        // Source Cards lead with their Spell/element category tips; Clear and option cards lead
        // with the keyword mechanics their static tips explain (Manifest before Temporary).
        var body = card is SakuraSourceCard ? statics.Concat(keywords) : keywords.Concat(statics);
        return plan.Cards.Select(static type => HoverTipFactory.FromCard(ModelDb.GetById<CardModel>(ModelDb.GetId(type))))
            .Concat(plan.Powers.Select(PowerTip))
            .Concat(body)
            .Distinct();
    }

    internal static TipPlan Plan(CardModel card)
    {
        var keywords = KeywordTips(card).ToArray();
        return new TipPlan(
            CardPreviewTypes(card).Distinct().ToArray(),
            Declared(card, static sakura => sakura.ReferencedPowerTypes, static _ => []).Distinct().ToArray(),
            StaticTipKeys(card).ToArray(),
            keywords,
            DependentPowerTypes(keywords).ToArray());
    }

    internal static IEnumerable<CardKeyword> KeywordTips(CardModel card) =>
        Declared(card, static sakura => sakura.ReferencedKeywords, static option => option.ReferencedKeywords)
            .Concat(RuleKeywords(card))
            .Distinct();

    internal static IEnumerable<string> StaticTipKeys(CardModel card) =>
        ExpandDependentStaticTipKeys(
            KeywordTips(card).Concat(card.CanonicalKeywords),
            DirectStaticTipKeys(card));

    internal static IEnumerable<string> ExpandDependentStaticTipKeys(
        IEnumerable<CardKeyword> keywordTips,
        IEnumerable<string> staticTipKeys)
    {
        var keys = staticTipKeys.ToList();
        if (keywordTips.Any(keyword => keyword == SakuraKeywords.Manifest || keyword == SakuraKeywords.Stabilize))
            keys.Add(TemporaryTipKey);

        if (keys.Any(key => key == RemindTipKey))
            keys.Add(SakuraMemoryPile.PileId);

        return keys.Distinct();
    }

    internal static IEnumerable<IHoverTip> DependentPowerTips(IEnumerable<CardKeyword> keywordTips) =>
        DependentPowerTypes(keywordTips).Select(PowerTip);

    internal static IEnumerable<CardKeyword> ElementKeywords(SakuraElementSet elements) =>
        elements.AsElements().Select(SakuraActions.KeywordFor).Distinct();

    internal static string ElementStateTipKey(SakuraElement element) =>
        element switch
        {
            SakuraElement.Earth => "SAKURAMOD-EARTHY_STATE",
            SakuraElement.Fire => "SAKURAMOD-FIREY_STATE",
            SakuraElement.Water => "SAKURAMOD-WATERY_STATE",
            SakuraElement.Wind => "SAKURAMOD-WINDY_STATE",
            _ => throw new ArgumentOutOfRangeException(nameof(element), element, null)
        };

    internal static HoverTip StaticTip(string key) =>
        new(
            new LocString("static_hover_tips", $"{key}.title"),
            new LocString("static_hover_tips", $"{key}.description"));

    private static IEnumerable<Type> CardPreviewTypes(CardModel card)
    {
        if (card is ClowCard { Identity: { } identity }
            && SakuraSourceCardRules.SakuraTypeFor(identity) is { } sakuraForm)
        {
            yield return sakuraForm;
        }

        foreach (var type in Declared(card, static sakura => sakura.ReferencedCardTypes, static _ => []))
            yield return type;

        if (card is SakuraSourceCard { ShowsSakuraCardVoidTip: true })
            yield return typeof(MegaCrit.Sts2.Core.Models.Cards.Void);
    }

    private static IEnumerable<CardKeyword> RuleKeywords(CardModel card)
    {
        if (card is not SakuraSourceCard source)
        {
            foreach (var keyword in ElementKeywords(SakuraActions.StaticElementSetOf(card)))
                yield return keyword;
            yield break;
        }

        if (source.ShowsSakuraCardVoidTip)
            yield return SakuraKeywords.SakuraCard;

        if (source is { IsClowCard: true, Identity: SourceCardIdentity.Voice })
            yield return SakuraKeywords.Invisible;

        if (source.Identity is SourceCardIdentity.Return or SourceCardIdentity.Create)
            yield return SakuraKeywords.Removable;

        if (source is { IsClowCard: true, Identity: SourceCardIdentity.Create })
        {
            yield return SakuraKeywords.CostDecreasing;
            yield return SakuraKeywords.EntityLimited;
        }
    }

    private static IEnumerable<string> DirectStaticTipKeys(CardModel card)
    {
        if (card is SakuraSourceCard { IsSpellCard: true })
            yield return SpellCardTipKey;

        foreach (var key in Declared(card, static sakura => sakura.ReferencedStaticHoverTipKeys, static option => option.ReferencedStaticHoverTipKeys))
            yield return key;

        if (card is not SakuraSourceCard source)
            yield break;

        foreach (var element in source.Elements.AsElements())
            yield return source.IsSpellCard ? SourceElementSpellTipKey(element) : SourceElementCardTipKey(element);

        foreach (var element in ElementStatesReferencedBy(source))
            yield return ElementStateTipKey(element);
    }

    private static IEnumerable<SakuraElement> ElementStatesReferencedBy(SakuraSourceCard card) =>
        card.IsClassicSourceCard
        && card.Identity is SourceCardIdentity.Flower
            or SourceCardIdentity.Earthy
            or SourceCardIdentity.Firey
            or SourceCardIdentity.Watery
            or SourceCardIdentity.Windy
            ? card.Elements.AsElements()
            : [];

    private static IEnumerable<Type> DependentPowerTypes(IEnumerable<CardKeyword> keywordTips)
    {
        if (keywordTips.Contains(SakuraKeywords.Frostbite))
            yield return typeof(ClassicFreezePower);
    }

    private static IEnumerable<T> Declared<T>(
        CardModel card,
        Func<SakuraCardModel, IEnumerable<T>> sakuraCard,
        Func<SakuraOptionCard, IEnumerable<T>> optionCard) =>
        card switch
        {
            SakuraCardModel sakura => sakuraCard(sakura),
            SakuraOptionCard option => optionCard(option),
            _ => []
        };

    internal static IHoverTip PowerTip(Type type) =>
        HoverTipFactory.FromPower(ModelDb.GetById<PowerModel>(ModelDb.GetId(type)));

    private static string SourceElementCardTipKey(SakuraElement element) =>
        element switch
        {
            SakuraElement.Earth => "SAKURAMOD-EARTHY_CARD",
            SakuraElement.Fire => "SAKURAMOD-FIREY_CARD",
            SakuraElement.Water => "SAKURAMOD-WATERY_CARD",
            SakuraElement.Wind => "SAKURAMOD-WINDY_CARD",
            _ => throw new ArgumentOutOfRangeException(nameof(element), element, null)
        };

    private static string SourceElementSpellTipKey(SakuraElement element) =>
        element switch
        {
            SakuraElement.Earth => "SAKURAMOD-EARTHY_SPELL_CARD",
            SakuraElement.Fire => "SAKURAMOD-FIREY_SPELL_CARD",
            SakuraElement.Water => "SAKURAMOD-WATERY_SPELL_CARD",
            SakuraElement.Wind => "SAKURAMOD-WINDY_SPELL_CARD",
            _ => throw new ArgumentOutOfRangeException(nameof(element), element, null)
        };
}
