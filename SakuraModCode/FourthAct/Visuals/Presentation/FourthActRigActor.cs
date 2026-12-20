using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

internal sealed class FourthActRigActor(Node2D actor, string scene)
{
    internal const string DashScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/dash/actor.tscn";
    internal const string EarthyScene = "res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/actor.tscn";
    internal const string FireyScene = "res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/actor.tscn";
    internal const string FreezeScene = "res://SakuraMod/scenes/vfx/fourth_act/water/freeze/actor.tscn";
    internal const string FloatScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/float/actor.tscn";
    internal const string ShadowScene = "res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/actor.tscn";
    internal const string SleepScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/actor.tscn";
    internal const string SwordScene = "res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/actor.tscn";
    internal const string WateryScene = "res://SakuraMod/scenes/vfx/fourth_act/water/watery/actor.tscn";
    internal const string WindyScene = "res://SakuraMod/scenes/vfx/fourth_act/wind/windy/actor.tscn";

    // Only Freeze supplies its own sounds and ice wall.
    internal bool OwnsCues => scene == FreezeScene;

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
            EarthyScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/EarthyActor"),
            FireyScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FireyActor"),
            FreezeScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FreezeActor"),
            FloatScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/FloatActor"),
            ShadowScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/ShadowActor"),
            SleepScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/SleepActor"),
            SwordScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/SwordActor"),
            WateryScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/WateryActor"),
            WindyScene => node.Visuals.GetNodeOrNull<Node2D>("%Visuals/WindyActor"),
            _ => null
        };
        return actor is not null && actor.HasMethod("begin") && actor.IsProcessing() ? new(actor, scene) : null;
    }

    internal static FourthActRigActor? Cast(FourthActMonsterTemplate monster, string? clip)
    {
        if (clip is null || TestMode.IsOn)
            return null;
        try
        {
            if (Find(monster.Creature.GetCreatureNode()) is not { } rig)
                return null;
            var aim = monster is FreezeMonster || (monster is SwordMonster && clip != "Charge")
                || (monster is FireyMonster && clip == "FlameBreath")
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

    // Rig-local effects replace the static cast. Sword's glint is in the clip;
    // wait to the held frame, then let AttackCommand supply its pre-hit delay.
    internal float? CastContact => _action switch
    {
        "ShadowBite" => FourthActFxPlayer.ContactTime(actor.GetNode("ShadowEyes")),
        "Tremor" or "Rockfall" when scene == EarthyScene => Windup - 1f / 24f,
        // The ground wave travels for 0.42s, then the native pre-hit wait reaches frame 23.
        "Landslide" when scene == EarthyScene => 12f / 24f,
        "Arson" or "Fireball" when scene == FireyScene => actor.Get("launch").AsInt32() / 24f,
        "FlameBreath" when scene == FireyScene => Windup - 1f / 24f,
        "Slash" or "DoubleCut" when scene == SwordScene => Windup - 1f / 24f,
        "TidalDraw" or "WaterDragon" or "Flood" when scene == WateryScene => actor.Get("launch").AsInt32() / 24f,
        "WindBlades" or "Gust" => FourthActFxPlayer.ContactTime(actor.GetNode("GaleGather")),
        _ => null
    };

    // Firey's continuous jet follows his mouth until the last native hit.
    internal bool OwnsTravel => scene == FireyScene && _action == "FlameBreath";

    internal bool OwnsImpact => scene == EarthyScene && _action == "RockfallCharge";

    internal Vector2? LaunchPosition => (_action is "WaterDragon" or "DragonEcho" or "Gust" or "Arson" or "Fireball")
        && GodotObject.IsInstanceValid(actor)
        && actor.Get("clip").AsString() == _action
        ? actor.Call("bolt_origin").AsVector2()
        : null;

    private string _action = "";

    internal bool Begin(string action, Vector2 aim = default)
    {
        // Keep the full casting gesture in the half-length CustomScaledWait window.
        if ((scene is SleepScene or WateryScene or WindyScene or SwordScene or FireyScene or EarthyScene)
            && action is not ("Hit" or "Death"))
            actor.Set("fast_cast", SaveManager.Instance?.PrefsSave.FastMode == FastModeType.Fast);
        if (!actor.Call("begin", action, aim).AsBool())
            return false;
        _action = action;
        // AnimDie frees the creature. Only the fallen prop lives on with this room.
        if (scene == SwordScene && action == "Death" && NCombatRoom.Instance is { } room)
            actor.Reparent(room.BackCombatVfxContainer, keepGlobalTransform: true);
        if (OwnsCues && action != "Hit")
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
        if (actor.Call("contact", index).AsBool() && OwnsCues)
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
