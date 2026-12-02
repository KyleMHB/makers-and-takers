using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 03: the memes and the loved levels. Expected values are the spec's defaults: loved +15% for fitting gear, -10% for
// off-side gear. Each stat value is the same item on the same pawn with the belief against without it.
public sealed class LovedLevelsBatch : MakersBatch
{
    private const string P = "makers.loved.";
    private const string Defs = P + "defs-wired", Editor = P + "editor-rules", SelfMadeCrafted = P + "selfmade-crafted-bonus",
        SelfMadeLoot = P + "selfmade-loot-penalty", Gleaner = P + "gleaner-reverse", Weapon = P + "weapon-accuracy";

    public override string Id => "makers-loved";
    public override int RunAllOrder => 20;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Defs, Levels.Mechanical, "both memes and both loved precepts exist; each loved precept requires its meme, each meme requires its loved precept, and the memes share an exclusion tag"),
        new PlannedCase(Editor, Levels.Mechanical, "the ideoligion's own validation: a loved level needs its meme, either side's precepts are refused under the other meme, and the memes exclude each other"),
        new PlannedCase(SelfMadeCrafted, Levels.Mechanical, "Self-made loved: a crafted flak vest gives x1.15 sharp armour with a Gear origin line"),
        new PlannedCase(SelfMadeLoot, Levels.Mechanical, "Self-made loved: a loot flak vest gives x0.90 sharp armour with a Gear origin line"),
        new PlannedCase(Gleaner, Levels.Mechanical, "Gleaner loved reverses both: crafted x0.90, loot x1.15"),
        new PlannedCase(Weapon, Levels.Mechanical, "a wielded loot assault rifle: medium accuracy x0.90 for Self-made loved, x1.15 for Gleaner loved"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        var sharp = Stat("ArmorRating_Sharp");
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;

        var selfMeme = DefDatabase<MemeDef>.GetNamedSilentFail("GearOrigin_SelfMade");
        var gleanMeme = DefDatabase<MemeDef>.GetNamedSilentFail("GearOrigin_Gleaner");
        var selfLoved = DefDatabase<PreceptDef>.GetNamedSilentFail(SelfMadeLoved);
        var gleanLoved = DefDatabase<PreceptDef>.GetNamedSilentFail(GleanerLoved);
        var selfLiked = DefDatabase<PreceptDef>.GetNamedSilentFail(SelfMadeLiked);
        var gleanLiked = DefDatabase<PreceptDef>.GetNamedSilentFail(GleanerLiked);

        // ---- Defs -------------------------------------------------------------------------------------------------------
        var c = ctx.Begin(Defs);
        c.Subject(believer);
        bool present = selfMeme != null && gleanMeme != null && selfLoved != null && gleanLoved != null;
        c.Step(present, "both memes and both loved precepts are loaded");
        if (present)
        {
            c.Step(selfLoved.requiredMemes.SequenceEqual(new[] { selfMeme }) && gleanLoved.requiredMemes.SequenceEqual(new[] { gleanMeme }),
                "each loved precept requires its own meme");
            c.Step(selfMeme.requireOne?.Any(l => l.Contains(selfLoved)) == true && gleanMeme.requireOne?.Any(l => l.Contains(gleanLoved)) == true,
                "each meme requires its loved precept");
            c.Step(selfMeme.exclusionTags.Intersect(gleanMeme.exclusionTags).Any(), "the memes share an exclusion tag");
            c.Step(selfLiked.conflictingMemes.Contains(gleanMeme) && gleanLiked.conflictingMemes.Contains(selfMeme)
                   && selfLoved.conflictingMemes.Contains(gleanMeme) && gleanLoved.conflictingMemes.Contains(selfMeme),
                "each side's precepts list the other side's meme as conflicting");
            c.Step(selfLiked.requiredMemes.NullOrEmpty() && gleanLiked.requiredMemes.NullOrEmpty(), "the liked levels need no meme");
        }
        c.Conclude();
        if (!present) yield break;

        // ---- Editor rules ------------------------------------------------------------------------------------------------
        c = ctx.Begin(Editor);
        c.Subject(believer);
        var savedMemes = ideo.memes.ToList();
        bool Accepts(PreceptDef def) => ideo.foundation.CanAdd(def, checkDuplicates: false).Accepted;
        void Memes(params MemeDef[] memes)
        {
            ideo.memes.Clear();
            ideo.memes.AddRange(memes);
        }
        try
        {
            Memes();
            c.Step(!Accepts(selfLoved) && !Accepts(gleanLoved), "with neither meme, neither loved level is offered");
            c.Step(Accepts(selfLiked) && Accepts(gleanLiked), "with neither meme, the liked levels are offered");
            Memes(selfMeme);
            c.Step(Accepts(selfLoved) && !Accepts(gleanLoved), "with Self-made, Self-made loved is offered and Gleaner loved is not");
            c.Step(Accepts(selfLiked) && !Accepts(gleanLiked), "with Self-made, Self-made liked is offered and Gleaner liked is not");
            c.Step(ideo.PreceptIsRequired(selfLoved) && !ideo.PreceptIsRequired(gleanLoved), "with Self-made, the ideoligion requires Self-made loved");
            Memes(gleanMeme);
            c.Step(Accepts(gleanLoved) && !Accepts(selfLoved), "with Gleaner, Gleaner loved is offered and Self-made loved is not");
            c.Step(Accepts(gleanLiked) && !Accepts(selfLiked), "with Gleaner, Gleaner liked is offered and Self-made liked is not");
            c.Step(ideo.PreceptIsRequired(gleanLoved) && !ideo.PreceptIsRequired(selfLoved), "with Gleaner, the ideoligion requires Gleaner loved");
            // Both memes present is what the meme picker's exclusion tag prevents; check the tag rule directly.
            c.Step(selfMeme.exclusionTags.Any(t => gleanMeme.exclusionTags.Contains(t)), "the meme picker refuses the second of the two memes");
        }
        finally
        {
            ideo.memes.Clear();
            ideo.memes.AddRange(savedMemes);
        }
        ctx.Setup("Developer tried the ideoligion's precept validation under each meme, then restored its memes");
        c.Conclude();

        // ---- Stat values -------------------------------------------------------------------------------------------------
        var crafted = Craft(ctx, "Make_Apparel_FlakVest", believer);
        var loot = Loot(ctx, "Apparel_FlakVest");
        SetBelief(ctx, ideo, null);

        c = ctx.Begin(SelfMadeCrafted);
        c.Subject(believer);
        Equip(believer, crafted);
        var m = Measure(ctx, c, ideo, crafted, sharp, SelfMadeLoved);
        if (Kit.Require(ctx, SelfMadeCrafted, (m.without > 0f, "the vest has positive sharp armour"), (Comp(crafted)?.mark == OriginMark.Ours, "the product step marked it ours")))
        {
            c.Expect("ratio", 1.15f).Expect("line", "Gear origin (Self-made, colony-made): x115%");
            c.Step(Near(m.ratio, 1.15f), "sharp armour is 15% higher");
            c.Step(OriginLine(m.explanation) == "Gear origin (Self-made, colony-made): x115%", "the breakdown names the belief and that the vest is colony-made");
            c.Conclude();
        }
        Unequip(believer, crafted);

        c = ctx.Begin(SelfMadeLoot);
        c.Subject(believer);
        Equip(believer, loot);
        m = Measure(ctx, c, ideo, loot, sharp, SelfMadeLoved);
        if (Kit.Require(ctx, SelfMadeLoot, (m.without > 0f, "the vest has positive sharp armour"), (Comp(loot)?.mark == OriginMark.Unmarked, "the loot vest is unmarked")))
        {
            c.Expect("ratio", 0.90f);
            c.Step(Near(m.ratio, 0.90f), "sharp armour is 10% lower");
            c.Step(OriginLine(m.explanation) == "Gear origin (Self-made, made outside the colony): x90%", "the breakdown says it was made outside the colony");
            c.Conclude();
        }
        Unequip(believer, loot);

        c = ctx.Begin(Gleaner);
        c.Subject(believer);
        Equip(believer, crafted);
        var mc = Measure(ctx, c, ideo, crafted, sharp, GleanerLoved);
        c.Step(Near(mc.ratio, 0.90f), "Gleaner loved: the crafted vest's sharp armour is 10% lower");
        c.Step(OriginLine(mc.explanation) == "Gear origin (Gleaner, colony-made): x90%", "the breakdown names Gleaner and colony-made");
        Unequip(believer, crafted);
        Equip(believer, loot);
        var ml = Measure(ctx, c, ideo, loot, sharp, GleanerLoved);
        c.Step(Near(ml.ratio, 1.15f), "Gleaner loved: the loot vest is 15% better");
        c.Step(OriginLine(ml.explanation) == "Gear origin (Gleaner, made outside the colony): x115%", "the breakdown names Gleaner and outside");
        Unequip(believer, loot);
        c.Conclude();

        c = ctx.Begin(Weapon);
        c.Subject(believer);
        var rifle = Loot(ctx, "Gun_AssaultRifle");
        Equip(believer, rifle);
        var accuracy = Stat("AccuracyMedium");
        var ws = Measure(ctx, c, ideo, rifle, accuracy, SelfMadeLoved);
        var wg = Measure(ctx, c, ideo, rifle, accuracy, GleanerLoved);
        c.Step(Near(ws.ratio, 0.90f) && OriginLine(ws.explanation) != null, "Self-made loved: medium accuracy 10% lower, with a line");
        c.Step(Near(wg.ratio, 1.15f) && OriginLine(wg.explanation) != null, "Gleaner loved: medium accuracy 15% higher, with a line");
        Unequip(believer, rifle);
        SetBelief(ctx, ideo, null);
        c.Conclude();
    }
}
