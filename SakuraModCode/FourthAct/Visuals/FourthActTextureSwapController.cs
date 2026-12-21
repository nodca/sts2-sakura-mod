using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SakuraMod.SakuraModCode.FourthAct.Wind;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals;

internal sealed partial class FourthActTextureSwapController : Node
{
    private const double FrameSeconds = 0.055;
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.Ordinal);
    private readonly Sprite2D _sprite;
    private readonly string? _action;
    private string _rest;
    private int _generation;

    private FourthActTextureSwapController(Sprite2D sprite, string rest, string? action, IReadOnlyList<string> extra)
    {
        Name = nameof(FourthActTextureSwapController);
        _sprite = sprite;
        _rest = rest;
        _action = action;
        foreach (var path in extra.Append(rest).Append(action).OfType<string>().Distinct())
        {
            if (ResourceLoader.Load<Texture2D>(path) is { } texture)
                _textures[path] = texture;
            else
                MainFile.Logger.Warn($"Could not load fourth-act texture {path}.");
        }
    }

    internal static void Attach(Node2D body, string restTexturePath, string? actionPoseTexture, IReadOnlyList<string> extraTextures)
    {
        if (body is Sprite2D sprite)
            body.AddChild(new FourthActTextureSwapController(sprite, restTexturePath, actionPoseTexture, extraTextures));
    }

    internal static FourthActTextureSwapController? TryGet(Creature creature) =>
        creature.GetCreatureNode() is { } node ? TryGet(node) : null;

    internal static FourthActTextureSwapController? TryGet(NCreature node) =>
        node.Visuals.GetNodeOrNull<FourthActTextureSwapController>("%Visuals/" + nameof(FourthActTextureSwapController));

    internal bool HasActionPose => _action is not null;

    internal void SetActionPose(bool posing)
    {
        if (_action is not null)
            ShowTexture(posing ? _action : _rest);
    }

    internal static Task PlayFlyLandingAsync(Creature fly) => TryGet(fly)?.PlayFlyAsync(true) ?? Task.CompletedTask;
    internal static Task PlayFlyTakeoffAsync(Creature fly) => TryGet(fly)?.PlayFlyAsync(false) ?? Task.CompletedTask;

    public override void _ExitTree() => _generation++;

    private bool ShowTexture(string path)
    {
        if (!GodotObject.IsInstanceValid(_sprite) || !_sprite.IsInsideTree() || !_textures.TryGetValue(path, out var texture))
            return false;
        _sprite.Texture = texture;
        return true;
    }

    private async Task PlayFlyAsync(bool landing)
    {
        var generation = ++_generation;
        _rest = landing ? WindEnemyAssets.FlyGrounded : WindEnemyAssets.FlyAirborne;
        var frames = WindEnemyAssets.FlyTransitionFrames;
        foreach (var frame in landing ? frames.AsEnumerable() : frames.Reverse())
        {
            if (generation != _generation || !ShowTexture(frame))
                break;
            await ToSignal(GetTree().CreateTimer(FrameSeconds), SceneTreeTimer.SignalName.Timeout);
        }
        if (generation == _generation)
            ShowTexture(_rest);
    }
}
