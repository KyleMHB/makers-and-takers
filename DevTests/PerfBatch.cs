using System.Collections.Generic;
using System.Linq;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 08: what the StatPart costs on the armour and accuracy reads. The stat itself is not cached in vanilla, so every
// read runs the part. The case reads straight through the stat worker (no Thing.GetStatValue cache) for 50 pawns in full gear,
// once with the part and once with it taken off the stats, and reports the difference.
public sealed class PerfBatch : MakersBatch
{
    private const string StatPartCase = "perf.stat-part";
    private const int Pawns = 50;
    // Apparel armour reads plus one weapon accuracy read per pawn: what a volley of hits and shots asks of a 50-pawn fight.
    private static readonly string[] Apparel = { "Apparel_CollarShirt", "Apparel_Pants", "Apparel_FlakVest", "Apparel_AdvancedHelmet" };
    private const string Weapon = "Gun_AssaultRifle";
    // One pass is 50 x (4 armour + 1 accuracy) = 250 reads. Budget for the whole pass, leaving room for other mods on the same read.
    private const double BudgetMsPerPass = 0.5;

    public override string Id => "makers-perf";
    public override int RunAllOrder => 90;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(StatPartCase, Levels.Mechanical, $"{Pawns} pawns in full gear under Self-made liked: the StatPart adds under {BudgetMsPerPass} ms to one pass of {Pawns * (Apparel.Length + 1)} armour and accuracy reads"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var sharp = Stat("ArmorRating_Sharp");
        var accuracy = Stat("AccuracyMedium");
        var c = ctx.Begin(StatPartCase);
        c.Subject(believer);

        var pawns = new List<Pawn>();
        var removedParts = new List<(StatDef stat, StatPart part)>();
        try
        {
            SetBelief(ctx, ideo, SelfMadeLiked);
            for (int i = 0; i < Pawns; i++)
            {
                var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                    forceGenerateNewPawn: true, canGeneratePawnRelations: false));
                pawn.ideo.SetIdeo(ideo);
                foreach (var apparel in pawn.apparel.WornApparel.ToList()) pawn.apparel.Remove(apparel);
                var items = Apparel.Select(Kit.Def).Append(Kit.Def(Weapon)).Select(d => ThingMaker.MakeThing(d, d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null)).ToList();
                foreach (var item in items)
                {
                    // Half the pawns wear colony-made gear, so both outcomes of the judgement are timed.
                    if (i % 2 == 1 && Comp(item) is { } comp) comp.mark = OriginMark.Ours;
                    Equip(pawn, item);
                }
                pawns.Add(pawn);
            }
            ctx.Setup($"Developer generated {Pawns} unspawned colonists with the believer's ideoligion, each wearing {string.Join(", ", Apparel)} and wielding {Weapon}; odd-numbered pawns' gear marked ours, the rest loot");

            // One pass, read through the worker so the stat cache cannot hide the part's cost.
            var armour = pawns.SelectMany(p => p.apparel.WornApparel).ToList();
            var guns = pawns.Select(p => p.equipment.Primary).ToList();
            void Pass()
            {
                foreach (var a in armour) sharp.Worker.GetValue(StatRequest.For(a));
                foreach (var g in guns) accuracy.Worker.GetValue(StatRequest.For(g));
            }

            c.Step(armour.Count == Pawns * Apparel.Length && guns.All(g => g != null), "every pawn wears all four apparel pieces and wields the rifle");
            var ours = armour.Count(a => OriginOf(a) == Origin.Ours);
            c.Observe("armourOurs", ours).Observe("armourTotal", armour.Count);
            c.Step(ours > 0 && ours < armour.Count, "the gear mixes ours and outside, so both judgements run");

            const int passes = 20;
            double withPart = PerfTiming.MsPerCall(Pass, passes);
            foreach (var name in GearOriginSetup.JudgedStats)
            {
                var stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
                foreach (var part in stat?.parts?.OfType<StatPart_GearOrigin>().ToList() ?? new List<StatPart_GearOrigin>())
                {
                    stat.parts.Remove(part);
                    removedParts.Add((stat, part));
                }
            }
            double withoutPart = PerfTiming.MsPerCall(Pass, passes);
            foreach (var (stat, part) in removedParts) stat.parts.Add(part);
            removedParts.Clear();

            int reads = armour.Count + guns.Count;
            double added = withPart - withoutPart;
            c.Observe("scalePawns", Pawns).Observe("readsPerPass", reads)
                .Observe("withPartMsPerPass", withPart).Observe("withoutPartMsPerPass", withoutPart)
                .Observe("addedMsPerPass", added).Observe("addedMsPerRead", added / reads)
                .Evidence($"{Pawns} pawns in full gear, {reads} armour and accuracy reads per pass, median of 5 rounds of {passes} passes: {CaseScope.Format(withPart)} ms with the part, {CaseScope.Format(withoutPart)} ms without, {CaseScope.Format(added / reads)} ms added per read");
            c.Expect("addedMsPerPass", $"< {BudgetMsPerPass}").Step(added < BudgetMsPerPass, $"the part adds under {BudgetMsPerPass} ms to a pass of {reads} reads");
            c.Conclude();
        }
        finally
        {
            foreach (var (stat, part) in removedParts) stat.parts.Add(part);
            SetBelief(ctx, ideo, null);
            foreach (var pawn in pawns)
            {
                pawn.apparel.DestroyAll();
                pawn.equipment.DestroyAllEquipment();
                pawn.Discard(silentlyRemoveReferences: true);
            }
        }
    }
}
