namespace MakersAndTakers.Model;

public partial class OriginSettings
{
    // Added to the optimise-apparel score. Scores run around 0.1 to 3 and a quality step moves them by a few hundredths, so
    // 0.3 beats a small quality or hit-point gap without making a colonist wear rags. Ticket 07 makes these settings.
    public float likedApparelScore = 0.3f;
    public float lovedApparelScore = 0.5f;
}
