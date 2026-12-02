# 05: Sold our work and took spoils

Type: build
Status: ready-for-agent
Blocked by: 03
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Event thoughts":

- **Sold our work.** A HistoryEventDef recorded once per completed trade in which the player sold at least one weapon or apparel item marked ours, from a postfix on `TradeDeal.TryExecute`. Self-made loved has a `PreceptComp_KnowsMemoryThought` for it: −3, stacking like vanilla event memories, lasting a few days.
- **Took spoils.** A HistoryEventDef recorded when the strip job finishes on a pawn or corpse of a hostile faction that wore or carried any weapon or apparel, with the stripping pawn as doer. Gleaner loved has a `PreceptComp_SelfTookMemoryThought` for it: +3.
- Values come from the settings object ticket 01 created.

## Done when

- Both builds succeed and the translation check passes.
- In game, selling a crafted rifle to a trader gives every Self-made loved colonist the memory once for that trade; selling only loot gives nothing.
- A Gleaner loved pawn stripping a dead raider gets the memory; stripping a downed colonist or a naked raider doesn't.
- Liked pawns get neither memory.
- The batch covers each of the above.

## Comments
