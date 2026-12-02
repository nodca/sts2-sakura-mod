using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals;

// One programmatic combat background an encounter declares: its layer scenes, the painting
// node those scenes name, what mounts on that painting once the room builds the background,
// and how far the scene grounds enemies and allies below the native positions.
internal sealed record SakuraCombatBackground(
    IReadOnlyList<string> Layers,
    string? PaintingNodeName = null,
    Action<TextureRect, NCombatRoom, Control>? Mount = null)
{
    internal Vector2 EnemyOffset { get; init; } = Vector2.Zero;
    internal Vector2 AllyOffset { get; init; } = Vector2.Zero;

    internal BackgroundAssets Create() =>
        CombatBackgroundAssetsFactory.Create(FourthActCombatBackgrounds.MainScenePath, Layers, null);

    internal void MountOn(NCombatRoom room, Control background)
    {
        if (Mount is null || PaintingNodeName is null)
            return;
        if (background.FindChild(PaintingNodeName, true, false) is TextureRect painting)
            Mount(painting, room, background);
        else
            MainFile.Logger.Warn($"Combat background painting {PaintingNodeName} was not found.");
    }

    internal static SakuraCombatBackground? Of(EncounterModel? encounter) =>
        (encounter as ISakuraCombatBackgroundOwner)?.CombatBackground;
}

internal interface ISakuraCombatBackgroundOwner
{
    SakuraCombatBackground CombatBackground { get; }
}
