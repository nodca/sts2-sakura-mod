using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

// How one fourth-act move looks and sounds. Attacks hit with ImpactFx (default: the
// element impact) and ImpactCue on every hit; other moves play ImpactFx on the targets the
// move passes after it resolves. The standee never moves: Charge lights its rim while the
// move winds up, and Pose swaps in its action pose when it has one.
//
// CastFx plays on the caster at CastAnchor; TravelFx then flies (or aims) from there at the
// target, and the move resolves once it arrives. ImpactCycle replaces ImpactFx with one
// variant per hit, starting at the variant the move passes (a pan, a fireball's size).
// A travel lands at ImpactAnchor; Shake adds native screen trauma on every hit.
// HitStop runs the native hit stop once after an attack resolves, as vanilla does only for a
// boss's signature single heavy blow (CeremonialBeast's Plow, MechaKnight's Heavy Cleave).
internal sealed record FourthActMovePresentation(
    FourthActElement Element,
    FourthActAudioCue? CastCue = null,
    FourthActAudioCue? ImpactCue = null,
    FourthActFxId? CastFx = null,
    FourthActFxId? ImpactFx = null,
    bool Pose = false,
    bool Charge = true,
    FourthActFxId? TravelFx = null,
    IReadOnlyList<FourthActFxId>? ImpactCycle = null,
    FourthActFxAnchor CastAnchor = FourthActFxAnchor.Center,
    FourthActFxAnchor ImpactAnchor = FourthActFxAnchor.Center,
    ShakeStrength Shake = ShakeStrength.None,
    bool HitStop = false,
    string? RigClip = null)
{
    internal FourthActFxId ImpactFor(int variant, int hit) =>
        ImpactCycle is { Count: > 0 } cycle
            ? cycle[(variant + hit) % cycle.Count]
            : ImpactFx ?? FourthActElements.Profile(Element).Impact;
}

// One move a fourth-act monster declares next to its MoveState (or a sub-action it plays
// inside a move): the id is written once, here, and the MoveState reads it back.
internal sealed record FourthActMove(string Id, FourthActMovePresentation Presentation);
