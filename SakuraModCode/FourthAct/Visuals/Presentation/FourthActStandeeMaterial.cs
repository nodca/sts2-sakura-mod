using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

// A fourth-act standee's acting: the element shader on its sprite, driven by this node.
// Charge lights the rim while a move winds up, a hit flashes the body, a lasting buff keeps
// a state rim lit, and death dissolves it. Uniforms are written every frame from
// session-owned values (the shader never reads TIME), so no uniform is ever tweened.
//
// It also owns the monster's ambient layer from the catalog: either drawn behind the
// standee (`ambient_layer = "behind"`, at its centre or `ambient_anchor = "feet"`), over it
// (`"front"`, at its centre: The Nothing's sphere) or across the bottom of the room
// (`"room"`), faded by the monster's AmbientLevel and gone with the body. Its shaders get the
// standee's u_time, state_glow and dissolve every frame, and `impacts`: up to MaxImpacts wave
// sources (x, y on the layer's unit disc, age, strength) a surface layer ripples from.
internal sealed partial class FourthActStandeeMaterial : Node
{
    internal const string NodeName = "FourthActStandeeMaterial";
    internal const float DissolveDuration = 0.7f;

    private const float ChargeRate = 7f;
    private const float FlashDecay = 6.5f;

    private static readonly StringName TimeParam = "u_time";
    private static readonly StringName ChargeParam = "charge";
    private static readonly StringName FlashParam = "hit_flash";
    private static readonly StringName DissolveParam = "dissolve";
    private static readonly StringName AccentParam = "accent_color";
    private static readonly StringName FlashColorParam = "flash_color";
    private static readonly StringName EdgeParam = "dissolve_edge";
    private static readonly StringName SeedParam = "seed";
    private static readonly StringName StateParam = "state_glow";
    private static readonly StringName StateColorParam = "state_color";
    private static readonly StringName LevelParam = "level";
    private const string AmbientLayerMeta = "ambient_layer";
    // The layer shows its level itself (a rising surface) instead of fading with it.
    private const string AmbientFillsMeta = "ambient_fills";
    private const string AmbientAnchorMeta = "ambient_anchor";
    private const float StateRate = 3f;
    private const float AmbientRate = 1.5f;
    private const int AmbientAttempts = 120;
    private const int MaxImpacts = 4;
    private const float ImpactLifetime = 3f;
    private static readonly StringName ImpactsParam = "impacts";

    private readonly List<ShaderMaterial> _materials = [];
    private float _time;
    private float _charge;
    private float _chargeTarget;
    private float _flash;
    private float _dissolve = -1f;
    private bool _animatedDeath;
    private float _state;
    private float _level;
    private FourthActMonsterTemplate? _monster;
    private NCreatureVisuals? _visuals;
    private FourthActFxId? _ambientId;
    private Node2D? _ambient;
    private readonly List<ShaderMaterial> _ambientMaterials = [];
    private int _ambientAttempts;
    private readonly Vector4[] _impacts = new Vector4[MaxImpacts];
    private int _nextImpact;

    private FourthActStandeeMaterial() => Name = NodeName;

    internal static void Attach(NCreatureVisuals visuals, FourthActMonsterTemplate monster)
    {
        var element = monster.Element;
        if (TestMode.IsOn)
            return;

        try
        {
            var body = visuals.GetNode<Node2D>("%Visuals");
            if (body.GetNodeOrNull<FourthActStandeeMaterial>(NodeName) is not null)
                return;

            var sprites = Sprites(body).ToList();
            if (sprites.Count == 0)
                return;

            var shader = PreloadManager.Cache.GetAsset<Shader>(FourthActElements.StandeeShaderPath(element));
            var profile = FourthActElements.Profile(element);
            var driver = new FourthActStandeeMaterial
            {
                _monster = monster,
                _visuals = visuals,
                _ambientId = monster.Ambient
            };
            var seed = (float)GD.RandRange(0.0, 100.0);
            foreach (var sprite in sprites)
            {
                var material = new ShaderMaterial { Shader = shader };
                material.SetShaderParameter(AccentParam, monster.StandeeAccent);
                material.SetShaderParameter(FlashColorParam, profile.Flash);
                material.SetShaderParameter(EdgeParam, profile.DissolveEdge);
                material.SetShaderParameter(SeedParam, seed);
                driver.Write(material);
                sprite.Material = material;
                driver._materials.Add(material);
            }

            body.AddChild(driver);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act standee material ({element}) failed open: {exception.Message}");
        }
    }

