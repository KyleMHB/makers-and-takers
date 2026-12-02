namespace MakersAndTakers.Model;

/// <summary>
/// Every tunable value, with the spec's defaults. Partial so each feature keeps its values in its own file; the mod
/// settings screen fills one instance and saves its fields. Fractions, so 0.05 is 5%.
/// </summary>
public partial class OriginSettings
{
    public float likedBonus = 0.05f;
    public float likedPenalty = 0.05f;
    public float lovedBonus = 0.15f;
    public float lovedPenalty = 0.10f;
}
