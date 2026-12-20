using System.Text.Json;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Models.Acts;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;
using SakuraMod.SakuraModCode.FourthAct.Wind;
using SakuraMod.SakuraModCode.FourthAct.Wind.CardState;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;
using SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

public sealed class WindEnemyContractSuite
{
    [Fact]
    public void WindyUsesTheSameRigForBothLightBranchesSummonAndHeavyGale()
    {
        var actor = new WindyMonster();
        Assert.Equal(FourthActRigActor.WindyScene, actor.RigScene);
        Assert.Equal(FourthActFxId.GustBolt, actor.Presentation("FIRST_GUST").TravelFx);
        Assert.Equal(FourthActFxId.TornadoTravel, actor.Presentation("HEAVY_GALE").TravelFx);
        Assert.Equal("WindBlades", actor.Presentation("FIRST_GUSTS").RigClip);
        Assert.Equal("WindBlades", actor.Presentation("SECOND_GUSTS").RigClip);
        Assert.Equal("Gust", actor.Presentation("FIRST_GUST").RigClip);
        Assert.Equal("Gust", actor.Presentation("SECOND_GUST").RigClip);
        Assert.Equal("Summon", actor.Presentation("SUMMON_ATTENDANT").RigClip);
        Assert.Equal("HeavyGale", actor.Presentation("HEAVY_GALE").RigClip);

        var folder = Path.GetDirectoryName(RegressionTestHarness.FindRepoFile(actor.RigScene["res://".Length..]))!;
        var clips = SkinnedClipDurations(Path.Combine(folder, "Windy.glb"));
        Assert.All(actor.Moves, move =>
        {
            Assert.False(move.Presentation.Pose);
            Assert.Contains(move.Presentation.RigClip, clips.Keys);
        });
        Assert.Contains("Idle", clips.Keys);
        Assert.Contains("Hit", clips.Keys);
        Assert.Equal(actor.DeathAnimLengthOverride, clips["Death"]);
    }

    [Fact]
    public void DashUsesThePounceRigInsteadOfSwappingToTheStaticAttack()
    {
        var actor = new DashMonster();
        var move = actor.Presentation("DASH");
        Assert.DoesNotContain(WindEnemyAssets.DashAttack, actor.AssetPaths);
        Assert.False(move.Pose);
        Assert.Equal("Pounce", move.RigClip);
        Assert.Equal(FourthActFxId.DashAfterimage, move.CastFx);
        Assert.Equal(FourthActFxId.DashSlash, move.ImpactFx);

        AssertAttendantRig(actor, "Dash.glb", move.RigClip);
    }

    [Fact]
    public void FloatReleasesTheGuardWithItsWingbeatAndKeepsTheFullDeathWindow()
    {
        var actor = new FloatMonster();
        var move = actor.Presentation("FLOAT");
        Assert.Equal("Updraft", move.RigClip);
        Assert.Equal(FourthActFxId.FloatUpdraft, move.TravelFx);
        Assert.Equal(FourthActFxId.FloatGuard, move.ImpactFx);

        AssertAttendantRig(actor, "Float.glb", move.RigClip);
    }

    [Fact]
    public void SleepCastsWithTheWandAndKeepsTheCardPowderForTurnStart()
    {
        var actor = new SleepMonster();
        var move = actor.Presentation("SLEEP");
        Assert.DoesNotContain(WindEnemyAssets.SleepCast, actor.AssetPaths);
        Assert.False(move.Pose);
        Assert.Equal("Lullaby", move.RigClip);
        Assert.Equal(FourthActFxId.SleepDust, move.CastFx);
        Assert.Null(move.TravelFx);
        Assert.Contains(FourthActFxId.SleepPowder, actor.PowerFx);

        AssertAttendantRig(actor, "Sleep.glb", move.RigClip);
    }

