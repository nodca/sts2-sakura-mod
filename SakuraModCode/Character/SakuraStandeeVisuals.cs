using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;
using STS2RitsuLib.Scaffolding.Godot;

namespace SakuraMod.SakuraModCode.Character;

public static class SakuraStandeeVisuals
{
    internal static void SetFacing(NCreature? creatureNode, bool faceLeft)
    {
        if (creatureNode?.Visuals.GetNodeOrNull<Sprite2D>("%Visuals") is not { } sprite)
            return;

        sprite.FlipH = faceLeft;
        if (sprite.Scale.X < 0f)
            sprite.Scale = new Vector2(Mathf.Abs(sprite.Scale.X), sprite.Scale.Y);

        if (SakuraStandeeIdleController.TryGet(creatureNode) is { } standard)
            standard.ForceSyncFlip();
        if (SakuraChibiStandeeIdleController.TryGet(creatureNode) is { } chibi)
            chibi.ForceSyncFlip();
    }

    internal static void SetFacing(Creature? creature, bool faceLeft)
    {
        if (creature is null) return;
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is { } node)
            SetFacing(node, faceLeft);
    }

    internal static float FacingSign(NCreature node) =>
        node.Visuals.GetNodeOrNull<Sprite2D>("%Visuals") is { FlipH: true } ? -1f : 1f;

    internal static bool HasAnimatedRig(NCreature node) =>
        HasSkeletalAttackAnim(node) || SakuraChibiStandeeIdleController.TryGet(node) is not null;

    internal static bool HasSkeletalAttackAnim(NCreature node) => SakuraStandeeIdleController.TryGet(node) is not null;

    internal static ModAnimStateMachine? TryCreateAnimator(Node visuals) =>
        SakuraStandeeIdleController.CreateAnimator(visuals);

    internal static async Task<bool> TryPlaySizeEffectAsync(NCreature node, SakuraStandeeSizeEffect effect, Func<Task> resolveAtContact)
    {
        if (SakuraStandeeMotionController.TryGet(node) is not { } motion)
            return false;
        await motion.PlaySizeEffectAsync(effect, resolveAtContact);
        return true;
    }

    internal static void ApplySizeEffectState(NCreature node, SakuraStandeeSizeEffect effect) =>
        SakuraStandeeMotionController.TryGet(node)?.ApplySizeEffectState(effect);

    internal static void HideStaticStandee(Sprite2D body) => body.SelfModulate = body.SelfModulate with { A = 0f };

    internal static Vector2 SyncFlip(Sprite2D body)
    {
        if (body.Scale.X < 0f)
        {
            body.Scale = new Vector2(-body.Scale.X, body.Scale.Y);
            body.FlipH = true;
        }
        return new Vector2(body.FlipH ? -1f : 1f, body.FlipV ? -1f : 1f);
    }

    private const float CombatVisualScale = 0.28f;
    private static readonly Vector2 CombatVisualSize = new(264f, 468f);
    private static readonly Vector2 CombatVisualTopLeft = new(-132f, -468f);
    private static readonly Vector2 CombatVisualCenter = new(0f, -234f);

    internal enum IdleMode { WholeSprite, ClearDressRig, ChibiRig }

    internal readonly record struct StandeeSpec(
        string? VisualPath,
        string Label,
        float Scale,
        Vector2 VisualPosition,
        Rect2 Bounds,
        Vector2 CenterPosition,
        Vector2 IntentPosition,
        Vector2 OrbPosition,
        Vector2 TalkPosition,
        IdleMode Mode = IdleMode.WholeSprite);

    public static NCreatureVisuals Create(string visualPath, string label) =>
        Create(visualPath, label, CombatVisualScale);

    public static NCreatureVisuals Create(string visualPath, string label, float combatVisualScale) =>
        Create(StandardLayout(visualPath, label, combatVisualScale));

    // The rig mounts under this sprite and draws the whole enemy, so the sprite has no picture:
    // it only gives the rig its scale, its material and the standard hitbox layout.
    internal static NCreatureVisuals CreateFourthActEnemy(string label) =>
        CreateFourthActEnemy(StandardLayout(null, label, CombatVisualScale));

    internal static NCreatureVisuals CreateFourthActEnemy(
        string label,
        float scale,
        Vector2 visualPosition,
        Rect2 bounds,
        Vector2 centerPosition,
        Vector2 intentPosition,
        Vector2 orbPosition,
        Vector2 talkPosition) =>
        CreateFourthActEnemy(new StandeeSpec(null, label, scale, visualPosition, bounds, centerPosition,
            intentPosition, orbPosition, talkPosition));

    private static NCreatureVisuals CreateFourthActEnemy(StandeeSpec layout)
    {
        var visuals = Create(layout, animate: false);
        // RitsuLib must bind to the standee rather than a temporary effect.
        visuals.AddChild(new AnimationPlayer { Name = "AnimationPlayer" });
        return visuals;
    }

    internal static NCreatureVisuals Create(StandeeSpec spec) => Create(spec, animate: true);

    private static NCreatureVisuals Create(StandeeSpec layout, bool animate)
    {
        try
        {
            var visuals = RitsuGodotNodeFactories.CreateFromResource<NCreatureVisuals>(
                (object?)layout.VisualPath ?? new PlaceholderTexture2D());
            ApplyCombatVisualLayout(visuals, layout);
            if (!animate)
                return visuals;

            var body = visuals.GetNode<Node2D>("%Visuals");
            SakuraStandeeMotionController.Attach(body, layout.VisualPosition, Vector2.One * layout.Scale,
                layout.Bounds.End.Y, layout.Mode == IdleMode.WholeSprite);
            if (NCombatRoom.Instance?.Mode == CombatRoomMode.ActiveCombat)
            {
                if (layout.Mode == IdleMode.ClearDressRig)
                    SakuraStandeeIdleController.Attach(body);
                else if (layout.Mode == IdleMode.ChibiRig)
                    SakuraChibiStandeeIdleController.Attach(body);
            }
            return visuals;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to create {layout.Label} combat visuals from {layout.VisualPath ?? "its rig"}: {ex}");
            throw;
        }
    }

    private static StandeeSpec StandardLayout(string? path, string label, float scale) =>
        new(path, label,
            scale,
            CombatVisualCenter,
            new Rect2(CombatVisualTopLeft, CombatVisualSize),
            CombatVisualCenter,
            new Vector2(0f, CombatVisualTopLeft.Y - 40f),
            new Vector2(0f, -190f),
            new Vector2(0f, -420f));

    private static void ApplyCombatVisualLayout(NCreatureVisuals visuals, StandeeSpec layout)
    {
        var body = visuals.GetNode<Node2D>("%Visuals");
        body.Visible = true;
        body.Modulate = Colors.White;
        body.Position = layout.VisualPosition;
        body.Scale = Vector2.One * layout.Scale;
        body.Rotation = 0f;

        var bounds = visuals.GetNode<Control>("%Bounds");
        bounds.Position = layout.Bounds.Position;
        bounds.Size = layout.Bounds.Size;
        bounds.CustomMinimumSize = layout.Bounds.Size;
        bounds.PivotOffset = layout.Bounds.Size * 0.5f;

        MoveMarker(visuals, "%CenterPos", layout.CenterPosition);
        MoveMarker(visuals, "%IntentPos", layout.IntentPosition);
        MoveMarker(visuals, "%OrbPos", layout.OrbPosition);
        MoveMarker(visuals, "%TalkPos", layout.TalkPosition);
    }

    private static void MoveMarker(Node root, string nodePath, Vector2 position)
    {
        if (root.HasNode(nodePath))
            root.GetNode<Marker2D>(nodePath).Position = position;
    }
}
