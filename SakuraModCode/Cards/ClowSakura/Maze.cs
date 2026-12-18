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

public class ClowMaze() : ClowExtraEffectCard(2, CardType.Skill, CardRarity.Common, TargetType.None)
{
    internal override IEnumerable<Type> ReferencedCardTypes =>
        [typeof(MegaCrit.Sts2.Core.Models.Cards.Dazed)];

    private const int ExtraBlock = 14;

    public override bool GainsBlock => true;
    public override SakuraElementSet Elements => SakuraElementSet.Earth;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new SakuraSourceBlockVar(18, ValueProp.Move), new CardsVar(1)];

    protected override Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        ResolveMaze(play, 0);

    // The Extra Block joins the same gain, so Dexterity applies once.
    protected override Task PlayActivatedCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        ResolveMaze(play, ExtraBlock);

    private async Task ResolveMaze(CardPlay play, int extraBlock)
    {
        await GainBlock(play, DynamicVars["Block"].IntValue + extraBlock);
        for (var i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            var dazed = CombatState!.CreateCard<Dazed>(Owner);
            CardCmd.PreviewCardPileAdd(await SakuraGeneratedCardLifecycle.AddGeneratedCardToCombatWithResult(
                dazed, PileType.Discard, Owner, CardPilePosition.Bottom));
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public class SakuraMaze() : SakuraFormCard(1, CardType.Skill, TargetType.None)
{
    public override bool GainsBlock => true;
    public override SakuraElementSet Elements => SakuraElementSet.Earth;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new SakuraSourceBlockVar(8, ValueProp.Move), new DynamicVar("Magic", 3)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        for (var i = 0; i < DynamicVars["Magic"].IntValue; i++)
            await GainBlock(play, DynamicVars["Block"].IntValue);
    }
}
