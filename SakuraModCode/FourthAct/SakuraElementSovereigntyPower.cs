using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;

namespace SakuraMod.SakuraModCode.FourthAct;

/// <summary>
/// Shared base for the six fourth-act bosses enforcing Element Sovereignty (ADR-0038).
/// Each boss declares only its governed element set; interception, HUD lock queries,
/// prevented-element pulse selection, and hover tips derive from that declaration.
/// </summary>
public abstract class SakuraElementSovereigntyPower : SakuraPowerModel
{
    public sealed override PowerType Type => PowerType.Buff;
    public sealed override PowerStackType StackType => PowerStackType.Single;
    public sealed override int DisplayAmount => -1;

    internal abstract SakuraElementSet LockedElements { get; }

    internal IEnumerable<string> ElementStateTipKeys =>
        LockedElements.AsElements().Select(SakuraCardHoverTips.ElementStateTipKey);

    protected sealed override IEnumerable<IHoverTip> AdditionalHoverTips =>
        ElementStateTipKeys.Select(static key => (IHoverTip)SakuraCardHoverTips.StaticTip(key));

    internal SakuraElementSet PreventedElements(PowerModel canonicalPower, Creature target, decimal amount) =>
        target.IsPlayer && amount > 0
            ? SakuraElementState.LocksForPower(canonicalPower) & LockedElements
            : SakuraElementSet.None;

    public sealed override bool TryModifyPowerAmountReceived(
        PowerModel canonicalPower,
        Creature target,
        decimal amount,
        Creature? applier,
        out decimal modifiedAmount)
    {
        var prevented = PreventedElements(canonicalPower, target, amount);
        if (prevented != SakuraElementSet.None)
        {
            modifiedAmount = 0;
            Flash();
            SakuraElementStateHud.NotifyPrevented(target.Player, prevented);
            return true;
        }

        modifiedAmount = amount;
        return false;
    }
}