    internal static FourthActStandeeMaterial? TryGet(Creature creature) =>
        creature.GetCreatureNode() is { } node ? TryGet(node) : null;

    internal static FourthActStandeeMaterial? TryGet(NCreature node) =>
        node.Visuals.GetNodeOrNull<Node2D>("%Visuals")?.GetNodeOrNull<FourthActStandeeMaterial>(NodeName);

    internal void SetCharge(bool charging) => _chargeTarget = charging ? 1f : 0f;

    internal void Flash()
    {
        if (_dissolve < 0f)
            _flash = 1f;
    }

    internal bool IsDissolving => _dissolve >= 0f;

    // A wave source on the ambient surface (The Nothing's sphere): `at` on its unit disc.
    // Returns false when there is no surface to ripple.
    internal bool Impact(Vector2 at, float strength)
    {
        if (_ambientMaterials.Count == 0 || _dissolve >= 0f)
            return false;
        _impacts[_nextImpact] = new Vector4(at.X, at.Y, 0f, strength);
        _nextImpact = (_nextImpact + 1) % MaxImpacts;
        return true;
    }

    internal void Dissolve(bool animatedDeath = false)
    {
        _animatedDeath = animatedDeath;
        _chargeTarget = 0f;
        _dissolve = Mathf.Max(_dissolve, 0f);
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _time += step;
        _charge = Mathf.MoveToward(_charge, _chargeTarget, ChargeRate * step);
        _flash = Mathf.Max(0f, _flash - FlashDecay * step);
        if (_dissolve >= 0f)
            _dissolve = Mathf.Min(1f, _dissolve + step / Mathf.Max(0.05f, _monster?.DissolveDuration ?? DissolveDuration));
        _state = Mathf.MoveToward(_state, _dissolve >= 0f ? 0f : StateTarget(), StateRate * step);
        foreach (var material in _materials)
            Write(material);
        UpdateAmbient(step);
    }

    public override void _ExitTree()
    {
        if (_ambient is not null && IsInstanceValid(_ambient))
            _ambient.QueueFreeSafely();
        _ambient = null;
    }

    private float StateTarget()
    {
        try
        {
            return Mathf.Clamp(_monster?.StandeeStateGlow ?? 0f, 0f, 1f);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act standee state failed open: {exception.Message}");
            _monster = null;
            return 0f;
        }
    }

    private void Write(ShaderMaterial material)
    {
        material.SetShaderParameter(TimeParam, _time);
        material.SetShaderParameter(ChargeParam, _charge);
        material.SetShaderParameter(FlashParam, _flash);
        material.SetShaderParameter(DissolveParam, _animatedDeath ? 0f : Mathf.Max(_dissolve, 0f));
        material.SetShaderParameter(StateParam, _state);
        if (_monster is not null)
            material.SetShaderParameter(StateColorParam, _monster.StandeeStateColor);
    }

    private void UpdateAmbient(float step)
    {
        if (_ambientId is not { } id)
            return;
        if (_ambient is null)
        {
            if (_dissolve < 0f && _ambientAttempts++ < AmbientAttempts)
                TryAttachAmbient(id);
            return;
        }
        if (!IsInstanceValid(_ambient))
        {
            _ambient = null;
            _ambientId = null;
            return;
        }

        var target = 0f;
        if (_dissolve < (_monster?.AmbientHoldsUntil ?? 0f))
        {
            try
            {
                target = Mathf.Clamp(_monster?.AmbientLevel ?? 1f, 0f, 1f);
            }
            catch (Exception exception)
            {
                MainFile.Logger.Warn($"Fourth-act ambient level failed open: {exception.Message}");
            }
        }

        _level = Mathf.MoveToward(_level, target, AmbientRate * step);
        _ambient.Modulate = new Color(1f, 1f, 1f, _ambient.HasMeta(AmbientFillsMeta) ? 1f : _level);
        _ambient.Visible = _level > 0.001f;
        for (var i = 0; i < MaxImpacts; i++)
        {
            if (_impacts[i].W <= 0f)
                continue;
            _impacts[i].Z += step;
            if (_impacts[i].Z > ImpactLifetime)
                _impacts[i] = Vector4.Zero;
        }

        foreach (var material in _ambientMaterials)
        {
            material.SetShaderParameter(ImpactsParam, _impacts);
            material.SetShaderParameter(TimeParam, _time);
            material.SetShaderParameter(StateParam, _state);
            material.SetShaderParameter(LevelParam, _level);
            material.SetShaderParameter(DissolveParam, Mathf.Max(_dissolve, 0f));
        }
        if (_dissolve >= 1f && _level <= 0f)
        {
            _ambient.QueueFreeSafely();
            _ambient = null;
            _ambientId = null;
        }
    }

