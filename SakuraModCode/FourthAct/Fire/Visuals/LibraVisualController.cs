using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

namespace SakuraMod.SakuraModCode.FourthAct.Fire.Visuals;

internal sealed partial class LibraVisualController : Node2D
{
    internal const string NodeName = "SakuraLibraVisualController";

    private const int BindFrameLimit = 180;
    private const float CentralX = 960f;
    private const float CentralY = LibraVisualLayout.CentralY;
    private const float DeckY = 905f;
    private const float VoteDuration = 0.24f;
    private const float ImbalanceDuration = 0.14f;
    private const float RecenterDuration = 0.30f;
    private static readonly Color Gold = new("e8b94f");
    private static readonly Color Warning = new("ff765e");
    private static readonly Color LineOutline = new("533724");
    private static readonly ConditionalWeakTable<Creature, LibraVisualController> Sessions = new();

    private Node2D? _central;
    private Node2D? _scale;
    private FourthActRigActor? _leftRig;
    private FourthActRigActor? _rightRig;
    private LibraDialVisual? _dial;
    private LibraBeamVisual? _beam;
    private LibraHaloVisual? _leftHalo;
    private LibraHaloVisual? _rightHalo;
    private Line2D? _leftOutline;
    private Line2D? _leftCore;
    private Line2D? _rightOutline;
    private Line2D? _rightCore;
    private NCreature? _left;
    private NCreature? _right;
    private LibraPendulumPower? _leftPower;
    private LibraPendulumPower? _rightPower;
    private Tween? _motionTween;
    private Tween? _pulseTween;
    private Task _pending = Task.CompletedTask;
    private int _bindFrames;
    private bool _bound;
    private bool _disposed;
    private bool _cueActive;
    private bool _critical;
    private bool _extreme;
    private string? _criticalSide;
    private int _presentationGeneration;
    private bool _assemblyFading;
    private bool _judged;
    private bool _heavyLeft;
    private ColorRect? _vignette;
    private ColorRect? _veil;
    private bool _leftLost;
    private bool _rightLost;
    private ShaderMaterial? _vignetteMaterial;
    private GradientTexture2D? _shadow;
    private float _vignetteLevel;
    private float _vignetteTarget;

    public LibraVisualController()
    {
        Name = NodeName;
        ZIndex = 0;
        ZAsRelative = true;
        // The lines are drawn to where the Pans hang in this very frame.
        ProcessPriority = 1;
    }

    internal static LibraVisualController? TryGet(Creature creature) =>
        Sessions.TryGetValue(creature, out var controller) && !controller._disposed
            ? controller
            : null;

    internal static async Task WaitForPendingAsync(ICombatState combatState)
    {
        if (TestMode.IsOn || Find(combatState) is not { } controller)
            return;

        try
        {
            await controller._pending.WaitAsync(TimeSpan.FromSeconds(0.8));
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra presentation wait failed open: {ex.Message}");
            controller.AbortPendingPresentation();
        }
    }

    internal static async Task PlayExtremeConfirmationAsync(ICombatState combatState)
    {
        if (TestMode.IsOn || Find(combatState) is not { } controller)
            return;

        try
        {
            await controller.PlayVerdictAsync().WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra extreme confirmation failed open: {ex.Message}");
            controller.AbortPendingPresentation();
        }
    }

    private static LibraVisualController? Find(ICombatState combatState) =>
        combatState.Enemies
            .Where(static enemy => enemy.Monster is LibraPanMonster)
            .Select(TryGet)
            .FirstOrDefault(static controller => controller is not null);

