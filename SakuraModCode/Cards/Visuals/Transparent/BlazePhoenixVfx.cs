using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace SakuraMod.SakuraModCode.Cards;

internal sealed class BlazePhoenixVfx : CelVfxSession
{
    internal const string ScenePath =
        MainFile.ResPath + "/scenes/combat/card_vfx/blaze_phoenix_vfx.tscn";
    internal const string ShaderPath =
        MainFile.ResPath + "/shaders/card_vfx/blaze_phoenix.gdshader";
    internal static IReadOnlyList<string> AssetPaths { get; } = [ScenePath];

    /// <summary>Vanilla's shared fire hit (<c>FmodSfx.fire</c>), as Fiend Fire plays per hit.</summary>
    internal const string StrikeSfx = "event:/sfx/characters/attack_fire";

    internal const float Contact = 63f / 60f;
    internal const float Tail = 63f / 60f;
    private static bool _loadFailureLogged;
    private readonly Vector2? _pileAnchor;
    private float _time;
    private bool _struck;
    private float _end;

    internal readonly record struct Fuel(int ExhaustCount, bool Empowered);

    private BlazePhoenixVfx(Node2D root, Node2D rear, NCombatRoom room, Vector2? pileAnchor)
        : base(root, room)
    {
        _pileAnchor = pileAnchor;
        root.TreeExiting += () => rear.QueueFreeSafely();
    }

    protected override IEnumerable<ShaderMaterial> Materials => Array.Empty<ShaderMaterial>();
    protected override float MaximumLifetime => 8f;

    protected override void OnFrame(float delta)
    {
        _time += delta;
        var anchor = _time < 0.6f ? LivePileAnchor() : null;
        Root.Call("sample_at", _time, anchor ?? Vector2.Zero);
    }

    private async Task<bool> PlayPrelude(CardModel card, Creature? caster)
    {
        if (!await PlayCelPrelude(card, caster))
            return false;
        return await WaitActive(Math.Max(0f, Contact - _time));
    }

    private void Strike()
    {
        if (_struck || !IsActive())
            return;

        _struck = true;
        _end = _time + Tail;
        SfxCmd.Play(StrikeSfx);
        Root.Call("impact", _time);
    }

    private void PlayAsh(Vector2 position)
    {
        _end = Math.Max(_end, _time + 44f / 60f);
        Root.Call("ash", position, _time);
    }

    private void Finish()
    {
        if (!IsActive() || _end <= _time)
        {
            Dispose();
            return;
        }

        var finish = Track(Root.CreateTween());
        finish.TweenInterval(_end - _time);
        finish.TweenCallback(Callable.From(Dispose));
    }

    // --- Orchestration --------------------------------------------------------

    internal static Task PlayOrResolveAsync(
        CardModel card,
        Creature? caster,
        Creature target,
        Fuel fuel,
        Func<Cues, Task> resolveGameplay)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(resolveGameplay);

        return CelVfxSession.PlayOrResolveAsync(
            "Blaze phoenix",
            () => TryCreate(card, caster, target, fuel),
            session => session.PlayPrelude(card, caster),
            scope => resolveGameplay(new Cues(scope)),
            session => session.Finish(),
            session => session.Dispose());
    }

    internal sealed class Cues(CueScope<BlazePhoenixVfx> scope)
    {
        /// <summary>The bird lands on the target. Call immediately before the attack.</summary>
        internal void Strike() => scope.Invoke("strike", static session => session.Strike());

        /// <summary>
        /// Runs the authoritative removal exactly once, live presentation or not,
        /// and burns the exhaust pile to ash where its button was.
        /// </summary>
        /// <remarks>
        /// The button position is read before the removal: the empty-pile patch
        /// hides the button as soon as the pile empties. Removal is awaited outside
        /// the cue scope, so a dead or disabled session can never skip or repeat it,
        /// and its exceptions stay gameplay exceptions.
        /// </remarks>
        internal async Task AshAsync(Func<Task> removeFromCombat)
        {
            ArgumentNullException.ThrowIfNull(removeFromCombat);
            Vector2? anchor = null;
            scope.Invoke("ash anchor", session => anchor = session.LivePileAnchor());
            await removeFromCombat();
            if (anchor is { } position)
                scope.Invoke("ash", session => session.PlayAsh(position));
        }
    }

    private static BlazePhoenixVfx? TryCreate(CardModel card, Creature? caster, Creature target, Fuel fuel)
    {
        if (caster is null
            || !TryPrepare("Blaze phoenix", LoadScene, out var room, out _, out var scene))
        {
            return null;
        }

        Node2D? root = null;
        Node2D? rear = null;
        try
        {
            var viewport = room.CombatVfxContainer.GetViewportRect();
            if (CelVfxGeometry.ResolveCaster(room.GetCreatureNode(caster)) is not { } casterAnchor)
                return null;

            var enemy = CelVfxGeometry.Resolve(room, target, 0, Budget);
            // Pile-anchored beats belong to the local player's own exhaust pile.
            Vector2? pileAnchor = null;
            if (fuel.ExhaustCount > 0
                && card.Owner is { } owner
                && LocalContext.IsMe(owner)
                && PileExchangeVfx.TryGetPileCenter(room, PileType.Exhaust, out var pileCenter))
            {
                pileAnchor = pileCenter;
            }

            root = scene.Instantiate<Node2D>();
            root.Name = "SakuraBlazePhoenixVfx";
            root.ZAsRelative = true;
            root.ZIndex = 0;
            room.CombatVfxContainer.AddChildSafely(root);
            root.GlobalPosition = Vector2.Zero;

            if (!root.Call("configure", viewport, casterAnchor.Floor, enemy.Center, enemy.Size,
                    fuel.ExhaustCount, fuel.Empowered, pileAnchor.HasValue).AsBool())
                throw new InvalidOperationException("The Blaze scene failed to configure.");

            rear = root.GetNode<Node2D>("Rear");
            rear.Reparent(room.BackCombatVfxContainer);
            var session = new BlazePhoenixVfx(root, rear, room, pileAnchor);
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

    private static CelVfxGeometry.GeometryBudget Budget => new(
        HorizontalPadding: 0f,
        VerticalPadding: 0f,
        MinWidth: 100f,
        MinHeight: 140f,
        MaxWidth: 360f,
        MaxHeight: 480f,
        FallbackWidth: 200f,
        FallbackHeight: 300f,
        FloorClearance: 0f);

    /// <summary>
    /// The exhaust pile button's current centre, or the create-time capture when
    /// it cannot be resolved. Null when the pile-anchored beats are skipped.
    /// </summary>
    /// <remarks>
    /// Re-read rather than cached: when Blaze exhausts into an empty pile, the
    /// native button is still sliding in (150px, 0.5s) when the session is created.
    /// </remarks>
    private Vector2? LivePileAnchor()
    {
        if (_pileAnchor is not { } captured)
            return null;
        return PileExchangeVfx.TryGetPileCenter(Room, PileType.Exhaust, out var center) ? center : captured;
    }

    private static PackedScene LoadScene() =>
        PreloadManager.Cache.GetScene(ScenePath);

    private static void LogLoadFailure(Exception exception)
    {
        if (_loadFailureLogged)
            return;

        _loadFailureLogged = true;
        MainFile.Logger.Error(
            $"Could not create Blaze phoenix VFX from {ScenePath} and {ShaderPath}: {exception}");
    }

}
