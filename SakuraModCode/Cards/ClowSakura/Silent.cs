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

public class ClowSilent() : ClowExtraEffectCard(1, CardType.Skill, CardRarity.Common, TargetType.None)
{
    internal override IEnumerable<Type> ReferencedPowerTypes =>
        [typeof(MegaCrit.Sts2.Core.Models.Powers.BufferPower)];

    private protected override IEnumerable<string> EffectRunAssetPaths =>
        SilentQuietVisual.AssetPaths;

    public override SakuraElementSet Elements => SakuraElementSet.Water;

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await ApplyPower<BufferPower>(choiceContext, Owner.Creature, 1);
        SilentQuietVisual.NotifyVeilSummoned(Owner.Creature);
        await ApplyPower<ClassicSilentPendingPower>(choiceContext, Owner.Creature, 1);
    }

    protected override async Task PlayActivatedCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await ApplyPower<BufferPower>(choiceContext, Owner.Creature, 1);
        SilentQuietVisual.NotifyVeilSummoned(Owner.Creature);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public class SakuraSilent() : SakuraFormCard(1, CardType.Skill, TargetType.None)
{
    internal override IEnumerable<Type> ReferencedPowerTypes =>
        [typeof(MegaCrit.Sts2.Core.Models.Powers.BufferPower)];

    private protected override IEnumerable<string> EffectRunAssetPaths =>
        SilentQuietVisual.AssetPaths;

    public override SakuraElementSet Elements => SakuraElementSet.Water;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<BufferPower>(2)];

    protected override async Task PlayCard(PlayerChoiceContext choiceContext, CardPlay play)
    {
        await ApplyPower<BufferPower>(choiceContext, Owner.Creature, DynamicVars["BufferPower"].IntValue);
        SilentQuietVisual.NotifyVeilSummoned(Owner.Creature);
    }
}

