using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using Godot;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.SakuraModCode.Character;

using Cue = SakuraMod.SakuraModCode.FourthAct.Visuals.FourthActAudioCue;
using Fx = SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation.FourthActFxId;

namespace SakuraMod.SakuraModCode.FourthAct.Water.Models;

public sealed class RainMonster : FourthActMonsterTemplate
{
    private static readonly FourthActMove DownpourMove = new("DOWNPOUR", new(FourthActElement.Water, Cue.WaterWave,
        Cue.BluntHit, Fx.RainCloud, Fx.DownpourSplash, CastAnchor: FourthActFxAnchor.Head,
        ImpactAnchor: FourthActFxAnchor.Feet, RigClip: "Downpour"));
    private static readonly FourthActMove CloudCoverMove = new("CLOUD_COVER", new(FourthActElement.Water,
        Cue.WaterWave, ImpactFx: Fx.CloudVeil, RigClip: "CloudCover"));
    private static readonly FourthActMove FloodMove = new("FLOOD", new(FourthActElement.Water, Cue.WaterEruption,
        Cue.HeavyHit, Fx.FloodRise, Fx.FloodCrash, TravelFx: Fx.FloodWave, CastAnchor: FourthActFxAnchor.Feet,
        ImpactAnchor: FourthActFxAnchor.Feet, Shake: ShakeStrength.Medium, RigClip: "Flood"));

    internal override string RigScene => "res://SakuraMod/scenes/vfx/fourth_act/water/rain/actor.tscn";
    internal override float DissolveDuration => 60 / 24f;
    internal override FourthActElement Element => FourthActElement.Water;
    internal override FourthActFxId? Ambient => FourthActFxId.RainFall;
    internal override IReadOnlyList<FourthActMove> Moves => [DownpourMove, CloudCoverMove, FloodMove];

    public const int BaseHp = 370, ToughHp = 390, DownpourDamage = 22, DeadlyDownpourDamage = 25, FloodDamage = 34, DeadlyFloodDamage = 40;
    public const int CoverBlock = 14, DeadlyCoverBlock = 16;
    protected override int BaseInitialHp => BaseHp;
    protected override int ToughInitialHp => ToughHp;
    public override string? CustomVisualsPath => WaterEnemyAssets.Rain;
    protected override string StandeeLabel => "The Rain";

    protected override NCreatureVisuals? CreateStandee()
    {
        var visuals = base.CreateStandee();
        // Keep intent icons above the raised water wings without changing the hitbox.
        if (visuals?.GetNodeOrNull<Marker2D>("%IntentPos") is { } intent)
            intent.Position += Vector2.Up * 116f;
        return visuals;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var downpour = new MoveState(DownpourMove.Id, t => Hit(t, CurrentDownpour), new SingleAttackIntent(() => CurrentDownpour));
        var cover = new MoveState(CloudCoverMove.Id, Cover, new DefendIntent());
        var flood = new MoveState(FloodMove.Id, t => Hit(t, CurrentFlood), new SingleAttackIntent(() => CurrentFlood));
        downpour.FollowUpState = cover; cover.FollowUpState = flood; flood.FollowUpState = downpour;
        return new MonsterMoveStateMachine([downpour, cover, flood], downpour);
    }
    private int CurrentDownpour => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyDownpourDamage, DownpourDamage);
    private int CurrentFlood => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyFloodDamage, FloodDamage);
    private Task Cover(IReadOnlyList<Creature> targets) => PerformAsync(async () =>
    {
        await CreatureCmd.GainBlock(Creature, AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DeadlyCoverBlock, CoverBlock), ValueProp.Move, null, false);
        await PowerCmd.Apply<DrenchedPower>(new ThrowingPlayerChoiceContext(), CombatState.Players.Where(static p => p.Creature.IsAlive).Select(static p => p.Creature), 1, Creature, null, false);
    }, [Creature]);
    private Task Hit(IReadOnlyList<Creature> targets, int damage) => AttackAsync(DamageCmd.Attack(damage).FromMonster(this));
}