    public override void _Ready()
    {
        TreeExiting += OnTreeExiting;
        if (TestMode.IsOn)
        {
            SetProcess(false);
            return;
        }

        try
        {
            _central = new Node2D { Name = "CentralAssembly", Position = new Vector2(CentralX, CentralY) };
            _scale = PreloadManager.Cache.GetScene(LibraEnemyAssets.ScaleScene).Instantiate<Node2D>();
            _beam = new LibraBeamVisual();
            _dial = new LibraDialVisual(LibraEnemyAssets.CentralScale)
            {
                Position = LibraDialVisual.RingCenterTexels * LibraEnemyAssets.CentralScale
            };
            _central.AddChild(_scale);
            _central.AddChild(_beam);
            _central.AddChild(_dial);
            _veil = new ColorRect
            {
                Name = "VerdictVeil",
                Position = new Vector2(-400f, -200f),
                Size = new Vector2(2720f, 1480f),
                Color = Colors.Transparent,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            AddChild(_veil);
            (_leftOutline, _leftCore) = CreateSuspensionLine("LeftSuspension");
            (_rightOutline, _rightCore) = CreateSuspensionLine("RightSuspension");
            AddChild(_leftOutline);
            AddChild(_leftCore);
            AddChild(_rightOutline);
            AddChild(_rightCore);
            AddChild(_central);
            _shadow = new GradientTexture2D
            {
                Gradient = new Gradient { Colors = [new Color("110b28ac"), new Color("110b2800")] },
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(0.5f, 0f),
                Width = 128,
                Height = 64
            };
            CreateVignette();
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"Failed to create Libra encounter visuals: {ex}");
            Visible = false;
            SetProcess(false);
        }
    }

    public override void _Process(double delta)
    {
        if (_disposed || !Visible)
            return;
        if (!_bound)
        {
            TryBind();
            return;
        }

        var time = Time.GetTicksMsec() * 0.001f;
        if (!_cueActive && _central is not null)
            _central.Position = new Vector2(CentralX, CentralY + Mathf.Sin(time * 1.7f) * LibraVisualLayout.CentralBob
                + (_scale?.Call("sunk").AsSingle() ?? 0f));
        QueueRedraw();
        if (_beam is not null && _scale is not null)
        {
            _beam.Rotation = _scale.Call("lean").AsSingle();
            if (_judged)
                FollowVerdict(_scale);
        }
        _beam?.Sway(time);
        RefreshLines(time);
        var tension = _extreme ? 1f : _critical ? 0.55f + Mathf.Sin(time * 8f) * 0.25f : 0f;
        _dial?.SetTension(tension);
        _beam?.SetTension(_criticalSide, tension);
        UpdateVignette((float)delta, time);
    }

    private void FollowVerdict(Node2D scale)
    {
        var weights = scale.Call("weights").AsVector3();
        var (heavy, light) = _heavyLeft ? (_leftRig, _rightRig) : (_rightRig, _leftRig);
        heavy?.Send("carry", weights.X, weights.Y);
        light?.Send("carry", weights.Z, 0f);
        if (_veil is not null)
            _veil.Color = new Color(0.07f, 0.02f, 0.11f, 0.66f * scale.Call("dusk").AsSingle());
        _judged = scale.Call("judging").AsBool();
    }

    public override void _Draw()
    {
        if (_disposed || !_bound || _shadow is null)
            return;
        DrawShadow(_left, _leftRig, _shadow);
        DrawShadow(_right, _rightRig, _shadow);
    }

    private void DrawShadow(NCreature? pan, FourthActRigActor? rig, Texture2D texture)
    {
        if (pan?.Entity.IsAlive != true)
            return;
        var center = ToLocal(CentreOf(pan, rig));
        var drop = Mathf.Clamp((center.Y - LibraVisualLayout.NeutralPanCenterY) / 95f, -1f, 1f);
        var size = new Vector2(540f, 100f) * (1f - 0.2f * drop);
        var ground = new Vector2(center.X, 888f + 30f * drop);
        DrawTextureRect(texture, new Rect2(ground - size * 0.5f, size), false);
    }

    internal const string VignetteShaderPath = MainFile.ResPath + "/shaders/fourth_act/libra_vignette.gdshader";

