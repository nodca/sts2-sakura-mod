using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

internal sealed class FourthActRigActor(Node2D actor, bool freeze)
{
    internal const string DashScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/dash/actor.tscn";
    internal const string FreezeScene = "res://SakuraMod/scenes/vfx/fourth_act/water/freeze/actor.tscn";
    internal const string FloatScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/float/actor.tscn";
    internal const string ShadowScene = "res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/actor.tscn";
    internal const string SleepScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/actor.tscn";

    // Only Freeze supplies its own sounds and ice wall.
    internal bool OwnsCues => freeze;

    internal static void Attach(NCreatureVisuals visuals, string scene)
    {
        if (TestMode.IsOn)
            return;
        try
        {
            var sprite = visuals.GetNode<Sprite2D>("%Visuals");
            sprite.AddChild(PreloadManager.Cache.GetScene(scene).Instantiate<Node2D>());
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"{scene} animation unavailable: {exception.Message}");
        }
    }

    internal static FourthActRigActor? Find(NCreature? node)
    {
        if (node?.Entity.Monster is not FourthActMonsterTemplate { RigScene: { } scene })
            return null;
        var actor = scene switch
        {
            DashScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/DashActor"),
            FreezeScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FreezeActor"),
            FloatScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FloatActor"),
            ShadowScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/ShadowActor"),
            SleepScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/SleepActor"),
            _ => null
        };
        return actor is not null && actor.HasMethod("begin") && actor.IsProcessing() ? new(actor, scene == FreezeScene) : null;
    }

    internal static FourthActRigActor? Cast(FourthActMonsterTemplate monster, string? clip)
    {
        if (clip is null || TestMode.IsOn)
            return null;
        try
        {
            if (Find(monster.Creature.GetCreatureNode()) is not { } rig)
                return null;
            var aim = monster is FreezeMonster
                ? monster.CombatState?.Players.FirstOrDefault(p => p.Creature.IsAlive)?.Creature.GetCreatureNode()
                : null;
            return rig.Begin(clip, aim?.VfxSpawnPosition ?? Vector2.Zero) ? rig : null;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Rig move {clip} failed open: {exception.Message}");
            return null;
        }
    }

    // Actors hold one frame before contact. Non-attacks have no AttackCommand
    // callback, so use that same window for the scaled gameplay wait.
    internal float Windup => (actor.Get("limit").AsInt32() + 1 - actor.Get("cursor").AsSingle()) / 24f;

    // The bite scene carries its existing eye effect on the animated cowl.
    internal float? CastContact => _action == "ShadowBite"
        ? FourthActFxPlayer.ContactTime(actor.GetNode("ShadowEyes"))
        : null;

    private string _action = "";

    internal bool Begin(string action, Vector2 aim = default)
    {
        // Keep the full wand sweep in the half-length CustomScaledWait window.
        if (action == "Lullaby")
            actor.Set("fast_cast", SaveManager.Instance?.PrefsSave.FastMode == FastModeType.Fast);
        if (!actor.Call("begin", action, aim).AsBool())
            return false;
        _action = action;
        if (freeze && action != "Hit")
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
        if (actor.Call("contact", index).AsBool() && freeze)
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
