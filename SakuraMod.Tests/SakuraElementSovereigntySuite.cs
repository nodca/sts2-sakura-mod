using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct;
using SakuraMod.SakuraModCode.FourthAct.Dark.Powers;
using SakuraMod.SakuraModCode.FourthAct.Earth.Powers;
using SakuraMod.SakuraModCode.FourthAct.Fire.Powers;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;
using SakuraMod.SakuraModCode.Powers;

public sealed class SakuraElementSovereigntySuite
{
    public static TheoryData<Func<SakuraElementSovereigntyPower>, SakuraElementSet, string[]> BossSovereignties => new()
    {
        { () => new WindSovereigntyPower(), SakuraElementSet.Wind, ["SAKURAMOD-WINDY_STATE"] },
        { () => new WaterSovereigntyPower(), SakuraElementSet.Water, ["SAKURAMOD-WATERY_STATE"] },
        { () => new FireSovereigntyPower(), SakuraElementSet.Fire, ["SAKURAMOD-FIREY_STATE"] },
        { () => new EarthSovereigntyPower(), SakuraElementSet.Earth, ["SAKURAMOD-EARTHY_STATE"] },
        { () => new LightSovereigntyPower(), SakuraElementSet.Fire | SakuraElementSet.Earth, ["SAKURAMOD-FIREY_STATE", "SAKURAMOD-EARTHY_STATE"] },
        { () => new DarkSovereigntyPower(), SakuraElementSet.Wind | SakuraElementSet.Water, ["SAKURAMOD-WINDY_STATE", "SAKURAMOD-WATERY_STATE"] },
    };

    private static readonly (Func<PowerModel> Create, SakuraElement Element, bool IsTrigger)[] AllElementPowers =
    [
        (() => new ClassicWindyPower(), SakuraElement.Wind, true),
        (() => new ClassicWateryPower(), SakuraElement.Water, true),
        (() => new ClassicFireyPower(), SakuraElement.Fire, true),
        (() => new ClassicEarthyPower(), SakuraElement.Earth, true),
        (() => new ClassicWindyPermanentPower(), SakuraElement.Wind, false),
        (() => new ClassicWateryPermanentPower(), SakuraElement.Water, false),
        (() => new ClassicFireyPermanentPower(), SakuraElement.Fire, false),
        (() => new ClassicEarthyPermanentPower(), SakuraElement.Earth, false),
    ];

    public static TheoryData<Func<PowerModel>, SakuraElement, bool> ElementPowers
    {
        get
        {
            var data = new TheoryData<Func<PowerModel>, SakuraElement, bool>();
            foreach (var entry in AllElementPowers)
                data.Add(entry.Create, entry.Element, entry.IsTrigger);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(BossSovereignties))]
    public void SovereigntyDeclaresMetadataTipKeysAndLocks(
        Func<SakuraElementSovereigntyPower> createSovereignty,
        SakuraElementSet expectedLocks,
        string[] expectedTipKeys)
    {
        var sovereignty = createSovereignty();
        Assert.Equal(PowerType.Buff, sovereignty.Type);
        Assert.Equal(PowerStackType.Single, sovereignty.StackType);
        Assert.Equal(-1, sovereignty.DisplayAmount);
        Assert.Equal(expectedLocks, sovereignty.LockedElements);
        Assert.Equal(expectedTipKeys, sovereignty.ElementStateTipKeys.ToArray());
        Assert.Equal(expectedLocks, SakuraElementState.ReadLocks([sovereignty]));
    }

