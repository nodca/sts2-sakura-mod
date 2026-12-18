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

public class SpellShuiLong() : ElementSpellCard(0, CardType.Attack, TargetType.None, SakuraElementSet.Water)
{
    internal override IEnumerable<CardKeyword> ReferencedKeywords => [SakuraKeywords.Frostbite];

    private protected override IEnumerable<string> EffectRunAssetPaths =>
        SpellTalismanVfx.RunAssetPaths(this);

    protected override IEnumerable<DynamicVar> CanonicalVars => [new SakuraSourceDamageVar(4, ValueProp.Move), new PowerVar<SakuraFrostbitePower>(1)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        await SpellTalismanVfx.PlayOrResolveAsync(this, async cues =>
        {
            await cues.Release();
            await DealDamageToEnemies(choiceContext, play, CombatState!.HittableEnemies, DynamicVars["Damage"].IntValue, hitVfxNode: SakuraNativeHitFx.WaterSplash);
            foreach (var enemy in CombatState!.HittableEnemies.ToList())
                await ApplyPower<SakuraFrostbitePower>(choiceContext, enemy, DynamicVars["SakuraFrostbitePower"].IntValue);
        });
}
