using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.Events;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 07: the settings object the settings window fills. The window itself is drawn by hand; this batch sets the values the way an
// input box does (the Row setters) and checks that stats and thoughts follow at once. It never calls Write(), so the user's
// settings file is untouched, and it restores every value it changes.
public sealed class SettingsBatch : MakersBatch
{
    private const string P = "makers.settings.";
    private const string StatCase = P + "liked-bonus-changes-armour", Mood = P + "off-side-mood-changes-thought",
        Memory = P + "event-memory-follows-setting", Reset = P + "reset-restores-defaults";

    public override string Id => "makers-settings";
    public override int RunAllOrder => 70;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(StatCase, Levels.Mechanical, "liked bonus set to 10% and liked penalty to 20%: a crafted vest gives x1.10 sharp armour and a loot vest x0.80 for Self-made liked, with no reload"),
        new PlannedCase(Mood, Levels.Mechanical, "off-side mood set to -3 per item: two loot items give the thought -6 at its current stage"),
        new PlannedCase(Memory, Levels.Mechanical, "took-spoils memory set to 5 and applied: the thought def's stage reads +5"),
        new PlannedCase(Reset, Levels.Mechanical, "reset on a settings object with every row moved returns every row to the spec default"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var values = MakersAndTakersMod.Values;
        var sharp = Stat("ArmorRating_Sharp");
        var defaults = new OriginSettings();
        var saved = new Dictionary<string, float>();
        foreach (var row in MakersAndTakersSettings.Rows) saved[row.Key] = row.Get(values);

        try
        {
            // ---- A stat under non-default settings --------------------------------------------------------------------------
            var c = ctx.Begin(StatCase);
            c.Subject(believer);
            var crafted = Craft(ctx, "Make_Apparel_FlakVest", believer);
            var loot = Loot(ctx, "Apparel_FlakVest");
            values.likedBonus = 0.10f;
            values.likedPenalty = 0.20f;
            ctx.Setup("Developer set likedBonus 0.10 and likedPenalty 0.20 on the mod's settings object, restored after the batch");
            c.Expect("craftedRatio", 1.10f).Expect("lootRatio", 0.80f);
            Equip(believer, crafted);
            var m = Measure(ctx, c, ideo, crafted, sharp, SelfMadeLiked);
            c.Step(m.without > 0f && Near(m.ratio, 1.10f), "the crafted vest gives 10% more sharp armour");
            Unequip(believer, crafted);
            Equip(believer, loot);
            m = Measure(ctx, c, ideo, loot, sharp, SelfMadeLiked);
            c.Step(m.without > 0f && Near(m.ratio, 0.80f), "the loot vest gives 20% less sharp armour");
            Unequip(believer, loot);
            c.Conclude();

            // ---- A thought under non-default settings -----------------------------------------------------------------------
            c = ctx.Begin(Mood);
            c.Subject(believer);
            foreach (var apparel in believer.apparel.WornApparel.ToList()) believer.apparel.Remove(apparel);
            if (believer.equipment.Primary != null) believer.equipment.Remove(believer.equipment.Primary);
            values.offSideMoodPerItem = -3f;
            ctx.Setup($"Developer stripped {believer.LabelShort} and set offSideMoodPerItem -3");
            SetBelief(ctx, ideo, SelfMadeLoved);
            Equip(believer, Loot(ctx, "Apparel_FlakVest"));
            Equip(believer, Loot(ctx, "Apparel_FlakPants"));
            believer.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
            var thoughts = new List<Thought>();
            believer.needs.mood.thoughts.situational.AppendMoodThoughts(thoughts);
            var off = thoughts.FirstOrDefault(t => t.def.defName == "GearOrigin_SelfMade_OffSide");
            c.Expect("mood", -6f);
            if (Kit.Require(ctx, Mood, (off != null, "the off-side thought is active")))
            {
                c.Observe("stage", off.CurStageIndex + 1).Observe("mood", off.MoodOffset());
                c.Step(off.CurStageIndex == 1 && Near(off.MoodOffset(), -6f), "two off-side items at -3 each: stage 2, mood -6");
                c.Conclude();
            }
            SetBelief(ctx, ideo, null);

            // ---- An event memory --------------------------------------------------------------------------------------------
            c = ctx.Begin(Memory);
            c.Subject(believer);
            var spoils = DefDatabase<ThoughtDef>.GetNamedSilentFail(GearEvents.TookSpoilsThought);
            if (Kit.Require(ctx, Memory, (spoils != null && spoils.stages.Count > 0, "the took-spoils thought def has a stage")))
            {
                values.tookSpoilsMemory = 5f;
                GearEvents.ApplySettings(values);
                ctx.Setup("Developer set tookSpoilsMemory 5 and ran GearEvents.ApplySettings");
                c.Expect("stageMood", 5f).Observe("stageMood", spoils.stages[0].baseMoodEffect);
                c.Step(Near(spoils.stages[0].baseMoodEffect, 5f), "the thought's stage reads +5");
                c.Conclude();
            }

            // ---- Reset ------------------------------------------------------------------------------------------------------
            c = ctx.Begin(Reset);
            var scratch = new MakersAndTakersSettings();
            foreach (var row in MakersAndTakersSettings.Rows) row.Set(scratch.values, row.Max);
            scratch.ResetToDefaults();
            var wrong = MakersAndTakersSettings.Rows.Where(r => !Near(r.Get(scratch.values), r.Get(defaults))).Select(r => r.Key).ToList();
            c.Observe("rowsNotAtDefault", string.Join(",", wrong));
            c.Step(wrong.Count == 0, $"all {MakersAndTakersSettings.Rows.Count} rows are back at their defaults");
            c.Conclude();
        }
        finally
        {
            foreach (var row in MakersAndTakersSettings.Rows) row.Set(values, saved[row.Key]);
            GearEvents.ApplySettings(values);
            SetBelief(ctx, ideo, null);
        }
    }

}
