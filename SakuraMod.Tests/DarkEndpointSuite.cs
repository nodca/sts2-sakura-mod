using System.Text.Json;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Rooms;
using SakuraMod.SakuraModCode.Cards;
using SakuraMod.SakuraModCode.Character;
using SakuraMod.SakuraModCode.FourthAct.Dark;
using SakuraMod.SakuraModCode.FourthAct.Dark.Cards;
using SakuraMod.SakuraModCode.FourthAct.Dark.Encounters;
using SakuraMod.SakuraModCode.FourthAct.Dark.Models;
using SakuraMod.SakuraModCode.FourthAct.Dark.Powers;
using SakuraMod.SakuraModCode.FourthAct.Visuals.Presentation;

public sealed class DarkEndpointSuite
{
    [Fact]
    public void MicroLightIsRetainedAndLowersDarkness()
    {
        var card = new MicroLight();
        Assert.Contains(CardKeyword.Retain, card.CanonicalKeywords);
        Assert.Contains(CardKeyword.Exhaust, card.CanonicalKeywords);
        Assert.Equal(-1, card.DynamicVars[nameof(DarknessPower)].IntValue);
        Assert.IsAssignableFrom<ISakuraForgottenImmune>(card);
        Assert.Contains(typeof(MicroLight), SakuraContentRegistration.AllCardTypesForRegistration());
        Assert.Contains(typeof(MicroLight), SakuraContentRegistration.ClearLayoutOnlyCardTypes);
    }

    [Fact]
    public void DarkPowersDoNotUseGenericMultiplayerScaling()
    {
        Assert.All(new MegaCrit.Sts2.Core.Models.PowerModel[]
        {
            new DarknessPower(), new DarkSovereigntyPower(), new DarkBattlePower(),
            new DarkConfinementSelectionPower()
        }, static power => Assert.False(power.ShouldScaleInMultiplayer));
    }

    [Fact]
    public void LocalizedDarknessAndMicroLightTextExistInAllLocales()
    {
        foreach (var locale in new[] { "eng", "zhs", "jpn" })
        {
            var cards = ReadJson($"SakuraMod/localization/{locale}/cards.json");
            var powers = ReadJson($"SakuraMod/localization/{locale}/powers.json");
            Assert.Contains("SAKURA_MOD_CARD_MICRO_LIGHT.description", cards.Keys);
            Assert.Contains("SAKURA_MOD_POWER_DARKNESS_POWER.title", powers.Keys);
            Assert.Contains("SAKURA_MOD_POWER_DARK_CONFINEMENT_SELECTION_POWER.selectionPrompt", powers.Keys);
        }
    }

    [Fact]
    public void DarkCastsEveryMoveFromTheRig()
    {
        var dark = new DarkMonster();
        var ultimate = dark.Presentation("ULTIMATE");
        Assert.Equal("EternalNight", ultimate.RigClip);
        Assert.Equal(FourthActFxId.Totality, ultimate.ImpactFx);
        Assert.Equal(FourthActFxId.ShadowChains, dark.Presentation("CONFINEMENT").ImpactFx);
        Assert.Equal(FourthActFxId.NightCrescent, dark.Presentation("NON_CONFINEMENT").ImpactFx);
        // The rig's shadow closes round the middle of the target, where the impact takes it over.
        Assert.Equal(FourthActFxAnchor.Center, ultimate.ImpactAnchor);
        // The sky and her rim show Darkness; nothing hangs round her between moves.
        Assert.Null(dark.Ambient);
        // The rig carries every move to its target; a cast or travel scene would never be seen.
        Assert.All(dark.Moves, move =>
        {
            Assert.Null(dark.Presentation(move.Id).CastFx);
            Assert.Null(dark.Presentation(move.Id).TravelFx);
        });
        // The rig finds the painting it closes, and its moon, by these names.
        var room = File.ReadAllText(RegressionTestHarness.FindRepoFile(
            "SakuraMod/scenes/backgrounds/fourth_act/tsukimine_shrine/eclipse.tscn"));
        Assert.Contains("groups=[\"eternal_night\"]", room, StringComparison.Ordinal);
        Assert.Contains("shader_parameter/moon_center", room, StringComparison.Ordinal);
        Assert.Contains("shader_parameter/loom_center", room, StringComparison.Ordinal);
    }

    private static Dictionary<string, string> ReadJson(string relativePath) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(RegressionTestHarness.FindRepoFile(relativePath)))
        ?? throw new InvalidOperationException($"Could not parse {relativePath}.");
}
