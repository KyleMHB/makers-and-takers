using HarmonyLib;
using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

// Apparel choice and the inspect line. Kept out of CompGearOrigin.cs so that file stays about the mark.
public partial class CompGearOrigin
{
    /// <summary>
    /// The pawn whose apparel is being scored. <c>CompGetSpecialApparelScoreOffset</c> takes no pawn, so
    /// <see cref="OptimizeApparelScorePatch"/> sets this around <c>ApparelScoreRaw</c>.
    /// </summary>
    internal static Pawn scoringPawn;

    // Positive for apparel that fits the scoring pawn's belief, negative for off-side, zero without the precept or for neutral
    // apparel. The size is in OriginSettings (liked 0.3, loved 0.5), large enough to win over a small quality or hit-point gap.
    public override float CompGetSpecialApparelScoreOffset()
    {
        var pawn = scoringPawn;
        if (pawn == null || !(parent is Apparel)) return 0f;
        var judgement = GearJudge.Judge(parent, pawn, out Belief belief, out _);
        return ApparelChoice.ScoreOffset(judgement, belief, MakersAndTakersMod.Values);
    }

    // Weapons and apparel nobody wears say how they would be judged; worn ones show it in the stat breakdown instead.
    public override string CompInspectStringExtra()
    {
        if (GearJudge.HolderOf(parent) != null) return null;
        return "MakersAndTakers_InspectOrigin".Translate(StatPart_GearOrigin.OriginLabel(Origin));
    }
}

/// <summary>Tells the origin comp which pawn is choosing, for the duration of one apparel score.</summary>
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw))]
public static class OptimizeApparelScorePatch
{
    public static void Prefix(Pawn pawn) => CompGearOrigin.scoringPawn = pawn;

    // A finalizer, so the pawn is cleared even when scoring throws.
    public static void Finalizer() => CompGearOrigin.scoringPawn = null;
}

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
    public static Origin OriginOf(Thing t) => (t as ThingWithComps)?.GetComp<CompGearOrigin>()?.Origin ?? Origin.Neutral;

    // An item no recipe makes is always neutral, so neither filter can ever match it.
    public static bool CanEverMatch(ThingDef def) => def.IsApparel && def.GetCompProperties<CompProperties_GearOrigin>()?.craftable == true;
}
