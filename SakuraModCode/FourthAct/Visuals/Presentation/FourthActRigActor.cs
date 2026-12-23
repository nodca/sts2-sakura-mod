using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

internal sealed class FourthActRigActor(Node2D actor)
{
    internal const string ActorNodeName = "FourthActRigActor";
    private string _action = "";
    private bool IsCurrent => GodotObject.IsInstanceValid(actor) && actor.Get("clip").AsString() == _action;

    internal static void Attach(NCreatureVisuals visuals, string scene)
    {
        if (TestMode.IsOn)
            return;
        try
        {
            var sprite = visuals.GetNode<Sprite2D>("%Visuals");
            var actor = PreloadManager.Cache.GetScene(scene).Instantiate<Node2D>();
            actor.Name = ActorNodeName;
            sprite.AddChild(actor);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"{scene} animation unavailable: {exception.Message}");
        }
    }

    internal static FourthActRigActor? Find(NCreature? node)
    {
        var actor = node?.Visuals.GetNodeOrNull<Node2D>("%Visuals/" + ActorNodeName);
        return actor is not null && actor.HasMethod("begin") && actor.IsProcessing() ? new(actor) : null;
    }

    internal static FourthActRigActor? Cast(FourthActMonsterTemplate monster, string? clip, Creature? target = null)
    {
        if (clip is null || TestMode.IsOn)
            return null;
        try
        {
            if (Find(monster.Creature.GetCreatureNode()) is not { } rig)
                return null;
            var struck = target is not null ? [target]
                : monster.CombatState?.Players.Select(static p => p.Creature).Where(static c => c.IsAlive) ?? [];
            var nodes = struck.Select(static c => c.GetCreatureNode()).OfType<NCreature>().ToArray();
            var points = nodes.Select(static node => node.VfxSpawnPosition).ToArray();
            rig.Send("face", points, nodes.Select(static node => node.GetBottomOfHitbox()).ToArray());
            return rig.Begin(clip, points.FirstOrDefault()) ? rig : null;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Rig move {clip} failed open: {exception.Message}");
            return null;
        }
    }

    internal float Windup => actor.Call("windup_seconds").AsSingle();
    internal float? CastContact => actor.Call("cast_contact").AsSingle() is var seconds && seconds >= 0 ? seconds : null;
    internal bool OwnsCues => GodotObject.IsInstanceValid(actor) && actor.Call("owns_cues").AsBool();
    internal bool OwnsTravel => IsCurrent && actor.Call("owns_travel").AsBool();
    internal bool OwnsImpact => IsCurrent && actor.Call("owns_impact").AsBool();
    internal Vector2? LaunchPosition => IsCurrent && actor.Call("launch_origin") is { VariantType: Variant.Type.Vector2 } point
        ? point.AsVector2() : null;

    internal bool Begin(string action, Vector2 aim = default)
    {
        if (action is not ("Hit" or "Death"))
            actor.Set("fast_cast", SaveManager.Instance?.PrefsSave.FastMode == FastModeType.Fast);
        if (!actor.Call("begin", action, aim).AsBool())
            return false;
        _action = action;
        if (action == "Death" && actor.Call("persists_after_death").AsBool() && NCombatRoom.Instance is { } room)
            actor.Reparent(room.BackCombatVfxContainer, keepGlobalTransform: true);
        PlayCue(-1);
        return true;
    }

    internal void StyleImpact(Node2D? effect)
    {
        if (effect is not null && IsCurrent)
            actor.Call("style_impact", effect);
    }

    internal void Contact(int index)
    {
        if (IsCurrent && actor.Call("contact", index).AsBool())
            PlayCue(index);
    }

    private void PlayCue(int index)
    {
        if (OwnsCues && actor.Call("cue_resource", _action, index).AsString() is { Length: > 0 } path)
            FourthActEnemyAudio.PlayResource(path, System.IO.Path.GetFileNameWithoutExtension(path));
    }

    // A message only one rig understands; the others ignore it.
    internal Variant Send(string method, params Variant[] arguments) =>
        GodotObject.IsInstanceValid(actor) && actor.HasMethod(method) ? actor.Call(method, arguments) : default;

    internal void Finish()
    {
        if (IsCurrent)
            actor.Call("finish");
    }
}
