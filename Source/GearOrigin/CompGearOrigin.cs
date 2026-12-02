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

    // Whether the item is a relic, worked out on first use. A relic's source precept is set when the relic is generated and
    // does not change, and StyleSourcePrecept goes through a comp lookup, which is too slow to repeat on every stat read.
    // Not saved: it is recomputed after load.
    private bool relicChecked;
    private bool isRelic;

    public Origin Origin
    {
        get
        {
            bool craftable = Props.craftable;
            // The relic check only matters for craftable items, so an uncraftable one skips it.
            if (craftable && !relicChecked)
            {
                isRelic = parent.StyleSourcePrecept is Precept_Relic;
                relicChecked = true;
            }
            return Judging.OriginOf(craftable, isRelic, mark);
        }
    }

    /// <summary>The item's origin, or null when it carries no origin comp (not a weapon or apparel).</summary>
    public static Origin? Of(Thing thing) => (thing as ThingWithComps)?.GetComp<CompGearOrigin>()?.Origin;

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
