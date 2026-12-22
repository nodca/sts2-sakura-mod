using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace SakuraMod.SakuraModCode.Cards;

/// <summary>
/// Gameplay owns the ordered attack and the post-damage survivor snapshot. The
/// scene owns rendering only. Its zero is the beginning of the shared prelude.
/// </summary>
internal sealed class AquaPhoenixVfx : CelVfxSession
{
    internal const string ScenePath =
        MainFile.ResPath + "/scenes/combat/card_vfx/aqua_phoenix_vfx.tscn";
    internal const string ShaderPath =
        MainFile.ResPath + "/shaders/card_vfx/aqua_phoenix.gdshader";
    internal static IReadOnlyList<string> AssetPaths { get; } = [ScenePath];

    internal const int CrystalsPerEnemy = 4;
    internal const float FirstReach = 42f / 60f;
    internal const float SweepSpanCap = 20f / 60f;
    private const float SharedPreludeLead = 0.18f;
    private const float BodyClockSpan = 7.8f;
    private const float FadeDuration = 0.06f;
    private static bool _loadFailureLogged;
    private readonly IReadOnlyList<Creature> _targets;
    private readonly bool[] _reached;
    private readonly Node2D _rear;
    private float _t;
    private bool _bodyStarted;
    private float? _end;

    private AquaPhoenixVfx(Node2D root, Node2D rear, NCombatRoom room, IReadOnlyList<Creature> targets)
        : base(root, room)
    {
        _targets = targets;
        _reached = new bool[targets.Count];
        _rear = rear;
        root.TreeExiting += ReleaseRear;
    }

    private void ReleaseRear()
    {
        Root.TreeExiting -= ReleaseRear;
        if (GodotObject.IsInstanceValid(_rear) && !_rear.IsQueuedForDeletion())
            _rear.QueueFreeSafely();
    }

    // No free-running shader clocks. All layers sample the same timeline.
    protected override IEnumerable<ShaderMaterial> Materials => Array.Empty<ShaderMaterial>();
    protected override float MaximumLifetime => 8f;

    protected override void OnFrame(float delta)
    {
        if (!_bodyStarted)
            Advance(Math.Min(_t + delta, SharedPreludeLead));
    }

    internal static float ArrivalTime(int index, int count) =>
        count <= 1 ? FirstReach : FirstReach + SweepSpanCap * index / (count - 1);

    // --- Orchestration --------------------------------------------------------

    internal static Task PlayOrResolveAsync(
        CardModel card,
        Creature? caster,
        IReadOnlyList<Creature> targets,
        bool empowered,
        Func<Cues, Task> resolveGameplay)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(resolveGameplay);

