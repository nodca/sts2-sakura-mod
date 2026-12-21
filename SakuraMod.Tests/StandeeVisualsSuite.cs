using Godot;
using SakuraMod.SakuraModCode.Character;
using Variant = SakuraMod.SakuraModCode.Character.SakuraCombatVisualVariant;

public sealed class StandeeVisualsSuite
{
    [Fact]
    public void CostumesHaveTheSamePriorityInBothStyles()
    {
        foreach (var chibi in new[] { false, true })
        {
            Assert.Equal(chibi ? Variant.Chibi : Variant.Standard,
                SakuraCombatVisuals.ResolveVariant(chibi, false, false, false));
            Assert.Equal(chibi ? Variant.PinkTransformationChibi : Variant.PinkTransformation,
                SakuraCombatVisuals.ResolveVariant(chibi, false, false, true));
            Assert.Equal(chibi ? Variant.FrogRaincoatChibi : Variant.FrogRaincoat,
                SakuraCombatVisuals.ResolveVariant(chibi, false, true, true));
            Assert.Equal(chibi ? Variant.RedCapeChibi : Variant.RedCape,
                SakuraCombatVisuals.ResolveVariant(chibi, true, true, true));
        }
    }

    [Fact]
    public void SizeEffectsStackAroundTheFeet()
    {
        Assert.Equal(1f, SakuraStandeeSizeRules.Multiplier(false, false));
        Assert.Equal(1.25f, SakuraStandeeSizeRules.Multiplier(true, false));
        Assert.Equal(0.78f, SakuraStandeeSizeRules.Multiplier(false, true));
        Assert.Equal(1.25f * 0.78f, SakuraStandeeSizeRules.Multiplier(true, true));
        Assert.Equal(new Vector2(5, 10), SakuraStandeeSizeRules.RestScale(new(4, 8), 1.25f));
        Assert.Equal(new Vector2(2, -90), SakuraStandeeSizeRules.FootAnchoredPosition(new(2, -70), 10, 1.25f));
    }

    [Fact]
    public void StalePlaybackCannotFinishANewerAction()
    {
        var state = new SakuraStandeePlaybackState();
        Assert.True(state.TryBegin(SakuraStandeePlaybackPriority.Idle, out var entry));
        Assert.True(state.TryBegin(SakuraStandeePlaybackPriority.Action, out var action));
        Assert.False(state.TryFinish(entry));
        Assert.False(state.TryBegin(SakuraStandeePlaybackPriority.Idle, out _));
        Assert.True(state.TryFinish(action));
        Assert.True(state.TryBegin(SakuraStandeePlaybackPriority.Idle, out var idle));
        state.Dispose();
        Assert.False(state.TryFinish(idle));
        Assert.False(state.TryBegin(SakuraStandeePlaybackPriority.Action, out _));
    }
}
