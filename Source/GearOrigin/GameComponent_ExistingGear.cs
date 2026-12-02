using System.Collections.Generic;
using MakersAndTakers.Model;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MakersAndTakers.GearOrigin;

/// <summary>
/// Marks the gear a colony already has as neutral, once per game: at a new game's start, or on the first load of a save
/// that never had the mod. A saved flag stops it running again, so loot gained later stays outside.
/// </summary>
public class GameComponent_ExistingGear : GameComponent
{
    // The save key is permanent: every save with the mod holds it.
    private const string SaveKey = "makersAndTakersExistingGearMarked";

    // False on a fresh game and on a save without the mod: FillComponents builds this component and the key is missing.
    public bool marked;

    public GameComponent_ExistingGear(Game game)
    {
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref marked, SaveKey, false);
    }

    // A new game calls FinalizeInit before the scenario's PostGameStart, so this pass runs again at the very end, whatever
    // FinalizeInit already did. Marking is idempotent, so running twice at the start changes nothing.
    public override void StartedNewGame()
    {
        MarkExistingGear();
    }

    // On load, the first time the mod sees this save.
    public override void FinalizeInit()
    {
        if (!marked) MarkExistingGear();
    }

    /// <summary>Marks every weapon and apparel item the colony has as neutral, leaving ours alone. Returns how many changed.</summary>
    public int MarkExistingGear()
    {
        marked = true;
        var gear = ColonyGear();
        int changed = 0;
        foreach (var thing in gear)
        {
            var comp = (thing as ThingWithComps)?.GetComp<CompGearOrigin>();
            if (comp == null) continue;
            var mark = ExistingGear.MarkFor(comp.mark);
            if (mark == comp.mark) continue;
            comp.mark = mark;
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Every thing on player home maps, except what other factions' pawns (alive or as corpses) wear or carry and what passing
    /// trade ships hold, plus everything player pawns carry anywhere: in caravans, transporters or on other maps.
    /// </summary>
    public static HashSet<Thing> ColonyGear()
    {
        var all = new HashSet<Thing>();
        var found = new List<Thing>();
        foreach (var map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Everything), found, passCheck: IsColonyHolder);
            all.UnionWith(found);
        }
        foreach (var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction)
        {
            ThingOwnerUtility.GetAllThingsRecursively(pawn, found);
            all.UnionWith(found);
        }
        return all;
    }

    // Visitors', traders', raiders' and prisoners' gear is not the colony's yet; a trade ship's stock is for sale.
    private static bool IsColonyHolder(IThingHolder holder) => holder switch
    {
        Pawn pawn => pawn.Faction == Faction.OfPlayer,
        PassingShip => false,
        _ => true,
    };
}
