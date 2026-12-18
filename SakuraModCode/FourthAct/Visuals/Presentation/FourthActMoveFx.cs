using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using SakuraMod.SakuraModCode.FourthAct.Fire.Visuals;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

// The one entry every fourth-act move resolves through. Presentation is looked up in the
// catalog and always fails open: gameplay runs exactly once, and a presentation that could
// not be shown adds no wait.
internal static class FourthActMoveFx
{
    // Long enough for the rim to read as a wind-up before the first hit lands.
    private const float WindupFast = 0.1f;
    private const float WindupStandard = 0.2f;

    // `variant` picks the first ImpactCycle entry (see FourthActMovePresentation); `aim` is
    // the creature a TravelFx flies at when the command's targets are not known up front.
    internal static Task AttackAsync(FourthActMonsterTemplate monster, string id, AttackCommand command, int variant = 0, Creature? aim = null)
    {
        var presentation = monster.Presentation(id);
        var rig = FourthActRigActor.Cast(monster, presentation.RigClip);
        Dress(monster, presentation, command, variant, rig);
        return PerformCoreAsync(monster, presentation, () => command.Execute(null), aim is null ? [] : [aim], attack: true, rig);
    }

    // Gives a native attack the move's per-hit effect and sound without wrapping it, for a
    // move that runs several attacks inside one performance.
    internal static AttackCommand Dress(FourthActMonsterTemplate monster, string id, AttackCommand command, int variant = 0) =>
        Dress(monster, monster.Presentation(id), command, variant);

    private static AttackCommand Dress(FourthActMonsterTemplate monster, FourthActMovePresentation presentation, AttackCommand command, int variant, FourthActRigActor? rig = null)
    {
        var attacker = monster.Creature;
        var hit = 0;
        command
            .WithNoAttackerAnim()
            .OnlyPlayAnimOnce()
            .WithHitVfxNode(target =>
            {
                Shake(presentation.Shake);
                var index = rig is null ? hit++ : command.Results.Count();
                var effect = FourthActFxPlayer.CreateHit(presentation.ImpactFor(variant, index), attacker, target, presentation.ImpactAnchor);
                rig?.StyleImpact(effect);
                return effect;
            })
            .WithWaitBeforeHit(0.02f, 0.05f);
        if (rig is not null)
        {
            // Native BeforeDamage runs once per strike, unlike the per-target VFX callback.
            command.BeforeDamage(() =>
            {
                rig.Contact(command.Results.Count());
                return Task.CompletedTask;
            });
        }
        if (rig?.OwnsCues != true && presentation.ImpactCue is { } cue)
        {
            var (sfx, plainSound) = FourthActEnemyAudio.HitArguments(cue);
            command.WithHitFx(null, sfx, plainSound);
        }

        return command;
    }

    internal static Task PerformAsync(
        FourthActMonsterTemplate monster,
        string id,
        Func<Task> resolve,
        IEnumerable<Creature>? impactTargets = null)
    {
        var presentation = monster.Presentation(id);
        return PerformCoreAsync(
            monster,
            presentation,
            resolve,
            impactTargets ?? [],
            attack: false, FourthActRigActor.Cast(monster, presentation.RigClip));
    }