    private void TryAttachAmbient(FourthActFxId id)
    {
        if (_visuals is null || !_visuals.IsInsideTree() || NCombatRoom.Instance is not { } room)
            return;

        try
        {
            var root = FourthActFxPlayer.Instantiate(id);
            if (root is null)
            {
                _ambientId = null;
                return;
            }

            root.Modulate = new Color(1f, 1f, 1f, 0f);
            _level = 0f;
            var layer = root.HasMeta(AmbientLayerMeta) ? root.GetMeta(AmbientLayerMeta).AsString() : "behind";
            if (layer == "room")
            {
                room.CombatVfxContainer.AddChildSafely(root);
                var size = room.GetViewportRect().Size;
                root.GlobalPosition = new Vector2(size.X * 0.5f, FeetOf(root, room)?.Y ?? size.Y);
            }
            else if (layer == "front")
            {
                _visuals.AddChild(root);
                root.GlobalPosition = _visuals.VfxSpawnPosition.GlobalPosition;
            }
            else
            {
                // `ambient_anchor = "feet"` sits the layer on the hitbox bottom (a pool, roots).
                var position = FeetOf(root, room) ?? _visuals.VfxSpawnPosition.GlobalPosition;
                _visuals.AddChild(root);
                _visuals.MoveChild(root, 0);
                root.GlobalPosition = position;
            }

            CollectMaterials(root);
            _ambient = root;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act ambient {id} failed open: {exception.Message}");
            _ambientId = null;
        }
    }

    private Vector2? FeetOf(Node root, NCombatRoom room) =>
        root.HasMeta(AmbientAnchorMeta) && root.GetMeta(AmbientAnchorMeta).AsString() == "feet"
        && _monster is not null && room.GetCreatureNode(_monster.Creature) is { } node
            ? node.GetBottomOfHitbox()
            : null;

    private void CollectMaterials(Node node)
    {
        if (node is CanvasItem { Material: ShaderMaterial material })
            _ambientMaterials.Add(material);
        foreach (var child in node.GetChildren())
            CollectMaterials(child);
    }

    private static IEnumerable<Sprite2D> Sprites(Node root)
    {
        if (root is Sprite2D sprite)
            yield return sprite;
        foreach (var child in root.GetChildren())
        {
            foreach (var nested in Sprites(child))
                yield return nested;
        }
    }

    // Illusion projections dissolve through their own reveal; the hit shell and death of a
    // real fourth-act body belong here.
    internal static bool Owns(NCreature node) =>
        node.Entity.Monster is FourthActMonsterTemplate and not IllusionProjectionMonster;
}

[HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
internal static class FourthActStandeeHitPatch
{
    private static void Postfix(NCreature __instance, string trigger)
    {
        if (trigger != "Hit" || !FourthActStandeeMaterial.Owns(__instance))
            return;

        try
        {
            if (__instance.Entity.Monster is FourthActMonsterTemplate monster && monster.TryPlayStandeeHit(__instance))
                return;
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act standee hit failed open: {exception.Message}");
        }

        FourthActStandeeMaterial.TryGet(__instance)?.Flash();
    }
}

// Native StartDeathAnim only plays a death sound and animation for Spine bodies; a static
// standee gets both here, inside the DeathAnimLengthOverride window the template declares.
[HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
internal static class FourthActStandeeDeathPatch
{
    private static void Prefix(NCreature __instance)
    {
        if (!FourthActStandeeMaterial.Owns(__instance) || __instance.DeathAnimationTask is { IsCompleted: false })
            return;

        if (FourthActStandeeMaterial.TryGet(__instance) is { IsDissolving: false } standee)
        {
            var rig = FourthActRigActor.Find(__instance);
            var animatedDeath = rig?.Begin("Death") == true || IllusionActor.Begin(__instance, "Death") != null;
            standee.Dissolve(animatedDeath);
            // The sphere breaks independently of the animation inside it.
            if (__instance.Entity.Monster is FourthActMonsterTemplate { DeathFx: { } deathFx })
                FourthActFxPlayer.Spawn(deathFx, __instance.VfxSpawnPosition);
            if (animatedDeath && rig?.OwnsCues == true)
                return;
        }

        if (__instance.Entity.Monster is { HasDeathSfx: true } monster)
            SfxCmd.PlayDeath(monster);
    }
}
