using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.Powers;

namespace SakuraMod.SakuraModCode.Character;

internal static class SakuraElementState
{
    // Elements the card now in flight has entered. Entering an element state is part of
    // resolving the play that grants it, so the record is held against that card: the state
    // then pays off on element cards played while it is up, and not on the play that entered
    // it. Recorded here rather than in a Before hook, so the trigger keeps deciding from the
    // play the After hook carries.
    private static readonly ConditionalWeakTable<CardModel, EnteredElements> EnteredByPlayInFlight = new();

    private sealed class EnteredElements
    {
        internal SakuraElementSet Elements;
    }

    internal static void MarkEnteredByPlay(CardModel card, SakuraElement element)
    {
        var entered = EnteredByPlayInFlight.GetOrCreateValue(card);
        entered.Elements |= element.ToSet();
    }

    internal static bool ConsumeEnteredByPlay(CardModel card, SakuraElement element)
    {
        if (!EnteredByPlayInFlight.TryGetValue(card, out var entered)
            || !entered.Elements.AsElements().Contains(element))
        {
            return false;
        }

        entered.Elements &= ~element.ToSet();
        if (entered.Elements == SakuraElementSet.None)
            EnteredByPlayInFlight.Remove(card);

        return true;
    }

    public static async Task ApplyMissing(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (!card.IsMutable)
            return;

        foreach (var element in SakuraActions.ElementSetOf(card).AsElements())
        {
            if (await ApplyMissing(choiceContext, card.Owner, element))
                MarkEnteredByPlay(card, element);
        }
    }

    public static bool Has(Player player, SakuraElement element) =>
        TriggerAmount(player, element) > 0;

    public static SakuraElementSet ReadActive(Player player)
    {
        var states = SakuraElementSet.None;
        foreach (var element in SakuraElementSets.AllElements)
        {
            if (Has(player, element))
                states |= element.ToSet();
        }

        return states;
    }

    public static SakuraElementSet NewlyActive(SakuraElementSet previous, SakuraElementSet current) =>
        current & ~previous;

    public static SakuraElementSet ReadLocks(ICombatState combatState) =>
        ReadLocks(combatState.Enemies
            .Where(static enemy => enemy.IsAlive)
            .SelectMany(static enemy => enemy.Powers));

    internal static SakuraElementSet ReadLocks(IEnumerable<PowerModel> activeEnemyPowers)
    {
        var locks = SakuraElementSet.None;
        foreach (var sovereignty in activeEnemyPowers.OfType<SakuraElementSovereigntyPower>())
            locks |= sovereignty.LockedElements;
        return locks;
    }

    internal static IEnumerable<Type> SovereigntyPowerTypesLocking(ICombatState combatState, SakuraElement facet) =>
        SovereigntyPowerTypesLocking(
            combatState.Enemies
                .Where(static enemy => enemy.IsAlive)
                .SelectMany(static enemy => enemy.Powers),
            facet);

    internal static IEnumerable<Type> SovereigntyPowerTypesLocking(IEnumerable<PowerModel> activeEnemyPowers, SakuraElement facet) =>
        activeEnemyPowers
            .OfType<SakuraElementSovereigntyPower>()
            .Where(power => power.LockedElements.HasElement(facet))
            .Select(static power => power.GetType())
            .Distinct();

    public static SakuraElementSet LocksForPower(PowerModel power) => power switch
    {
        SakuraElementStatePower state => state.Element.ToSet(),
        SakuraPermanentElementPower permanent => permanent.Element.ToSet(),
        _ => SakuraElementSet.None
    };

    public static bool IsTriggerPower(PowerModel power) =>
        power is SakuraElementStatePower;

    /// <summary>Turns the element state has left; it ends at the turn end that takes it to 0.</summary>
    public static int ReadTurns(Player player, SakuraElement element) => TriggerAmount(player, element);

    /// <summary>A permanent element power keeps the state from counting down.</summary>
    public static bool IsPermanent(Player player, SakuraElement element) =>
        player.Creature.Powers.Any(power => power is SakuraPermanentElementPower permanent && permanent.Element == element);

    private static async Task<bool> ApplyMissing(
        PlayerChoiceContext choiceContext,
        Player owner,
        SakuraElement element)
    {
        switch (element)
        {
            case SakuraElement.Earth when owner.Creature.GetPower<ClassicEarthyPower>() is null:
                await PowerCmd.Apply<ClassicEarthyPower>(choiceContext, owner.Creature, 1, owner.Creature, null, false);
                break;
            case SakuraElement.Fire when owner.Creature.GetPower<ClassicFireyPower>() is null:
                await PowerCmd.Apply<ClassicFireyPower>(choiceContext, owner.Creature, 1, owner.Creature, null, false);
                break;
            case SakuraElement.Water when owner.Creature.GetPower<ClassicWateryPower>() is null:
                await PowerCmd.Apply<ClassicWateryPower>(choiceContext, owner.Creature, 1, owner.Creature, null, false);
                break;
            case SakuraElement.Wind when owner.Creature.GetPower<ClassicWindyPower>() is null:
                await PowerCmd.Apply<ClassicWindyPower>(choiceContext, owner.Creature, 1, owner.Creature, null, false);
                break;
            default:
                return false;
        }

        return Has(owner, element);
    }

    private static int TriggerAmount(Player player, SakuraElement element) =>
        player.Creature.Powers.OfType<SakuraElementStatePower>().FirstOrDefault(power => power.Element == element)?.Amount ?? 0;
}
