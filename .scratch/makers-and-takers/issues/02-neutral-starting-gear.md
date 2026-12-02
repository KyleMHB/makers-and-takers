# 02: Neutral starting and existing gear

Type: build
Status: ready-for-agent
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
