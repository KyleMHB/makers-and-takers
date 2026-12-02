using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>Matches colony-made apparel. Used by the apparel policy's "allow colony-made" filter.</summary>
public class SpecialThingFilterWorker_ColonyMade : SpecialThingFilterWorker
{
    public override bool Matches(Thing t) => t.def.IsApparel && GearOriginFilters.OriginOf(t) == Origin.Ours;

    public override bool CanEverMatch(ThingDef def) => GearOriginFilters.CanEverMatch(def);
}

/// <summary>Matches apparel made outside the colony, never neutral apparel (starting gear, relics, uncraftable items).</summary>
public class SpecialThingFilterWorker_FromOutside : SpecialThingFilterWorker
{
    public override bool Matches(Thing t) => t.def.IsApparel && GearOriginFilters.OriginOf(t) == Origin.Outside;

    public override bool CanEverMatch(ThingDef def) => GearOriginFilters.CanEverMatch(def);
}

internal static class GearOriginFilters
{
    public static Origin OriginOf(Thing t) => CompGearOrigin.Of(t) ?? Origin.Neutral;

    // An item no recipe makes is always neutral, so neither filter can ever match it.
    public static bool CanEverMatch(ThingDef def) => def.IsApparel && def.GetCompProperties<CompProperties_GearOrigin>()?.craftable == true;
}
