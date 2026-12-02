# 05: Sold our work and took spoils

Type: build
Status: resolved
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

Built (not yet run in game). Code in `Source/Events/GearEvents.cs`: `TradeDeal.TryExecute` gets a prefix that reads whether the deal sells an ours-marked item (relics and uncraftable items are neutral, so they don't count) and a postfix that records `GearOrigin_SoldOurWork` once if the deal went through and traded something; gift mode is skipped. The strip job is patched by wrapping the final instant toil of `JobDriver_Strip.MakeNewToils`: before the strip it checks the target pawn or corpse is of a hostile faction and has worn apparel, a primary weapon, or a weapon or apparel in its inventory, and after it records `GearOrigin_TookSpoils` with the stripper as doer. Defs: `Defs/HistoryEventDefs/GearOrigin_Events.xml`, `Defs/ThoughtDefs/GearOrigin_EventThoughts.xml` (4 days, stack 5, x0.75 like the vanilla organ memory), and a `PreceptComp_KnowsMemoryThought` on Self-made loved and a `PreceptComp_SelfTookMemoryThought` on Gleaner loved, appended in `GearOrigin_Loved.xml`. Mood values are `soldOurWorkMemory` and `tookSpoilsMemory` in `Source/Model/OriginSettings.Events.cs`; `GearEvents.ApplySettings` copies them onto the thought stages at startup, and ticket 07 should call it when a setting changes. Batch `makers-events` (`DevTests/EventMemoriesBatch.cs`, run-all order 50): defs, patches and mood values; the sale cases drive the patch's own prefix and postfix with a hand-built deal (no trader on the map), covering crafted, loot only, mixed (once), a failed deal, Self-made liked and Gleaner loved; the strip cases run the real strip job on a dead dressed raider and a downed colonist, call the rule directly for naked raiders (the game never offers the job on them), and check Gleaner liked. Both builds, the translation check (passes; the new def text shows no new untranslated count) and 28 xunit tests pass; DevTests compile.

- 2026-12-02: in game, run 20261202-234409-makers-events-s1-af1a1ee7: makers-events 11/11 pass. Fixed a real bug on the way: the seller (history event doer) was skipped by the knows comp, so Self-made loved also has a self-took comp for the same event.
