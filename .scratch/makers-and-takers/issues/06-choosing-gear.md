# 06: Choosing gear

Type: build
Status: resolved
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

2026-12-02, built (not yet run in game; 1.6 compile-checked only):

- Offsets (in `OriginSettings.Apparel.cs`, ticket 07 makes them settings): liked 0.3, loved 0.5; positive for fitting, negative for off-side, zero for neutral or no precept. Vanilla scores run about 0.1 to 3 and a quality step moves them a few hundredths. The pure rule is `ApparelChoice.ScoreOffset`, covered by 12 xunit cases (40 total pass).
- Deviation from the spec: `CompGetSpecialApparelScoreOffset()` takes no pawn, so a Harmony prefix/finalizer on `JobGiver_OptimizeApparel.ApparelScoreRaw` sets `CompGearOrigin.scoringPawn` for the duration of the score. Outside it the offset is zero.
- Filters: `Defs/SpecialThingFilterDefs/GearOrigin_Filters.xml`, workers in `GearChoice.cs`. Colony-made matches ours; from-outside matches outside only. Neither can match a def no recipe makes.
- Inspect line: `CompInspectStringExtra` on the comp, only when nobody wears or wields the item. Key `MakersAndTakers_InspectOrigin`.
- Batch `makers-choosing` (`DevTests/ChoosingGearBatch.cs`, run order 60): scores via `ApparelScoreRaw`, `ThingFilter.Allows`, `GetInspectString`.
- Builds 1.7 and 1.6 pass with the translation check; DevTests project compiles.

- 2026-12-02: in game, run 20261202-233452-run-all-s1-22121e8e: makers-choosing 11/11 pass after the inspect-line check was made case-insensitive. Deviation: a Harmony prefix/finalizer on ApparelScoreRaw supplies the pawn, since CompGetSpecialApparelScoreOffset receives none.
