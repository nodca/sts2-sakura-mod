using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Visuals;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

internal static class WindCombatGrounding
{
    // Allies stand on the scene the encounter's background declares (the Wind rooftop).
    internal static Vector2 AllyOffsetFor(EncounterModel? encounter) =>
        SakuraCombatBackground.Of(encounter)?.AllyOffset ?? Vector2.Zero;

    internal static void ApplyToAllies(IReadOnlyList<NCreature> creatureNodes)
    {
        var offset = creatureNodes
            .Select(static node => AllyOffsetFor(node.Entity.CombatState?.Encounter))
            .FirstOrDefault(static offset => offset != Vector2.Zero);
        if (offset == Vector2.Zero)
            return;

        foreach (var node in creatureNodes)
            node.Position += offset;
    }
}

[HarmonyPatch(
    typeof(NCombatRoom),
    nameof(NCombatRoom.PositionPlayersAndPets),
    [typeof(List<NCreature>), typeof(float), typeof(bool)])]
internal static class WindCombatGroundingPatch
{
    [HarmonyPostfix]
    private static void PositionPlayersAndPetsPostfix(List<NCreature> creatureNodes) =>
        WindCombatGrounding.ApplyToAllies(creatureNodes);
}
