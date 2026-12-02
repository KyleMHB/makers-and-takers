namespace MakersAndTakers.Model;

/// <summary>How much a colonist's apparel choice favours or avoids a piece, from how it was judged.</summary>
public static class ApparelChoice
{
    public static float ScoreOffset(Judgement judgement, Belief belief, OriginSettings settings)
    {
        // Neutral items fit with a multiplier of exactly 1; only a decisive origin moves the score.
        if (judgement.Fit == Fit.NoBelief) return 0f;
        bool neutral = judgement.Fit == Fit.Fits && judgement.StatMultiplier == 1f;
        if (neutral) return 0f;
        bool loved = belief == Belief.SelfMadeLoved || belief == Belief.GleanerLoved;
        float size = loved ? settings.lovedApparelScore : settings.likedApparelScore;
        return judgement.Fit == Fit.Fits ? size : -size;
    }
}
