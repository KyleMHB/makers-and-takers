using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Scales the stats quality scales (armour, insulation, accuracy, weapon damage) by how the wearer's or wielder's belief
/// judges the item. Positive values only, as quality treats them. Added in code by <see cref="GearOriginSetup"/>.
/// </summary>
public class StatPart_GearOrigin : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (val <= 0f || !req.HasThing) return;
        var judgement = GearJudge.Judge(req.Thing);
        if (judgement.Fit != Fit.NoBelief) val *= judgement.StatMultiplier;
    }

    public override string ExplanationPart(StatRequest req)
    {
        if (!req.HasThing) return null;
        var pawn = GearJudge.HolderOf(req.Thing);
        if (pawn == null) return null;
        var judgement = GearJudge.Judge(req.Thing, pawn, out Belief belief, out Origin origin);
        if (judgement.Fit == Fit.NoBelief || judgement.StatMultiplier == 1f) return null;
        if (req.Thing.GetStatValue(parentStat) <= 0f) return null;
        // Built like vanilla's quality line (StatPart_Quality): translated label, then ": x105%". Putting the
        // multiplier inside the translated string lets RimWorld capitalise it to "X105%".
        return "MakersAndTakers_StatExplanation".Translate(BeliefLabel(belief), OriginLabel(origin)) + ": x" + judgement.StatMultiplier.ToStringPercent();
    }

    public static string BeliefLabel(Belief belief) =>
        belief.IsSelfMade()
            ? "MakersAndTakers_Belief_SelfMade".Translate()
            : "MakersAndTakers_Belief_Gleaner".Translate();

    public static string OriginLabel(Origin origin) => origin switch
    {
        Origin.Ours => "MakersAndTakers_Origin_Ours".Translate(),
        Origin.Outside => "MakersAndTakers_Origin_Outside".Translate(),
        _ => "MakersAndTakers_Origin_Neutral".Translate(),
    };
}
