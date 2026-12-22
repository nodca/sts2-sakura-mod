using Godot;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using STS2RitsuLib.Scaffolding.Content;

namespace SakuraMod.SakuraModCode.FourthAct;

// Shared contract for every fourth-act monster (and The Nothing). Each monster declares its
// own definition here: element (hit material, death cue, standee shader), ambient layer, extra
// effects, and the presentation of every move. Moves resolve through FourthActMoveFx with all
// of those effects preloaded.
public abstract class FourthActMonsterTemplate : ModMonsterTemplate
{
    internal abstract FourthActElement Element { get; }

    // Long-lived layer the monster keeps while alive (FourthActStandeeMaterial owns it).
    internal virtual FourthActFxId? Ambient => null;

    // Effects shown outside its moves (a power's bind, a relic-like corona), preloaded too.
    internal virtual IReadOnlyList<FourthActFxId> PowerFx => [];

    // Every MoveState id and every sub-action the monster plays inside a move.
    internal abstract IReadOnlyList<FourthActMove> Moves { get; }

    protected abstract int BaseInitialHp { get; }
    protected abstract int ToughInitialHp { get; }
    protected abstract string StandeeLabel { get; }

    protected static bool IsDeadly => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 1, 0) == 1;
    protected static bool IsTough => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 1, 0) == 1;

    public override int MinInitialHp =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, ToughInitialHp, BaseInitialHp);
    public override int MaxInitialHp => MinInitialHp;

    private FourthActElementProfile Profile => FourthActElements.Profile(Element);

    // A move without a declared presentation still plays the element floor; the definition
    // contract suite keeps every shipped MoveState declared.
    internal FourthActMovePresentation Presentation(string moveId)
    {
        foreach (var move in Moves)
        {
            if (move.Id == moveId)
                return move.Presentation;
        }

        MainFile.Logger.Warn($"Fourth-act move {GetType().Name}.{moveId} has no presentation entry.");
        return new FourthActMovePresentation(Element);
    }

    public override bool HasDeathSfx => true;
    public override string DeathSfx => FourthActEnemyAudio.PathFor(Profile.Death);
    public override DamageSfxType TakeDamageSfxType => Profile.DamageSfx;
    public override float DeathAnimLengthOverride => DissolveDuration;

    // The standee dissolves itself; the native fade would only replay over an empty body.
    public override bool ShouldFadeAfterDeath => false;

    public sealed override IEnumerable<string> AssetPaths =>
        MonsterAssetPaths
            .Concat(RigScene is { } scene ? [scene] : Array.Empty<string>())
            .Concat(EffectIds().Distinct().Select(FourthActFxScenes.PathFor))
            .Append(FourthActElements.StandeeShaderPath(Element))
            .Distinct();

    protected virtual IEnumerable<string> MonsterAssetPaths => [CustomVisualsPath!];

    internal virtual string? ActionPoseTexture => null;
    internal virtual IReadOnlyList<string> SwapTextures => [];
    internal virtual string? RigScene => null;

    protected virtual NCreatureVisuals? CreateStandee() =>
        SakuraStandeeVisuals.CreateFourthActEnemy(CustomVisualsPath!, StandeeLabel);

    private IEnumerable<FourthActFxId> EffectIds()
    {
        yield return Profile.Impact;
        foreach (var presentation in Moves.Select(static move => move.Presentation))
        {
            if (presentation.CastFx is { } cast)
                yield return cast;
            if (presentation.ImpactFx is { } impact)
                yield return impact;
            if (presentation.TravelFx is { } travel)
                yield return travel;
            foreach (var variant in presentation.ImpactCycle ?? [])
                yield return variant;
        }

        if (Ambient is { } ambient)
            yield return ambient;
        foreach (var fx in PowerFx)
            yield return fx;
    }

    protected sealed override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        var visuals = CreateStandee();
        if (visuals is not null && RigScene is { } scene)
            FourthActRigActor.Attach(visuals, scene);
        if (visuals is not null && (ActionPoseTexture is not null || SwapTextures.Count > 0))
        {
            var body = visuals.GetNode<Node2D>("%Visuals");
            if (!body.HasNode(FourthActRigActor.ActorNodeName))
                FourthActTextureSwapController.Attach(body, CustomVisualsPath!, ActionPoseTexture, SwapTextures);
        }
        if (visuals is not null)
            FourthActStandeeMaterial.Attach(visuals, this);
        return visuals;
    }

    // Read every frame by the standee material. StateGlow (0..1) lights a lasting rim in
    // StateColor for a buff worth watching; AmbientLevel fades the catalog's ambient layer.
    internal virtual float StandeeStateGlow => 0f;
    internal virtual Color StandeeStateColor => Profile.Accent;
    internal virtual Color StandeeAccent => Profile.Accent;
    internal virtual float AmbientLevel => 1f;

    // Death: how long the standee takes to dissolve, and an effect played at its centre as it
    // starts (The Nothing's sphere coming apart).
    internal virtual float DissolveDuration => FourthActStandeeMaterial.DissolveDuration;
    internal virtual FourthActFxId? DeathFx => null;

    // A hit normally flashes the body; a monster that shows hits another way (The Nothing's
    // sphere ripples where it was struck) plays that here and returns true.
    internal virtual bool TryPlayStandeeHit(NCreature node)
    {
        if (RigScene is not null)
            FourthActRigActor.Find(node)?.Begin("Hit");
        return false; // Keep the element flash, even between strikes that cannot be interrupted.
    }

    // NextMove is the move being performed for the whole of MonsterModel.PerformMove, so a
    // method shared by several moves resolves under whichever one is running.
    protected Task AttackAsync(AttackCommand command, int variant = 0, Creature? aim = null, Action? onContact = null) =>
        FourthActMoveFx.AttackAsync(this, NextMove.Id, command, variant, aim, onContact);

    protected Task PerformAsync(Func<Task> resolve, IEnumerable<Creature>? impactTargets = null) =>
        PerformAsync(NextMove.Id, resolve, impactTargets);

    protected AttackCommand WithMoveFx(AttackCommand command) =>
        FourthActMoveFx.Dress(this, NextMove.Id, command);

    protected AttackCommand WithMoveFx(string moveId, AttackCommand command) =>
        FourthActMoveFx.Dress(this, moveId, command);

    protected Task AttackAsync(string moveId, AttackCommand command, int variant = 0, Creature? aim = null) =>
        FourthActMoveFx.AttackAsync(this, moveId, command, variant, aim);

    protected Task PerformAsync(string moveId, Func<Task> resolve, IEnumerable<Creature>? impactTargets = null) =>
        FourthActMoveFx.PerformAsync(this, moveId, resolve, impactTargets);
}
