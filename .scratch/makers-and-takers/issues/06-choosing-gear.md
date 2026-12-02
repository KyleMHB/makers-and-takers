# 06: Choosing gear

Type: build
Status: ready-for-agent
Blocked by: 01
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Apparel choice" and "Policy filters", and user story 24:

- The origin comp overrides `CompGetSpecialApparelScoreOffset`: positive for fitting apparel, negative for off-side apparel, zero for pawns without the precept. Pick offsets large enough to win over a small quality or hit-point difference, and note them in the comments; ticket 07 makes them settings.
- Two SpecialThingFilterDefs under Apparel, "colony-made" (matches ours) and "from outside the colony" (matches outside only, never neutral), shown in the apparel policy dialog.
- An inspect or tooltip line on unworn weapons and apparel saying whether the item is ours, outside or neutral.

## Done when

- Both builds succeed and the translation check passes.
- In game, a Self-made pawn given a choice between a crafted and a looted parka of the same quality takes the crafted one; a Gleaner pawn takes the looted one; a pawn without the precept is unaffected.
- A policy with "from outside the colony" disallowed keeps starting gear and relics on and removes loot.
- An unworn item lying on the floor says whether it's ours, outside or neutral.
- The batch covers the score offset and both filters.

## Comments
