namespace MakersAndTakers.Model;

/// <summary>The one-time pass over gear a colony already has: at a new game's start, or when the mod joins a save.</summary>
public static class ExistingGear
{
    /// <summary>Gear the colony already had fits either belief; a colony-made mark is never taken away.</summary>
    public static OriginMark MarkFor(OriginMark current) =>
        current == OriginMark.Ours ? OriginMark.Ours : OriginMark.Neutral;
}
