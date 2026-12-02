# 02: Neutral starting and existing gear

Type: build
Status: resolved
Blocked by: 01
Recommended model: opus

Opus because this pass rewrites marks in players' saves, once. Running it twice, or on the wrong things, silently turns loot neutral or punishes gear a colony already had, and can't be undone.

## What to build

From the [spec](../spec.md), section "Neutral marking":

- A GameComponent that, in `StartedNewGame`, marks as neutral every weapon and apparel item on player home maps and every one carried, worn or equipped by player pawns. That covers starting colonists' gear and the scenario's starting items.
- The same pass, run once in `FinalizeInit` for a save that has never had the mod, recorded by a saved flag on the component. A new game sets the flag too, so the pass never runs again on its saves.
- Leave items already marked ours alone.

## Done when

- Both builds succeed and the translation check passes.
- In game, a fresh new game's starting gear is neutral for both beliefs, while gear generated afterwards as loot is outside.
- Loading a save made without the mod marks the colony's existing gear neutral. Saving and loading again doesn't run the pass a second time: loot gained after the first load stays outside.
- The batch covers the new-game and pre-mod-save cases.

## Comments

2026-12-02, built; not yet run in game (the orchestrator runs the batches after merging):

- `GameComponent_ExistingGear` (`Source/GearOrigin/`) with saved flag `makersAndTakersExistingGearMarked`. `StartedNewGame` always runs the pass, because a new game calls `FinalizeInit` before `Scenario.PostGameStart`. `FinalizeInit` runs it only when the flag is unset, which happens on a save without the mod: `FillComponents` builds the component fresh. The mark rule `ExistingGear.MarkFor` (`Source/Model/`) turns unmarked into neutral and keeps ours. It has xunit tests, 32/32 pass.
- Scope of "the colony's gear": everything on player home maps, found recursively (drop-pod skyfallers included), except gear on or in other factions' pawns and their corpses (visitors, traders, raiders, prisoners) and passing trade ships' stock. Gear worn or carried by player pawns anywhere is also included (`PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction`). Change `IsColonyHolder` if other factions' gear on the map should count too.
- Both builds succeed and the translation check passed. No new player text.
- Batches: `makers-newgame-gear` uses `NewGamePages`, so the real Crashlanded drop-pod start is tested. `makers-premod-save` uses the quickstart and has 3 segments. It simulates a save without the mod by clearing every colony gear mark (except one vest crafted as ours) and removing the component from `Current.Game.components` before the runner's reload. The load then takes the real pre-mod path. A second reload checks that loot gained after the first load stays outside.

- 2026-12-02: in game, run 20261202-233452-run-all-s1-22121e8e: makers-newgame-gear 4/4 and makers-premod-save 7/7 pass.
