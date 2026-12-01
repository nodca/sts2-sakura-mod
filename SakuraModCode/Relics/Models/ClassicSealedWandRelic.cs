using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Powers;
using SakuraMod.SakuraModCode.Extensions;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Utils;
using CoreVoid = MegaCrit.Sts2.Core.Models.Cards.Void;

namespace SakuraMod.SakuraModCode.Relics;

public class ClassicSealedWandRelic : SakuraRelicModel
{
    private const string ChargeGainVar = "ChargeGain";
    private const string EliteBossExtraGainVar = "EliteBossExtraGain";
    private const string SealExtraGainVar = "SealExtraGain";
    private const string TriggerThresholdVar = "TriggerThreshold";
    private const string TriggerIncreaseVar = "TriggerIncrease";
    private const string RemainingChargeVar = "RemainingCharge";

    private const int DefaultBaseTrigger = 40;
    private const int DefaultTriggerIncrease = 20;
    private const int DefaultBaseChargeGain = 3;
    private const int DefaultEliteBossExtraGain = 2;
    internal const int DefaultSealExtraGain = 2;

    private static readonly SavedAttachedState<ClassicSealedWandRelic, int> Charge =
        new("SakuraMod_ClassicSealedWandCharge", () => 0);

    // Relic templates may be shallow-cloned by the game. Include the owner in
    // the dedupe key so shared clone state cannot suppress another player's reward.
    private readonly HashSet<(ulong PlayerNetId, uint CombatId)> _chargedDeathsThisCombat = [];
    private readonly HashSet<Creature> _sealKillsThisCombat = new(ReferenceEqualityComparer.Instance);
    private bool _generatedTurnThisPlayerTurn;