    private static async Task PerformCoreAsync(
        FourthActMonsterTemplate monster,
        FourthActMovePresentation presentation,
        Func<Task> resolve,
        IEnumerable<Creature> impactTargets,
        bool attack,
        FourthActRigActor? rig)
    {
        if (TestMode.IsOn)
        {
            await resolve();
            return;
        }

        var actor = monster.Creature;
        var standee = FourthActStandeeMaterial.TryGet(actor);
        var controller = SakuraStandeeActionController.TryGet(actor);
        var shown = false;
        try
        {
            if (rig?.OwnsCues != true && presentation.CastCue is { } castCue)
                FourthActEnemyAudio.Play(castCue);
            if (presentation.Charge && standee is not null)
            {
                standee.SetCharge(true);
                shown = true;
            }
            if (presentation.Pose && controller is { HasActionPose: true })
            {
                controller.SetActionPose(true);
                shown = true;
            }

            var contact = presentation.CastFx is { } castFx
                ? rig?.CastContact ?? FourthActFxPlayer.SpawnAt(castFx, actor, presentation.CastAnchor)
                : null;
            // A ripple on just the caster would identify the real body.
            if (monster is IllusionMonster && presentation.CastFx is { } mirrorFx)
            {
                foreach (var image in monster.CombatState.Enemies)
                {
                    if (image.IsAlive && image.Monster is IllusionProjectionMonster)
                        FourthActFxPlayer.SpawnAt(mirrorFx, image, presentation.CastAnchor);
                }
            }
            if (rig is not null && !attack)
            {
                var rise = rig.Windup;
                await Cmd.CustomScaledWait(rise * 0.5f, rise);
                rig.Contact(0);
            }
            else if (contact is { } seconds)
                await Cmd.CustomScaledWait(seconds * 0.5f, seconds);
            else if (shown)
                await Cmd.CustomScaledWait(WindupFast, WindupStandard);

            if (presentation.TravelFx is { } travelFx && AimOf(monster, impactTargets) is { } aim
                && FourthActFxPlayer.SpawnToward(travelFx, actor, presentation.CastAnchor, aim, presentation.ImpactAnchor) is { } arrival)
                await Cmd.CustomScaledWait(arrival * 0.5f, arrival);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act move wind-up failed open: {exception.Message}");
        }

        try
        {
            if (LibraVisualController.TryGet(actor) is { } libra)
                await libra.PlayAttackAsync(actor, resolve);
            else
                await resolve();
            if (attack)
                HitStop(presentation);
        }
        finally
        {
            rig?.Finish();
            standee?.SetCharge(false);
            controller?.SetActionPose(false);
        }

        // An attack's impact rides each native hit; anything else lands once it resolved.
        if (attack || rig?.OwnsCues == true)
            return;
        if (presentation.ImpactCue is { } impactCue)
            FourthActEnemyAudio.Play(impactCue);
        if (presentation.ImpactFx is { } impact)
        {
            foreach (var target in impactTargets)
                FourthActFxPlayer.SpawnAt(impact, target, presentation.ImpactAnchor);
        }
    }

    // Flies the move's TravelFx at one more target inside a running performance (a follow-up
    // hit), and returns once it arrives. Fails open with no wait.
    internal static async Task TravelAsync(FourthActMonsterTemplate monster, string id, Creature target)
    {
        if (TestMode.IsOn)
            return;

        try
        {
            var presentation = monster.Presentation(id);
            if (presentation.TravelFx is { } travelFx
                && FourthActFxPlayer.SpawnToward(travelFx, monster.Creature, presentation.CastAnchor, target, presentation.ImpactAnchor) is { } arrival)
                await Cmd.CustomScaledWait(arrival * 0.5f, arrival);
        }
        catch (Exception exception)
        {
            MainFile.Logger.Warn($"Fourth-act travel failed open: {exception.Message}");
        }
    }

    // Native trauma, layered on the damage-graded punch that CreatureCmd.Damage plays right
    // after this hit callback. A punch here would be replaced by that one within the frame;
    // trauma rides its own channel, adds up over quick hits and honours the shake setting.
    private static void Shake(ShakeStrength strength)
    {
        if (TraumaFor(strength) is { } trauma)
            NGame.Instance?.ScreenShakeTrauma(trauma);
    }

    // One step below the declared strength: trauma peaks far above a punch of the same name
    // (Medium already reaches the 50px cap) and sits on top of the native punch.
    internal static ShakeStrength? TraumaFor(ShakeStrength strength) => strength switch
    {
        ShakeStrength.None => null,
        ShakeStrength.VeryWeak or ShakeStrength.Weak => ShakeStrength.VeryWeak,
        ShakeStrength.Medium => ShakeStrength.Weak,
        _ => ShakeStrength.Medium
    };

    // Once per move, after every hit resolved: the per-target hit callback would repeat it.
    private static void HitStop(FourthActMovePresentation presentation)
    {
        if (presentation.HitStop
            && HitStopFor(SaveManager.Instance?.PrefsSave.FastMode ?? FastModeType.Normal) is var (strength, duration))
            NGame.Instance?.DoHitStop(strength, duration);
    }

    // Normal matches vanilla's heavy blows (0.3s); Fast keeps Vantom's short stop (0.15s);
    // Instant waits for nothing, so it stops for nothing.
    internal static (ShakeStrength, ShakeDuration)? HitStopFor(FastModeType mode) => mode switch
    {
        FastModeType.Instant => null,
        FastModeType.Fast => (ShakeStrength.Weak, ShakeDuration.Short),
        _ => (ShakeStrength.Strong, ShakeDuration.Normal)
    };

    private static Creature? AimOf(FourthActMonsterTemplate monster, IEnumerable<Creature> targets) =>
        targets.FirstOrDefault(static target => target.IsAlive)
        ?? monster.CombatState?.Players.Select(static player => player.Creature).FirstOrDefault(static creature => creature.IsAlive);
}
