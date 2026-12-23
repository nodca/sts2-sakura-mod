using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

internal sealed class IllusionActor(Node2D actor, string action)
{
    private const string Root = "res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/";
    internal const float ProjectionFadeDuration = 12 / 24f;
    // stage.gd winds a strike up over 0.6 s; the native attack waits the last 0.05 itself.
    internal const float StrikeWindup = 0.55f;
    internal const float ReweaveWindup = 0.45f;
    internal const string Scene = Root + "actor.tscn";
    internal const string Veil = Root + "veil.gdshader";

    internal static void Attach(NCreatureVisuals visuals, bool projection)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
            return;

        try
        {
            var sprite = visuals.GetNode<Sprite2D>("%Visuals");
            var actor = PreloadManager.Cache.GetScene(Scene).Instantiate<Node2D>();
            actor.Set("projection", projection);
            actor.Set("group", $"SakuraIllusion_{room.GetInstanceId()}");
            sprite.AddChild(actor);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Illusion animation unavailable: {exception.Message}");
        }
    }

    private readonly List<Node2D> _mirrors = [];

    // A strike raises one mirror per target, over the combatants so that it can reflect them.
    internal static IllusionActor? Strike(Creature caster, string action, IEnumerable<Creature> targets,
        FourthActFxId mirror, FourthActFxAnchor anchor)
    {
        var aimed = targets.ToList();
        var actor = Begin(caster.GetCreatureNode(), action, aimed);
        if (actor is null || NCombatRoom.Instance is not { } room)
            return actor;
        foreach (var target in aimed)
        {
            if (FourthActFxPlayer.CreateHit(mirror, caster, target, anchor) is not { } node)
                continue;
            if (IsFast)
                node.Set("speed", 2f);
            room.CombatVfxContainer.AddChildSafely(node);
            actor._mirrors.Add(node);
        }
        return actor;
    }

    private static bool IsFast => SaveManager.Instance?.PrefsSave.FastMode == FastModeType.Fast;

    internal static void Reveal(NCreature node)
    {
        if (node.Visuals.GetNodeOrNull<Node2D>("%Visuals/IllusionActor") is { } actor && actor.HasMethod("reveal"))
            actor.Call("reveal");
    }

    internal static IllusionActor? Begin(NCreature? node, string action, IReadOnlyList<Creature>? targets = null)
    {
        if (TestMode.IsOn || node?.Entity.Monster is not IllusionImage)
            return null;
        try
        {
            var actor = node.Visuals.GetNodeOrNull<Node2D>("%Visuals/IllusionActor");
            var aims = (targets ?? []).Select(static target => target.GetCreatureNode()).OfType<NCreature>()
                .Select(static target => target.VfxSpawnPosition).ToArray();
            return actor is not null && actor.HasMethod("begin") && actor.Call("begin", action, aims, IsFast).AsBool()
                ? new(actor, action) : null;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Illusion {action} unavailable: {exception.Message}");
            return null;
        }
    }

    internal Task Contact()
    {
        if (GodotObject.IsInstanceValid(actor))
            actor.Call("contact", action);
        // The impact scene starts from the same whole mirror and breaks it.
        foreach (var mirror in _mirrors.Where(GodotObject.IsInstanceValid))
            mirror.QueueFreeSafely();
        _mirrors.Clear();
        return Task.CompletedTask;
    }
}
