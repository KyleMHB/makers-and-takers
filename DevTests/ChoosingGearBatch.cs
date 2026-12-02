using System;
using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 06: apparel choice and the apparel policy filters. Apparel choice is read through the same call the optimise-apparel
// job giver scores with (JobGiver_OptimizeApparel.ApparelScoreRaw), so the Harmony patch that tells the comp which pawn is
// choosing is exercised. Both parkas share stuff, quality and hit points, so any score difference is the origin offset.
public sealed class ChoosingGearBatch : MakersBatch
{
    private const string P = "makers.choosing.";
    private const string Canary = P + "canary", SelfMade = P + "selfmade-prefers-crafted", Gleaner = P + "gleaner-prefers-loot",
        NoPrecept = P + "no-precept-unaffected", Neutral = P + "neutral-no-offset", Loved = P + "loved-offset-larger",
        OutsideFilter = P + "filter-outside-keeps-neutral", ColonyFilter = P + "filter-colony-made", FilterListed = P + "filters-in-apparel-category",
        Inspect = P + "inspect-line", ScoreClears = P + "scoring-pawn-cleared";

    public override string Id => "makers-choosing";
    public override int RunAllOrder => 60;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Canary, Levels.Mechanical, "both filters exist under Apparel, a crafted and a looted parka share quality and hit points, and the scoring patch is applied"),
        new PlannedCase(SelfMade, Levels.Mechanical, "Self-made liked: the crafted parka scores 0.3 above where it would with no precept and the loot parka 0.3 below, so the crafted one wins"),
        new PlannedCase(Gleaner, Levels.Mechanical, "Gleaner liked: the loot parka scores 0.3 higher than the crafted one"),
        new PlannedCase(NoPrecept, Levels.Mechanical, "no Gear origin precept: both parkas score the same"),
        new PlannedCase(Neutral, Levels.Mechanical, "a neutral parka (marked neutral) scores the same as with no precept, for Self-made and Gleaner"),
        new PlannedCase(Loved, Levels.Mechanical, "Self-made loved: offsets are +0.5 and -0.5 (skipped when the loved precepts are not loaded)"),
        new PlannedCase(OutsideFilter, Levels.Mechanical, "with 'from outside the colony' disallowed, a policy filter rejects the loot parka and keeps the crafted, neutral and uncraftable apparel (and a relic parka when one can be made)"),
        new PlannedCase(ColonyFilter, Levels.Mechanical, "with 'colony-made' disallowed, a policy filter rejects the crafted parka and keeps loot and neutral"),
        new PlannedCase(FilterListed, Levels.Mechanical, "both filters are child special filters of the Apparel category, which the policy dialog lists"),
        new PlannedCase(Inspect, Levels.Mechanical, "unworn crafted, loot and neutral apparel and weapons say colony-made, made outside the colony or neutral; worn gear has no such line"),
        new PlannedCase(ScoreClears, Levels.Mechanical, "after a score the comp has no scoring pawn, so a read outside the job giver returns zero"),
    };

    private static float Score(Pawn pawn, Apparel ap) => JobGiver_OptimizeApparel.ApparelScoreRaw(pawn, ap);

    private static ThingFilter PolicyWithout(SpecialThingFilterDef disallowed)
    {
        var filter = new ThingFilter();
        filter.SetAllowAll(null);
        filter.SetAllow(disallowed, false);
        return filter;
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var area = Kit.Area(ctx, 14, 10);
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var outsideDef = DefDatabase<SpecialThingFilterDef>.GetNamedSilentFail("MakersAndTakers_AllowFromOutsideApparel");
        var colonyDef = DefDatabase<SpecialThingFilterDef>.GetNamedSilentFail("MakersAndTakers_AllowColonyMadeApparel");

        // ---- Canary ----------------------------------------------------------------------------------------------------
        var c = ctx.Begin(Canary);
        c.Subject(believer);
        SetBelief(ctx, ideo, null);
        var crafted = (Apparel)Craft(ctx, "Make_Apparel_Parka", believer);
        var loot = (Apparel)Loot(ctx, "Apparel_Parka");
        var neutral = (Apparel)Loot(ctx, "Apparel_Parka");
        // Same quality and hit points, so the base score is identical and only the origin offset can differ.
        foreach (var a in new[] { crafted, loot, neutral })
        {
            a.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            a.HitPoints = a.MaxHitPoints;
        }
        Comp(neutral).mark = OriginMark.Neutral;
        ctx.Setup($"Developer set {crafted.ThingID}, {loot.ThingID} and {neutral.ThingID} (parkas) to normal quality and full hit points; marked {neutral.ThingID} neutral");
        c.Observe("crafted", crafted.ThingID).Observe("loot", loot.ThingID).Observe("neutral", neutral.ThingID);
        c.Step(outsideDef != null && colonyDef != null, "both special filter defs loaded");
        c.Step(OriginOf(crafted) == Origin.Ours && OriginOf(loot) == Origin.Outside && OriginOf(neutral) == Origin.Neutral, "the parkas are ours, outside and neutral");
        c.Step(crafted.Stuff == loot.Stuff, $"both parkas are made of {crafted.Stuff?.defName}");
        c.Step(Near(Score(believer, crafted), Score(believer, loot)), "with no precept the two parkas score the same");
        c.Step(HarmonyLib.Harmony.GetAllPatchedMethods().Any(m => m.Name == nameof(JobGiver_OptimizeApparel.ApparelScoreRaw)),
            "ApparelScoreRaw is patched");
        c.Conclude();
        if (outsideDef == null || colonyDef == null)
        {
            Kit.SkipRemaining(ctx, this, "special filter defs missing", CoverageReasons.SetupFailed);
            yield break;
        }

        // ---- Self-made -------------------------------------------------------------------------------------------------
        c = ctx.Begin(SelfMade);
        c.Subject(believer);
        float baseCrafted = Score(believer, crafted), baseLoot = Score(believer, loot), baseNeutral = Score(believer, neutral);
        SetBelief(ctx, ideo, SelfMadeLiked);
        float sc = Score(believer, crafted), sl = Score(believer, loot);
        c.Observe("base.crafted", baseCrafted).Observe("base.loot", baseLoot).Observe("selfmade.crafted", sc).Observe("selfmade.loot", sl);
        c.Expect("crafted - base", 0.3f).Expect("loot - base", -0.3f);
        c.Step(Near(sc - baseCrafted, 0.3f), "the crafted parka scores 0.3 above its no-precept score");
        c.Step(Near(sl - baseLoot, -0.3f), "the loot parka scores 0.3 below its no-precept score");
        c.Step(sc > sl, "the crafted parka outscores the loot parka, so a Self-made colonist picks it");
        c.Conclude();

        // ---- Gleaner ---------------------------------------------------------------------------------------------------
        c = ctx.Begin(Gleaner);
        c.Subject(believer);
        SetBelief(ctx, ideo, GleanerLiked);
        float gc = Score(believer, crafted), gl = Score(believer, loot);
        c.Observe("gleaner.crafted", gc).Observe("gleaner.loot", gl);
        c.Step(Near(gc - baseCrafted, -0.3f) && Near(gl - baseLoot, 0.3f), "crafted is 0.3 below, loot 0.3 above");
        c.Step(gl > gc, "the loot parka outscores the crafted parka, so a Gleaner colonist picks it");
        c.Conclude();

        // ---- No precept ------------------------------------------------------------------------------------------------
        c = ctx.Begin(NoPrecept);
        c.Subject(believer);
        SetBelief(ctx, ideo, null);
        c.Step(Near(Score(believer, crafted), baseCrafted) && Near(Score(believer, loot), baseLoot), "scores return to their no-precept values");
        c.Step(Near(baseCrafted, baseLoot), "the crafted and loot parkas score the same");
        c.Conclude();

        // ---- Neutral ---------------------------------------------------------------------------------------------------
        c = ctx.Begin(Neutral);
        c.Subject(believer);
        foreach (var belief in new[] { SelfMadeLiked, GleanerLiked })
        {
            SetBelief(ctx, ideo, belief);
            float s = Score(believer, neutral);
            c.Observe(belief + ".neutral", s);
            c.Step(Near(s, baseNeutral), $"{belief}: the neutral parka's score is unchanged");
        }
        SetBelief(ctx, ideo, null);
        c.Conclude();

        // ---- Loved -----------------------------------------------------------------------------------------------------
        c = ctx.Begin(Loved);
        c.Subject(believer);
        if (DefDatabase<PreceptDef>.GetNamedSilentFail(SelfMadeLoved) == null) c.EnvironmentUnavailable("the loved precepts are not loaded yet (ticket 03)");
        else
        {
            SetBelief(ctx, ideo, SelfMadeLoved);
            c.Step(Near(Score(believer, crafted) - baseCrafted, 0.5f) && Near(Score(believer, loot) - baseLoot, -0.5f), "Self-made loved: +0.5 for crafted, -0.5 for loot");
            SetBelief(ctx, ideo, null);
            c.Conclude();
        }

        // ---- Outside filter --------------------------------------------------------------------------------------------
        c = ctx.Begin(OutsideFilter);
        c.Subject(believer);
        var uncraftableDef = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d =>
            d.IsApparel && !d.MadeFromStuff && d.GetCompProperties<CompProperties_GearOrigin>()?.craftable == false && d.apparel?.PawnCanWear(believer) != null);
        Apparel uncraftable = uncraftableDef == null ? null : (Apparel)ThingMaker.MakeThing(uncraftableDef);
        var outside = PolicyWithout(outsideDef);
        c.Step(!outside.Allows(loot), "the loot parka is rejected");
        c.Step(outside.Allows(crafted), "the crafted parka is allowed");
        c.Step(outside.Allows(neutral), "the starting-gear (neutral-marked) parka is allowed");
        if (uncraftable != null) c.Step(outside.Allows(uncraftable), $"{uncraftableDef.defName}, which no recipe makes, is allowed");
        else c.Note("no uncraftable apparel def found; step skipped");
        // A relic apparel is neutral however it is marked. Not every game has a relic apparel precept to hand, so this tries.
        try
        {
            var relicPrecept = (Precept_Relic)PreceptMaker.MakePrecept(PreceptDefOf.IdeoRelic);
            ideo.AddPrecept(relicPrecept, init: true);
            relicPrecept.ThingDef = Kit.Def("Apparel_Parka");
            var relic = relicPrecept.GenerateRelic();
            ctx.Setup($"Developer added a parka relic precept to {ideo.name} and generated the relic {relic.ThingID}");
            c.Step(OriginOf(relic) == Origin.Neutral && outside.Allows(relic), "a relic parka is neutral and allowed");
        }
        catch (Exception e)
        {
            c.Note("relic parka not made: " + e.GetType().Name + " " + e.Message);
        }
        c.Observe("outside.loot", outside.Allows(loot)).Observe("outside.crafted", outside.Allows(crafted));
        c.Conclude();

        // ---- Colony filter ---------------------------------------------------------------------------------------------
        c = ctx.Begin(ColonyFilter);
        c.Subject(believer);
        var colony = PolicyWithout(colonyDef);
        c.Step(!colony.Allows(crafted), "the crafted parka is rejected");
        c.Step(colony.Allows(loot), "the loot parka is allowed");
        c.Step(colony.Allows(neutral), "the neutral parka is allowed");
        c.Conclude();

        // ---- Filters listed --------------------------------------------------------------------------------------------
        c = ctx.Begin(FilterListed);
        var apparelCat = ThingCategoryDefOf.Apparel;
        c.Step(apparelCat.DescendantSpecialThingFilterDefs.Contains(outsideDef) || apparelCat.childSpecialFilters.Contains(outsideDef), "'from outside the colony' is under Apparel");
        c.Step(apparelCat.DescendantSpecialThingFilterDefs.Contains(colonyDef) || apparelCat.childSpecialFilters.Contains(colonyDef), "'colony-made' is under Apparel");
        c.Step(outsideDef.Worker.CanEverMatch(loot.def) && colonyDef.Worker.CanEverMatch(loot.def), "both can match parkas");
        c.Conclude();

        // ---- Inspect line ----------------------------------------------------------------------------------------------
        c = ctx.Begin(Inspect);
        c.Subject(believer);
        var cell = area.CenterCell;
        foreach (var a in new Thing[] { crafted, loot, neutral })
            GenSpawn.Spawn(a, cell, ctx.Map, WipeMode.Vanish);
        ctx.Setup($"Developer spawned the three parkas on the floor at {cell}");
        string Line(Thing t) => t.GetInspectString();
        c.Observe("crafted", Line(crafted)).Observe("loot", Line(loot)).Observe("neutral", Line(neutral));
        c.Step(Line(crafted).IndexOf("Gear origin: colony-made", System.StringComparison.OrdinalIgnoreCase) >= 0, "the crafted parka says colony-made");
        c.Step(Line(loot).IndexOf("Gear origin: made outside the colony", System.StringComparison.OrdinalIgnoreCase) >= 0, "the loot parka says made outside the colony");
        c.Step(Line(neutral).IndexOf("Gear origin: neutral", System.StringComparison.OrdinalIgnoreCase) >= 0, "the neutral parka says neutral");
        var rifle = Loot(ctx, "Gun_AssaultRifle");
        GenSpawn.Spawn(rifle, cell, ctx.Map, WipeMode.Vanish);
        c.Step(Line(rifle).IndexOf("Gear origin: made outside the colony", System.StringComparison.OrdinalIgnoreCase) >= 0, "an unworn loot rifle says made outside the colony");
        c.Observe("rifle", Line(rifle));
        crafted.DeSpawn();
        Equip(believer, crafted);
        c.Step(!Line(crafted).Contains("Gear origin:"), "a worn parka has no inspect line (its stat breakdown has one)");
        Unequip(believer, crafted);
        c.Conclude();

        // ---- Scoring pawn cleared --------------------------------------------------------------------------------------
        c = ctx.Begin(ScoreClears);
        SetBelief(ctx, ideo, SelfMadeLiked);
        Score(believer, crafted);
        c.Step(crafted.GetSpecialApparelScoreOffset() == 0f, "with no job giver scoring, the comp offset is zero");
        SetBelief(ctx, ideo, null);
        c.Conclude();
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.0005f;
}
