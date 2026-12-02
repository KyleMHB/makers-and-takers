using MakersAndTakers.Model;
using RimWorld;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>Added in code to every weapon and apparel def at startup (see <see cref="GearOriginSetup"/>).</summary>
public class CompProperties_GearOrigin : CompProperties
{
    /// <summary>Whether a loaded recipe makes this def. Worked out at every launch, so a recipe mod changes it on the next load.</summary>
    public bool craftable;

    public CompProperties_GearOrigin() => compClass = typeof(CompGearOrigin);
}

/// <summary>Records whether the player's colony made an item. One saved value; an unmarked item writes nothing.</summary>
public partial class CompGearOrigin : ThingComp
{
    // The save key is permanent: every save with the mod holds it.
    private const string SaveKey = "makersAndTakersOrigin";

    public OriginMark mark;

    public CompProperties_GearOrigin Props => (CompProperties_GearOrigin)props;

    public Origin Origin
    {
        get
        {
            bool craftable = Props.craftable;
            // The relic check only matters for craftable items, so an uncraftable one skips it.
            bool relic = craftable && parent.StyleSourcePrecept is Precept_Relic;
            return Judging.OriginOf(craftable, relic, mark);
        }
    }

    // Every bill product passes through here (GenRecipe.MakeRecipeProducts). Colony slaves and mechanoids carry the player's
    // faction, so their work counts as ours.
    public override void Notify_RecipeProduced(Pawn pawn)
    {
        if (pawn?.Faction != null && pawn.Faction.IsPlayer) mark = OriginMark.Ours;
    }

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref mark, SaveKey, OriginMark.Unmarked);
    }
}