    [Theory]
    [MemberData(nameof(BossSovereignties))]
    public void SovereigntyBlocksOnlyGovernedElementsAndPulsesBlockedElement(
        Func<SakuraElementSovereigntyPower> createSovereignty,
        SakuraElementSet expectedLocks,
        string[] _)
    {
        var sovereignty = createSovereignty();
        var flashed = 0;
        sovereignty.Flashed += _ => flashed++;

        var playerTarget = CreatePlayerCreature();
        var enemyTarget = new Creature((Player)null!, 30, 30);

        foreach (var (createPower, element, _) in AllElementPowers)
        {
            var candidate = createPower();
            var expectedElement = element.ToSet();
            var shouldBlock = expectedLocks.HasElement(element);
            var previousFlashes = flashed;

            var intercepted = sovereignty.TryModifyPowerAmountReceived(
                candidate, playerTarget, 2m, enemyTarget, out var modified);

            Assert.Equal(shouldBlock, intercepted);
            Assert.Equal(shouldBlock ? 0m : 2m, modified);
            Assert.Equal(shouldBlock ? previousFlashes + 1 : previousFlashes, flashed);
            Assert.Equal(
                shouldBlock ? expectedElement : SakuraElementSet.None,
                sovereignty.PreventedElements(candidate, playerTarget, 2m));

            // Non-player targets and non-positive amounts never trigger sovereignty.
            Assert.False(sovereignty.TryModifyPowerAmountReceived(
                candidate, enemyTarget, 2m, enemyTarget, out var enemyModified));
            Assert.Equal(2m, enemyModified);
            Assert.False(sovereignty.TryModifyPowerAmountReceived(
                candidate, playerTarget, 0m, enemyTarget, out var zeroModified));
            Assert.Equal(0m, zeroModified);
        }

        Assert.False(sovereignty.TryModifyPowerAmountReceived(
            new ClassicMagicChargePower(), playerTarget, 5m, enemyTarget, out var chargeModified));
        Assert.Equal(5m, chargeModified);
    }

    [Fact]
    public void DualElementSovereigntiesPulseOnlyTheBlockedElement()
    {
        var playerTarget = CreatePlayerCreature();

        var light = new LightSovereigntyPower();
        Assert.Equal(SakuraElementSet.Fire, light.PreventedElements(new ClassicFireyPower(), playerTarget, 1m));
        Assert.Equal(SakuraElementSet.Earth, light.PreventedElements(new ClassicEarthyPermanentPower(), playerTarget, 1m));

        var dark = new DarkSovereigntyPower();
        Assert.Equal(SakuraElementSet.Wind, dark.PreventedElements(new ClassicWindyPermanentPower(), playerTarget, 1m));
        Assert.Equal(SakuraElementSet.Water, dark.PreventedElements(new ClassicWateryPower(), playerTarget, 1m));
    }

    [Theory]
    [MemberData(nameof(ElementPowers))]
    public void ElementStateRecognizesTriggerAndPermanentPowers(
        Func<PowerModel> createPower,
        SakuraElement expectedElement,
        bool expectedTrigger)
    {
        var power = createPower();
        Assert.Equal(expectedElement.ToSet(), SakuraElementState.LocksForPower(power));
        Assert.Equal(expectedTrigger, SakuraElementState.IsTriggerPower(power));
    }

    [Fact]
    public void ElementStateUnrelatedPowersAndCombinedLocksResolveCleanly()
    {
        Assert.Equal(SakuraElementSet.None, SakuraElementState.LocksForPower(new ClassicMagicChargePower()));
        Assert.False(SakuraElementState.IsTriggerPower(new ClassicMagicChargePower()));
        Assert.IsNotAssignableFrom<SakuraElementSovereigntyPower>(new LightBattlePower());

        Assert.Equal(
            SakuraElementSet.Wind | SakuraElementSet.Water | SakuraElementSet.Fire | SakuraElementSet.Earth,
            SakuraElementState.ReadLocks([new LightSovereigntyPower(), new DarkSovereigntyPower()]));
    }

    [Fact]
    public void SovereigntyPowerTypesLockingFiltersPerFacetAndDeduplicates()
    {
        PowerModel[] active =
        [
            new DarkSovereigntyPower(),
            new DarkSovereigntyPower(),
            new LightSovereigntyPower(),
            new FireSovereigntyPower(),
            new LightBattlePower(),
        ];

        Assert.Equal([typeof(DarkSovereigntyPower)], SakuraElementState.SovereigntyPowerTypesLocking(active, SakuraElement.Wind).ToArray());
        Assert.Equal([typeof(DarkSovereigntyPower)], SakuraElementState.SovereigntyPowerTypesLocking(active, SakuraElement.Water).ToArray());
        Assert.Equal([typeof(LightSovereigntyPower), typeof(FireSovereigntyPower)], SakuraElementState.SovereigntyPowerTypesLocking(active, SakuraElement.Fire).ToArray());
        Assert.Equal([typeof(LightSovereigntyPower)], SakuraElementState.SovereigntyPowerTypesLocking(active, SakuraElement.Earth).ToArray());
    }

    private static Creature CreatePlayerCreature() =>
        new((Player)RuntimeHelpers.GetUninitializedObject(typeof(Player)), 30, 30);
}
