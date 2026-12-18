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

public class ClowCloud() : ClowExtraEffectCard(1, CardType.Skill, CardRarity.Common, TargetType.None)
{
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(CloudRainWeatherVfx.AssetPaths);

    internal const int ExtraBlock = 12;

    public override bool GainsBlock => true;
    public override SakuraElementSet Elements => SakuraElementSet.Water;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new SakuraSourceBlockVar(8, ValueProp.Move)];

    protected override Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        ResolveCloud(choiceContext, play, 0);

    // The Extra Block joins the same gain, so Dexterity applies once.
    protected override Task PlayActivatedCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        ResolveCloud(choiceContext, play, ExtraBlock);

    private Task ResolveCloud(PlayerChoiceContext choiceContext, CardPlay play, int extraBlock) =>
        CloudRainWeatherVfx.PlayOrResolveAsync(
            this,
            Owner.Creature,
            WeatherMode.Cloud,
            async cues =>
            {
                cues.Impact();
                await GainBlock(play, DynamicVars.Block.IntValue + extraBlock);
                await ApplyPower<ClassicCloudPower>(choiceContext, Owner.Creature, 1);
            });

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public class SakuraCloud() : SakuraFormCard(1, CardType.Skill, TargetType.None)
{
    private protected override IEnumerable<string> EffectRunAssetPaths =>
        CelVfxSession.WithSharedAssets(CloudRainWeatherVfx.AssetPaths);

    public override bool GainsBlock => true;
    public override SakuraElementSet Elements => SakuraElementSet.Water;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new SakuraSourceBlockVar(16, ValueProp.Move)];

    protected override Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play) =>
        CloudRainWeatherVfx.PlayOrResolveAsync(
            this,
            Owner.Creature,
            WeatherMode.Cloud,
            async cues =>
            {
                cues.Impact();
                await GainBlock(play, DynamicVars.Block.IntValue);
                await ApplyPower<ClassicCloudSakuraPower>(choiceContext, Owner.Creature, 1);
            });
}
