using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using SakuraMod.SakuraModCode.Cards;

namespace SakuraMod.SakuraModCode.Powers;

// Clow Through: whenever one of the owner's cards enters Memory or the Exhaust
// pile, apply Amount Poison to a random enemy. Every card movement is
// one trigger, so swapping a pile into Memory triggers once per card.
public class ClassicThroughPower : SakuraPowerModel
{
    protected override string IconFileName => "through.svg";
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PoisonPower>()];

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        var newPileType = card.Pile?.Type ?? PileType.None;
        if (Amount <= 0
            || card.Owner?.Creature != Owner
            || newPileType == oldPileType
            || !Triggers(oldPileType, newPileType))
            return;

        if (Owner.Player is not { } player
            || Owner.CombatState?.HittableEnemies.ToList() is not { Count: > 0 } enemies)
            return;

        IReadOnlyList<Creature> targets = PoisonsAllEnemies
            ? enemies
            : player.RunState.Rng.CombatTargets.NextItem(enemies) is { } target ? [target] : [];
        if (targets.Count == 0)
            return;

        Flash();
        var choiceContext = new ThrowingPlayerChoiceContext();
        foreach (var enemy in targets)
            await PowerCmd.Apply<PoisonPower>(choiceContext, enemy, Amount, Owner, null);
    }

    protected virtual bool PoisonsAllEnemies => false;

    protected virtual bool Triggers(PileType oldPileType, PileType newPileType) =>
        IsThroughPile(newPileType);

    protected static bool IsThroughPile(PileType pileType) =>
        pileType == PileType.Exhaust || pileType == SakuraMemoryPile.PileType;
}
