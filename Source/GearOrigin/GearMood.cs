using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>Counts what a pawn wears and wields against its belief, for the loved levels' mood thoughts.</summary>
public static class GearMood
{
    public struct Tally
    {
        public int items;
        public int offSide;
        /// <summary>The first off-side item's label, the thought's reason.</summary>
        public string firstOffSide;
    }

    public static Tally Count(Pawn pawn)
    {
        var tally = new Tally();
        var apparel = pawn.apparel?.WornApparel;
        if (apparel != null)
            for (int i = 0; i < apparel.Count; i++) Add(ref tally, apparel[i], pawn);
        var weapon = pawn.equipment?.Primary;
        if (weapon != null) Add(ref tally, weapon, pawn);
        return tally;
    }

    private static void Add(ref Tally tally, Thing item, Pawn pawn)
    {
        var judgement = GearJudge.Judge(item, pawn, out _, out _);
        if (judgement.Fit == Fit.NoBelief) return;
        tally.items++;
        if (judgement.CountsOffSide)
        {
            tally.offSide++;
            if (tally.firstOffSide == null) tally.firstOffSide = item.def.label;
        }
    }
}

public class ThoughtWorker_Precept_OffSideGear : ThoughtWorker_Precept
{
    protected override ThoughtState ShouldHaveThought(Pawn p)
    {
        var tally = GearMood.Count(p);
        int stage = Judging.OffSideStage(tally.offSide);
        return stage == 0 ? ThoughtState.Inactive : ThoughtState.ActiveAtStage(stage - 1, tally.firstOffSide);
    }
}

public class ThoughtWorker_Precept_AllGearFits : ThoughtWorker_Precept
{
    protected override ThoughtState ShouldHaveThought(Pawn p)
    {
        var tally = GearMood.Count(p);
        return Judging.AllFit(tally.items, tally.offSide) ? ThoughtState.ActiveAtStage(0) : ThoughtState.Inactive;
    }
}

/// <summary>A situational thought whose mood comes from the settings, so the stage values in XML are only the tooltip's defaults.</summary>
public class Thought_OffSideGear : Thought_Situational
{
    protected override float BaseMoodOffset => Judging.OffSideMood(CurStageIndex + 1, MakersAndTakersMod.Values);
}

public class Thought_AllGearFits : Thought_Situational
{
    protected override float BaseMoodOffset => MakersAndTakersMod.Values.allFitMood;
}
