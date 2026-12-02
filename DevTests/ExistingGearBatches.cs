using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

/// <summary>Setup and reads shared by the existing-gear batches (ticket 02).</summary>
public static class ExistingGearKit
{
    public static GameComponent_ExistingGear Component() => Current.Game.GetComponent<GameComponent_ExistingGear>();

    /// <summary>
    /// The colony's gear, read independently of the pass: weapon and apparel items lying on the map, plus everything player
    /// pawns on the map wear, wield or carry.
    /// </summary>
    public static List<Thing> ColonyGear(Map map)
    {
        var gear = new List<Thing>();
        gear.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.Weapon));
        gear.AddRange(map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel));
        foreach (var pawn in map.mapPawns.PawnsInFaction(Faction.OfPlayer))
        {
            if (pawn.apparel != null) gear.AddRange(pawn.apparel.WornApparel);
            if (pawn.equipment != null) gear.AddRange(pawn.equipment.AllEquipmentListForReading);
            if (pawn.inventory != null) gear.AddRange(pawn.inventory.innerContainer);
        }
        return gear.Where(t => Comp(t) != null).Distinct().ToList();
    }

    public static string Describe(IEnumerable<Thing> things) =>
        string.Join(", ", things.Select(t => $"{t.ThingID}={Comp(t)?.mark}"));

    /// <summary>A worn starting item with positive cold insulation, so a stat ratio can be read.</summary>
    public static Apparel WornWithInsulation(Pawn pawn, StatDef stat) =>
        pawn.apparel?.WornApparel.FirstOrDefault(a => a.GetStatValue(stat) > 0f);

    /// <summary>Records that worn gear gets no bonus or penalty and no breakdown line from either liked belief.</summary>
    public static void CheckNeutralForBoth(BatchContext ctx, CaseScope c, Ideo ideo, Thing item, StatDef stat)
    {
        foreach (var belief in new[] { SelfMadeLiked, GleanerLiked })
        {
            var m = Measure(ctx, c, ideo, item, stat, belief);
            c.Step(Near(m.ratio, 1f) && OriginLine(m.explanation) == null, $"{belief}: {item.LabelShort} {stat.defName} unchanged (x{m.ratio:0.###}), no Gear origin line");
        }
        SetBelief(ctx, ideo, null);
    }

    /// <summary>A loot vest worn by the believer reads 5% lower for Self-made liked: the outside rule still applies.</summary>
    public static void CheckOutside(BatchContext ctx, CaseScope c, Ideo ideo, Thing item, string what)
    {
        var sharp = Stat("ArmorRating_Sharp");
        c.Step(Comp(item)?.mark == OriginMark.Unmarked && OriginOf(item) == Origin.Outside, $"{what} is unmarked and judged outside");
        var m = Measure(ctx, c, ideo, item, sharp, SelfMadeLiked);
        c.Step(m.without > 0f && Near(m.ratio, 0.95f), $"{what}: Self-made liked sharp armour x{m.ratio:0.###} (expected x0.95)");
        SetBelief(ctx, ideo, null);
    }
}

// Ticket 02, new game: a colony started through the player's new-game pages (Crashlanded, colonists and starting items in drop
// pods) ends up with every piece of starting gear neutral, while loot made afterwards is outside.
public sealed class NewGameGearBatch : MakersBatch
{
    private const string P = "makers.newgame.";
    private const string Pass = P + "pass-recorded", Starting = P + "starting-gear-neutral", Both = P + "starting-gear-fits-both",
        Loot = P + "later-loot-outside";

