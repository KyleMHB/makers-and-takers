namespace MakersAndTakers.Model;

/// <summary>Mood values of the loved levels' gear thoughts. Mood points, not fractions.</summary>
public partial class OriginSettings
{
    /// <summary>Mood for each off-side item worn or wielded, up to five items.</summary>
    public float offSideMoodPerItem = -2f;

    /// <summary>Mood while every worn and wielded item fits and there is at least one.</summary>
    public float allFitMood = 4f;
}
