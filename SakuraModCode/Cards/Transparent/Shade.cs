using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Extensions;
using SakuraMod.SakuraModCode.Powers;
using STS2RitsuLib.Cards.DynamicVars;

namespace SakuraMod.SakuraModCode.Cards;

public class Shade() : TransparentExtraEffectCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(ShadeGroundDragonVfx.AssetPaths);

    internal const int ExtraBlock = 14;

    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [SakuraKeywords.Earth];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(11, ValueProp.Move), new PowerVar<WeakPower>(1)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play, SakuraExtraEffectActivation activation)
    {
        var targets = CombatState!.HittableEnemies.ToList();
        await ShadeGroundDragonVfx.PlayOrResolveAsync(this, Owner.Creature, targets, activation.IsActive, async cues =>
        {
            await cues.SpreadAsync();
            // The Extra Block joins the same gain, so Dexterity applies once.
            var block = DynamicVars.Block.IntValue + (activation.IsActive ? ExtraBlock : 0);
            await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, play, false);

            // Native multi-target Apply is this same per-target loop; splitting it
            // lets each enemy's Weak land as the shadow passes under it.
            foreach (var enemy in targets)
            {
                await cues.ReachAsync(enemy);
                await PowerCmd.Apply<WeakPower>(choiceContext, enemy, DynamicVars.Weak.IntValue, Owner.Creature, this, false);
            }
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars.Weak.UpgradeValueBy(1);
    }
}
