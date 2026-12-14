using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

internal sealed class IllusionActor(Node2D actor, string action)
{
    private const string Root = "res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/";
    internal const float ProjectionFadeDuration = 12 / 24f;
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

    internal static IllusionActor? Begin(NCreature? node, string action)
    {
        if (TestMode.IsOn || node?.Entity.Monster is not IllusionImage)
            return null;
        try
        {
            var actor = node.Visuals.GetNodeOrNull<Node2D>("%Visuals/IllusionActor");
            return actor is not null && actor.HasMethod("begin") && actor.Call("begin", action).AsBool()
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
        return Task.CompletedTask;
    }
}
