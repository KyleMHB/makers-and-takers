namespace MakersAndTakers.Model;

/// <summary>How an item is judged: made by the player's colony, made by anyone else, or fitting either belief.</summary>
public enum Origin
{
    Ours,
    Outside,
    Neutral,
}

/// <summary>A pawn's Gear origin belief, from its ideoligion's precept. None when the ideoligion has no Gear origin precept.</summary>
public enum Belief
{
    None,
    SelfMadeLiked,
    SelfMadeLoved,
    GleanerLiked,
    GleanerLoved,
}

public enum Fit
{
    /// <summary>The pawn has no Gear origin belief, so the item is not judged.</summary>
    NoBelief,
    Fits,
    OffSide,
}

public readonly struct Judgement
{
    public readonly Fit Fit;
    public readonly float StatMultiplier;
    public readonly bool CountsOffSide;
    /// <summary>
    /// Whether the item's origin decided the outcome (it is ours or outside, and the pawn has a belief). Carried here because
    /// a multiplier of 1 cannot tell a neutral item from a decisive one once a bonus or penalty setting is 0.
    /// </summary>
    public readonly bool Decisive;

    public Judgement(Fit fit, float statMultiplier, bool countsOffSide, bool decisive)
    {
        Fit = fit;
        StatMultiplier = statMultiplier;
        CountsOffSide = countsOffSide;
        Decisive = decisive;
    }
}

public static class BeliefExtensions
{
    public static bool IsSelfMade(this Belief belief) => belief == Belief.SelfMadeLiked || belief == Belief.SelfMadeLoved;

    public static bool IsLoved(this Belief belief) => belief == Belief.SelfMadeLoved || belief == Belief.GleanerLoved;
}

/// <summary>What an item's saved mark records. Unmarked is the default and saves nothing.</summary>
public enum OriginMark : byte
{
    Unmarked = 0,
    Ours = 1,
    Neutral = 2,
}

public static class Judging
{
    /// <summary>The most off-side items the loved mood thought counts.</summary>
    public const int MaxOffSideStage = 5;

    /// <summary>
    /// An item no loaded recipe makes, or a relic, is neutral whatever its mark; otherwise the mark decides, and an unmarked
    /// item is outside.
    /// </summary>
    public static Origin OriginOf(bool craftable, bool relic, OriginMark mark)
    {
        if (!craftable || relic) return Origin.Neutral;
        if (mark == OriginMark.Ours) return Origin.Ours;
        if (mark == OriginMark.Neutral) return Origin.Neutral;
        return Origin.Outside;
    }

    /// <summary>The off-side thought's stage for a count of off-side items: 0 for none, then one per item up to five.</summary>
    public static int OffSideStage(int offSideItems) =>
        offSideItems < 0 ? 0 : offSideItems > MaxOffSideStage ? MaxOffSideStage : offSideItems;

    /// <summary>Whether the all-fit mood bonus applies: at least one judged item and none off-side. Neutral items fit.</summary>
    public static bool AllFit(int items, int offSideItems) => items > 0 && offSideItems == 0;

    /// <summary>The off-side thought's mood at a stage (1 to 5): the per-item value times the stage.</summary>
    public static float OffSideMood(int stage, OriginSettings settings) => settings.offSideMoodPerItem * stage;

    public static Judgement Judge(Origin origin, Belief belief, OriginSettings settings)
    {
        if (belief == Belief.None) return new Judgement(Fit.NoBelief, 1f, false, false);
        // Neutral gear fits either belief and is neither rewarded nor punished.
        if (origin == Origin.Neutral) return new Judgement(Fit.Fits, 1f, false, false);

        bool loved = belief.IsLoved();
        bool fits = (origin == Origin.Ours) == belief.IsSelfMade();
        if (fits) return new Judgement(Fit.Fits, 1f + (loved ? settings.lovedBonus : settings.likedBonus), false, true);
        return new Judgement(Fit.OffSide, 1f - (loved ? settings.lovedPenalty : settings.likedPenalty), loved, true);
    }
}
