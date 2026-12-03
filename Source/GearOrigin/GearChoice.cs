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

    // Hover tooltip, shown in the Gear tab among other places. The info card's damage per second hides the damage
    // multiplier, so this is where the player sees the effect on held gear without digging through stat breakdowns.
    public override string CompTipStringExtra()
    {
        var pawn = GearJudge.HolderOf(parent);
        if (pawn == null) return null;
        var judgement = GearJudge.Judge(parent, pawn, out Belief belief, out Origin origin);
        if (judgement.Fit == Fit.NoBelief)
            return "MakersAndTakers_InspectOrigin".Translate(StatPart_GearOrigin.OriginLabel(origin));
        string label = "MakersAndTakers_StatExplanation".Translate(StatPart_GearOrigin.BeliefLabel(belief), StatPart_GearOrigin.OriginLabel(origin));
        string key = parent is Apparel ? "MakersAndTakers_TipApparel" : "MakersAndTakers_TipWeapon";
        return key.Translate(label, judgement.StatMultiplier.ToStringPercent());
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

