using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Rooms;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals;

// The native room builds the background from its encounter; the same encounter then says
// what mounts on the painting. Creature _Ready runs before this, so controllers see the room.
// Reads the private NCombatRoom._visuals field: recheck its name on game upgrades.
[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.SetUpBackground))]
internal static class SakuraCombatBackgroundPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCombatRoom __instance, ICombatRoomVisuals ____visuals)
    {
        if (TestMode.IsOn || __instance.Background is not { } background)
            return;

        SakuraCombatBackground.Of(____visuals.Encounter)?.MountOn(__instance, background);
    }
}
