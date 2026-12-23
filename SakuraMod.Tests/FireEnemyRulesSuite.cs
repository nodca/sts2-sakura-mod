using SakuraMod.SakuraModCode.FourthAct.Fire;
using SakuraMod.SakuraModCode.FourthAct.Visuals;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Fire.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using SakuraMod.SakuraModCode.FourthAct.Fire.Models;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

public sealed class FireEnemyRulesSuite
{
    [Fact]
    public void LibraKeepsPointLabelsAndDialBelowHudAndRingAbovePlayer()
    {
        // Bounds in the 1920x1080 encounter. The furthest pendant is 621 px
        // off-axis, its rays extend 37 px and the ring ends 415 texels below the pivot.
        for (var left = 0; left <= 10; left++)
        {
            var tilt = LibraVisualLayout.TiltDegrees(left, 10 - left) * MathF.PI / 180f;
            var rise = 372f * LibraVisualLayout.BeamScaleY * MathF.Cos(tilt) + 621f * MathF.Abs(MathF.Sin(tilt));
            var top = LibraVisualLayout.CentralY - LibraVisualLayout.CentralBob
                - (rise + 37f) * LibraVisualLayout.CentralPulse;
            Assert.True(top >= 70f);
            if (left is 0 or 10)
                continue;
            var jolt = left == 4 ? LibraVisualLayout.HeavyStrikeJolt : LibraVisualLayout.StrikeJolt;
            var thrown = MathF.Abs(tilt) + LibraVisualLayout.ThrowDegrees(jolt) * MathF.PI / 180f;
            var thrownTop = LibraVisualLayout.CentralY - LibraVisualLayout.CentralBob - 37f
                - 372f * LibraVisualLayout.BeamScaleY * MathF.Cos(thrown) - 621f * MathF.Sin(thrown);
            Assert.True(thrownTop >= 70f);
        }
        // The dial is centred 36.72 texels above the pivot.
        var dialTop = LibraVisualLayout.CentralY - LibraVisualLayout.CentralBob
            - (36.72f * LibraEnemyAssets.CentralScale + LibraVisualLayout.DialReach) * LibraVisualLayout.CentralPulse;
        Assert.True(dialTop >= 70f);
        var bottom = LibraVisualLayout.CentralY + LibraVisualLayout.CentralBob
            + 415f * LibraEnemyAssets.CentralScale * LibraVisualLayout.CentralPulse;
        Assert.True(bottom <= 460f);
    }

    [Theory]
    [InlineData(0, false, 12)]
    [InlineData(10, false, 42)]
    [InlineData(10, true, 52)]
    public void JudgmentUsesResolutionHandSize(int handSize, bool empowered, int expected) =>
        Assert.Equal(expected, FireEnemyRules.JudgmentDamage(handSize, empowered));

    [Fact]
    public void LightCastsEveryMoveFromTheRig()
    {
        var light = new LightMonster();
        var judgment = light.Presentation("JUDGMENT");
        Assert.Equal("Judgment", judgment.RigClip);
        Assert.Equal(FourthActFxId.Illumination, judgment.ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, judgment.ImpactAnchor);
        Assert.Equal(FourthActFxId.Dazzle, light.Presentation("RADIANCE").ImpactFx);
        // The cloud and its shafts are drawn up from the floor.
        Assert.Equal(FourthActFxId.Grace, light.Presentation("BENEDICTION").ImpactFx);
        Assert.Equal(FourthActFxAnchor.Feet, light.Presentation("BENEDICTION").ImpactAnchor);
        // The rig draws the empowered corona itself, from the standee's glow.
        Assert.Null(light.Ambient);
        // The rig carries every move to its target; a cast or travel scene would never be seen.
        Assert.All(light.Moves, move =>
        {
            Assert.Null(light.Presentation(move.Id).CastFx);
            Assert.Null(light.Presentation(move.Id).TravelFx);
        });
        // The rig finds the painting it darkens, and its sun, by these names.
        var room = File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/backgrounds/fourth_act/light_eternal_day/light_eternal_day_base.tscn"));
        Assert.Contains("groups=[\"eternal_day\"]", room, StringComparison.Ordinal);
        Assert.Contains("shader_parameter/sun_center", room, StringComparison.Ordinal);
    }

