using SakuraMod.SakuraModCode.FourthAct.Water;
using SakuraMod.SakuraModCode.FourthAct.Water.Models;
using SakuraMod.SakuraModCode.FourthAct.Water.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Water.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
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
        Assert.True(RegressionTestHarness.DeclaresMethod<FreezeMonster>("AfterDamageReceived"));
        Assert.False(new WaterFrozenPower().ShouldScaleInMultiplayer);
        Assert.False(new DrenchedPower().ShouldScaleInMultiplayer);
        Assert.False(new WaterReservoirPower().ShouldScaleInMultiplayer);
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
            var path = RegressionTestHarness.FindRepoFile($"{root}{rig}.glb");
            bytes += new FileInfo(path).Length;
            using var model = GlbContractHelper.ReadGlbHeader(path);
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
    public void FreezePlantsOneLancePerHitAndRaisesHerRampartFromTheRig()
    {
        var actor = new FreezeMonster();
        var heavy = actor.Presentation("HEAVY_STRIKE");
        Assert.Equal(FourthActFxId.IceLance, heavy.ImpactFx);
        Assert.Equal(FourthActFxId.FrostBloom, actor.Presentation("COLD_BLOW").ImpactFx);
        // Both are drawn from the floor up.
        Assert.Equal(FourthActFxAnchor.Feet, heavy.ImpactAnchor);
        Assert.Equal(FourthActFxAnchor.Feet, actor.Presentation("COLD_BLOW").ImpactAnchor);
        // The rig owns its cues, so an impact scene here would never play.
        Assert.Null(actor.Presentation("ICE_FORMATION").ImpactFx);

        var script = File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/vfx/fourth_act/water/freeze/lance_hit.gd"));
        var plants = script[script.IndexOf("const PLANTS", StringComparison.Ordinal)..];
        plants = plants[..plants.IndexOf("\n]", StringComparison.Ordinal)];
        Assert.Equal(FreezeMonster.HeavyHits, plants.Split("Vector4(").Length - 1);
    }

    [Fact]
    public void WateryCallsHerDragonsFromTheRigAndBurstsThemOnThePlayers()
    {
        var actor = new WateryMonster();
        foreach (var (move, clip) in new[] { ("WATER_DRAGON", "WaterDragon"), ("DRAGON_ECHO", "DragonEcho") })
        {
            var presentation = actor.Presentation(move);
            Assert.Equal(clip, presentation.RigClip);
            Assert.Equal(FourthActFxId.DragonSplash, presentation.ImpactFx);
            Assert.Equal(FourthActFxAnchor.Center, presentation.ImpactAnchor);
            // The rig flies the dragon itself; a scene here would show a second one.
            Assert.Null(presentation.CastFx);
            Assert.Null(presentation.TravelFx);
        }
    }

    [Fact]
    public void WateryRaisesHerWhirlpoolFromTheRig()
    {
        var presentation = new WateryMonster().Presentation("TIDAL_DRAW");
        Assert.Equal("TidalDraw", presentation.RigClip);
        Assert.Equal(FourthActFxId.TidalDrain, presentation.ImpactFx);
        Assert.Null(presentation.CastFx);
        Assert.Null(presentation.TravelFx);
    }

    [Fact]
    public void WateryFloodsTheRoomFromTheRigAndKeepsItsLevelOnTheFloor()
    {
        var actor = new WateryMonster();
        var presentation = actor.Presentation("FLOOD");
        Assert.Equal("Flood", presentation.RigClip);
        Assert.Equal(FourthActFxId.FloodSurge, presentation.ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, presentation.ImpactAnchor);
        Assert.Null(presentation.CastFx);
        Assert.Null(presentation.TravelFx);
        // The surface rises from the real floor line; hung from the screen's edge it hides behind the hand.
        var surface = File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/vfx/fourth_act/water/water_surface.tscn"));
        Assert.Contains("metadata/ambient_anchor = \"feet\"", surface);
        Assert.Contains("metadata/ambient_fills = true", surface);
    }

    [Fact]
    public void RainLeavesHerWindupsToTheRigAndSoaksThePlayers()
    {
        var actor = new RainMonster();
        foreach (var (move, impact) in new[] { ("DOWNPOUR", FourthActFxId.DownpourSplash),
            ("CLOUD_COVER", FourthActFxId.Drench), ("FLOOD", FourthActFxId.FloodCrash) })
        {
            var presentation = actor.Presentation(move);
            Assert.Equal(impact, presentation.ImpactFx);
            Assert.Equal(FourthActFxAnchor.Feet, presentation.ImpactAnchor);
            // The rig paints these itself; a scene here would show the wave or the cloud twice.
            Assert.Null(presentation.CastFx);
            Assert.Null(presentation.TravelFx);
        }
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
