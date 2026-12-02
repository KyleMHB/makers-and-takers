using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 04: the loved levels' mood thoughts. Expected values are the spec's defaults: -2 mood per off-side item up to five,
// +4 when everything worn and wielded fits. "Stage 2" in the ticket is two off-side items, which is stage index 1.
public sealed class GearMoodBatch : MakersBatch
{
    private const string P = "makers.mood.";
    private const string Defs = P + "defs-wired", TwoOffSide = P + "two-offside-stage-2", SixOffSide = P + "six-offside-caps-at-5",
        AllFit = P + "all-fit-bonus", Bare = P + "bare-pawn-neither", Liked = P + "liked-neither", Gleaner = P + "gleaner-mirrors",
        Settings = P + "values-from-settings", Mixed = P + "one-offside-blocks-bonus";

    private const string OffSideSelf = "GearOrigin_SelfMade_OffSide", AllFitSelf = "GearOrigin_SelfMade_AllFit",
        OffSideGleaner = "GearOrigin_Gleaner_OffSide", AllFitGleaner = "GearOrigin_Gleaner_AllFit";

    public override string Id => "makers-mood";
    public override int RunAllOrder => 40;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Defs, Levels.Mechanical, "each loved precept carries a situational comp for its off-side thought and its all-fit thought"),
        new PlannedCase(TwoOffSide, Levels.Mechanical, "Self-made loved, two loot items worn: the off-side thought is at stage 2 (-4 mood) and its label names one of them"),
        new PlannedCase(SixOffSide, Levels.Mechanical, "Self-made loved, five loot apparel and a loot rifle: the thought stays at stage 5 (-10 mood)"),
        new PlannedCase(AllFit, Levels.Mechanical, "Self-made loved in a crafted vest and a neutral helmet: the all-fit thought (+4) and no off-side thought"),
        new PlannedCase(Mixed, Levels.Mechanical, "a crafted vest, a neutral helmet and one loot helmet swapped in: the off-side thought at stage 1 and no all-fit thought"),
        new PlannedCase(Bare, Levels.Mechanical, "a naked, unarmed loved pawn has neither thought"),
        new PlannedCase(Liked, Levels.Mechanical, "Self-made liked with two loot items and with only crafted gear: neither thought"),
        new PlannedCase(Gleaner, Levels.Mechanical, "Gleaner loved reverses it: crafted items are off-side, loot items give the all-fit bonus"),
        new PlannedCase(Settings, Levels.Mechanical, "the mood comes from the settings object: changed values change the thoughts' offset"),
    };

    private static readonly string[] LootApparel = { "Apparel_FlakVest", "Apparel_FlakPants", "Apparel_SimpleHelmet", "Apparel_BasicShirt", "Apparel_Pants" };

    /// <summary>The pawn's current gear mood thoughts, forced to recompute first.</summary>
    private static Dictionary<string, Thought> Active(Pawn pawn)
    {
        pawn.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
        var all = new List<Thought>();
        pawn.needs.mood.thoughts.situational.AppendMoodThoughts(all);
        return all.Where(t => t.def.defName.StartsWith("GearOrigin_")).ToDictionary(t => t.def.defName);
    }

    private static string Describe(Dictionary<string, Thought> thoughts) =>
        thoughts.Count == 0 ? "none" : string.Join("; ", thoughts.Values.Select(t => $"{t.def.defName} stage {t.CurStageIndex + 1} '{t.LabelCap}' mood {t.MoodOffset():0.##}"));

    private static void Strip(BatchContext ctx, Pawn pawn)
    {
        foreach (var apparel in pawn.apparel.WornApparel.ToList()) pawn.apparel.Remove(apparel);
        if (pawn.equipment.Primary != null) pawn.equipment.Remove(pawn.equipment.Primary);
        ctx.Setup($"Developer removed all apparel and weapons from {pawn.LabelShort}");
    }

    private static List<Thing> LootItems(BatchContext ctx, int apparelCount, bool rifle)
    {
        var items = LootApparel.Take(apparelCount).Select(d => Loot(ctx, d)).ToList();
        if (rifle) items.Add(Loot(ctx, "Gun_AssaultRifle"));
        return items;
    }

    private static void Wear(Pawn pawn, IEnumerable<Thing> items)
    {
        foreach (var item in items) Equip(pawn, item);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var values = MakersAndTakersMod.Values;

        // ---- Defs -------------------------------------------------------------------------------------------------------
        var c = ctx.Begin(Defs);
        c.Subject(believer);
        foreach (var (precept, off, fit) in new[] { (SelfMadeLoved, OffSideSelf, AllFitSelf), (GleanerLoved, OffSideGleaner, AllFitGleaner) })
        {
            var def = DefDatabase<PreceptDef>.GetNamedSilentFail(precept);
            var thoughts = def?.comps.OfType<PreceptComp_SituationalThought>().Select(t => t.thought?.defName).ToList() ?? new List<string>();
            c.Step(thoughts.Contains(off) && thoughts.Contains(fit), $"{precept} carries the off-side and all-fit thoughts");
            var offDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(off);
            c.Step(offDef != null && offDef.stages.Count == 5, $"{off} has five stages");
        }
        c.Conclude();

        Strip(ctx, believer);
        SetBelief(ctx, ideo, SelfMadeLoved);

        // ---- Two off-side items ------------------------------------------------------------------------------------------
        c = ctx.Begin(TwoOffSide);
        c.Subject(believer);
        var two = LootItems(ctx, 2, false);
        Wear(believer, two);
        var active = Active(believer);
        c.Observe("thoughts", Describe(active));
        c.Expect("stage", 2).Expect("mood", -4f);
        if (Kit.Require(ctx, TwoOffSide, (active.ContainsKey(OffSideSelf), "the off-side thought is active")))
        {
            var t = active[OffSideSelf];
            c.Step(t.CurStageIndex == 1, "the thought is at stage 2");
            c.Step(Near(t.MoodOffset(), -4f), "the mood is -4");
            c.Step(two.Any(i => t.LabelCap.ToString().IndexOf(i.def.label, System.StringComparison.OrdinalIgnoreCase) >= 0), "the label names one of the two items");
            c.Step(!active.ContainsKey(AllFitSelf), "no all-fit thought");
            c.Conclude();
        }

        // ---- Six off-side items ------------------------------------------------------------------------------------------
        c = ctx.Begin(SixOffSide);
        c.Subject(believer);
        Strip(ctx, believer);
        // Candidates that may share slots: wear them in turn and keep going until five stay on.
        foreach (var def in new[] { "Apparel_FlakVest", "Apparel_FlakPants", "Apparel_SimpleHelmet", "Apparel_BasicShirt", "Apparel_Pants", "Apparel_Duster", "Apparel_CowboyHat", "Apparel_Parka" })
        {
            if (believer.apparel.WornApparel.Count >= 5) break;
            Equip(believer, Loot(ctx, def));
        }
        Equip(believer, Loot(ctx, "Gun_AssaultRifle"));
        active = Active(believer);
        c.Observe("thoughts", Describe(active)).Observe("wornApparel", believer.apparel.WornApparel.Count).Observe("weapon", believer.equipment.Primary?.def.defName ?? "none");
        if (Kit.Require(ctx, SixOffSide, (believer.apparel.WornApparel.Count + (believer.equipment.Primary != null ? 1 : 0) == 6, "the pawn wears five apparel and wields a rifle"),
                (active.ContainsKey(OffSideSelf), "the off-side thought is active")))
        {
            c.Expect("stage", 5).Expect("mood", -10f);
            c.Step(active[OffSideSelf].CurStageIndex == 4, "six off-side items stay at stage 5");
            c.Step(Near(active[OffSideSelf].MoodOffset(), -10f), "the mood is -10");
            c.Conclude();
        }

        // ---- All fit -----------------------------------------------------------------------------------------------------
        c = ctx.Begin(AllFit);
        c.Subject(believer);
        Strip(ctx, believer);
        var crafted = Craft(ctx, "Make_Apparel_FlakVest", believer);
        var neutral = Loot(ctx, "Apparel_SimpleHelmet");
        Comp(neutral).mark = OriginMark.Neutral;
        Wear(believer, new[] { crafted, neutral });
        active = Active(believer);
        c.Observe("thoughts", Describe(active));
        c.Expect("mood", 4f);
        if (Kit.Require(ctx, AllFit, (Comp(crafted)?.mark == OriginMark.Ours, "the vest is marked ours")))
        {
            c.Step(active.ContainsKey(AllFitSelf) && Near(active[AllFitSelf].MoodOffset(), 4f), "the all-fit thought gives +4");
            c.Step(!active.ContainsKey(OffSideSelf), "no off-side thought");
            c.Conclude();
        }

        // ---- One off-side item blocks the bonus --------------------------------------------------------------------------
        c = ctx.Begin(Mixed);
        c.Subject(believer);
        Equip(believer, Loot(ctx, "Apparel_SimpleHelmet"));
        active = Active(believer);
        c.Observe("thoughts", Describe(active));
        c.Step(active.ContainsKey(OffSideSelf) && active[OffSideSelf].CurStageIndex == 0 && Near(active[OffSideSelf].MoodOffset(), -2f), "one loot helmet gives stage 1 (-2)");
        c.Step(!active.ContainsKey(AllFitSelf), "the all-fit bonus is gone");
        c.Conclude();

        // ---- Bare pawn ---------------------------------------------------------------------------------------------------
        c = ctx.Begin(Bare);
        c.Subject(believer);
        Strip(ctx, believer);
        active = Active(believer);
        c.Observe("thoughts", Describe(active));
        c.Step(active.Count == 0, "a naked, unarmed pawn has neither thought");
        c.Conclude();

        // ---- Liked --------------------------------------------------------------------------------------------------------
        c = ctx.Begin(Liked);
        c.Subject(believer);
        SetBelief(ctx, ideo, SelfMadeLiked);
        Wear(believer, LootItems(ctx, 2, false));
        active = Active(believer);
        c.Observe("withLoot", Describe(active));
        c.Step(active.Count == 0, "Self-made liked with two loot items: no gear thought");
        Strip(ctx, believer);
        Wear(believer, new[] { Craft(ctx, "Make_Apparel_FlakVest", believer) });
        active = Active(believer);
        c.Observe("withCrafted", Describe(active));
        c.Step(active.Count == 0, "Self-made liked in crafted gear: no gear thought");
        c.Conclude();

        // ---- Gleaner -----------------------------------------------------------------------------------------------------
        c = ctx.Begin(Gleaner);
        c.Subject(believer);
        SetBelief(ctx, ideo, GleanerLoved);
        Strip(ctx, believer);
        Wear(believer, new[] { Craft(ctx, "Make_Apparel_FlakVest", believer), Craft(ctx, "Make_Apparel_FlakPants", believer) });
        active = Active(believer);
        c.Observe("withCrafted", Describe(active));
        c.Step(active.ContainsKey(OffSideGleaner) && active[OffSideGleaner].CurStageIndex == 1 && Near(active[OffSideGleaner].MoodOffset(), -4f),
            "two crafted items: off-side stage 2 (-4)");
        c.Step(active.Count == 1, "only the off-side thought");
        Strip(ctx, believer);
        Wear(believer, LootItems(ctx, 2, false));
        active = Active(believer);
        c.Observe("withLoot", Describe(active));
        c.Step(active.ContainsKey(AllFitGleaner) && Near(active[AllFitGleaner].MoodOffset(), 4f) && active.Count == 1, "two loot items: the all-fit bonus only");
        c.Conclude();

        // ---- Settings ----------------------------------------------------------------------------------------------------
        c = ctx.Begin(Settings);
        c.Subject(believer);
        float savedPerItem = values.offSideMoodPerItem, savedFit = values.allFitMood;
        try
        {
            values.offSideMoodPerItem = -3f;
            values.allFitMood = 7f;
            ctx.Setup("Developer set offSideMoodPerItem -3 and allFitMood 7 on the mod's settings object, restored after the case");
            SetBelief(ctx, ideo, SelfMadeLoved);
            Strip(ctx, believer);
            Wear(believer, LootItems(ctx, 2, false));
            active = Active(believer);
            c.Observe("offSide", Describe(active));
            c.Step(active.ContainsKey(OffSideSelf) && Near(active[OffSideSelf].MoodOffset(), -6f), "two off-side items at -3 each give -6");
            Strip(ctx, believer);
            Wear(believer, new[] { Craft(ctx, "Make_Apparel_FlakVest", believer) });
            active = Active(believer);
            c.Observe("allFit", Describe(active));
            c.Step(active.ContainsKey(AllFitSelf) && Near(active[AllFitSelf].MoodOffset(), 7f), "the all-fit thought gives +7");
        }
        finally
        {
            values.offSideMoodPerItem = savedPerItem;
            values.allFitMood = savedFit;
        }
        SetBelief(ctx, ideo, null);
        c.Conclude();
    }
}
