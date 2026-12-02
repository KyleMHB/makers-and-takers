namespace MakersAndTakers.Model;

/// <summary>How much a colonist's apparel choice favours or avoids a piece, from how it was judged.</summary>
public static class ApparelChoice
{
    public static float ScoreOffset(Judgement judgement, Belief belief, OriginSettings settings)
    {
        // Only a decisive origin moves the score, whatever the stat bonus slider says.
        if (!judgement.Decisive) return 0f;
        float size = belief.IsLoved() ? settings.lovedApparelScore : settings.likedApparelScore;
        return judgement.Fit == Fit.Fits ? size : -size;
    }
}
