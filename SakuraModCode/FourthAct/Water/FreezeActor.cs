using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Water;

internal sealed class FreezeActor(Node2D actor)
{
    internal const string Scene = "res://SakuraMod/scenes/vfx/fourth_act/water/freeze/actor.tscn";

    internal static void Attach(NCreatureVisuals visuals)
    {
        if (TestMode.IsOn)
            return;
        try
        {
            var sprite = visuals.GetNode<Sprite2D>("%Visuals");
            sprite.AddChild(PreloadManager.Cache.GetScene(Scene).Instantiate<Node2D>());
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Freeze animation unavailable: {exception.Message}");
        }
    }

    internal static FreezeActor? Find(NCreature? node) =>
        node?.Entity.Monster is FreezeMonster &&
        node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FreezeActor") is { } actor &&
        actor.HasMethod("begin") && actor.IsProcessing() ? new(actor) : null;

    internal static FreezeActor? Cast(FourthActMonsterTemplate monster, string id)
    {
        if (TestMode.IsOn || monster is not FreezeMonster)
            return null;
        try
        {
            return StartMove(monster, id);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Freeze move {id} failed open: {exception.Message}");
            return null;
        }
    }

    private static FreezeActor? StartMove(FourthActMonsterTemplate monster, string id)
    {
        if (Find(monster.Creature.GetCreatureNode()) is not { } actor)
            return null;

        var action = id switch
        {
            "HEAVY_STRIKE" => "HeavyStrike",
            "COLD_BLOW" => "ColdBlow",
            "ICE_FORMATION" => "IceFormation",
            _ => null
        };
        var aim = monster.CombatState?.Players.FirstOrDefault(p => p.Creature.IsAlive)?.Creature.GetCreatureNode();
        return action != null && actor.Begin(action, aim?.VfxSpawnPosition ?? Vector2.Zero) ? actor : null;
    }

    private string _action = "";

    internal bool Begin(string action, Vector2 aim = default)
    {
        if (!actor.Call("begin", action, aim).AsBool())
            return false;
        _action = action;
        if (action != "Hit")
            Sound(action);
        return true;
    }

    internal void StyleImpact(Node2D? effect)
    {
        if (_action != "ColdBlow" || effect is null)
            return;

        // Keep the impact mist and shards without layering rings over the breath.
        foreach (var child in new[] { "Ring", "RingB", "Glints", "Flash" })
            effect.GetNodeOrNull<CanvasItem>(child)?.Hide();
        effect.Modulate = new Color(1f, 1f, 1f, 0.65f);
    }

    internal void Contact(int index)
    {
        if (!GodotObject.IsInstanceValid(actor) || actor.Get("clip").AsString() != _action)
            return;
        if (actor.Call("contact", index).AsBool())
            Sound($"{_action}{index + 1}");
    }

    internal void Finish()
    {
        if (GodotObject.IsInstanceValid(actor))
            actor.Call("finish");
    }

    private static void Sound(string name) =>
        FourthActEnemyAudio.PlayResource($"{MainFile.ResPath}/sfx/fourth_act/freeze/{name}.ogg", name);
}
