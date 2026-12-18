using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine.Backends;

namespace SakuraMod.SakuraModCode.Character;

internal sealed partial class SakuraStandeeIdleController : Node2D
{
    internal const string NodeName = "SakuraStandeeIdleController";

    internal const string RiggedScenePath =
        MainFile.ResPath + "/scenes/charui/clear_dress/sakura.tscn";

    private readonly Sprite2D _body;
    private readonly Node2D _rig;
    private Creature? _lastTarget;
    private static readonly StringName LookTarget = "look_target";
    private readonly AnimationPlayer _player;
    private readonly Color _originalSelfModulate;

    private SakuraStandeeIdleController(Sprite2D body, Node2D layers)
    {
        _body = body;
        _rig = layers;
        _player = layers.GetNode<AnimationPlayer>("AnimationPlayer");
        _originalSelfModulate = body.SelfModulate;
        Name = NodeName;
        AddChild(layers);
        SyncFlip();
    }

    internal static bool Attach(Node2D body)
    {
        if (body.GetNodeOrNull<SakuraStandeeIdleController>(NodeName) is not null)
            return true;
        if (body is not Sprite2D baseSprite || baseSprite.Texture is null)
        {
            MainFile.Logger.Error("Could not find the Sakura battle standee Sprite2D for layered idle animation.");
            return false;
        }

        var layers = CreateLayers();
        if (layers is null)
            return false;

        var controller = new SakuraStandeeIdleController(baseSprite, layers);
        body.AddChild(controller);
        if (controller.GetParent() != body)
        {
            controller.Free();
            MainFile.Logger.Error("Could not attach the Sakura layered idle scene before battle tree entry.");
            return false;
        }

        if (!controller.IsInsideTree())
            controller.HideStaticStandee();
        return true;
    }

    // Game over reparents the entire visuals subtree. Each exit restores the
    // fallback sprite, so every entry (not just _Ready) must hide it again.
    public override void _EnterTree() => HideStaticStandee();

    private void HideStaticStandee()
    {
        var hidden = _body.SelfModulate;
        hidden.A = 0f;
        _body.SelfModulate = hidden;
    }

    // Non-Spine Dead and Revive come from RitsuLib's StartDeathAnim and
    // StartReviveAnim hooks. Only the standard battle costume owns this rig.
    internal static ModAnimStateMachine? CreateAnimator(Node visuals)
    {
        var controller = visuals.GetNodeOrNull<Node2D>("%Visuals")
            ?.GetNodeOrNull<SakuraStandeeIdleController>(NodeName);
        if (controller is null)
            return null;

        var player = controller._player;
        var machine = new ModAnimStateMachine(new GodotAnimationPlayerBackend(player));
        var idle = new ModAnimState("idle_loop", isLooping: true);
        var attack = new ModAnimState("Attack") { NextState = idle };
        var hit = new ModAnimState("Hit") { NextState = idle };
        var death = new ModAnimState("Death");
        bool Alive() => machine.Current != death;

        // A burst of cards must not keep rewinding the wind-up. The marker
        // only protects the visible sweep; a hit or death still interrupts it.
        var recovery = player.GetAnimation("Attack").GetMarkerTime("Contact") + 0.08;
        bool CanSwing() => Alive() && (player.CurrentAnimation != "Attack"
            || player.CurrentAnimationPosition >= recovery);

        machine.AddAnyState("Attack", attack, CanSwing);
        machine.AddAnyState("Cast", attack, CanSwing);
        machine.AddAnyState("Hit", hit, Alive);
        machine.AddAnyState("Dead", death, Alive);
        machine.AddAnyState("Idle", idle, Alive);
        machine.AddAnyState("Revive", idle);
        return machine;
    }

    internal static SakuraStandeeIdleController? TryGet(NCreature node) =>
        node.Visuals.GetNodeOrNull<Node2D>("%Visuals")
            ?.GetNodeOrNull<SakuraStandeeIdleController>(NodeName);

    /// <summary>
    /// Which way the standee faces, as a sign a caster-side effect can multiply its
    /// own horizontal offset by.
    /// </summary>
    /// <remarks>
    /// Exposed as a sign rather than as this node's <see cref="Node2D.Scale"/>:
    /// <see cref="SyncFlip"/> publishes the flip by negating that scale, so an effect
    /// reading the transform would inherit the mirroring instead of deciding for
    /// itself which side to sit on.
    /// </remarks>
    internal float FacingSign =>
        GodotObject.IsInstanceValid(_body) && _body.FlipH ? -1f : 1f;

    internal void FocusEnemy(Creature target)
    {
        if (target.IsEnemy)
            _lastTarget = target;
    }

    public override void _Process(double delta)
    {
        SyncFlip();
        if (_player.CurrentAnimation == "idle_loop")
            _rig.Set(LookTarget, FindGazeTarget());
    }

