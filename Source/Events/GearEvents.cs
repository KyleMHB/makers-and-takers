using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MakersAndTakers.GearOrigin;
using MakersAndTakers.Model;
using RimWorld;
using Verse;
using Verse.AI;

namespace MakersAndTakers.Events;

/// <summary>
/// The two events the loved precepts remember (ticket 05). Vanilla records history events for selling organs and prisoners but
/// none for items or stripping, so both are recorded here and the precept comps in the defs turn them into memories.
/// </summary>
[StaticConstructorOnStartup]
public static class GearEvents
{
    public const string SoldOurWorkName = "GearOrigin_SoldOurWork", TookSpoilsName = "GearOrigin_TookSpoils";
    public const string KnowSoldOurWorkThought = "GearOrigin_KnowSoldOurWork", TookSpoilsThought = "GearOrigin_TookSpoils";

    static GearEvents() => ApplySettings(MakersAndTakersMod.Values);

    /// <summary>Copies the mood values over the thought defs. The settings screen (ticket 07) calls this when a value changes.</summary>
    public static void ApplySettings(OriginSettings values)
    {
        SetMood(KnowSoldOurWorkThought, values.soldOurWorkMemory);
        SetMood(TookSpoilsThought, values.tookSpoilsMemory);
    }

    private static void SetMood(string thoughtName, float mood)
    {
        var stages = DefDatabase<ThoughtDef>.GetNamedSilentFail(thoughtName)?.stages;
        if (stages != null && stages.Count > 0) stages[0].baseMoodEffect = mood;
    }

    // ---- Sold our work ------------------------------------------------------------------------------------------------

    /// <summary>Whether the deal sells at least one weapon or apparel item marked ours.</summary>
    public static bool SellsOurWork(IEnumerable<Tradeable> tradeables)
    {
        foreach (var tradeable in tradeables)
        {
            if (tradeable.ActionToDo != TradeAction.PlayerSells) continue;
            // Weapons and apparel don't stack, so each tradeable is one item; the count keeps a stack of them honest.
            int selling = tradeable.CountToTransferToDestination;
            for (int i = 0; i < tradeable.thingsColony.Count && i < selling; i++)
                if (IsOurs(tradeable.thingsColony[i])) return true;
        }
        return false;
    }

    public static bool IsOurs(Thing thing) =>
        thing is ThingWithComps t && t.GetComp<CompGearOrigin>()?.Origin == Origin.Ours;

    public static void RecordSoldOurWork(Pawn negotiator) => Record(SoldOurWorkName, negotiator);

    // ---- Took spoils --------------------------------------------------------------------------------------------------

    /// <summary>Whether stripping this thing takes gear off a pawn of a faction hostile to the player.</summary>
    public static bool IsHostileSpoils(Thing target)
    {
        var pawn = target as Pawn ?? (target as Corpse)?.InnerPawn;
        if (pawn?.Faction == null || !pawn.Faction.HostileTo(Faction.OfPlayer)) return false;
        return pawn.apparel?.WornApparelCount > 0
               || pawn.equipment?.Primary != null
               || pawn.inventory?.innerContainer.Any(t => t.def.IsApparel || t.def.IsWeapon) == true;
    }

    public static void RecordTookSpoils(Pawn stripper) => Record(TookSpoilsName, stripper);

    private static void Record(string eventName, Pawn doer)
    {
        var def = DefDatabase<HistoryEventDef>.GetNamedSilentFail(eventName);
        if (def == null || doer == null) return;
        Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, doer.Named(HistoryEventArgsNames.Doer)));
    }
}

// Items leave the colony inside TryExecute, so what is being sold is read before it and recorded after, once the deal went through.
[HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
public static class Patch_TradeDeal_TryExecute
{
    public static void Prefix(List<Tradeable> ___tradeables, out bool __state) =>
        __state = !TradeSession.giftMode && GearEvents.SellsOurWork(___tradeables);

    public static void Postfix(bool __result, bool actuallyTraded, bool __state)
    {
        if (__state && __result && actuallyTraded) GearEvents.RecordSoldOurWork(TradeSession.playerNegotiator);
    }
}

// The strip job's last toil does the stripping. Wrapping it reads the target before gear leaves it and records once it has.
[HarmonyPatch(typeof(JobDriver_Strip), "MakeNewToils")]
public static class Patch_JobDriver_Strip_MakeNewToils
{
    public static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, JobDriver_Strip __instance)
    {
        foreach (var toil in __result)
        {
            if (toil.defaultCompleteMode == ToilCompleteMode.Instant && toil.initAction != null)
            {
                var strip = toil.initAction;
                toil.initAction = () =>
                {
                    bool spoils = GearEvents.IsHostileSpoils(__instance.job.targetA.Thing);
                    strip();
                    if (spoils) GearEvents.RecordTookSpoils(__instance.pawn);
                };
            }
            yield return toil;
        }
    }
}