        return CelVfxSession.PlayOrResolveAsync(
            "Aqua phoenix",
            () => TryCreate(caster, targets, empowered),
            session => session.PlayPrelude(card, caster),
            scope => resolveGameplay(new Cues(scope)),
            session => session.FadeAndDispose(),
            session => session.Dispose());
    }

    internal sealed class Cues(CueScope<AquaPhoenixVfx> scope)
    {
        /// <summary>
        /// Waits until the bird reaches <paramref name="enemy"/>, then throws its
        /// splash. Await immediately before that enemy's attack.
        /// </summary>
        /// <remarks>
        /// Returns at once when presentation is off, failed, or already past that
        /// enemy, so the wait exists only while the bird is actually flying.
        /// </remarks>
        internal Task ReachAsync(Creature enemy)
        {
            ArgumentNullException.ThrowIfNull(enemy);
            return scope.InvokeAsync("reach", session => session.ReachAsync(enemy));
        }

        /// <summary>
        /// Every listed enemy freezes its splash and sends ice back to the vortex.
        /// Call once, after the Frostbite read; an empty list lets the vortex close.
        /// </summary>
        internal void Return(IReadOnlyList<Creature> frostbiteEnemies)
        {
            ArgumentNullException.ThrowIfNull(frostbiteEnemies);
            scope.Invoke("return", session => session.Return(frostbiteEnemies));
        }
    }

    private static AquaPhoenixVfx? TryCreate(Creature? caster, IReadOnlyList<Creature> targets, bool empowered)
    {
        if (targets.Count == 0
            || !TryPrepare("Aqua phoenix", LoadScene, out var room, out _, out var scene))
        {
            return null;
        }

        Node2D? root = null;
        Node2D? rear = null;
        try
        {
            var viewport = room.CombatVfxContainer.GetViewportRect();
            var geometries = targets
                .Select((target, index) => CelVfxGeometry.Resolve(room, target, index, Budget))
                .ToArray();
            var hasNode = targets
                .Select(target => room.GetCreatureNode(target) is { } node && GodotObject.IsInstanceValid(node))
                .ToArray();
            var centroidX = geometries.Average(static geometry => geometry.Center.X);

            float casterX;
            float casterFloorY;
            float casterWidth;
            if (caster is not null
                && CelVfxGeometry.ResolveCaster(room.GetCreatureNode(caster)) is { } anchor)
            {
                casterX = anchor.BodyCenter.X;
                casterFloorY = anchor.Floor.Y;
                casterWidth = anchor.BodySize.X;
            }
            else
            {
                // No caster node: a stand-in on the far side of the arena from the enemies.
                casterX = centroidX >= viewport.GetCenter().X
                    ? viewport.Position.X + viewport.Size.X * 0.25f
                    : viewport.End.X - viewport.Size.X * 0.25f;
                casterFloorY = geometries.Max(static geometry => geometry.Center.Y + geometry.Size.Y * 0.5f);
                casterWidth = FallbackCasterWidth;
            }

            var forward = centroidX >= casterX ? 1f : -1f;

            root = scene.Instantiate<Node2D>();
            root.Name = "SakuraAquaPhoenixVfx";
            root.ZAsRelative = true;
            root.ZIndex = 0;
            room.CombatVfxContainer.AddChildSafely(root);
            root.GlobalPosition = Vector2.Zero;

            var centres = geometries.Select(g => g.Center).ToArray();
            var sizes = geometries.Select((g, i) => hasNode[i] ? g.Size : Vector2.Zero).ToArray();
            if (!root.Call("configure", viewport, new Vector2(casterX, casterFloorY), casterWidth,
                    forward, centres, sizes, empowered).AsBool())
                throw new InvalidOperationException("The Aqua scene failed to configure.");

            rear = root.GetNode<Node2D>("Rear");
            rear.Name = "SakuraAquaRear";
            rear.Reparent(room.BackCombatVfxContainer);
            var session = new AquaPhoenixVfx(root, rear, room, targets);
            // Started after construction, never inside it: the base clock pulls
            // Materials, and during a base constructor the subclass fields are empty.
            session.StartClock();
            return session;
        }
        catch (Exception exception)
        {
            LogLoadFailure(exception);
            rear?.QueueFreeSafely();
            root?.QueueFreeSafely();
            return null;
        }
    }

    private const float FallbackCasterWidth = 240f;

    private static CelVfxGeometry.GeometryBudget Budget => new(
        HorizontalPadding: 0f,
        VerticalPadding: 0f,
        MinWidth: 80f,
        MinHeight: 120f,
        MaxWidth: 420f,
        MaxHeight: 520f,
        FallbackWidth: 200f,
        FallbackHeight: 300f,
        FloorClearance: 0f);

    /// <summary>
    /// Shared wand prelude, then the body clock starts. Gameplay is not held here:
    /// each <see cref="Cues.ReachAsync"/> waits for its own enemy instead.
    /// </summary>
    private async Task<bool> PlayPrelude(CardModel card, Creature? caster)
    {
        if (!await PlayCelPrelude(card, caster))
            return false;

        StartBody();
        return IsActive();
    }

    private void StartBody()
    {
        if (_bodyStarted || !IsActive())
            return;

        _bodyStarted = true;
        Advance(SharedPreludeLead);
        // One tween owns body time for every layer; configured fully before any yield.
        var body = Track(Root.CreateTween());
        body.TweenMethod(Callable.From<float>(Advance), SharedPreludeLead, BodyClockSpan, BodyClockSpan - SharedPreludeLead);
    }

    // --- Cues -----------------------------------------------------------------

    private async Task ReachAsync(Creature enemy)
    {
        var index = IndexOf(enemy);
        if (index < 0 || _reached[index] || !_bodyStarted || _end.HasValue || !IsActive())
            return;

        var wait = ArrivalTime(index, _targets.Count) - _t;
        if (wait > 0f && !await WaitActive(wait))
            return;

        _reached[index] = true;
        Root.Call("impact", index, _t);
    }

    private void Return(IReadOnlyList<Creature> frostbiteEnemies)
    {
        if (!_bodyStarted || _end.HasValue || !IsActive())
            return;

        var frozen = frostbiteEnemies.Where(enemy => enemy.IsAlive)
            .Select(IndexOf).Where(index => index >= 0).Distinct().ToArray();
        _end = Root.Call("release", frozen, _t).AsSingle();
    }

    private int IndexOf(Creature enemy)
    {
        for (var i = 0; i < _targets.Count; i++)
        {
            if (ReferenceEquals(_targets[i], enemy))
                return i;
        }
        return -1;
    }

    private void Advance(float seconds)
    {
        _t = seconds;
        Root.Call("sample_at", seconds);
    }

    private void FadeAndDispose()
    {
        if (!_bodyStarted || !IsActive())
        {
            Dispose();
            return;
        }

        if (!_end.HasValue)
            Return([]);
        var remaining = _end.GetValueOrDefault() - _t;
        if (remaining <= 0f)
        {
            Dispose();
            return;
        }
        var fadeSeconds = Math.Min(FadeDuration, remaining);
        var fade = Track(Root.CreateTween());
        if (remaining > fadeSeconds)
            fade.TweenInterval(remaining - fadeSeconds);
        fade.TweenProperty(Root, "modulate:a", 0f, fadeSeconds);
        fade.TweenCallback(Callable.From(Dispose));
    }

    private static PackedScene LoadScene() =>
        PreloadManager.Cache.GetScene(ScenePath);

    private static void LogLoadFailure(Exception exception)
    {
        if (_loadFailureLogged)
            return;

        _loadFailureLogged = true;
        MainFile.Logger.Error(
            $"Could not create Aqua phoenix VFX from {ScenePath} and {ShaderPath}: {exception}");
    }
}
