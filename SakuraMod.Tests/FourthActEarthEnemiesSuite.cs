using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Earth;
using SakuraMod.SakuraModCode.FourthAct.Earth.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Earth.Intents;
using SakuraMod.SakuraModCode.FourthAct.Earth.Models;
using SakuraMod.SakuraModCode.FourthAct.Earth.Powers;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.Powers;

public sealed class FourthActEarthEnemiesSuite
{
    [Theory]
    [InlineData(0, false, 14)]
    [InlineData(1, false, 16)]
    [InlineData(5, false, 24)]
    [InlineData(0, true, 16)]
    [InlineData(1, true, 18)]
    [InlineData(5, true, 26)]
    public void WoodStrikeDamageScalesWithRootedCount(int rooted, bool deadly, int expected) =>
        Assert.Equal(expected, EarthEnemyRules.WoodStrikeDamage(rooted, deadly));

    [Theory]
    [InlineData(0, false, 10)]
    [InlineData(3, false, 13)]
    [InlineData(0, true, 12)]
    [InlineData(3, true, 15)]
    public void WoodSproutBlockScalesWithRootedCount(int rooted, bool tough, int expected) =>
        Assert.Equal(expected, EarthEnemyRules.WoodSproutBlock(rooted, tough));

    [Theory]
    [InlineData(0, false, 18)]
    [InlineData(4, false, 22)]
    [InlineData(0, true, 20)]
    [InlineData(4, true, 24)]
    public void EarthyTremorDamageScalesWithSediment(int sediment, bool deadly, int expected) =>
        Assert.Equal(expected, EarthEnemyRules.EarthyTremorDamage(sediment, deadly));

