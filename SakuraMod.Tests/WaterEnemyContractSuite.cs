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
    public void FreezeUsesVanillaHurtCryAndSfxBus()
    {
        Assert.Equal("event:/sfx/enemy/enemy_attacks/skulking_colony/skulking_colony_hurt", new FreezeMonster().HurtSfx);
        // Mod one-shots must follow the game's SFX slider: a RitsuLib FMOD core sound skips every game bus.
        var source = File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraModCode/FourthAct/Visuals/FourthActEnemyAudio.cs"));
        Assert.DoesNotContain("ResourceSoundFileSource", source);
        Assert.Equal("SFX", FourthActEnemyAudio.SfxBus);
    }

    [Fact]
    public void FreezeRigContainsCombatClipsAndSeparateContactSounds()
    {
        const string root = "SakuraMod/scenes/vfx/fourth_act/water/freeze/";
        var moves = new[] { ("Idle", 0), ("HeavyStrike", 5), ("ColdBlow", 2),
            ("IceFormation", 2), ("Hit", 0), ("Death", 1) };
        long bytes = 0;
        foreach (var rig in new[] { "Freeze", "Shatter" })
        {
            using var glb = new BinaryReader(File.OpenRead(RegressionTestHarness.FindRepoFile($"{root}{rig}.glb")));
            bytes += glb.BaseStream.Length;
            Assert.Equal("glTF", new string(glb.ReadChars(4)));
            Assert.Equal(2, glb.ReadInt32());
            Assert.Equal(glb.BaseStream.Length, (long)glb.ReadInt32());
            var length = glb.ReadInt32();
            Assert.Equal("JSON", new string(glb.ReadChars(4)));
            using var model = JsonDocument.Parse(glb.ReadBytes(length));
            Assert.True(model.RootElement.GetProperty("skins").GetArrayLength() > 0);
            var clips = model.RootElement.GetProperty("animations").EnumerateArray()
                .Select(animation => animation.GetProperty("name").GetString()).ToArray();
            string[] expected = rig == "Freeze" ? moves.Select(m => m.Item1).ToArray() : ["Shatter"];
            foreach (var clip in expected)
                Assert.Contains(clip, clips);
        }
        foreach (var (name, sounds) in moves)
        {
            for (var i = 0; i < sounds; i++)
            {
                var cue = i == 0 ? name : $"{name}{i}";
                bytes += new FileInfo(RegressionTestHarness.FindRepoFile(
                    $"SakuraMod/sfx/fourth_act/freeze/{cue}.ogg")).Length;
            }
        }
        Assert.True(bytes < 2_000_000);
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