    public override string Id => "makers-newgame-gear";
    public override int RunAllOrder => 20;
    public override int SegmentCount => 1;
    // The real start drops colonists and starting items in pods that are still in the air when StartedNewGame runs; the
    // quickstart places them at once, so only the pages exercise that path.
    public override bool NewGamePages => true;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Pass, Levels.PlayerWorkflow, "after a start from the new-game pages, the existing-gear component has recorded its pass"),
        new PlannedCase(Starting, Levels.PlayerWorkflow, "once the drop pods land, every weapon and apparel item on the map and on the colonists is marked neutral"),
        new PlannedCase(Both, Levels.PlayerWorkflow, "a colonist's starting apparel gets no bonus, no penalty and no breakdown line for Self-made liked or Gleaner liked"),
        new PlannedCase(Loot, Levels.PlayerWorkflow, "a flak vest generated after the start is unmarked, outside, and 5% worse for Self-made liked"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        var landed = Wait.Until(() => map.mapPawns.FreeColonistsSpawned.Count >= 3, 2500);
        yield return landed;

        var c = ctx.Begin(Pass);
        var comp = ExistingGearKit.Component();
        c.Step(comp != null, "the game has the existing-gear component");
        c.Step(comp?.marked == true, "its pass is recorded as done");
        c.Conclude();

        c = ctx.Begin(Starting);
        c.Observe("landedAtTick", landed.TimedOut ? "never" : Find.TickManager.TicksGame);
        if (!Kit.Require(ctx, Starting, (!landed.TimedOut, "the colonists landed from their drop pods")))
        {
            ctx.Begin(Both).Blocked("the colonists never landed", Starting);
            ctx.Begin(Loot).Blocked("the colonists never landed", Starting);
            yield break;
        }
        var gear = ExistingGearKit.ColonyGear(map);
        var notNeutral = gear.Where(t => Comp(t).mark != OriginMark.Neutral).ToList();
        var worn = map.mapPawns.FreeColonistsSpawned.SelectMany(p => p.apparel.WornApparel).ToList();
        c.Observe("gear", gear.Count).Observe("worn", worn.Count).Observe("notNeutral", ExistingGearKit.Describe(notNeutral));
        c.Step(worn.Count > 0, $"the colonists wear {worn.Count} pieces of starting apparel");
        c.Step(gear.Count > worn.Count, $"there is starting gear besides what they wear ({gear.Count} items in all)");
        c.Step(notNeutral.Count == 0, $"every one of the {gear.Count} items is marked neutral");
        c.Conclude();

        c = ctx.Begin(Both);
        var believer = Believer(ctx);
        c.Subject(believer);
        var insulation = Stat("Insulation_Cold");
        var apparel = ExistingGearKit.WornWithInsulation(believer, insulation);
        if (Kit.Require(ctx, Both, (apparel != null, $"{believer.LabelShort} wears starting apparel with cold insulation")))
        {
            c.Observe("item", apparel.ThingID);
            c.Step(OriginOf(apparel) == Origin.Neutral, $"{apparel.LabelShort} is judged neutral");
            ExistingGearKit.CheckNeutralForBoth(ctx, c, believer.Ideo, apparel, insulation);
            c.Conclude();
        }

        c = ctx.Begin(Loot);
        c.Subject(believer);
        var loot = GearKit.Loot(ctx, "Apparel_FlakVest");
        Equip(believer, loot);
        ExistingGearKit.CheckOutside(ctx, c, believer.Ideo, loot, "the flak vest generated after the start");
        Unequip(believer, loot);
        loot.Destroy();
        c.Conclude();
    }
}

// Ticket 02, the mod joining a save. A save made without the mod is simulated in the quickstart: every mark is cleared and the
// existing-gear component is removed from the game before the runner saves, so the load sees no component, FillComponents
// builds a fresh one with its flag unset, and FinalizeInit runs the pass, as for a real pre-mod save.
public sealed class PreModSaveBatch : MakersBatch
{
    private const string P = "makers.premod.";
    private const string QuickStart = P + "quickstart-marked", Simulated = P + "save-without-mod", Marks = P + "load-marks-existing",
        KeepsOurs = P + "load-keeps-ours", Others = P + "load-skips-others", FitsBoth = P + "existing-fits-both", Once = P + "second-load-no-rerun";