    [Fact]
    public void EarthyUsesSeparateRockfallAndGuardClipsAndStrikesFromTheRig()
    {
        var earthy = new EarthyMonster();
        Assert.Contains(earthy.RigScene, earthy.AssetPaths);
        var tremor = earthy.Presentation("TREMOR");
        Assert.Equal("Tremor", tremor.RigClip);
        Assert.Equal(FourthActFxId.Fissure, tremor.ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, tremor.ImpactAnchor);
        var fall = earthy.Presentation("ROCKFALL");
        Assert.Equal("Rockfall", fall.RigClip);
        Assert.Equal(FourthActFxId.RockShatter, fall.ImpactFx);
        Assert.Equal("RockfallCharge", earthy.Presentation("ROCKFALL_CHARGE").RigClip);
        var slide = earthy.Presentation("LANDSLIDE");
        Assert.Equal("Landslide", slide.RigClip);
        Assert.Equal(FourthActFxId.LandslideCrush, slide.ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, slide.ImpactAnchor);
        // The rig carries every strike to its target; a cast or travel scene would show it twice.
        Assert.All(earthy.Moves, move =>
        {
            Assert.Null(earthy.Presentation(move.Id).CastFx);
            Assert.Null(earthy.Presentation(move.Id).TravelFx);
        });
        // Every Tremor the monster can ask for has its crystals.
        var fissure = File.ReadAllText(RegressionTestHarness.FindRepoFile("SakuraMod/scenes/vfx/fourth_act/earth/earthy/fissure.gd"));
        foreach (var table in new[] { "COUNT", "HEIGHT", "REACH", "WIDTH" })
        {
            var row = fissure.Split('\n').Single(line => line.StartsWith($"const {table} := [", StringComparison.Ordinal));
            Assert.Equal(EarthyMonster.FissureTier(int.MaxValue) + 1, row.Split(',').Length);
        }

        var folder = Path.GetDirectoryName(RegressionTestHarness.FindRepoFile(earthy.RigScene["res://".Length..]))!;
        using var curves = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder, "curves.json")));
        var clips = curves.RootElement.GetProperty("clips");
        var link = clips.GetProperty("Rockfall").GetProperty("markers").GetProperty("Link · RockfallCharge").GetInt32();
        var release = clips.GetProperty("Rockfall").GetProperty("keys")[link];
        var guard = clips.GetProperty("RockfallCharge").GetProperty("keys")[0];
        var channels = curves.RootElement.GetProperty("channels");
        for (var i = 0; i < channels.GetArrayLength(); i++)
        {
            // Flow is the phase of the highlight in turns: 1 and 0 coincide.
            var delta = release[i].GetSingle() - guard[i].GetSingle();
            Assert.Equal(0f, channels[i].GetString() == "flow" ? delta % 1f : delta);
        }
        var frames = clips.GetProperty("Death").GetProperty("keys").GetArrayLength() - 1;
        Assert.Equal(earthy.DeathAnimLengthOverride, frames / curves.RootElement.GetProperty("fps").GetSingle());
    }

    [Fact]
    public void BuriedCardShufflePatchTargetsCardPileCmdShuffle()
    {
        Assert.False(EarthCombatRules.IsBuried(new ClowWood()));
        var patchAttr = typeof(EarthBuriedCardShufflePatch).GetCustomAttributes(typeof(HarmonyPatch), false)
            .Cast<HarmonyPatch>()
            .FirstOrDefault();

        Assert.NotNull(patchAttr);
        Assert.NotNull(typeof(EarthBuriedCardShufflePatch).GetMethod("Prefix"));
        Assert.NotNull(typeof(EarthBuriedCardShufflePatch).GetMethod("Postfix"));
    }

    [Fact]
    public void ShadowEchoSelectsTheFourSkinnedMovesAndKeepsTheFullDeathWindow()
    {
        var shadow = new ShadowMonster();
        Assert.Null(shadow.Presentation("SHADOW_ECHO").RigClip);
        Assert.Equal("ShadowClaws", shadow.Presentation("SHADOW_CLAWS").RigClip);
        Assert.Equal("ShadowBite", shadow.Presentation("SHADOW_BITE").RigClip);
        Assert.Equal("ShadowVeil", shadow.Presentation("SHADOW_VEIL").RigClip);
        Assert.Equal("ShadowSurge", shadow.Presentation("SHADOW_SURGE").RigClip);
        // Both strikes are drawn from the floor up, and the rig owns everything before them.
        foreach (var (move, impact) in new[] { ("SHADOW_CLAWS", FourthActFxId.ShadowClaw), ("SHADOW_BITE", FourthActFxId.ShadowMaw) })
        {
            Assert.Equal(impact, shadow.Presentation(move).ImpactFx);
            Assert.Equal(FourthActFxAnchor.Feet, shadow.Presentation(move).ImpactAnchor);
            Assert.Null(shadow.Presentation(move).CastFx);
        }
        // The rig paints these on its own cloak: a scene here would show them twice.
        Assert.Null(shadow.Presentation("SHADOW_VEIL").ImpactFx);
        Assert.Null(shadow.Presentation("SHADOW_SURGE").ImpactFx);
        // Claws come from one side, the other, then both: one entry per hit.
        var claws = File.ReadAllText(RegressionTestHarness.FindRepoFile("SakuraMod/scenes/vfx/fourth_act/earth/shadow/claw_hit.gd"));
        Assert.Contains($"const LAST := {EarthEnemyRules.ShadowClawsHits - 1}", claws);

        var folder = Path.GetDirectoryName(RegressionTestHarness.FindRepoFile(shadow.RigScene["res://".Length..]))!;
        using var model = GlbContractHelper.ReadGlbHeader(Path.Combine(folder, "Shadow.glb"));
        var root = model.RootElement;
        Assert.NotEmpty(root.GetProperty("skins").EnumerateArray());
        var shapes = root.GetProperty("meshes")[0].GetProperty("extras").GetProperty("targetNames");
        Assert.Equal("Fallen", shapes[shapes.GetArrayLength() - 1].GetString());
        Assert.Equal(86 / 24f, shadow.DeathAnimLengthOverride, 4);
        Assert.Equal(shadow.DeathAnimLengthOverride,
            GlbContractHelper.SkinnedClipDurations(Path.Combine(folder, "Shadow.glb"))["Death"], 4);
    }

    [Theory]
    [InlineData(false, 21, 16, 16)]
    [InlineData(true, 24, 19, 20)]
    public void ShadowSkillsAttackAndHealWithoutBlock(bool deadly, int claws, int damage, int totalHeal)
    {
        var attacker = new Creature((Player)null!, 30, 30);
        var skillPlayer = new Creature((Player)null!, 30, 30);
        var otherSkillPlayer = new Creature((Player)null!, 30, 30);
        var intents = ShadowMonster.BuildEchoIntents(
            [(attacker, CardType.Attack), (skillPlayer, CardType.Skill), (otherSkillPlayer, CardType.Skill)], deadly, deadly);

        var attacks = intents.OfType<ShadowAttackIntent>().ToArray();
        Assert.Equal(3, attacks.Length);
        Assert.Same(attacker, attacks[0].Target);
        Assert.Equal(3, attacks[0].Repeats);
        Assert.Equal(claws, attacks[0].GetTotalDamage([], attacker));
        Assert.Same(skillPlayer, attacks[1].Target);
        Assert.Same(otherSkillPlayer, attacks[2].Target);
        Assert.All(attacks.Skip(1), attack =>
        {
            Assert.Equal(1, attack.Repeats);
            Assert.Equal(damage, attack.GetTotalDamage([], attacker));
        });
        Assert.Empty(intents.OfType<DefendIntent>());
        Assert.Equal(totalHeal, Assert.Single(intents.OfType<ShadowHealIntent>()).Amount);
        Assert.Empty(intents.OfType<BuffIntent>());
    }

    [Fact]
    public void ShadowKeepsSeparateAttackTargetsAndSharedPowerResponse()
    {
        var attacker = new Creature((Player)null!, 30, 30);
        var passingPlayer = new Creature((Player)null!, 30, 30);
        var powerPlayer = new Creature((Player)null!, 30, 30);
        var intents = ShadowMonster.BuildEchoIntents(
            [(attacker, CardType.Attack), (passingPlayer, null), (powerPlayer, CardType.Power)], true, true);

        var attacks = intents.OfType<ShadowAttackIntent>().ToArray();
        Assert.Equal(3, attacks.Length);
        Assert.Same(attacker, attacks[0].Target);
        Assert.Equal(24, attacks[0].GetTotalDamage([], attacker));
        Assert.Same(passingPlayer, attacks[1].Target);
        Assert.Equal(1, attacks[1].Repeats);
        Assert.Equal(32, attacks[1].GetTotalDamage([], passingPlayer));
        Assert.Same(powerPlayer, attacks[2].Target);
        Assert.Equal(14, attacks[2].GetTotalDamage([], attacker));
        Assert.Equal(14, Assert.Single(intents.OfType<ShadowDefendIntent>()).GetBlock(attacker));
        Assert.Equal(4, Assert.Single(intents.OfType<ShadowStrengthIntent>()).Amount);
        Assert.Empty(intents.OfType<HealIntent>());
    }

    [Theory]
    [InlineData(false, false, 30, 9)]
    [InlineData(true, true, 42, 12)]
    public void ShadowEveryPowerPlayerAddsBlockAndStrength(bool deadly, bool tough, int block, int strength)
    {
        var players = Enumerable.Range(0, 3).Select(_ => new Creature((Player)null!, 30, 30)).ToArray();
        var intents = ShadowMonster.BuildEchoIntents(
            players.Select(player => (player, (CardType?)CardType.Power)), deadly, tough);

        var attacks = intents.OfType<ShadowAttackIntent>().ToArray();
        Assert.Equal(players, attacks.Select(attack => attack.Target).ToArray());
        Assert.All(attacks, attack =>
        {
            Assert.Equal(1, attack.Repeats);
            Assert.Equal(deadly ? 14 : 12, attack.GetTotalDamage([], players[0]));
        });
        Assert.Equal(block, Assert.Single(intents.OfType<ShadowDefendIntent>()).GetBlock(players[0]));
        Assert.Equal(strength, Assert.Single(intents.OfType<ShadowStrengthIntent>()).Amount);
        Assert.Empty(intents.OfType<HealIntent>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(CardType.Status)]
    [InlineData(CardType.Curse)]
    public void ShadowPassStatusAndCurseShowSingleHeavyAttack(CardType? lastCard)
    {
        var player = new Creature((Player)null!, 30, 30);
        var intent = Assert.IsType<ShadowAttackIntent>(Assert.Single(
            ShadowMonster.BuildEchoIntents([(player, lastCard)], false, false)));

        Assert.Equal(1, intent.Repeats);
        Assert.Equal(28, intent.GetTotalDamage([], player));
    }

    [Fact]
    public void WoodGrowsHerMovesFromTheRigAndOnlyTheSnareIsAScene()
    {
        var wood = new WoodMonster();
        var strike = wood.Presentation("TWINING_STRIKE");
        Assert.Equal("TwiningStrike", strike.RigClip);
        Assert.Equal(FourthActFxId.RootSnare, strike.ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, strike.ImpactAnchor);
        // A cast scene would wait on its own clock instead of her fist.
        Assert.Null(strike.CastFx);
        var sprout = wood.Presentation("VITAL_SPROUT");
        Assert.Equal("VitalSprout", sprout.RigClip);
        Assert.Null(sprout.CastFx);
        Assert.Null(sprout.ImpactFx);

        // Every grip the monster can ask for has its roots.
        var snare = File.ReadAllText(RegressionTestHarness.FindRepoFile("SakuraMod/scenes/vfx/fourth_act/earth/wood/root_snare.gd"));
        foreach (var table in new[] { "COUNT", "HEIGHT", "THICK" })
        {
            var row = snare.Split('\n').Single(line => line.StartsWith($"const {table} := [", StringComparison.Ordinal));
            Assert.Equal(WoodMonster.SnareTier(int.MaxValue) + 1, row.Split(',').Length);
        }
    }

    [Fact]
    public void EarthPowersUseStandardContracts()
    {
        Assert.True(RegressionTestHarness.DeclaresMethod<ShadowEchoPower>("AfterCardPlayed"));
        Assert.True(RegressionTestHarness.DeclaresMethod<ShadowEchoPower>("AfterSideTurnEnd"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WoodRootedPower>("AfterCardExhausted"));
        Assert.True(RegressionTestHarness.DeclaresMethod<EarthySedimentPower>("AfterCardPlayed"));
        Assert.True(RegressionTestHarness.DeclaresMethod<EarthySedimentPower>("AfterCardDiscarded"));
        Assert.True(RegressionTestHarness.DeclaresMethod<EarthySedimentPower>("AfterCardChangedPiles"));
        Assert.True(RegressionTestHarness.DeclaresMethod<EarthySedimentPower>("AfterDeath"));
    }
}
