using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Models.Acts;
using System.Text.Json;

public sealed class WaterEnemyContractSuite
{
    [Fact]
    public void ReservoirOnlyConsumesUnblockedWater()
    {
        Assert.Equal(6, WaterEnemyRules.RemainingReservoir(10, 4));
        Assert.Equal(10, WaterEnemyRules.RemainingReservoir(10, 0));
        Assert.Equal(0, WaterEnemyRules.RemainingReservoir(10, 20));
    }

    [Fact]
    public void TidalDamageIsIdempotentAndBounded()
    {
        var first = WaterEnemyRules.RollTidalDamage(123, 7, 2, 14, 18);
        Assert.Equal(first, WaterEnemyRules.RollTidalDamage(123, 7, 2, 14, 18));
        Assert.InRange(first, 14, 18);
        Assert.All(Enumerable.Range(0, 32), round =>
            Assert.InRange(WaterEnemyRules.RollTidalDamage(123, 7, round, 16, 20), 16, 20));
    }

    [Fact]
    public void WaterPowersUseNativePlayerScopedHooks()
    {
        Assert.True(RegressionTestHarness.DeclaresMethod<WaterFrozenPower>("ShouldPlay"));
        Assert.True(RegressionTestHarness.DeclaresMethod<DrenchedPower>("TryModifyEnergyCostInCombat"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WaterSovereigntyPower>("TryModifyPowerAmountReceived"));
        Assert.True(RegressionTestHarness.DeclaresMethod<FreezeMonster>("AfterDamageReceived"));
        Assert.False(new WaterFrozenPower().ShouldScaleInMultiplayer);
        Assert.False(new DrenchedPower().ShouldScaleInMultiplayer);
        Assert.False(new WaterReservoirPower().ShouldScaleInMultiplayer);
        Assert.Equal(SakuraElementSet.Water, SakuraElementState.LocksFromSovereignty(false, false, true));
    }

    [Fact]
    public void WaterLocalizationContractsAreComplete()
    {
        foreach (var locale in new[] { "eng", "zhs", "jpn" })
        {
            using var monsters = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                $"SakuraMod/localization/{locale}/monsters.json")));
            using var powers = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                $"SakuraMod/localization/{locale}/powers.json")));
            using var intents = JsonDocument.Parse(File.ReadAllText(RegressionTestHarness.FindRepoFile(
                $"SakuraMod/localization/{locale}/intents.json")));
            Assert.True(monsters.RootElement.TryGetProperty("SAKURA_MOD_MONSTER_WATERY_MONSTER.moves.FLOOD.title", out _));
            Assert.True(powers.RootElement.TryGetProperty("SAKURA_MOD_POWER_WATER_RESERVOIR_POWER.title", out _));
            Assert.True(intents.RootElement.TryGetProperty("SAKURA_MOD_FORMAT_DAMAGE_RANGE", out _));
            Assert.True(intents.RootElement.TryGetProperty("SAKURA_MOD_STEAL_BLOCK.description", out _));
        }
    }
}