    [Fact]
    public void SleepKeepsThePortraitUvSeparateFromTheCelPalette()
    {
        using var model = ReadGlbHeader(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/vfx/fourth_act/wind/sleep/Sleep.glb"));
        var mesh = model.RootElement.GetProperty("meshes").EnumerateArray()
            .Single(m => m.GetProperty("name").GetString() == "Dreamer");
        foreach (var part in mesh.GetProperty("primitives").EnumerateArray())
        {
            var attributes = part.GetProperty("attributes");
            Assert.NotEqual(attributes.GetProperty("TEXCOORD_0").GetInt32(),
                attributes.GetProperty("TEXCOORD_1").GetInt32());
        }
    }

    private static void AssertAttendantRig(WindAttendantMonster actor, string model, string? moveClip)
    {
        Assert.NotNull(actor.RigScene);
        Assert.NotNull(moveClip);
        Assert.Contains(actor.RigScene, actor.AssetPaths);
        var folder = Path.GetDirectoryName(RegressionTestHarness.FindRepoFile(actor.RigScene["res://".Length..]))!;
        var clips = SkinnedClipDurations(Path.Combine(folder, model));
        Assert.Contains(moveClip, clips.Keys);
        Assert.Contains("Idle", clips.Keys);
        Assert.Contains("Hit", clips.Keys);
        Assert.Equal(actor.DeathAnimLengthOverride, clips["Death"]);
    }

    [Fact]
    public void IllusionImagesShareTheRigAndNeverChargeOnlyTheCaster()
    {
        foreach (IllusionImage image in new IllusionImage[] { new IllusionMonster(), new IllusionProjectionMonster() })
        {
            Assert.Contains(IllusionActor.Scene, image.AssetPaths);
            Assert.Contains(IllusionActor.Veil, image.AssetPaths);
            Assert.DoesNotContain(WindEnemyAssets.IllusionCast, image.AssetPaths);
            Assert.All(image.Moves, move =>
            {
                Assert.False(move.Presentation.Charge);
                Assert.False(move.Presentation.Pose);
            });
        }

        var clips = SkinnedClipDurations(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/vfx/fourth_act/wind/illusion/Illusion.glb"));
        foreach (var name in new[] { "Idle", "BeguilingStrike", "LuredFall", "Shuffle", "Reweave", "Hit", "ProjectionFade", "Death" })
            Assert.Contains(name, clips.Keys);
        Assert.Equal(new IllusionMonster().DeathAnimLengthOverride, clips["Death"]);
        Assert.Equal(IllusionActor.ProjectionFadeDuration, clips["ProjectionFade"]);
    }

    private static JsonDocument ReadGlbHeader(string path)
    {
        using var file = new BinaryReader(File.OpenRead(path));
        file.BaseStream.Position = 12;
        var length = file.ReadInt32();
        Assert.Equal("JSON", new string(file.ReadChars(4)));
        return JsonDocument.Parse(file.ReadBytes(length));
    }

    private static Dictionary<string, float> SkinnedClipDurations(string path)
    {
        using var data = ReadGlbHeader(path);
        var root = data.RootElement;
        Assert.NotEmpty(root.GetProperty("skins").EnumerateArray());
        var accessors = root.GetProperty("accessors");
        return root.GetProperty("animations").EnumerateArray().ToDictionary(
            clip => clip.GetProperty("name").GetString()!,
            clip => clip.GetProperty("samplers").EnumerateArray()
                .Max(s => accessors[s.GetProperty("input").GetInt32()].GetProperty("max")[0].GetSingle()));
    }

    [Fact]
    public void SleepingUsesOneAfflictionStateAndBlocksOnlyManualPlay()
    {
        var sleeping = new SakuraMod.SakuraModCode.FourthAct.Dark.Cards.MicroLight();
        var other = new SakuraMod.SakuraModCode.FourthAct.Dark.Cards.MicroLight();

        Assert.True(SleepingAffliction.ShouldBlockPlay(sleeping, sleeping, MegaCrit.Sts2.Core.Entities.Cards.AutoPlayType.None));
        Assert.False(SleepingAffliction.ShouldBlockPlay(other, sleeping, MegaCrit.Sts2.Core.Entities.Cards.AutoPlayType.None));
        Assert.False(SleepingAffliction.ShouldBlockPlay(sleeping, sleeping, MegaCrit.Sts2.Core.Entities.Cards.AutoPlayType.Default));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    public void BindConversionRoundsEachPlayerUp(int unresolved, int wall) =>
        Assert.Equal(wall, WindEnemyRules.WallFromUnresolvedBind(unresolved));

    [Fact]
    public void MultiplayerWallUsesStableParticipantCapWithoutRemovingExistingLayers()
    {
        Assert.Equal(2, WindEnemyRules.AggregateWall(0, [5], 1));
        Assert.Equal(2, WindEnemyRules.AggregateWall(1, [2], 1));
        Assert.Equal(4, WindEnemyRules.AggregateWall(1, [3, 2], 2));
        Assert.Equal(5, WindEnemyRules.AggregateWall(2, [1, 4, 0], 3));
        Assert.Equal(4, WindEnemyRules.AggregateWall(4, [5], 1));
        Assert.Equal(6, WindEnemyRules.AggregateWall(4, [5], 3));
        Assert.Equal(7, WindEnemyRules.FailedBindAttackBonus([2, 5, 0]));
    }

    [Fact]
    public void HighRiskWindMechanicsRemainOnTheirNativeHookBoundaries()
    {
        Assert.True(RegressionTestHarness.DeclaresMethod<IllusionIdentityPower>("AfterPlayerTurnStart"));
        Assert.True(RegressionTestHarness.DeclaresMethod<IllusionIdentityPower>("AfterDamageReceived"));
        Assert.True(RegressionTestHarness.DeclaresMethod<IllusionProjectionPower>("TryModifyPowerAmountReceived"));
        Assert.True(RegressionTestHarness.DeclaresMethod<IllusionProjectionPower>("ModifyDamageCap"));
        Assert.True(RegressionTestHarness.DeclaresMethod<IllusionProjectionPower>("AfterDamageReceived"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindWallPower>("ModifyDamageCap"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindWallPower>("AfterModifyingDamageAmount"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindyNextActionDamagePower>("ModifyDamageAdditive"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindyNextActionDamagePower>("AfterSideTurnEnd"));
        Assert.False(RegressionTestHarness.DeclaresMethod<WindyBattlePower>("BeforeHandDraw"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindyBattlePower>("BeforeSideTurnEnd"));
        Assert.True(RegressionTestHarness.DeclaresMethod<FloatDrawCounterPower>("AfterCardDrawn"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindSleepSelectionPower>("AfterPlayerTurnStart"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindSleepWakePower>("AfterDamageReceived"));
        Assert.True(RegressionTestHarness.DeclaresMethod<WindSleepWakePower>("AfterDeath"));
    }

    [Fact]
    public void WindPowerAmountsDoNotUseGenericMultiplayerScaling()
    {
        MegaCrit.Sts2.Core.Models.PowerModel[] powers =
        [
            new IllusionIdentityPower(),
            new IllusionProjectionPower(),
            new WindSovereigntyPower(),
            new WindBindPower(),
            new WindWallPower(),
            new WindyNextActionDamagePower(),
            new WindyBattlePower(),
            new FloatDrawCounterPower(),
            new WindSleepSelectionPower(),
            new WindSleepWakePower()
        ];

        Assert.All(powers, static power => Assert.False(power.ShouldScaleInMultiplayer));
    }

    [Fact]
    public void WindIllusionPowerIsLocalized()
    {
        var englishPowers = ReadJson("SakuraMod/localization/eng/powers.json");
        var chinesePowers = ReadJson("SakuraMod/localization/zhs/powers.json");
        const string illusionTitle = "SAKURA_MOD_POWER_ILLUSION_IDENTITY_POWER.title";
        const string illusionDescription = "SAKURA_MOD_POWER_ILLUSION_IDENTITY_POWER.description";
        Assert.True(englishPowers.ContainsKey(illusionTitle));
        Assert.True(chinesePowers.ContainsKey(illusionTitle));
        Assert.True(englishPowers.ContainsKey(illusionDescription));
        Assert.True(chinesePowers.ContainsKey(illusionDescription));
    }

    private static Dictionary<string, JsonElement> ReadJson(string relativePath) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(RegressionTestHarness.FindRepoFile(relativePath)))!;
}
