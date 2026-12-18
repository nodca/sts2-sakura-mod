using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Relics;
using SakuraMod.SakuraModCode.Extensions;
using STS2RitsuLib.Utils;

namespace SakuraMod.SakuraModCode.Cards;

public class ClowTime() : ClowExtraEffectCard(0, CardType.Skill, CardRarity.Rare, TargetType.None)
{
    internal override IEnumerable<Type> ReferencedPowerTypes => [typeof(ClassicTimeStasisPower)];

    // Stasis's sand plays on later turn ends, so the card declares it with its own hourglass.
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(ClowTimeHourglassVfx.AssetPaths, TimeStasisSandFx.AssetPaths);

    public override SakuraElementSet Elements => SakuraElementSet.Water;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2), new PowerVar<ClassicTimeStasisPower>(1)];

    protected override Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        ClowTimeHourglassVfx.PlayOrResolveAsync(this, Owner.Creature, async cues =>
        {
            await cues.HaltAsync();
            await PowerCmd.Apply<ClassicTimeStasisPower>(choiceContext, Owner.Creature, DynamicVars["ClassicTimeStasisPower"].IntValue, Owner.Creature, this, false);
        });

    protected override async Task PlayActivatedCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await PlayCard(choiceContext, play);
        await CardPileCmd.Draw(choiceContext, DynamicVars["Cards"].IntValue, Owner, false);
    }

    protected override void OnUpgrade() => DynamicVars["ClassicTimeStasisPower"].UpgradeValueBy(1);
}

public class SakuraTime() : SakuraFormCard(1, CardType.Skill, TargetType.AllEnemies)
{
    internal override IEnumerable<Type> ReferencedPowerTypes => [typeof(ClassicTimePower)];

    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(SakuraTimeSweepVfx.AssetPaths, TimeFreezeVisual.AssetPaths);

    public override SakuraElementSet Elements => SakuraElementSet.Water;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust, CardKeyword.Innate];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ClassicTimePower>(1)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        var targets = CombatState!.HittableEnemies.ToList();
        await SakuraTimeSweepVfx.PlayOrResolveAsync(this, Owner.Creature, targets, async cues =>
        {
            // Same per-target loop as before; each enemy's Time Stop now lands as
            // the star passes it.
            foreach (var enemy in targets)
            {
                await cues.ReachAsync(enemy);
                await SakuraPowerRules.ApplyBypassingArtifact<ClassicTimePower>(choiceContext, enemy, DynamicVars["ClassicTimePower"].IntValue, Owner.Creature, this);
            }
        });
        await SakuraMagicCharge.AddVoidToDiscardPile(choiceContext, Owner);
    }
}