    protected override string IconFileName => "sealed_wand.png";
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override bool ShowCounter => true;
    public override int DisplayAmount => Charge[this];
    public int ChargeAmount => Charge[this];
    public int ReturnRechargeAmount => ReturnRechargeAmountForThreshold(
        TriggerThreshold(),
        BaseTriggerAmount,
        TriggerIncreaseAmount);
    internal static int DefaultReturnRechargeAmount => ReturnRechargeAmountForThreshold(
        DefaultBaseTrigger,
        DefaultBaseTrigger,
        DefaultTriggerIncrease);
    protected virtual int BaseTriggerAmount => DefaultBaseTrigger;
    protected virtual int TriggerIncreaseAmount => DefaultTriggerIncrease;
    protected virtual int BaseChargeGainAmount => DefaultBaseChargeGain;
    protected virtual int EliteBossExtraGainAmount => DefaultEliteBossExtraGain;
    protected virtual int SealExtraGainAmount => DefaultSealExtraGain;
    protected virtual string GeneratedTurnSourceName => "Sealed Wand";
    internal virtual bool GrantsTurnRetain => false;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        GrantsTurnRetain ? [HoverTipFactory.FromKeyword(CardKeyword.Retain)] : [];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ChargeGainVar, BaseChargeGainAmount),
        new DynamicVar(EliteBossExtraGainVar, EliteBossExtraGainAmount),
        new DynamicVar(SealExtraGainVar, SealExtraGainAmount),
        new CardsVar(1),
        new SealedWandTriggerThresholdVar(BaseTriggerAmount),
        new DynamicVar(TriggerIncreaseVar, TriggerIncreaseAmount),
        new SealedWandRemainingChargeVar(BaseTriggerAmount)
    ];

    public override async Task BeforeCombatStart()
    {
        _chargedDeathsThisCombat.Clear();
        _sealKillsThisCombat.Clear();
        _generatedTurnThisPlayerTurn = false;
        await DowngradeDuplicateSakuraCards();
    }

    public override Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (SakuraSealKillPolicy.IsSealCard(cardSource)
            && result.WasTargetKilled
            && target.Side == CombatSide.Enemy
            && !target.IsSecondaryEnemy)
        {
            _sealKillsThisCombat.Add(target);
        }

        return Task.CompletedTask;
    }

    internal bool ConsumeSealKill(Creature creature) =>
        _sealKillsThisCombat.Remove(creature);

    internal int CalculateChargeGainForEnemyDeath(
        Creature creature,
        bool wasRemovalPrevented,
        bool wasKilledBySeal)
    {
        if (wasRemovalPrevented
            || creature.CombatState is null
            || creature.Side != CombatSide.Enemy
            || creature.IsSecondaryEnemy)
            return 0;

        var darknessWand = Owner.GetRelic<ClassicDarknessWandRelic>();
        return ChargeGainForDeath(
            BaseChargeGainAmount,
            EliteBossExtraGainAmount,
            SealExtraGainAmount,
            ClassicDarknessWandRelic.WandChargeGain,
            creature.CombatState.Encounter?.RoomType is RoomType.Elite or RoomType.Boss,
            wasKilledBySeal,
            darknessWand is not null);
    }

    internal bool ApplyDeathCharge(uint combatId, int amount)
    {
        if (amount <= 0
            || !TryRecordDeathForOwner(_chargedDeathsThisCombat, Owner.NetId, combatId))
            return false;

        AddCharge(amount);
        var darknessWand = Owner.GetRelic<ClassicDarknessWandRelic>();
        darknessWand?.Flash();
        return true;
    }

    internal static bool TryRecordDeathForOwner(
        ISet<(ulong PlayerNetId, uint CombatId)> chargedDeaths,
        ulong playerNetId,
        uint combatId) =>
        chargedDeaths.Add((playerNetId, combatId));

    internal static int ChargeGainForDeath(
        int baseGain,
        int eliteBossExtraGain,
        int sealExtraGain,
        int darknessWandExtraGain,
        bool isEliteOrBossRoom,
        bool wasKilledBySeal,
        bool hasDarknessWand) =>
        baseGain
        + (isEliteOrBossRoom ? eliteBossExtraGain : 0)
        + (wasKilledBySeal ? sealExtraGain : 0)
        + (hasDarknessWand ? darknessWandExtraGain : 0);

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner)
            return;

        _generatedTurnThisPlayerTurn = false;
        await TryGenerateTurnCard();
    }

    private async Task TryGenerateTurnCard()
    {
        if (_generatedTurnThisPlayerTurn)
            return;

        var threshold = TriggerThreshold();
        if (Charge[this] < threshold)
            return;

        _generatedTurnThisPlayerTurn = true;
        AddCharge(-threshold);
        if (Charge[this] < 0)
            Charge[this] = 0;

        Flash();
        await AddGeneratedTurnCard();
    }

    protected virtual Task AddGeneratedTurnCard() =>
        SpellTurn.GrantPersistentTurn(Owner, GeneratedTurnSourceName, this);

    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords) =>
        TryGrantTurnRetain(GrantsTurnRetain, Owner is not null && card.Owner == Owner, card, keywords);

    internal static bool TryGrantTurnRetain(
        bool grantsTurnRetain,
        bool isOwnedByRelicOwner,
        CardModel card,
        ISet<CardKeyword> keywords) =>
        grantsTurnRetain && isOwnedByRelicOwner && card is SpellTurn && keywords.Add(CardKeyword.Retain);

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _chargedDeathsThisCombat.Clear();
        _sealKillsThisCombat.Clear();
        _generatedTurnThisPlayerTurn = false;
        return Task.CompletedTask;
    }

    private int TriggerThreshold() =>
        TriggerThreshold(Owner, BaseTriggerAmount, TriggerIncreaseAmount);

    private static int TriggerThreshold(Player owner, int baseTrigger, int triggerIncrease) =>
        TriggerThresholdFor(
            SakuraSourceCardRules.ConvertedSakuraCount(owner),
            baseTrigger,
            triggerIncrease);

    internal static int TriggerThresholdFor(
        int convertedSakuraCount,
        int baseTrigger = DefaultBaseTrigger,
        int triggerIncrease = DefaultTriggerIncrease) =>
        baseTrigger + triggerIncrease * Math.Max(0, convertedSakuraCount);

    private int DisplayTriggerThreshold()
    {
        if (!IsMutable || Owner is null)
            return BaseTriggerAmount;

        return TriggerThreshold(Owner, BaseTriggerAmount, TriggerIncreaseAmount);
    }

    private int DisplayRemainingCharge()
    {
        if (!IsMutable || Owner is null)
            return BaseTriggerAmount;

        return Math.Max(0, TriggerThreshold(Owner, BaseTriggerAmount, TriggerIncreaseAmount) - Charge[this]);
    }

    public void AddReturnRecharge() =>
        AddCharge(ReturnRechargeAmount);

    public static int ReturnRechargeAmountFor(Player owner) =>
        owner.GetRelic<ClassicSealedWandRelic>() is { } wand
            ? wand.ReturnRechargeAmount
            : ReturnRechargeAmountForThreshold(
                TriggerThreshold(owner, DefaultBaseTrigger, DefaultTriggerIncrease),
                DefaultBaseTrigger,
                DefaultTriggerIncrease);

    internal static int ReturnRechargeAmountForThreshold(int currentThreshold, int baseTrigger, int triggerIncrease) =>
        Math.Max(baseTrigger, currentThreshold - triggerIncrease) * 3 / 4;

    private async Task DowngradeDuplicateSakuraCards()
    {
        if (Owner is null)
            return;

        HashSet<SourceCardIdentity> seen = [];
        List<CardTransformation> transformations = [];

        foreach (var card in Owner.Deck.Cards.OfType<SakuraFormCard>())
        {
            if (card.Identity is not { } identity || seen.Add(identity))
                continue;

            var clowType = SakuraSourceCardRules.ClowTypeFor(identity);
            if (clowType is null)
                continue;

            var canonicalClow = ModelDb.GetById<CardModel>(ModelDb.GetId(clowType));
            transformations.Add(new CardTransformation(card, Owner.RunState.CreateCard(canonicalClow, Owner)));
        }

        if (transformations.Count > 0)
            await CardCmd.Transform(transformations, null, CardPreviewStyle.None);
    }

    public void CopyChargeFrom(ClassicSealedWandRelic source) =>
        SetCharge(source.ChargeAmount);

    private void AddCharge(int amount) =>
        SetCharge(Charge[this] + amount);

    private void SetCharge(int amount)
    {
        Charge[this] = Math.Max(0, amount);
        InvokeDisplayAmountChanged();
    }

    private sealed class SealedWandTriggerThresholdVar(int fallbackValue) : DynamicVar(TriggerThresholdVar, fallbackValue)
    {
        public override string ToString() =>
            CurrentValue().ToString();

        protected override decimal GetBaseValueForIConvertible() =>
            CurrentValue();

        private int CurrentValue() =>
            _owner is ClassicSealedWandRelic relic ? relic.DisplayTriggerThreshold() : fallbackValue;
    }

    private sealed class SealedWandRemainingChargeVar(int fallbackValue) : DynamicVar(RemainingChargeVar, fallbackValue)
    {
        public override string ToString() =>
            CurrentValue().ToString();

        protected override decimal GetBaseValueForIConvertible() =>
            CurrentValue();

        private int CurrentValue() =>
            _owner is ClassicSealedWandRelic relic ? relic.DisplayRemainingCharge() : fallbackValue;
    }
}
