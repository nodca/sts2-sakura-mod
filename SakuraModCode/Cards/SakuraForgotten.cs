using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Powers;

namespace SakuraMod.SakuraModCode.Cards;

internal static class SakuraForgotten
{
    internal static async Task<bool> GrantTemporary(PlayerChoiceContext context, CardModel card)
    {
        if (card.IsTemporary() || card is ISakuraForgottenImmune)
            return false;

        card.MakeTemporary();
        if (card.Pile?.Type == PileType.Hand)
            await TrueOrFalsePower.AfterForgottenGrantedInHand(card);
        return true;
    }
}
