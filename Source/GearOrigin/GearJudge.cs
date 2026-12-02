using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>Judges a real item for a real pawn: the game-side wrapper around <see cref="Judging"/>.</summary>
public static class GearJudge
{
    public static readonly Judgement NotJudged = new Judgement(Fit.NoBelief, 1f, false);

    /// <summary>The pawn wearing or wielding an item, or null when nobody is.</summary>
    public static Pawn HolderOf(Thing thing) =>
        thing is Apparel apparel ? apparel.Wearer : (thing.ParentHolder as Pawn_EquipmentTracker)?.pawn;

    /// <summary>How an item is judged for the pawn wearing or wielding it.</summary>
    public static Judgement Judge(Thing thing)
    {
        var pawn = HolderOf(thing);
        return pawn == null ? NotJudged : Judge(thing, pawn, out _, out _);
    }

    /// <summary>How an item is judged for a pawn, worn or not. Cheapest checks first: this runs on every armour and accuracy read.</summary>
    public static Judgement Judge(Thing thing, Pawn pawn, out Belief belief, out Origin origin)
    {
        origin = Origin.Neutral;
        belief = BeliefCache.Of(pawn);
        if (belief == Belief.None) return NotJudged;
        var comp = (thing as ThingWithComps)?.GetComp<CompGearOrigin>();
        if (comp == null)
        {
            belief = Belief.None;
            return NotJudged;
        }
        origin = comp.Origin;
        return Judging.Judge(origin, belief, MakersAndTakersMod.Values);
    }
}
