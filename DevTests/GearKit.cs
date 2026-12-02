using System;
using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakersAndTakers.DevTests;

/// <summary>Shared setup for Makers and Takers cases: beliefs, gear from a known source, and reading what a pawn gets.</summary>
public static class GearKit
{
    public const string SelfMadeLiked = "GearOrigin_SelfMade_Liked", GleanerLiked = "GearOrigin_Gleaner_Liked";
    public const string SelfMadeLoved = "GearOrigin_SelfMade_Loved", GleanerLoved = "GearOrigin_Gleaner_Loved";
    public const string IssueDefName = "GearOrigin";

    public static StatDef Stat(string name) => DefDatabase<StatDef>.GetNamed(name);

    /// <summary>A spawned quickstart colonist with an ideoligion, the pawn whose belief a case sets.</summary>
    public static Pawn Believer(BatchContext ctx) =>
        ctx.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p.Ideo != null)
        ?? throw new SetupException("no spawned colonist with an ideoligion (is Ideology loaded?)");

    /// <summary>Gives an ideoligion exactly one Gear origin precept, or none when <paramref name="preceptDefName"/> is null.</summary>
    public static void SetBelief(BatchContext ctx, Ideo ideo, string preceptDefName)
    {
        foreach (var precept in ideo.PreceptsListForReading.Where(p => p.def.issue?.defName == IssueDefName).ToList())
            ideo.RemovePrecept(precept);
        if (preceptDefName != null)
            ideo.AddPrecept(PreceptMaker.MakePrecept(DefDatabase<PreceptDef>.GetNamed(preceptDefName)), init: true);
        ctx.Setup($"Developer set {ideo.name}'s Gear origin precept to {preceptDefName ?? "none"}");
    }

    /// <summary>An item made through the bill product path (GenRecipe.MakeRecipeProducts) with a colonist as the worker.</summary>
    public static Thing Craft(BatchContext ctx, string recipeDefName, Pawn worker)
    {
        var recipe = DefDatabase<RecipeDef>.GetNamed(recipeDefName);
        var product = recipe.products[0].thingDef;
        Thing dominant = product.MadeFromStuff ? ThingMaker.MakeThing(GenStuff.DefaultStuffFor(product)) : null;
        var made = GenRecipe.MakeRecipeProducts(recipe, worker, new List<Thing>(), dominant, null).ToList();
        if (made.Count != 1) throw new SetupException($"{recipeDefName} made {made.Count} products");
        ctx.Setup($"Developer ran {recipeDefName}'s product step with worker {worker.LabelShort} (faction {worker.Faction?.Name ?? "none"}): {made[0].ThingID}");
        return made[0];
    }

    /// <summary>An item as loot, trade stock or a quest reward arrive: made fresh, never through a bill.</summary>
    public static Thing Loot(BatchContext ctx, string defName)
    {
        var def = Kit.Def(defName);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        ctx.Setup($"Developer generated {thing.ThingID} with ThingMaker (no bill)");
        return thing;
    }

    /// <summary>Puts an item on a pawn: worn if apparel, wielded if a weapon (replacing the current weapon).</summary>
    public static void Equip(Pawn pawn, Thing item)
    {
        if (item is Apparel apparel)
        {
            pawn.apparel.Wear(apparel, dropReplacedApparel: true);
            return;
        }
        if (pawn.equipment.Primary != null) pawn.equipment.Remove(pawn.equipment.Primary);
        pawn.equipment.AddEquipment((ThingWithComps)item);
    }

    /// <summary>Takes an item off a pawn and leaves it unspawned.</summary>
    public static void Unequip(Pawn pawn, Thing item)
    {
        if (item is Apparel apparel && pawn.apparel.Contains(apparel)) pawn.apparel.Remove(apparel);
        else if (item is ThingWithComps eq && pawn.equipment.Contains(eq)) pawn.equipment.Remove(eq);
    }

    public static CompGearOrigin Comp(Thing thing) => (thing as ThingWithComps)?.GetComp<CompGearOrigin>();

    public static float Read(Thing item, StatDef stat) => item.GetStatValue(stat);

    /// <summary>The stat breakdown a player sees for the item.</summary>
    public static string Explanation(Thing item, StatDef stat) =>
        stat.Worker.GetExplanationFull(StatRequest.For(item), stat.toStringNumberSense, Read(item, stat));

    /// <summary>
    /// One equipped item under one belief, against the same item on the same pawn with no belief. Records both values, the
    /// ratio, and the explanation line; the caller checks them.
    /// </summary>
    public static (float without, float with, float ratio, string explanation) Measure(BatchContext ctx, CaseScope c, Ideo ideo, Thing item, StatDef stat, string preceptDefName)
    {
        SetBelief(ctx, ideo, null);
        float without = Read(item, stat);
        SetBelief(ctx, ideo, preceptDefName);
        float with = Read(item, stat);
        string explanation = Explanation(item, stat);
        float ratio = without > 0f ? with / without : float.NaN;
        string tag = $"{item.def.defName}.{stat.defName}.{preceptDefName ?? "none"}";
        c.Observe(tag + ".without", without).Observe(tag + ".with", with).Observe(tag + ".ratio", ratio)
            .Observe(tag + ".line", OriginLine(explanation) ?? "none");
        return (without, with, ratio, explanation);
    }

    /// <summary>The Gear origin line of a stat breakdown (English), or null when there is none.</summary>
    public static string OriginLine(string explanation) =>
        explanation.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("Gear origin ("));

    public static bool Near(float a, float b) => Math.Abs(a - b) < 0.0005f;

    /// <summary>Every thing on a map, including worn, wielded and carried ones.</summary>
    public static List<Thing> AllOnMap(Map map)
    {
        var all = new List<Thing>();
        ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Everything), all);
        return all.Distinct().ToList();
    }

    public static Thing ById(Map map, string id) =>
        int.TryParse(id, out int n) ? AllOnMap(map).FirstOrDefault(t => t.thingIDNumber == n) : null;

    public static Origin OriginOf(Thing thing) => Comp(thing)?.Origin ?? Origin.Neutral;
}
