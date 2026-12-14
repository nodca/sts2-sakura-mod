using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;

namespace SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

internal static class IllusionVisualController
{
    private static readonly Color HiddenProjectionTint = new(0.55f, 0.55f, 0.55f, 1f);
    private static readonly ConditionalWeakTable<Creature, Dictionary<string, Vector2>> DeclaredPositions = new();

    internal static Creature? RealBody(Creature projection) =>
        projection.CombatState?.Enemies.FirstOrDefault(
            static creature => creature.IsAlive && creature.Monster is IllusionMonster);

    internal static void ExchangePositions(Creature realBody, Creature other)
    {
        CaptureDeclaredPositions(realBody);
        var realNode = NCombatRoom.Instance?.GetCreatureNode(realBody);
        var otherNode = NCombatRoom.Instance?.GetCreatureNode(other);
        if (realNode is null || otherNode is null)
            return;

        (realNode.Position, otherNode.Position) = (otherNode.Position, realNode.Position);
    }

    internal static void ResetDeclaredPositions(Creature realBody)
    {
        if (realBody.CombatState is not { } combatState || NCombatRoom.Instance is null)
            return;

        CaptureDeclaredPositions(realBody);
        if (!DeclaredPositions.TryGetValue(realBody, out var positions))
            return;

        foreach (var image in combatState.Enemies.Where(
                     static creature => creature.IsAlive && creature.Monster is IllusionImage))
        {
            if (image.SlotName is { } slotName
                && positions.TryGetValue(slotName, out var position)
                && NCombatRoom.Instance.GetCreatureNode(image) is { } node)
            {
                node.GlobalPosition = position;
            }
        }
    }

    internal static void SetRealBodyRevealed(Creature realBody, bool revealed)
    {
        if (realBody.CombatState is not { } combatState || NCombatRoom.Instance is null)
            return;

        foreach (var image in combatState.Enemies.Where(
                     static creature => creature.IsAlive && creature.Monster is IllusionImage))
        {
            if (NCombatRoom.Instance.GetCreatureNode(image) is { } node)
                node.Modulate = revealed && image != realBody ? HiddenProjectionTint : Colors.White;
        }
    }

    internal static async Task ReshuffleWithOcclusionAsync(Creature realBody)
    {
        var images = realBody.CombatState?.Enemies
            .Where(static creature => creature.IsAlive && creature.Monster is IllusionImage)
            .ToList() ?? [];
        if (images.Count < 2)
        {
            SetRealBodyRevealed(realBody, revealed: false);
            return;
        }

        var actor = MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn ? null
            : IllusionActor.Begin(NCombatRoom.Instance?.GetCreatureNode(realBody), "Shuffle");
        await WithGroupOcclusionAsync(realBody, () =>
        {
            var other = realBody.Monster!.Rng.NextItem(images.Where(creature => creature != realBody).ToList());
            if (other is not null)
                ExchangePositions(realBody, other);
            SetRealBodyRevealed(realBody, revealed: false);
            return Task.CompletedTask;
        }, actor);
    }