    public override string Id => "makers-premod-save";
    public override int RunAllOrder => 21;
    public override int SegmentCount => 3;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(QuickStart, Levels.Mechanical, "the quickstart (also a new game) leaves every colony weapon and apparel item neutral and the pass recorded"),
        new PlannedCase(Simulated, Levels.Mechanical, "with marks cleared and the component removed, the save holds neither the component nor any origin mark"),
        new PlannedCase(Marks, Levels.Mechanical, "on loading that save, worn, wielded, carried and loose gear is marked neutral and the pass is recorded"),
        new PlannedCase(KeepsOurs, Levels.Mechanical, "a flak vest marked ours before the save is still ours after the pass"),
        new PlannedCase(Others, Levels.Mechanical, "loot carried by a visitor from another faction stays unmarked"),
        new PlannedCase(FitsBoth, Levels.Mechanical, "existing apparel is unchanged for Self-made liked and Gleaner liked, with no breakdown line"),
        new PlannedCase(Once, Levels.Mechanical, "after a second save and load, loot gained after the first load is still outside and 5% worse for Self-made liked"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var map = ctx.Map;
        if (index == 0)
        {
            var area = Kit.Area(ctx, 10, 6);
            yield return Wait.Ticks(1);
            var believer = Believer(ctx);
            SetBelief(ctx, believer.Ideo, null);

            var c = ctx.Begin(QuickStart);
            var gear = ExistingGearKit.ColonyGear(map);
            var notNeutral = gear.Where(t => Comp(t).mark != OriginMark.Neutral).ToList();
            c.Observe("gear", gear.Count).Observe("notNeutral", ExistingGearKit.Describe(notNeutral));
            c.Step(ExistingGearKit.Component()?.marked == true, "the existing-gear pass is recorded");
            c.Step(gear.Count > 0 && notNeutral.Count == 0, $"all {gear.Count} colony gear items are neutral");
            c.Conclude();

            // ---- Turn the quickstart into a save without the mod --------------------------------------------------------
            c = ctx.Begin(Simulated);
            c.Subject(believer);
            var loose = GearKit.Loot(ctx, "Apparel_FlakVest");
            GenSpawn.Spawn(loose, area.CenterCell, map);
            var carried = GearKit.Loot(ctx, "MeleeWeapon_Knife");
            believer.inventory.innerContainer.TryAdd(carried);
            var ours = Craft(ctx, "Make_Apparel_FlakVest", believer);
            GenSpawn.Spawn(ours, area.CenterCell + new IntVec3(2, 0, 0), map);
            ctx.Setup($"Developer spawned loot vest {loose.ThingID}, put loot knife {carried.ThingID} in {believer.LabelShort}'s inventory and spawned crafted vest {ours.ThingID}");

            var other = Find.FactionManager.AllFactions.FirstOrDefault(f => !f.IsPlayer && !f.def.hidden && f.def.humanlikeFaction && !f.HostileTo(Faction.OfPlayer));
            Pawn visitor = null;
            Thing visitorLoot = null;
            if (other != null)
            {
                visitor = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager, other, forceGenerateNewPawn: true, canGeneratePawnRelations: false));
                GenSpawn.Spawn(visitor, area.CenterCell + new IntVec3(-3, 0, 0), map);
                visitorLoot = GearKit.Loot(ctx, "Gun_Revolver");
                visitor.inventory.innerContainer.TryAdd(visitorLoot);
                ctx.Setup($"Developer spawned visitor {visitor.LabelShort} of {other.Name} carrying revolver {visitorLoot.ThingID}");
            }

            var wornItem = ExistingGearKit.WornWithInsulation(believer, Stat("Insulation_Cold"));
            int cleared = 0;
            foreach (var t in ExistingGearKit.ColonyGear(map))
                if (t != ours && Comp(t).mark != OriginMark.Unmarked) { Comp(t).mark = OriginMark.Unmarked; cleared++; }
            var component = ExistingGearKit.Component();
            Current.Game.components.Remove(component);
            ctx.Setup($"Developer cleared {cleared} neutral marks and removed the existing-gear component, as in a save made without the mod");

            c.Observe("cleared", cleared);
            c.Step(ExistingGearKit.Component() == null, "the game no longer has the existing-gear component");
            c.Step(ExistingGearKit.ColonyGear(map).All(t => t == ours || Comp(t).mark == OriginMark.Unmarked), "no colony gear but the crafted vest carries a mark");
            c.Step(Comp(ours)?.mark == OriginMark.Ours, "the crafted vest is marked ours");
            c.Conclude();