    [Fact]
    public void GlareIsANonEtherealExhaustStatusShownWithTheClearLayout()
    {
        var card = new Glare();
        Assert.Equal(CardType.Status, card.Type);
        Assert.Equal([CardKeyword.Exhaust], card.CanonicalKeywords);
        Assert.DoesNotContain(CardKeyword.Ethereal, card.CanonicalKeywords);
        Assert.Contains(typeof(Glare), SakuraContentRegistration.AllCardTypesForRegistration());
        Assert.Contains(typeof(Glare), SakuraContentRegistration.ClearLayoutOnlyCardTypes);
    }

    [Theory]
    [InlineData(312, 520, true)]
    [InlineData(313, 520, false)]
    [InlineData(327, 545, true)]
    [InlineData(328, 545, false)]
    [InlineData(600, 1001, true)]
    [InlineData(601, 1001, false)]
    public void LightEmpowermentIncludesSixtyPercentWithoutRoundingUp(int hp, int maxHp, bool expected) =>
        Assert.Equal(expected, FireEnemyRules.IsLightEmpowered(hp, maxHp));

    [Theory]
    [InlineData(5, 5, 4, 1, 9)]
    [InlineData(5, 5, -4, 9, 1)]
    [InlineData(1, 9, 4, 0, 10)]
    public void PendulumSwingClampsAtTheLethalEdges(int left, int right, int vote, int expectedLeft, int expectedRight)
    {
        var result = FireEnemyRules.Swing(left, right, vote);
        Assert.Equal((expectedLeft, expectedRight), result);
    }

    [Fact]
    public void BalanceMovesBothPansOneStepTowardCenter() =>
        Assert.Equal((4, 6), FireEnemyRules.Recenter(3, 7));

    [Fact]
    public void FacingVoteResolvesBeforeTheSeparateImbalancePoint()
    {
        var result = FireEnemyRules.ResolveLibraTurn(5, 5, 1, "RIGHT");

        Assert.Equal((4, 6), result.Vote);
        Assert.Equal((4, 7), result.Final);
        Assert.Equal(result.Vote, FireEnemyRules.ResolveLibraTurn(5, 5, 1, null).Final);
    }

    [Theory]
    [InlineData(0, LibraEnemyAssets.MoonHeight, LibraEnemyAssets.MoonScale, 459f)]
    [InlineData(5, LibraEnemyAssets.MoonHeight, LibraEnemyAssets.MoonScale, 554f)]
    [InlineData(10, LibraEnemyAssets.MoonHeight, LibraEnemyAssets.MoonScale, 649f)]
    [InlineData(0, LibraEnemyAssets.SunHeight, LibraEnemyAssets.SunScale, 459f)]
    [InlineData(5, LibraEnemyAssets.SunHeight, LibraEnemyAssets.SunScale, 554f)]
    [InlineData(10, LibraEnemyAssets.SunHeight, LibraEnemyAssets.SunScale, 649f)]
    public void LibraPanCentersUseTheSafeVisibleInterval(
        int points,
        float height,
        float scale,
        float expected)
    {
        var scaledHeight = height * scale;
        var center = LibraVisualLayout.PanCenterY(points, scaledHeight);

        Assert.InRange(center, expected - 0.01f, expected + 0.01f);
        Assert.True(center - scaledHeight * 0.5f >= LibraVisualLayout.SafeTop - 0.01f);
        Assert.True(center + scaledHeight * 0.5f <= LibraVisualLayout.SafeBottom + 0.01f);
    }

    // The shake and the sound are the encounter's, the picture is the pan's own.
    [Fact]
    public void LibraPanIsHeardWhenItMeetsTheDeck()
    {
        var rig = File.ReadAllText(RegressionTestHarness.FindRepoFile("SakuraMod/scenes/vfx/fourth_act/fire_light/libra/actor.gd"));
        var frame = System.Text.RegularExpressions.Regex.Match(rig, @"const LAND := ([\d.]+)").Groups[1].Value;
        Assert.Equal(float.Parse(frame, System.Globalization.CultureInfo.InvariantCulture) / 24f, LibraVisualLayout.PanFallSeconds, 0.001f);
    }
}
