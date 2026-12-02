using MakersAndTakers.Model;
using Xunit;

namespace MakersAndTakers.Tests;

public class JudgingTests
{
    // Every origin × belief pair at the spec's defaults: liked +5% / -5%, loved +15% / -10%. Off-side items count towards the
    // mood count only at the loved levels; liked has no mood.
    [Theory]
    [InlineData(Origin.Ours, Belief.None, Fit.NoBelief, 1.00f, false)]
    [InlineData(Origin.Outside, Belief.None, Fit.NoBelief, 1.00f, false)]
    [InlineData(Origin.Neutral, Belief.None, Fit.NoBelief, 1.00f, false)]
    [InlineData(Origin.Ours, Belief.SelfMadeLiked, Fit.Fits, 1.05f, false)]
    [InlineData(Origin.Outside, Belief.SelfMadeLiked, Fit.OffSide, 0.95f, false)]
    [InlineData(Origin.Neutral, Belief.SelfMadeLiked, Fit.Fits, 1.00f, false)]
    [InlineData(Origin.Ours, Belief.SelfMadeLoved, Fit.Fits, 1.15f, false)]
    [InlineData(Origin.Outside, Belief.SelfMadeLoved, Fit.OffSide, 0.90f, true)]
    [InlineData(Origin.Neutral, Belief.SelfMadeLoved, Fit.Fits, 1.00f, false)]
    [InlineData(Origin.Ours, Belief.GleanerLiked, Fit.OffSide, 0.95f, false)]
    [InlineData(Origin.Outside, Belief.GleanerLiked, Fit.Fits, 1.05f, false)]
    [InlineData(Origin.Neutral, Belief.GleanerLiked, Fit.Fits, 1.00f, false)]
    [InlineData(Origin.Ours, Belief.GleanerLoved, Fit.OffSide, 0.90f, true)]
    [InlineData(Origin.Outside, Belief.GleanerLoved, Fit.Fits, 1.15f, false)]
    [InlineData(Origin.Neutral, Belief.GleanerLoved, Fit.Fits, 1.00f, false)]
    public void EveryOriginAndBeliefAtDefaults(Origin origin, Belief belief, Fit fit, float multiplier, bool countsOffSide)
    {
        var j = Judging.Judge(origin, belief, new OriginSettings());

        Assert.Equal(fit, j.Fit);
        Assert.Equal(multiplier, j.StatMultiplier, 4);
        Assert.Equal(countsOffSide, j.CountsOffSide);
    }

    [Fact]
    public void ChangedSettingsScaleTheMultipliers()
    {
        var s = new OriginSettings { likedBonus = 0.2f, likedPenalty = 0.3f, lovedBonus = 0.5f, lovedPenalty = 0.25f };

        Assert.Equal(1.2f, Judging.Judge(Origin.Ours, Belief.SelfMadeLiked, s).StatMultiplier, 4);
        Assert.Equal(0.7f, Judging.Judge(Origin.Ours, Belief.GleanerLiked, s).StatMultiplier, 4);
        Assert.Equal(1.5f, Judging.Judge(Origin.Outside, Belief.GleanerLoved, s).StatMultiplier, 4);
        Assert.Equal(0.75f, Judging.Judge(Origin.Outside, Belief.SelfMadeLoved, s).StatMultiplier, 4);
        Assert.Equal(1f, Judging.Judge(Origin.Neutral, Belief.SelfMadeLoved, s).StatMultiplier, 4);
    }

    // The spec's order: uncraftable or relic first, then the ours mark, then the neutral mark, otherwise outside.
    [Theory]
    [InlineData(false, false, OriginMark.Ours, Origin.Neutral)]
    [InlineData(false, false, OriginMark.Unmarked, Origin.Neutral)]
    [InlineData(true, true, OriginMark.Ours, Origin.Neutral)]
    [InlineData(true, true, OriginMark.Unmarked, Origin.Neutral)]
    [InlineData(true, false, OriginMark.Ours, Origin.Ours)]
    [InlineData(true, false, OriginMark.Neutral, Origin.Neutral)]
    [InlineData(true, false, OriginMark.Unmarked, Origin.Outside)]
    public void OriginComesFromCraftabilityRelicAndMark(bool craftable, bool relic, OriginMark mark, Origin expected)
    {
        Assert.Equal(expected, Judging.OriginOf(craftable, relic, mark));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    [InlineData(12, 5)]
    public void OffSideMoodStageStopsAtFiveItems(int offSideItems, int stage)
    {
        Assert.Equal(stage, Judging.OffSideStage(offSideItems));
    }

    // The all-fit bonus needs at least one judged item and none off-side; neutral items fit, so they never block it.
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, true)]
    [InlineData(4, 0, true)]
    [InlineData(4, 1, false)]
    [InlineData(1, 1, false)]
    public void AllFitNeedsAnItemAndNoOffSideItem(int items, int offSideItems, bool allFit)
    {
        Assert.Equal(allFit, Judging.AllFit(items, offSideItems));
    }

    [Theory]
    [InlineData(1, -2f)]
    [InlineData(2, -4f)]
    [InlineData(5, -10f)]
    public void OffSideMoodIsPerItemTimesStage(int stage, float mood)
    {
        Assert.Equal(mood, Judging.OffSideMood(stage, new OriginSettings()), 4);
    }
}
