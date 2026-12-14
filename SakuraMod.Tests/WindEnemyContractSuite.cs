using System.Text.Json;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Models.Acts;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Routing;
using SakuraMod.SakuraModCode.FourthAct.Wind;
using SakuraMod.SakuraModCode.FourthAct.Wind.CardState;
using SakuraMod.SakuraModCode.FourthAct.Wind.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Wind.Models;
using SakuraMod.SakuraModCode.FourthAct.Wind.Powers;
using SakuraMod.SakuraModCode.FourthAct.Wind.Visuals;

public sealed class WindEnemyContractSuite
{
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

        using var file = new BinaryReader(File.OpenRead(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/vfx/fourth_act/wind/illusion/Illusion.glb")));
        file.BaseStream.Position = 12;
        var length = file.ReadInt32();
        Assert.Equal("JSON", new string(file.ReadChars(4)));
        using var data = JsonDocument.Parse(file.ReadBytes(length));
        var root = data.RootElement;
        Assert.NotEmpty(root.GetProperty("skins").EnumerateArray());
        var clips = root.GetProperty("animations").EnumerateArray()
            .ToDictionary(a => a.GetProperty("name").GetString()!);
        foreach (var name in new[] { "Idle", "BeguilingStrike", "LuredFall", "Shuffle", "Reweave", "Hit", "ProjectionFade", "Death" })
            Assert.Contains(name, clips.Keys);
        float Duration(string clip) => clips[clip].GetProperty("samplers").EnumerateArray()
            .Max(s => root.GetProperty("accessors")[s.GetProperty("input").GetInt32()].GetProperty("max")[0].GetSingle());
        Assert.Equal(new IllusionMonster().DeathAnimLengthOverride, Duration("Death"));
        Assert.Equal(IllusionActor.ProjectionFadeDuration, Duration("ProjectionFade"));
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