    private Vector2 FindGazeTarget()
    {
        if (NCombatRoom.Instance is not { } room)
            return Vector2.Zero;

        // Hover wins over the last play. Ignore actors behind us: facing is
        // controlled by the play and Surrounded hooks, never by eye tracking.
        var nearest = Vector2.Zero;
        var selected = Vector2.Zero;
        foreach (var node in room.CreatureNodes)
        {
            if (!node.Entity.IsEnemy || node.Entity.IsDead || !node.IsNodeReady() || !node.IsVisibleInTree())
                continue;

            var bounds = node.Hitbox.GetGlobalRect();
            var point = _rig.ToLocal(bounds.Position + bounds.Size * new Vector2(0.5f, 0.38f));
            if (point.X <= 0f)
                continue;
            if (node.IsFocused)
                return point;
            if (node.Entity == _lastTarget)
                selected = point;
            if (nearest.X == 0f || point.X < nearest.X)
                nearest = point;
        }
        return selected.X > 0f ? selected : nearest;
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_body) && _body.IsInsideTree())
            _body.SelfModulate = _originalSelfModulate;
    }

    private static Node2D? CreateLayers()
    {
        var scene = ResourceLoader.Load<PackedScene>(
            RiggedScenePath,
            null,
            ResourceLoader.CacheMode.Reuse);
        if (scene is null)
        {
            MainFile.Logger.Error($"Could not load Sakura rigged idle scene {RiggedScenePath}.");
            return null;
        }

        Node2D layers;
        try
        {
            layers = scene.Instantiate<Node2D>();
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Could not instantiate Sakura rigged idle scene {RiggedScenePath}: {ex}");
            return null;
        }

        if (layers.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is not { } player
            || !player.HasAnimation("idle_loop") || !player.HasAnimation("Attack")
            || !player.HasAnimation("Hit") || !player.HasAnimation("Death")
            || !player.GetAnimation("Attack").HasMarker("Contact")
            || layers.GetScript().VariantType == Variant.Type.Nil
            || layers.FindChildren("*", "MeshInstance2D").OfType<MeshInstance2D>().Any(m =>
                m.Mesh is null || m.Material is not ShaderMaterial { Shader: not null }
                || (m.Name != "NearArm" && m.Name != "FarArm" && m.Texture is null))
            || layers.FindChildren("*", "Sprite2D").OfType<Sprite2D>().Any(s => s.Texture is null)
            || layers.FindChildren("*", "Polygon2D").OfType<Polygon2D>().Any(p => p.Texture is null))
        {
            layers.Free();
            MainFile.Logger.Error($"Incomplete Sakura combat rig: {RiggedScenePath}.");
            return null;
        }

        return layers;
    }

    internal void ForceSyncFlip() => SyncFlip();

    private void SyncFlip()
    {
        if (GodotObject.IsInstanceValid(_body) && _body.Scale.X < 0f)
        {
            _body.Scale = new Vector2(Mathf.Abs(_body.Scale.X), _body.Scale.Y);
            _body.FlipH = true;
        }
        var flip = new Vector2(_body.FlipH ? -1f : 1f, _body.FlipV ? -1f : 1f);
        Scale = flip;
    }
}

[HarmonyLib.HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
internal static class SakuraStaticDeathStandeePatch
{
    private static void Prefix(NCreature __instance)
    {
        if (__instance.Entity.Player is not { } player
            || !SakuraStarterCompatibility.IsKinomotoSakura(player)
            || __instance.Visuals.GetNodeOrNull<Node2D>("%Visuals") is not { } body)
            return;

        SakuraChibiStandeeIdleController.ShowStaticStandeeForDeath(body);
    }
}

[HarmonyLib.HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
internal static class SakuraCombatFacingCardPatch
{
    private static void Prefix(ICombatState combatState, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature is not { } player)
            return;
        if (!SakuraStarterCompatibility.IsKinomotoSakura(cardPlay.Card.Owner))
            return;
        if (cardPlay.Card.Type != CardType.Attack && cardPlay.Card.TargetType != TargetType.AnyEnemy)
            return;

        if (NCombatRoom.Instance is not { } room || room.GetCreatureNode(player) is not { } playerNode)
            return;

        if (cardPlay.Target is { } target && room.GetCreatureNode(target) is { } targetNode)
        {
            SakuraStandeeVisuals.SetFacing(playerNode, targetNode.GlobalPosition.X < playerNode.GlobalPosition.X);
            SakuraStandeeIdleController.TryGet(playerNode)?.FocusEnemy(target);
        }
    }
}

[HarmonyLib.HarmonyPatch(typeof(Hook), nameof(Hook.BeforePotionUsed))]
internal static class SakuraCombatFacingPotionPatch
{
    private static void Prefix(IRunState runState, ICombatState? combatState, PotionModel potion, Creature? target)
    {
        if (target is null || potion.Owner?.Creature is not { } player)
            return;
        if (target.Side == player.Side)
            return;
        if (!SakuraStarterCompatibility.IsKinomotoSakura(potion.Owner))
            return;

        if (NCombatRoom.Instance is { } room
            && room.GetCreatureNode(player) is { } playerNode
            && room.GetCreatureNode(target) is { } targetNode)
        {
            var faceLeft = targetNode.GlobalPosition.X < playerNode.GlobalPosition.X;
            SakuraStandeeVisuals.SetFacing(playerNode, faceLeft);
            SakuraStandeeIdleController.TryGet(playerNode)?.FocusEnemy(target);
        }
    }
}

[HarmonyLib.HarmonyPatch(typeof(SurroundedPower), "FaceDirection", [typeof(SurroundedPower.Direction)])]
internal static class SakuraSurroundedPowerFacingPatch
{
    private static void Postfix(SurroundedPower __instance, SurroundedPower.Direction direction)
    {
        if (__instance.Owner?.Player is { } player && SakuraStarterCompatibility.IsKinomotoSakura(player))
        {
            SakuraStandeeVisuals.SetFacing(__instance.Owner, direction == SurroundedPower.Direction.Left);
        }
    }
}