    internal static async Task WithGroupOcclusionAsync(Creature realBody, Func<Task> hiddenAction, IllusionActor? actor)
    {
        if (MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            if (actor is not null)
                await actor.Contact();
            await hiddenAction();
            return;
        }

        CaptureDeclaredPositions(realBody);
        var points = realBody.CombatState?.Enemies
            .Where(static creature => creature.IsAlive && creature.Monster is IllusionImage)
            .Select(room.GetCreatureNode)
            .OfType<NCreature>()
            .Select(static node => node.VfxSpawnPosition)
            .ToList() ?? [];
        if (room.GetCreatureNode(realBody) is { } realNode
            && DeclaredPositions.TryGetValue(realBody, out var declaredPositions))
        {
            var vfxOffset = realNode.VfxSpawnPosition - realNode.GlobalPosition;
            points.AddRange(declaredPositions.Values.Select(position => position + vfxOffset));
        }
        if (points.Count == 0)
        {
            if (actor is not null)
                await actor.Contact();
            await hiddenAction();
            return;
        }

        // Include the whole 450px crest, its raised tips, and both old and new slots
        // inside the fully opaque part of the veil, not its feathered edge.
        var left = points.Min(static point => point.X) - 255f;
        var right = points.Max(static point => point.X) + 255f;
        var top = points.Min(static point => point.Y) - 380f;
        var bottom = points.Max(static point => point.Y) + 380f;
        var size = new Vector2(right - left, bottom - top);
        var root = new Polygon2D
        {
            Name = "SakuraIllusionGroupOcclusion",
            ZIndex = 120,
            ZAsRelative = false,
            Position = new Vector2(left, (top + bottom) / 2),
            Polygon = [new(0, -size.Y / 2), new(size.X, -size.Y / 2),
                new(size.X, size.Y / 2), new(0, size.Y / 2)],
            Color = new Color(0.08f, 0.07f, 0.16f),
            Modulate = Colors.Transparent
        };
        try
        {
            var veil = new ShaderMaterial { Shader = PreloadManager.Cache.GetAsset<Shader>(IllusionActor.Veil) };
            veil.SetShaderParameter("span", size);
            root.Material = veil;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Illusion veil using solid occlusion: {exception.Message}");
        }
        room.CombatVfxContainer.AddChildSafely(root);

        try
        {
            var close = root.CreateTween();
            close.TweenProperty(root, "modulate", Colors.White, 4f / 24f)
                .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
            await root.ToSignal(close, Tween.SignalName.Finished);
            await hiddenAction();
            if (actor is not null)
                await actor.Contact();
            var open = root.CreateTween().SetParallel();
            open.TweenProperty(root, "modulate:a", 0f, 0.18f)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            open.TweenProperty(root, "scale:y", 0.92f, 0.18f)
                .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            await root.ToSignal(open, Tween.SignalName.Finished);
        }
        finally
        {
            root.QueueFreeSafely();
        }
    }

    internal static async Task RevealRealBodyAsync(Creature realBody)
    {
        await PlayGroupRippleAsync(realBody);
        SetRealBodyRevealed(realBody, revealed: true);
    }

    internal static async Task DissolveProjectionAsync(Creature projection, Color anticipationColor)
    {
        if (MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn
            || NCombatRoom.Instance?.GetCreatureNode(projection) is not { } node)
        {
            return;
        }

        // Keep the silhouette intact for the whole fade. The rig controls its own
        // opacity; if it is unavailable, fade the original sprite over the same time.
        const float tintDuration = 0.09f;
        var animated = IllusionActor.Begin(node, "ProjectionFade") != null;
        var original = node.Modulate;
        var fade = node.CreateTween();
        fade.TweenProperty(node, "modulate", anticipationColor, tintDuration);
        fade.TweenProperty(node, "modulate", animated ? original : new Color(original, 0f),
                IllusionActor.ProjectionFadeDuration - tintDuration)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await node.ToSignal(fade, Tween.SignalName.Finished);
        node.Modulate = new Color(original, 0f);
    }

    internal static Color StatusColor(PowerModel power) => power.Type switch
    {
        MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff => new Color(0.86f, 0.32f, 0.42f, 0.92f),
        MegaCrit.Sts2.Core.Entities.Powers.PowerType.Buff => new Color(0.42f, 0.82f, 0.66f, 0.92f),
        _ => new Color(0.62f, 0.54f, 0.86f, 0.92f)
    };

