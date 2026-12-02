using MakersAndTakers.Model;
using Xunit;

namespace MakersAndTakers.Tests;

public class ApparelScoreTests
{
    // Apparel choice offsets at the defaults: liked 0.3, loved 0.5; fitting is positive, off-side negative, neutral and
    // pawns without the precept zero.
    [Theory]
    [InlineData(Origin.Ours, Belief.None, 0f)]
    [InlineData(Origin.Outside, Belief.None, 0f)]
    [InlineData(Origin.Neutral, Belief.SelfMadeLiked, 0f)]
    [InlineData(Origin.Neutral, Belief.GleanerLoved, 0f)]
    [InlineData(Origin.Ours, Belief.SelfMadeLiked, 0.3f)]
    [InlineData(Origin.Outside, Belief.SelfMadeLiked, -0.3f)]
    [InlineData(Origin.Ours, Belief.GleanerLiked, -0.3f)]
    [InlineData(Origin.Outside, Belief.GleanerLiked, 0.3f)]
    [InlineData(Origin.Ours, Belief.SelfMadeLoved, 0.5f)]
    [InlineData(Origin.Outside, Belief.SelfMadeLoved, -0.5f)]
    [InlineData(Origin.Ours, Belief.GleanerLoved, -0.5f)]
    [InlineData(Origin.Outside, Belief.GleanerLoved, 0.5f)]
    public void OffsetAtDefaults(Origin origin, Belief belief, float expected)
    {
        var settings = new OriginSettings();
        var judgement = Judging.Judge(origin, belief, settings);

        Assert.Equal(expected, ApparelChoice.ScoreOffset(judgement, belief, settings), 4);
    }

    // A bonus or penalty of 0 makes the stat multiplier 1 for a decisive item, which must not read as neutral.
    [Fact]
    public void ZeroStatBonusStillMovesApparelScore()
    {
        var settings = new OriginSettings { likedBonus = 0f, likedPenalty = 0f };
        var belief = Belief.SelfMadeLiked;

        var fitting = Judging.Judge(Origin.Ours, belief, settings);
        var offSide = Judging.Judge(Origin.Outside, belief, settings);
        var neutral = Judging.Judge(Origin.Neutral, belief, settings);

        Assert.Equal(settings.likedApparelScore, ApparelChoice.ScoreOffset(fitting, belief, settings), 4);
        Assert.Equal(-settings.likedApparelScore, ApparelChoice.ScoreOffset(offSide, belief, settings), 4);
        Assert.Equal(0f, ApparelChoice.ScoreOffset(neutral, belief, settings), 4);
    }
}
