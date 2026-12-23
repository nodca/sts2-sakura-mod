using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;

namespace SakuraMod.SakuraModCode.Powers;

// False: a Forgotten card showing up in hand hits a random enemy, like Juggernaut.
// True: a card leaving Memory, by any route, grants Block.
public class TrueOrFalsePower : SakuraPowerModel
{
    internal const string BlockVar = "Block";

    protected override string IconFileName => "true_or_false.png";
    public override PowerType Type => PowerType.Buff;
    // Amount is the damage; each copy also adds its Block.
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(BlockVar, 0)];

    public void AddBlock(int block)
    {
        if (block <= 0)
            return;

        DynamicVars[BlockVar].BaseValue += block;
        InvokeDisplayAmountChanged();
    }

    // A card already in hand that gains Forgotten changes no pile, so the grant reports it.
    internal static async Task AfterForgottenGrantedInHand(CardModel card)
    {
        if (card.Owner?.Creature.GetPower<TrueOrFalsePower>() is { } power)
            await power.HitRandomEnemy();
    }

    private async Task HitRandomEnemy()
    {
        if (Amount <= 0 || CombatState is not { } combatState)
            return;

        var enemies = combatState.HittableEnemies;
        if (enemies.Count == 0)
            return;

        var target = Owner.Player!.RunState.Rng.CombatTargets.NextItem(enemies);
        if (target is null)
            return;

        Flash();
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, Amount, SakuraPowerValueProps.Damage, Owner);
    }

    // Native code reports every pile change here, whichever card or power caused it.
    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        var pileType = card.Pile?.Type;
        if (card.Owner?.Creature != Owner || pileType == oldPileType || CombatManager.Instance.IsOverOrEnding)
            return;

        if (pileType == PileType.Hand && card.IsTemporary())
            await HitRandomEnemy();

        // Recall to hand, Exchange swapping the pile away, and Blaze burning it into the Exhaust pile.
        if (oldPileType == SakuraMemoryPile.PileType)
            await GainMemoryBlock();
    }

    private async Task GainMemoryBlock()
    {
        var block = DynamicVars[BlockVar].IntValue;
        if (block <= 0)
            return;

        Flash();
        await CreatureCmd.GainBlock(Owner, block, SakuraPowerValueProps.Block, null, false);
    }
}