    // Optional: a missing shader only loses the warning, never the encounter visuals.
    private void CreateVignette()
    {
        try
        {
            _vignetteMaterial = new ShaderMaterial
            {
                Shader = PreloadManager.Cache.GetAsset<Shader>(VignetteShaderPath)
            };
            _vignette = new ColorRect
            {
                Name = "PendulumVignette",
                Size = new Vector2(1920f, 1080f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Material = _vignetteMaterial,
                Visible = false,
                ZIndex = 2
            };
            AddChild(_vignette);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra vignette failed open: {ex.Message}");
            _vignette = null;
            _vignetteMaterial = null;
        }
    }

    private void UpdateVignette(float delta, float time)
    {
        if (_vignette is null || _vignetteMaterial is null)
            return;

        _vignetteLevel = Mathf.MoveToward(_vignetteLevel, _vignetteTarget, delta * 1.5f);
        _vignette.Visible = _vignetteLevel > 0.001f;
        _vignetteMaterial.SetShaderParameter("u_time", time);
        _vignetteMaterial.SetShaderParameter("intensity", _vignetteLevel);
    }

    private void TryBind()
    {
        var room = NCombatRoom.Instance;
        var pans = room?.CreatureNodes
            .Where(static node => node.Entity.Monster is LibraPanMonster)
            .ToArray();
        _left = pans?.FirstOrDefault(static node => node.Entity.SlotName == "LEFT");
        _right = pans?.FirstOrDefault(static node => node.Entity.SlotName == "RIGHT");
        _leftPower = _left?.Entity.GetPower<LibraPendulumPower>();
        _rightPower = _right?.Entity.GetPower<LibraPendulumPower>();
        if (_left is null || _right is null || _leftPower is null || _rightPower is null)
        {
            if (++_bindFrames < BindFrameLimit)
                return;
            MainFile.Logger.Warn("Libra visual controller could not bind both Pan nodes; using native Pan visuals only.");
            Visible = false;
            SetProcess(false);
            return;
        }

        // Vanilla draws allies before enemies. Keep the scale above the background
        // and behind the whole party, without raising actors into the combat VFX layer.
        var enemies = _left.GetParent();
        var allies = room?.CreatureNodes.FirstOrDefault(static n => n.Entity.IsPlayer)?.GetParent();
        if (allies != null && enemies.GetParent() == allies.GetParent() && enemies.GetIndex() > allies.GetIndex())
            enemies.GetParent().MoveChild(enemies, allies.GetIndex());

        _bound = true;
        _leftRig = FourthActRigActor.Find(_left);
        _rightRig = FourthActRigActor.Find(_right);
        _leftRig?.Send("stand_over", GlobalY(DeckY));
        _rightRig?.Send("stand_over", GlobalY(DeckY));
        _leftHalo = AttachHalo(_left, moon: true);
        _rightHalo = AttachHalo(_right, moon: false);
        Register(_left.Entity);
        Register(_right.Entity);
        _leftPower.PresentationChanged += OnPresentationChanged;
        _rightPower.PresentationChanged += OnPresentationChanged;
        _left.Entity.Died += OnPanDied;
        _right.Entity.Died += OnPanDied;
        CombatManager.Instance.CombatEnded += OnCombatEnded;
        SnapToCurrentState();
        UpdatePlayerFacing("RIGHT");
    }

    // Behind the Pan's body, under its creature visuals, so the halo rides every swing.
    private static LibraHaloVisual? AttachHalo(NCreature pan, bool moon)
    {
        var size = moon
            ? LibraEnemyAssets.MoonWidth * LibraEnemyAssets.MoonScale * 1.52f
            : LibraEnemyAssets.SunHeight * LibraEnemyAssets.SunScale * 1.35f;
        if (LibraHaloVisual.TryCreate(moon, size) is not { } halo)
            return null;
        halo.Position = pan.Body.Position;
        pan.Visuals.AddChild(halo);
        pan.Visuals.MoveChild(halo, 0);
        return halo;
    }

    private static void UpdatePlayerFacing(string? side)
    {
        if (string.IsNullOrEmpty(side)) return;
        var faceLeft = side == "LEFT";
        if (NCombatRoom.Instance is { } room)
        {
            foreach (var playerNode in room.CreatureNodes.Where(static c => c.Entity.IsPlayer))
                SakuraStandeeVisuals.SetFacing(playerNode, faceLeft);
        }
    }

    private void Register(Creature creature)
    {
        Sessions.Remove(creature);
        Sessions.Add(creature, this);
    }

    private void OnPresentationChanged(LibraPresentationEvent presentation)
    {
        _pending = PlayQueuedAsync(_pending, presentation, _presentationGeneration);
        TaskHelper.RunSafely(_pending);
    }

    private async Task PlayQueuedAsync(
        Task previous,
        LibraPresentationEvent presentation,
        int generation)
    {
        try
        {
            await previous;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra presentation recovered from an interrupted cue: {ex.Message}");
        }

        if (_disposed || !IsInsideTree() || generation != _presentationGeneration)
            return;

        try
        {
            if (presentation.Left > presentation.OldLeft)
                _leftRig?.Send("nudge", -0.68f);
            if (presentation.Right > presentation.OldRight)
                _rightRig?.Send("nudge", 0.68f);
            switch (presentation.Cause)
            {
                case LibraPresentationCause.FacingRecorded:
                    UpdatePlayerFacing(presentation.Side);
                    await PulseSideAsync(presentation.Side, 0.12f, 1.12f, generation);
                    break;
                case LibraPresentationCause.FacingVote:
                    if (presentation.Left == presentation.OldLeft && presentation.Right == presentation.OldRight)
                        await PulseCentralAsync(0.16f, 1.035f, generation);
                    else
                        await MovePansAsync(presentation.Left, presentation.Right, VoteDuration, generation);
                    break;
                case LibraPresentationCause.Imbalance:
                    await MovePansAsync(presentation.Left, presentation.Right, ImbalanceDuration, generation);
                    await PulseSideAsync(presentation.Side, 0.10f, 1.10f, generation);
                    break;
                case LibraPresentationCause.Recenter:
                    if (presentation.Left == presentation.OldLeft && presentation.Right == presentation.OldRight)
                        await PulseCentralAsync(0.20f, 1.04f, generation);
                    else
                    {
                        await MovePansAsync(presentation.Left, presentation.Right, RecenterDuration, generation);
                        await PulseCentralAsync(0.12f, 1.045f, generation);
                    }
                    break;
                case LibraPresentationCause.TierResolved:
                    await PulseSideAsync(
                        presentation.Right > presentation.Left ? "RIGHT" : presentation.Left > presentation.Right ? "LEFT" : null,
                        presentation.Strong ? 0.18f : 0.12f,
                        presentation.Strong ? 1.10f : 1.045f,
                        generation);
                    break;
                case LibraPresentationCause.PanLost:
                    RefreshDeathVisibility();
                    await PulseSideAsync(
                        presentation.Side == "LEFT" ? "RIGHT" : "LEFT",
                        0.18f,
                        1.10f,
                        generation);
                    break;
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra presentation cue failed open: {ex.Message}");
            if (generation == _presentationGeneration)
                SnapToCurrentState();
        }
        finally
        {
            if (generation == _presentationGeneration)
            {
                _cueActive = false;
                RefreshCritical(presentation.Left, presentation.Right);
            }
        }
    }

    // The impact callback stays synchronized with the native attack cue.
    internal async Task PlayAttackAsync(Creature actor, Func<Task> resolveAtContact)
    {
        ArgumentNullException.ThrowIfNull(resolveAtContact);
        var node = actor.SlotName == "LEFT" ? _left : _right;
        var cue = !_disposed && node is not null && !node.Entity.IsDead;
        // The swing is decoration around the native attack: whatever it throws, the attack
        // still resolves exactly once.
        if (cue)
            Present(() =>
            {
                _cueActive = true;
                // The line goes taut and pulls that end of the beam down, hardest under the 4/6 blow.
                var power = _rightPower ?? _leftPower;
                Jolt(node == _left, power is { Left: 4, Right: 6 }
                    ? LibraVisualLayout.HeavyStrikeJolt : LibraVisualLayout.StrikeJolt);
                SetLineModulate(actor.SlotName, new Color(1.35f, 1.2f, 0.75f, 1f));
            });

        try
        {
            await resolveAtContact();
        }
        finally
        {
            if (cue)
                Present(() =>
                {
                    SetLineModulate(actor.SlotName, Colors.White);
                    _cueActive = false;
                    SnapToCurrentState();
                });
        }
    }

    internal void Struck(Creature pan) => Present(() =>
        Jolt(pan.SlotName == "LEFT", LibraVisualLayout.HitJolt));

    // The left end is pulled down by turning counterclockwise. The other Pan feels it through its line.
    private void Jolt(bool left, float push)
    {
        var turn = left ? -push : push;
        _scale?.Call("jolt", turn);
        (left ? _rightRig : _leftRig)?.Send("nudge", turn * 0.8f);
    }

    private static void Present(Action show)
    {
        try
        {
            show();
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Libra attack swing failed open: {exception.Message}");
        }
    }

    private async Task MovePansAsync(int left, int right, float duration, int generation)
    {
        _cueActive = true;
        KillTween(ref _motionTween);
        _motionTween = CreateTween().SetParallel();
        if (_left is { Entity.IsAlive: true })
            _motionTween.TweenProperty(
                _left,
                "global_position:y",
                GlobalY(LibraVisualLayout.CreatureY(left, LibraEnemyAssets.MoonHeight * LibraEnemyAssets.MoonScale)),
                duration);
        if (_right is { Entity.IsAlive: true })
            _motionTween.TweenProperty(
                _right,
                "global_position:y",
                GlobalY(LibraVisualLayout.CreatureY(right, LibraEnemyAssets.SunHeight * LibraEnemyAssets.SunScale)),
                duration);
        if (_central is not null)
            _motionTween.TweenProperty(_central, "rotation", CentralRotation(left, right), duration);
        SetPointReadouts(left, right);
        if (_dial is not null)
        {
            var dial = _dial;
            var (fromMoon, fromSun) = dial.Markers;
            _motionTween.TweenMethod(
                Callable.From<float>(t => dial.SetMarkers(
                    Mathf.Lerp(fromMoon, 10 - left, t),
                    Mathf.Lerp(fromSun, right, t))),
                0f,
                1f,
                duration);
        }
        await AwaitTweenAsync(_motionTween);
        if (generation != _presentationGeneration)
            return;
        _cueActive = false;
        SnapPose(left, right);
    }

    private async Task PulseSideAsync(string? side, float duration, float scale, int generation = -1)
    {
        if (side is null)
        {
            await PulseCentralAsync(duration, scale, generation);
            return;
        }

        var node = side == "LEFT" ? _left : _right;
        if (node is null || node.Entity.IsDead)
            return;
        var body = node.Body;
        var restScale = body.Scale;
        SetLineModulate(side, new Color(1.3f, 1.18f, 0.72f, 1f));
        KillTween(ref _pulseTween);
        _pulseTween = CreateTween();
        _pulseTween.TweenProperty(body, "scale", restScale * scale, duration * 0.45f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        _pulseTween.TweenProperty(body, "scale", restScale, duration * 0.55f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        await AwaitTweenAsync(_pulseTween);
        if (generation >= 0 && generation != _presentationGeneration)
            return;
        body.Scale = restScale;
        SetLineModulate(side, Colors.White);
    }

    private async Task PulseCentralAsync(float duration, float scale, int generation = -1)
    {
        if (_central is null)
            return;
        var restScale = Vector2.One;
        KillTween(ref _pulseTween);
        _pulseTween = CreateTween();
        _pulseTween.TweenProperty(_central, "scale", restScale * scale, duration * 0.45f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        _pulseTween.TweenProperty(_central, "scale", restScale, duration * 0.55f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        await AwaitTweenAsync(_pulseTween);
        if (generation >= 0 && generation != _presentationGeneration)
            return;
        _central.Scale = restScale;
    }

    // The scale wavers, then the heavy Pan comes down on the deck and the stone looks at the players.
    // Returns when they fall; the picture stands on behind them and lets go by itself.
    private async Task PlayVerdictAsync()
    {
        if (_scale is null || (_rightPower ?? _leftPower) is not { } power)
            return;
        _extreme = true;
        _heavyLeft = power.Left > power.Right;
        SetLineModulate(_criticalSide, new Color(1.45f, 1.35f, 1.2f, 1f));
        var feet = NCombatRoom.Instance?.CreatureNodes
            .Where(static node => node.Entity is { IsPlayer: true, IsAlive: true })
            .Select(static node => node.GetBottomOfHitbox()).ToArray() ?? [];
        var mode = SaveManager.Instance?.PrefsSave.FastMode ?? FastModeType.Normal;
        var haste = mode switch { FastModeType.Instant => 6f, FastModeType.Fast => 1.8f, _ => 1f };
        var times = _scale.Call("judge", _heavyLeft, feet, haste).AsVector2();
        _judged = true;
        FourthActEnemyAudio.Play(FourthActAudioCue.LibraWeigh);
        await Wait(times.X);
        if (_disposed)
            return;
        (_heavyLeft ? _leftRig : _rightRig)?.Send("land", 1.35f);
        Crash(ShakeStrength.Strong);
        await Wait(times.Y - times.X);
    }

    private static void Crash(ShakeStrength strength)
    {
        FourthActEnemyAudio.Play(FourthActAudioCue.LandslideSlam);
        NGame.Instance?.ScreenShakeTrauma(strength);
    }

    private async Task Wait(float seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private async Task AwaitTweenAsync(Tween tween)
    {
        if (tween.IsValid())
            await ToSignal(tween, Tween.SignalName.Finished);
    }

    private void SnapToCurrentState()
    {
        var power = _rightPower ?? _leftPower;
        if (power is null)
            return;
        SnapPose(power.Left, power.Right);
        RefreshDeathVisibility();
        RefreshCritical(power.Left, power.Right);
    }

    private void SnapPose(int left, int right)
    {
        if (_left is { Entity.IsAlive: true })
            _left.GlobalPosition = _left.GlobalPosition with
            {
                Y = GlobalY(LibraVisualLayout.CreatureY(left, LibraEnemyAssets.MoonHeight * LibraEnemyAssets.MoonScale))
            };
        if (_right is { Entity.IsAlive: true })
            _right.GlobalPosition = _right.GlobalPosition with
            {
                Y = GlobalY(LibraVisualLayout.CreatureY(right, LibraEnemyAssets.SunHeight * LibraEnemyAssets.SunScale))
            };
        if (_central is not null)
        {
            _central.Position = new Vector2(CentralX, CentralY);
            _central.Rotation = CentralRotation(left, right);
        }
        SetPointReadouts(left, right);
        _dial?.SetPoints(left, right);
        RefreshLines(Time.GetTicksMsec() * 0.001f);
    }

    private void SetPointReadouts(int left, int right)
    {
        _beam?.SetPoints(left, right);
        _leftHalo?.SetPoints(left);
        _rightHalo?.SetPoints(right);
    }

    private float CurrentCentralRotation()
    {
        var power = _rightPower ?? _leftPower;
        return power is null ? 0f : CentralRotation(power.Left, power.Right);
    }

    private static float CentralRotation(int left, int right) =>
        Mathf.DegToRad(LibraVisualLayout.TiltDegrees(left, right));

    private float GlobalY(float encounterY) => ToGlobal(new Vector2(0f, encounterY)).Y;

    private void RefreshCritical(int left, int right)
    {
        _extreme = left is 0 or 10 || right is 0 or 10;
        _critical = !_extreme && (left is 1 or 9 || right is 1 or 9);
        _criticalSide = right > left ? "RIGHT" : left > right ? "LEFT" : null;
        var reach = Math.Max(Math.Abs(left - 5), Math.Abs(right - 5));
        _vignetteTarget = reach switch { >= 5 => 1f, 4 => 0.6f, 3 => 0.25f, _ => 0f };
    }

    private void RefreshDeathVisibility()
    {
        SetLineVisible("LEFT", _left?.Entity.IsAlive == true);
        SetLineVisible("RIGHT", _right?.Entity.IsAlive == true);
        if (_left?.Entity.IsAlive != true)
            _beam?.DropPendant(left: true);
        if (_right?.Entity.IsAlive != true)
            _beam?.DropPendant(left: false);
        if (_left?.Entity.IsAlive != true)
            _leftHalo?.FadeOut();
        if (_right?.Entity.IsAlive != true)
            _rightHalo?.FadeOut();
    }

    private void RefreshLines(float time)
    {
        if (_central is null)
            return;
        RefreshLine(_left, _leftRig, _leftOutline, _leftCore, left: true);
        RefreshLine(_right, _rightRig, _rightOutline, _rightCore, left: false);

        var tension = _extreme ? 1f : _critical ? 0.55f + Mathf.Sin(time * 8f) * 0.25f : 0f;
        var color = Gold.Lerp(Warning, tension);
        var onlyLeftAlive = _left?.Entity.IsAlive == true && _right?.Entity.IsAlive != true;
        var onlyRightAlive = _right?.Entity.IsAlive == true && _left?.Entity.IsAlive != true;
        if (_leftCore is not null)
            _leftCore.Width = onlyLeftAlive ? 5f : 3.5f;
        if (_rightCore is not null)
            _rightCore.Width = onlyRightAlive ? 5f : 3.5f;
        if (_criticalSide == "LEFT" && _leftCore is not null)
            _leftCore.DefaultColor = color;
        else if (onlyLeftAlive && _leftCore is not null)
            _leftCore.DefaultColor = Gold.Lightened(0.22f);
        else if (_leftCore is not null)
            _leftCore.DefaultColor = Gold;
        if (_criticalSide == "RIGHT" && _rightCore is not null)
            _rightCore.DefaultColor = color;
        else if (onlyRightAlive && _rightCore is not null)
            _rightCore.DefaultColor = Gold.Lightened(0.22f);
        else if (_rightCore is not null)
            _rightCore.DefaultColor = Gold;
    }

    private void RefreshLine(NCreature? pan, FourthActRigActor? rig, Line2D? outline, Line2D? core, bool left)
    {
        if (pan is null || outline is null || core is null || !pan.Entity.IsAlive)
            return;
        if (_beam is null)
            return;
        var beamTipGlobal = _beam.LineAnchorGlobal(left);
        var halo = left ? _leftHalo : _rightHalo;
        if (halo is not null)
            halo.GlobalPosition = CentreOf(pan, rig);
        var panAnchorGlobal = PointOf(rig, "hook") ?? pan.Body.GlobalPosition;
        var points = new[] { ToLocal(beamTipGlobal), ToLocal(panAnchorGlobal) };
        outline.Points = points;
        core.Points = points;
    }

    private static Vector2 CentreOf(NCreature pan, FourthActRigActor? rig) =>
        PointOf(rig, "centre") ?? pan.Body.GlobalPosition;

    private static Vector2? PointOf(FourthActRigActor? rig, string name) =>
        rig?.Send(name) is { VariantType: Variant.Type.Vector2 } point ? point.AsVector2() : null;

    private static (Line2D Outline, Line2D Core) CreateSuspensionLine(string name)
    {
        var outline = new Line2D
        {
            Name = $"{name}Outline",
            Width = 6f,
            DefaultColor = LineOutline,
            Antialiased = true,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            ZIndex = 0
        };
        var core = new Line2D
        {
            Name = $"{name}Core",
            Width = 3f,
            DefaultColor = Gold,
            Antialiased = true,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            ZIndex = 0
        };
        return (outline, core);
    }

    private void SetLineVisible(string side, bool visible)
    {
        var (outline, core) = side == "LEFT"
            ? (_leftOutline, _leftCore)
            : (_rightOutline, _rightCore);
        if (outline is not null)
            outline.Visible = visible;
        if (core is not null)
            core.Visible = visible;
    }

    private void SetLineModulate(string? side, Color color)
    {
        if (side is null)
            return;
        var (outline, core) = side == "LEFT"
            ? (_leftOutline, _leftCore)
            : (_rightOutline, _rightCore);
        if (outline is not null)
            outline.Modulate = color;
        if (core is not null)
            core.Modulate = color;
    }

    private void OnPanDied(Creature pan)
    {
        var left = pan.SlotName == "LEFT";
        ref var lost = ref left ? ref _leftLost : ref _rightLost;
        if (!lost)
        {
            lost = true;
            Present(() => LosePan(left));
        }
        RefreshDeathVisibility();
        if (_left?.Entity.IsAlive != true && _right?.Entity.IsAlive != true && !_assemblyFading)
        {
            _assemblyFading = true;
            TaskHelper.RunSafely(FadeAssemblyAsync());
        }
    }

    // The line snaps and whips back; rid of its weight, that end of the beam flies up.
    private void LosePan(bool left)
    {
        var line = left ? _leftCore : _rightCore;
        var length = line is { Points: [var from, var to] } ? from.DistanceTo(to) : 0f;
        _scale?.Call("snap", left, length);
        Jolt(!left, LibraVisualLayout.PanLostJolt);
        TaskHelper.RunSafely(LandAsync());

        async Task LandAsync()
        {
            await Wait(LibraVisualLayout.PanFallSeconds);
            Crash(ShakeStrength.Medium);
        }
    }

    // With nothing left to weigh, the scale falls to flakes of gold once the last Pan has broken.
    private async Task FadeAssemblyAsync()
    {
        await Wait(LibraVisualLayout.PanFallSeconds + 0.3f);
        // The tween is the dial's own: the end of the combat stops those of this controller.
        _dial?.CreateTween().TweenProperty(_dial, "modulate:a", 0f, 0.4f);
        _scale?.Call("vanish");
    }

    private void AbortPendingPresentation()
    {
        _presentationGeneration++;
        KillTween(ref _motionTween);
        KillTween(ref _pulseTween);
        _pending = Task.CompletedTask;
        _cueActive = false;
        SnapToCurrentState();
    }
    private void OnCombatEnded(CombatRoom _) => Cleanup();
    private void OnTreeExiting() => Cleanup();

    private void Cleanup()
    {
        if (_disposed)
            return;
        _disposed = true;
        _presentationGeneration++;
        TreeExiting -= OnTreeExiting;
        if (_leftPower is not null)
            _leftPower.PresentationChanged -= OnPresentationChanged;
        if (_rightPower is not null)
            _rightPower.PresentationChanged -= OnPresentationChanged;
        if (_left is not null)
        {
            _left.Entity.Died -= OnPanDied;
            Sessions.Remove(_left.Entity);
        }
        if (_right is not null)
        {
            _right.Entity.Died -= OnPanDied;
            Sessions.Remove(_right.Entity);
        }
        if (_bound)
            CombatManager.Instance.CombatEnded -= OnCombatEnded;
        KillTween(ref _motionTween);
        KillTween(ref _pulseTween);
    }

    private static void KillTween(ref Tween? tween)
    {
        if (tween is { } current && current.IsValid())
            current.Kill();
        tween = null;
    }
}
