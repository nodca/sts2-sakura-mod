using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Relics;
using SakuraMod.SakuraModCode.Extensions;
using STS2RitsuLib.Utils;

namespace SakuraMod.SakuraModCode.Cards;

public class ClowFly() : ClowExtraEffectCard(0, CardType.Skill, CardRarity.Rare, TargetType.None)
{
    internal override IEnumerable<Type> ReferencedPowerTypes =>
        [typeof(AirbornePower)];

    private const int ExtraAirborne = 1;

    public override SakuraElementSet Elements => SakuraElementSet.Wind;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<AirbornePower>(1), new CardsVar(1)];

    protected override Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        GainAirborne(choiceContext, 0);

    protected override Task PlayActivatedCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        GainAirborne(choiceContext, ExtraAirborne);

    private async Task GainAirborne(PlayerChoiceContext choiceContext, int extraAirborne)
    {
        await ApplyPower<AirbornePower>(choiceContext, Owner.Creature, DynamicVars["AirbornePower"].IntValue + extraAirborne);
        if (IsUpgraded)
            await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].IntValue, Owner, false);
    }

    // The upgrade unlocks the draw line; no displayed number changes.
    protected override void OnUpgrade() { }
}

public class SakuraFly() : SakuraFormCard(1, CardType.Power, TargetType.None)
{
    public override SakuraElementSet Elements => SakuraElementSet.Wind;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        await ApplyPower<ClassicFlyPower>(choiceContext, Owner.Creature, DynamicVars["Cards"].IntValue);
}