    private static async Task PlayGroupRippleAsync(Creature realBody)
    {
        if (MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn || NCombatRoom.Instance is not { } room)
            return;
        var roots = new List<Node2D>();
        foreach (var image in realBody.CombatState?.Enemies.Where(
                     static creature => creature.IsAlive && creature.Monster is IllusionImage) ?? [])
        {
            if (room.GetCreatureNode(image) is not { } node)
                continue;
            var ripple = new Line2D
            {
                Name = "SakuraIllusionRevealRipple",
                Width = 4f,
                DefaultColor = new Color(0.58f, 0.88f, 0.98f, 0.76f),
                Antialiased = true,
                Closed = true,
                Points = CirclePoints(42f, 24),
                Scale = Vector2.One * 0.45f
            };
            node.Visuals.VfxSpawnPosition.AddChildSafely(ripple);
            roots.Add(ripple);
            var tween = ripple.CreateTween().SetParallel();
            tween.TweenProperty(ripple, "scale", Vector2.One * 1.45f, 0.16f);
            tween.TweenProperty(ripple, "modulate:a", 0f, 0.12f).SetDelay(0.04f);
        }
        if (roots.Count == 0)
            return;
        await roots[0].ToSignal(roots[0].GetTree().CreateTween().TweenInterval(0.16f), Tween.SignalName.Finished);
        foreach (var root in roots)
            root.QueueFreeSafely();
    }

    private static Vector2[] CirclePoints(float radius, int count) =>
        Enumerable.Range(0, count)
            .Select(index => Mathf.Tau * index / (float)(count - 1))
            .Select(angle => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius)
            .ToArray();

    private static void CaptureDeclaredPositions(Creature realBody)
    {
        if (DeclaredPositions.TryGetValue(realBody, out _)
            || realBody.CombatState is not { } combatState
            || NCombatRoom.Instance is null)
        {
            return;
        }

        var positions = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        foreach (var image in combatState.Enemies.Where(
                     static creature => creature.IsAlive && creature.Monster is IllusionImage))
        {
            if (image.SlotName is { } slotName && NCombatRoom.Instance.GetCreatureNode(image) is { } node)
                positions[slotName] = node.GlobalPosition;
        }

        if (positions.Count > 0)
            DeclaredPositions.Add(realBody, positions);
    }
}

[HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.SetCreature))]
internal static class IllusionStateDisplayPatch
{
    [HarmonyPrefix]
    private static void UseRealBodyForProjection(ref Creature creature)
    {
        if (creature.Monster is IllusionProjectionMonster
            && IllusionVisualController.RealBody(creature) is { } realBody)
        {
            creature = realBody;
        }
    }
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.UpdateIntent))]
internal static class IllusionIntentDisplayPatch
{
    [HarmonyPrefix]
    private static bool CopyRealIntent(NCreature __instance, IEnumerable<Creature> targets, ref Task __result)
    {
        if (__instance.Entity.Monster is not IllusionProjectionMonster
            || IllusionVisualController.RealBody(__instance.Entity) is not { } realBody)
        {
            return true;
        }

        __result = UpdateIntent(__instance, realBody, targets);
        return false;
    }

    private static Task UpdateIntent(NCreature projectionNode, Creature realBody, IEnumerable<Creature> targets)
    {
        IReadOnlyList<AbstractIntent> intents = realBody.Monster!.NextMove.Intents;
        var container = projectionNode.IntentContainer;
        var index = 0;
        for (; index < intents.Count && index < container.GetChildCount(); index++)
        {
            var intentNode = container.GetChild<NIntent>(index);
            intentNode.SetFrozen(false);
            intentNode.UpdateIntent(intents[index], targets, realBody);
        }

        var offset = projectionNode.GetHashCode() * 0.01f;
        for (; index < intents.Count; index++)
        {
            var intentNode = NIntent.Create(offset + index * 0.3f);
            container.AddChild(intentNode);
            intentNode.UpdateIntent(intents[index], targets, realBody);
        }

        while (container.GetChildCount() > intents.Count)
        {
            var child = container.GetChild(container.GetChildCount() - 1);
            container.RemoveChildSafely(child);
            child.QueueFreeSafely();
        }

        return Task.CompletedTask;
    }
}
