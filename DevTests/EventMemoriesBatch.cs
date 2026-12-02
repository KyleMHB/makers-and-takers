using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MakersAndTakers.Events;
using RimWorld;
using RimWorldDevTests;
using Verse;
using Verse.AI;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 05: the sold-our-work and took-spoils memories. Expected values are the spec defaults: -3 for Self-made loved when
// colony-made gear is sold, +3 for a Gleaner loved pawn who strips gear off a hostile pawn, nothing for liked levels.
// The trade is driven through the patch's own prefix and postfix with a hand-built deal, because opening a trade window needs a
// trader on the map; the strip runs the game's real strip job.
public sealed class EventMemoriesBatch : MakersBatch
{
    private const string P = "makers.events.";
    private const string Wired = P + "defs-and-patches", SoldCrafted = P + "sold-crafted", SoldLoot = P + "sold-loot-only",
        SoldMixed = P + "sold-mixed-once", SoldLiked = P + "sold-liked-none", SoldGleaner = P + "sold-gleaner-none",
        SpoilsRaider = P + "strip-hostile-dead", SpoilsDowned = P + "strip-downed-colonist", SpoilsNaked = P + "strip-naked-raider",
        SpoilsLiked = P + "strip-liked-none", Values = P + "mood-values";

    public override string Id => "makers-events";
    public override int RunAllOrder => 50;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Wired, Levels.Mechanical, "both event defs and thoughts exist, each on only its loved precept, and both Harmony patches are installed"),
        new PlannedCase(Values, Levels.Mechanical, "the thought stages carry the settings values: -3 sold our work, +3 took spoils"),
        new PlannedCase(SoldCrafted, Levels.Mechanical, "Self-made loved: selling a crafted vest gives every holder of the precept one -3 memory"),
        new PlannedCase(SoldLoot, Levels.Mechanical, "Self-made loved: selling only loot gives nothing"),
        new PlannedCase(SoldMixed, Levels.Mechanical, "Self-made loved: a trade selling two crafted items and loot still gives one memory"),
        new PlannedCase(SoldLiked, Levels.Mechanical, "Self-made liked: selling a crafted vest gives nothing"),
        new PlannedCase(SoldGleaner, Levels.Mechanical, "Gleaner loved: selling a crafted vest gives nothing"),
        new PlannedCase(SpoilsRaider, Levels.Mechanical, "Gleaner loved: stripping a dead raider's gear with the strip job gives the stripper one +3 memory and nobody else"),
        new PlannedCase(SpoilsDowned, Levels.Mechanical, "Gleaner loved: stripping a downed colonist's gear gives nothing"),
        new PlannedCase(SpoilsNaked, Levels.Mechanical, "Gleaner loved: a naked dead raider is not spoils"),
        new PlannedCase(SpoilsLiked, Levels.Mechanical, "Gleaner liked: stripping a dead raider's gear gives nothing"),
    };

    private static int Count(Pawn pawn, string thought) =>
        pawn.needs?.mood?.thoughts.memories.Memories.Count(m => m.def.defName == thought) ?? 0;

    private static void Forget(IEnumerable<Pawn> pawns, string thought)
    {
        foreach (var p in pawns)
            p.needs?.mood?.thoughts.memories.RemoveMemoriesOfDef(DefDatabase<ThoughtDef>.GetNamed(thought));
    }

    private static Tradeable Sell(Thing item)
    {
        var tradeable = new Tradeable();
        tradeable.thingsColony.Add(item);
        tradeable.ForceToDestination(1);
        return tradeable;
    }

    // The patch's own prefix and postfix around a deal that went through.
    private static void CompleteTrade(Pawn negotiator, params Tradeable[] deal)
    {
        var before = TradeSession.playerNegotiator;
        TradeSession.playerNegotiator = negotiator;
        try
        {
            Patch_TradeDeal_TryExecute.Prefix(deal.ToList(), out bool state);
            Patch_TradeDeal_TryExecute.Postfix(true, true, state);
        }
        finally { TradeSession.playerNegotiator = before; }
    }

    private static Pawn Raider(BatchContext ctx, Pawn near, bool dressed)
    {
        // The quickstart may have no pirate faction; use any hostile one, else generate pirates.
        var faction = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => !f.IsPlayer && f.HostileTo(Faction.OfPlayer));
        if (faction == null)
        {
            faction = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(FactionDefOf.Pirate));
            Find.FactionManager.Add(faction);
            ctx.Setup($"Developer generated a pirate faction ({faction.Name}): the quickstart had no hostile faction");
        }
        if (!faction.HostileTo(Faction.OfPlayer)) throw new SetupException($"faction {faction.Name} is not hostile to the player");
        var pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(DefDatabase<PawnKindDef>.GetNamed("Pirate"), faction, forceGenerateNewPawn: true,
            canGeneratePawnRelations: false, mustBeCapableOfViolence: false, allowAddictions: false));
        pawn.equipment?.DestroyAllEquipment();
        pawn.apparel?.DestroyAll();
        pawn.inventory?.DestroyAll();
        GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(near.Position, ctx.Map, 4), ctx.Map);
        if (dressed) Equip(pawn, Loot(ctx, "Apparel_FlakVest"));
        ctx.Setup($"Developer spawned pirate {pawn.LabelShort} (faction {faction.Name}, hostile {faction.HostileTo(Faction.OfPlayer)}) {(dressed ? "wearing a flak vest" : "with no gear")}");
        return pawn;
    }

    private static string Diag = "";

    private static IEnumerable<Wait> RunStrip(Pawn stripper, Thing target)
    {
        // The corpse arrives forbidden in the test colony; the game refuses to strip forbidden things.
        target.SetForbidden(false, false);
        var job = JobMaker.MakeJob(JobDefOf.Strip, target);
        stripper.jobs.StartJob(job, JobCondition.InterruptForced);
        var wait = Wait.Until(() => !((IStrippable)target).AnythingToStrip(), 1200);
        string started = $"job {stripper.CurJobDef?.defName}, forbidden {target.IsForbidden(stripper)}, spawned {target.Spawned}, reach {stripper.CanReach(target, PathEndMode.ClosestTouch, Danger.Deadly)}, canStrip {StrippableUtility.CanBeStrippedByColony(target)}";
        yield return wait;
        Diag = $"{started}; after: job {stripper.CurJobDef?.defName}, timedOut {wait.TimedOut}, anything {((IStrippable)target).AnythingToStrip()}, pos {stripper.Position} target {target.Position}";
        yield return Wait.Ticks(2);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var members = ctx.Map.mapPawns.FreeColonistsSpawned.Where(p => p.Ideo == ideo).ToList();
        string sold = GearEvents.KnowSoldOurWorkThought, spoils = GearEvents.TookSpoilsThought;

        // ---- Defs and patches ---------------------------------------------------------------------------------------------
        var c = ctx.Begin(Wired);
        c.Subject(believer);
        var soldEvent = DefDatabase<HistoryEventDef>.GetNamedSilentFail(GearEvents.SoldOurWorkName);
        var spoilsEvent = DefDatabase<HistoryEventDef>.GetNamedSilentFail(GearEvents.TookSpoilsName);
        var selfLoved = DefDatabase<PreceptDef>.GetNamed(SelfMadeLoved);
        var gleanLoved = DefDatabase<PreceptDef>.GetNamed(GleanerLoved);
        c.Step(soldEvent != null && spoilsEvent != null, "both history event defs are loaded");
        c.Step(DefDatabase<ThoughtDef>.GetNamedSilentFail(sold) != null && DefDatabase<ThoughtDef>.GetNamedSilentFail(spoils) != null, "both thought defs are loaded");
        // The game tells everyone but the doer that they know, so the negotiator needs the self-took comp for the same memory.
        c.Step(selfLoved.comps.OfType<PreceptComp_KnowsMemoryThought>().Any(k => k.eventDef == soldEvent && k.thought.defName == sold)
               && selfLoved.comps.OfType<PreceptComp_SelfTookMemoryThought>().Any(k => k.eventDef == soldEvent && k.thought.defName == sold),
            "Self-made loved remembers the sale for the seller and for everyone else");
        c.Step(gleanLoved.comps.OfType<PreceptComp_SelfTookMemoryThought>().Any(k => k.eventDef == spoilsEvent && k.thought.defName == spoils)
               && !gleanLoved.comps.OfType<PreceptComp_KnowsMemoryThought>().Any(),
            "Gleaner loved remembers the spoils, and takes no sale comp");
        foreach (var name in new[] { SelfMadeLiked, GleanerLiked })
            c.Step(DefDatabase<PreceptDef>.GetNamed(name).comps.NullOrEmpty(), $"{name} has no event comps");
        var trade = Harmony.GetPatchInfo(AccessTools.Method(typeof(TradeDeal), nameof(TradeDeal.TryExecute)));
        var toils = Harmony.GetPatchInfo(AccessTools.Method(typeof(JobDriver_Strip), "MakeNewToils"));
        c.Step(trade != null && trade.Owners.Contains(MakersAndTakersMod.HarmonyId) && trade.Prefixes.Any() && trade.Postfixes.Any(), "TradeDeal.TryExecute is patched by the mod");
        c.Step(toils != null && toils.Owners.Contains(MakersAndTakersMod.HarmonyId), "JobDriver_Strip.MakeNewToils is patched by the mod");
        c.Observe("members", members.Count);
        c.Step(members.Count >= 1, "at least one colonist holds the test ideoligion");
        c.Conclude();

        // ---- Mood values --------------------------------------------------------------------------------------------------
        c = ctx.Begin(Values);
        c.Expect("sold", -3f).Expect("spoils", 3f);
        float soldMood = DefDatabase<ThoughtDef>.GetNamed(sold).stages[0].baseMoodEffect, spoilsMood = DefDatabase<ThoughtDef>.GetNamed(spoils).stages[0].baseMoodEffect;
        c.Observe("sold", soldMood).Observe("spoils", spoilsMood);
        c.Step(Near(soldMood, -3f) && Near(spoilsMood, 3f), "the stages carry -3 and +3");
        c.Conclude();

        // ---- Sales --------------------------------------------------------------------------------------------------------
        var crafted = Craft(ctx, "Make_Apparel_FlakVest", believer);
        var crafted2 = Craft(ctx, "Make_Apparel_FlakVest", believer);
        var loot = Loot(ctx, "Apparel_FlakVest");
        var loot2 = Loot(ctx, "Apparel_FlakVest");

        SetBelief(ctx, ideo, SelfMadeLoved);
        Forget(members, sold);
        c = ctx.Begin(SoldCrafted);
        c.Subject(believer);
        CompleteTrade(believer, Sell(crafted));
        var counts = members.Select(m => Count(m, sold)).ToList();
        c.Observe("memories", string.Join(",", counts));
        c.Step(counts.All(n => n == 1), "every holder of the precept has exactly one memory");
        var first = believer.needs.mood.thoughts.memories.Memories.FirstOrDefault(m => m.def.defName == sold);
        c.Step(first != null && Near(first.MoodOffset(), -3f), "the memory is worth -3");
        c.Conclude();

        Forget(members, sold);
        c = ctx.Begin(SoldLoot);
        c.Subject(believer);
        CompleteTrade(believer, Sell(loot), Sell(loot2));
        c.Step(members.All(m => Count(m, sold) == 0), "selling only loot gives no memory");
        c.Conclude();

        Forget(members, sold);
        c = ctx.Begin(SoldMixed);
        c.Subject(believer);
        CompleteTrade(believer, Sell(crafted), Sell(loot), Sell(crafted2));
        counts = members.Select(m => Count(m, sold)).ToList();
        c.Observe("memories", string.Join(",", counts));
        c.Step(counts.All(n => n == 1), "one trade with two crafted items gives one memory each, not two");
        Forget(members, sold);
        // A deal that was refused (TryExecute returned false) records nothing.
        var before = TradeSession.playerNegotiator;
        TradeSession.playerNegotiator = believer;
        try
        {
            Patch_TradeDeal_TryExecute.Prefix(new List<Tradeable> { Sell(crafted) }, out bool state);
            Patch_TradeDeal_TryExecute.Postfix(false, false, state);
        }
        finally { TradeSession.playerNegotiator = before; }
        c.Step(members.All(m => Count(m, sold) == 0), "a deal that did not go through gives no memory");
        c.Conclude();

        SetBelief(ctx, ideo, SelfMadeLiked);
        Forget(members, sold);
        c = ctx.Begin(SoldLiked);
        c.Subject(believer);
        CompleteTrade(believer, Sell(crafted));
        c.Step(members.All(m => Count(m, sold) == 0), "Self-made liked has no sale memory");
        c.Conclude();

        SetBelief(ctx, ideo, GleanerLoved);
        Forget(members, sold);
        c = ctx.Begin(SoldGleaner);
        c.Subject(believer);
        CompleteTrade(believer, Sell(crafted));
        c.Step(members.All(m => Count(m, sold) == 0), "Gleaner loved has no sale memory");
        c.Conclude();

        // ---- Strips -------------------------------------------------------------------------------------------------------
        SetBelief(ctx, ideo, GleanerLoved);
        Forget(members, spoils);
        var raider = Raider(ctx, believer, dressed: true);
        raider.Kill(null);
        var corpse = raider.Corpse;
        c = ctx.Begin(SpoilsRaider);
        c.Subject(believer);
        if (Kit.Require(ctx, SpoilsRaider, (corpse != null && corpse.Spawned, "the raider's corpse is spawned"), (((IStrippable)corpse).AnythingToStrip(), "the corpse has gear to strip")))
        {
            foreach (var w in RunStrip(believer, corpse)) yield return w;
            c.Observe("strip", Diag);
            c.Step(!((IStrippable)corpse).AnythingToStrip(), "the strip job finished");
            c.Step(Count(believer, spoils) == 1, "the stripper has exactly one memory");
            var memory = believer.needs.mood.thoughts.memories.Memories.FirstOrDefault(m => m.def.defName == spoils);
            c.Step(memory != null && Near(memory.MoodOffset(), 3f), "the memory is worth +3");
            c.Step(members.Where(m => m != believer).All(m => Count(m, spoils) == 0), "no one else has it");
            c.Conclude();
        }

        Forget(members, spoils);
        var colonist = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true,
            canGeneratePawnRelations: false, mustBeCapableOfViolence: false, allowAddictions: false));
        colonist.apparel.DestroyAll();
        GenSpawn.Spawn(colonist, CellFinder.RandomClosewalkCellNear(believer.Position, ctx.Map, 4), ctx.Map);
        Equip(colonist, Loot(ctx, "Apparel_FlakVest"));
        HealthUtility.DamageUntilDowned(colonist, allowBleedingWounds: false);
        ctx.Setup($"Developer spawned colonist {colonist.LabelShort} wearing a flak vest and downed them");
        c = ctx.Begin(SpoilsDowned);
        c.Subject(believer);
        if (Kit.Require(ctx, SpoilsDowned, (colonist.Downed, "the colonist is downed"), (((IStrippable)colonist).AnythingToStrip(), "they have gear to strip")))
        {
            foreach (var w in RunStrip(believer, colonist)) yield return w;
            c.Step(!((IStrippable)colonist).AnythingToStrip(), "the strip job finished");
            c.Step(members.All(m => Count(m, spoils) == 0), "stripping a colonist gives no memory");
            c.Conclude();
        }

        // A naked raider has nothing to strip, so the game never offers the job; the rule is checked directly.
        var nakedRaider = Raider(ctx, believer, dressed: false);
        nakedRaider.Kill(null);
        c = ctx.Begin(SpoilsNaked);
        c.Subject(believer);
        c.Step(!GearEvents.IsHostileSpoils(nakedRaider.Corpse), "a naked dead raider is not spoils");
        var livingNaked = Raider(ctx, believer, dressed: false);
        c.Step(!GearEvents.IsHostileSpoils(livingNaked), "a naked living raider is not spoils");
        var dressedRaider = Raider(ctx, believer, dressed: true);
        c.Step(GearEvents.IsHostileSpoils(dressedRaider), "a dressed raider is spoils");
        c.Step(!GearEvents.IsHostileSpoils(colonist), "a colonist is never spoils");
        c.Conclude();
        // Living hostile pirates make the colonists flee instead of stripping.
        livingNaked.Destroy();
        dressedRaider.Destroy();

        SetBelief(ctx, ideo, GleanerLiked);
        Forget(members, spoils);
        raider = Raider(ctx, believer, dressed: true);
        raider.Kill(null);
        corpse = raider.Corpse;
        c = ctx.Begin(SpoilsLiked);
        c.Subject(believer);
        if (Kit.Require(ctx, SpoilsLiked, (corpse != null && corpse.Spawned, "the raider's corpse is spawned"), (((IStrippable)corpse).AnythingToStrip(), "the corpse has gear to strip")))
        {
            foreach (var w in RunStrip(believer, corpse)) yield return w;
            c.Observe("strip", Diag);
            c.Step(!((IStrippable)corpse).AnythingToStrip(), "the strip job finished");
            c.Step(members.All(m => Count(m, spoils) == 0), "Gleaner liked has no spoils memory");
            c.Conclude();
        }
        SetBelief(ctx, ideo, null);
    }
}