            ctx.Remember("believer", believer.thingIDNumber.ToString());
            ctx.Remember("loose", loose.thingIDNumber.ToString());
            ctx.Remember("carried", carried.thingIDNumber.ToString());
            ctx.Remember("ours", ours.thingIDNumber.ToString());
            if (wornItem != null) ctx.Remember("worn", wornItem.thingIDNumber.ToString());
            if (believer.equipment.Primary != null) ctx.Remember("wielded", believer.equipment.Primary.thingIDNumber.ToString());
            if (visitorLoot != null) ctx.Remember("visitorLoot", visitorLoot.thingIDNumber.ToString());
            yield return Wait.Reload();
            yield break;
        }

        if (index == 1)
        {
            var believer = ById(map, ctx.Recall("believer")) as Pawn;
            var loose = ById(map, ctx.Recall("loose"));
            var carried = ById(map, ctx.Recall("carried"));
            var ours = ById(map, ctx.Recall("ours"));
            var worn = ctx.Recall("worn") == null ? null : ById(map, ctx.Recall("worn"));
            var wielded = ctx.Recall("wielded") == null ? null : ById(map, ctx.Recall("wielded"));

            var c = ctx.Begin(Marks);
            if (believer == null || loose == null || carried == null || ours == null)
            {
                c.SetupFailed("a remembered pawn or item is missing after the load");
                foreach (var id in new[] { KeepsOurs, Others, FitsBoth }) ctx.Begin(id).Blocked("remembered objects missing after the load", Marks);
                yield break;
            }
            c.Subject(believer);
            var comp = ExistingGearKit.Component();
            var gear = ExistingGearKit.ColonyGear(map);
            var notNeutral = gear.Where(t => t != ours && Comp(t).mark != OriginMark.Neutral).ToList();
            c.Observe("gear", gear.Count).Observe("notNeutral", ExistingGearKit.Describe(notNeutral));
            c.Step(comp != null && comp.marked, "the load added the existing-gear component and its pass is recorded");
            c.Step(Comp(loose).mark == OriginMark.Neutral && OriginOf(loose) == Origin.Neutral, "the loot vest on the ground is now neutral");
            c.Step(Comp(carried).mark == OriginMark.Neutral, "the loot knife in a colonist's inventory is now neutral");
            if (worn != null) c.Step(Comp(worn).mark == OriginMark.Neutral, $"worn {worn.LabelShort} is now neutral");
            else c.Note("the believer wore nothing with cold insulation, so no worn item was remembered");
            if (wielded != null) c.Step(Comp(wielded).mark == OriginMark.Neutral, $"wielded {wielded.LabelShort} is now neutral");
            else c.Note("the believer wielded nothing");
            c.Step(notNeutral.Count == 0, $"every colony gear item but the crafted vest is neutral ({gear.Count} items)");
            c.Conclude();

            c = ctx.Begin(KeepsOurs);
            c.Step(Comp(ours).mark == OriginMark.Ours && OriginOf(ours) == Origin.Ours, "the crafted vest is still ours");
            c.Conclude();

            c = ctx.Begin(Others);
            var visitorLoot = ctx.Recall("visitorLoot") == null ? null : ById(map, ctx.Recall("visitorLoot"));
            if (ctx.Recall("visitorLoot") == null) c.EnvironmentUnavailable("no non-hostile humanlike faction for a visitor");
            else if (visitorLoot == null) c.SetupFailed("the visitor's revolver is missing after the load");
            else
            {
                var holder = (visitorLoot.ParentHolder as Pawn_InventoryTracker)?.pawn;
                c.Observe("holder", holder?.LabelShort ?? "none").Observe("holderFaction", holder?.Faction?.Name ?? "none");
                c.Step(holder != null && holder.Faction != Faction.OfPlayer, "the revolver is still in the visitor's inventory");
                c.Step(Comp(visitorLoot).mark == OriginMark.Unmarked && OriginOf(visitorLoot) == Origin.Outside, "the visitor's revolver is still unmarked (outside)");
                c.Conclude();
            }

            c = ctx.Begin(FitsBoth);
            c.Subject(believer);
            var insulation = Stat("Insulation_Cold");
            if (Kit.Require(ctx, FitsBoth, (worn is Apparel a && a.Wearer == believer, "the believer still wears the remembered apparel")))
            {
                ExistingGearKit.CheckNeutralForBoth(ctx, c, believer.Ideo, worn, insulation);
                c.Conclude();
            }

            var later = GearKit.Loot(ctx, "Apparel_FlakVest");
            Equip(believer, later);
            ctx.Setup($"{believer.LabelShort} put on loot vest {later.ThingID}, gained after the first load");
            ctx.Remember("later", later.thingIDNumber.ToString());
            yield return Wait.Reload();
            yield break;
        }

        if (index == 2)
        {
            var c = ctx.Begin(Once);
            var believer = ById(map, ctx.Recall("believer")) as Pawn;
            var later = ById(map, ctx.Recall("later"));
            if (believer == null || later == null) { c.SetupFailed("the believer or the later loot vest is missing (the first load failed, or the second lost them)"); yield break; }
            c.Subject(believer);
            c.Step(ExistingGearKit.Component()?.marked == true, "the pass is still recorded after the second load");
            ExistingGearKit.CheckOutside(ctx, c, believer.Ideo, later, "the vest gained after the first load");
            c.Conclude();
        }
    }
}
