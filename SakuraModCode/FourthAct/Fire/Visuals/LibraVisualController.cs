using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;

namespace SakuraMod.SakuraModCode.FourthAct.Fire.Visuals;

internal sealed partial class LibraVisualController : Node2D
{
    internal const string NodeName = "SakuraLibraVisualController";

    private const int BindFrameLimit = 180;
    private const float CentralX = 960f;
    private const float CentralY = LibraVisualLayout.CentralY;
    private const float VoteDuration = 0.24f;
    private const float ImbalanceDuration = 0.14f;
    private const float RecenterDuration = 0.30f;
    private static readonly Color Gold = new("e8b94f");
    private static readonly Color Warning = new("ff765e");
    private static readonly Color LineOutline = new("533724");
    private static readonly ConditionalWeakTable<Creature, LibraVisualController> Sessions = new();

    private Sprite2D? _central;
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
    private ColorRect? _vignette;
    private ShaderMaterial? _vignetteMaterial;
    private GradientTexture2D? _shadow;
    private float _leftSwing;
    private float _rightSwing;
    private float _leftVelocity;
    private float _rightVelocity;
    private float _vignetteLevel;
    private float _vignetteTarget;

    public LibraVisualController()
    {
        Name = NodeName;
        ZIndex = 0;
        ZAsRelative = true;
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
            await controller.PlayExtremeAsync().WaitAsync(TimeSpan.FromSeconds(0.4));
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
            _central = new Sprite2D
            {
                Name = "CentralAssembly",
                Texture = ResourceLoader.Load<Texture2D>(LibraEnemyAssets.Central)
                    ?? throw new InvalidOperationException("Libra central texture could not be loaded."),
                Position = new Vector2(CentralX, CentralY),
                Scale = Vector2.One * LibraEnemyAssets.CentralScale
            };
            var unscale = Vector2.One / LibraEnemyAssets.CentralScale;
            _beam = new LibraBeamVisual
            {
                Scale = unscale,
                ShowBehindParent = true
            };
            _dial = new LibraDialVisual(LibraEnemyAssets.CentralScale)
            {
                Position = LibraDialVisual.RingCenterTexels,
                Scale = unscale
            };
            _central.AddChild(_beam);
            _central.AddChild(_dial);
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
            _central.Position = new Vector2(CentralX, CentralY + Mathf.Sin(time * 1.7f) * LibraVisualLayout.CentralBob);
        var idle = Mathf.Sin(time * 1.45f) * Mathf.DegToRad(1.5f);
        var step = (float)Math.Min(delta, 0.1);
        Swing(_left, ref _leftSwing, ref _leftVelocity, 4.85f, idle, step);
        Swing(_right, ref _rightSwing, ref _rightVelocity, 4.45f, -idle, step);
        QueueRedraw();
        _beam?.Sway(time);
        RefreshLines(time);
        var tension = _extreme ? 1f : _critical ? 0.55f + Mathf.Sin(time * 8f) * 0.25f : 0f;
        _dial?.SetTension(tension);
        _beam?.SetTension(_criticalSide, tension);
        UpdateVignette((float)delta, time);
    }

    public override void _Draw()
    {
        if (_disposed || !_bound || _shadow is null)
            return;
        DrawShadow(_left, _shadow);
        DrawShadow(_right, _shadow);
    }

    private void DrawShadow(NCreature? pan, Texture2D texture)
    {
        if (pan?.Entity.IsAlive != true)
            return;
        var center = ToLocal(pan.Body.GlobalPosition);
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
                Shader = MegaCrit.Sts2.Core.Assets.PreloadManager.Cache.GetAsset<Shader>(VignetteShaderPath)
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
                _leftVelocity = -0.68f;
            if (presentation.Right > presentation.OldRight)
                _rightVelocity = 0.68f;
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
                if (node == _left)
                    _leftVelocity = -0.98f;
                else
                    _rightVelocity = 0.98f;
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
        var restScale = Vector2.One * LibraEnemyAssets.CentralScale;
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

    private async Task PlayExtremeAsync()
    {
        _extreme = true;
        await PulseCentralAsync(0.20f, LibraVisualLayout.CentralPulse);
        SetLineModulate(_criticalSide, new Color(1.45f, 1.35f, 1.2f, 1f));
    }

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
        _beam?.SetPendantVisible(left: true, _left?.Entity.IsAlive == true);
        _beam?.SetPendantVisible(left: false, _right?.Entity.IsAlive == true);
        if (_left?.Entity.IsAlive != true)
            _leftHalo?.FadeOut();
        if (_right?.Entity.IsAlive != true)
            _rightHalo?.FadeOut();
    }

    private void RefreshLines(float time)
    {
        if (_central is null)
            return;
        RefreshLine(_left, _leftOutline, _leftCore, left: true);
        RefreshLine(_right, _rightOutline, _rightCore, left: false);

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

    private void RefreshLine(NCreature? pan, Line2D? outline, Line2D? core, bool left)
    {
        if (pan is null || outline is null || core is null || !pan.Entity.IsAlive)
            return;
        if (_beam is null)
            return;
        var beamTipGlobal = _beam.LineAnchorGlobal(left);
        var halfHeight = (left ? LibraEnemyAssets.MoonHeight : LibraEnemyAssets.SunHeight) * 0.5f;
        var halo = left ? _leftHalo : _rightHalo;
        if (halo is not null)
            halo.Position = pan.Body.Position;
        var panAnchorGlobal = pan.Body.ToGlobal(new Vector2(left ? 0f : 168f, -halfHeight));
        var points = new[] { ToLocal(beamTipGlobal), ToLocal(panAnchorGlobal) };
        outline.Points = points;
        core.Points = points;
    }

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

    private static void Swing(NCreature? pan, ref float angle, ref float velocity,
        float frequency, float idle, float delta)
    {
        if (pan?.Entity.IsAlive != true)
            return;
        // Integrate the same damped pendulum as the Blender study, driven by combat cues.
        while (delta > 0f)
        {
            var dt = Math.Min(delta, 1f / 120f);
            velocity -= (frequency * frequency * Mathf.Sin(angle) + 0.73f * frequency * velocity) * dt;
            angle = Mathf.Clamp(angle + velocity * dt, -0.19f, 0.19f);
            delta -= dt;
        }
        var rotation = idle + angle;
        pan.Body.Rotation = rotation;
        pan.Body.Position = new Vector2(-Mathf.Sin(rotation) * 320f,
            LibraVisualLayout.PanVisualCenterOffsetY + (Mathf.Cos(rotation) - 1f) * 320f);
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

    private void OnPanDied(Creature _)
    {
        RefreshDeathVisibility();
        if (_left?.Entity.IsAlive != true && _right?.Entity.IsAlive != true && !_assemblyFading)
            TaskHelper.RunSafely(FadeAssemblyAsync());
    }

    private async Task FadeAssemblyAsync()
    {
        _assemblyFading = true;
        if (_central is null)
            return;
        try
        {
            KillTween(ref _pulseTween);
            _pulseTween = CreateTween();
            _pulseTween.TweenProperty(_central, "modulate:a", 0f, 0.18f);
            await AwaitTweenAsync(_pulseTween);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"Libra final assembly exit failed open: {ex.Message}");
        }
        finally
        {
            if (_central is not null)
                _central.Visible = false;
        }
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
