# 04: Gear mood thoughts

Type: build
Status: resolved
Blocked by: 03
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Mood":

- On each loved precept, a `PreceptComp_SituationalThought` for off-side gear. Its worker counts worn apparel plus the equipped weapon that don't fit, returning stages 1 to 5 (capped at 5) at −2 per stage. The first off-side item's label is the reason, as in vanilla's human leather apparel thought.
- A second situational thought, +4, when the pawn wears or wields at least one item and every item fits. Neutral items fit.
- Mood values come from the settings object ticket 01 created.

## Done when

- Both builds succeed and the translation check passes.
- In game, a Self-made loved pawn wearing two looted items has the off-side thought at stage 2, naming one of them; with six it stays at stage 5.
- The same pawn in only crafted or neutral gear has the all-fit bonus; a naked, unarmed pawn has neither thought.
- Liked pawns get neither thought.
- The batch covers each of the above.

## Comments

Completed by the ticket 04 implementer, 2026-12-02. In-game batch `makers-mood` (DevTests/GearMoodBatch.cs, RunAllOrder 40) is written and compiles but has not been run in game.

- Each loved precept has two `PreceptComp_SituationalThought` comps (`Defs/PreceptDefs/GearOrigin_Loved.xml`): `GearOrigin_<Side>_OffSide` (5 stages, reason is the first off-side item's label via `{0}`) and `GearOrigin_<Side>_AllFit`. Thought defs are in `Defs/ThoughtDefs/GearOrigin_Thoughts.xml`; workers and counting are in `Source/GearOrigin/GearMood.cs`.
- Mood values come from `OriginSettings.offSideMoodPerItem` (-2) and `allFitMood` (+4), in `Source/Model/OriginSettings.Mood.cs`. The thought classes override `BaseMoodOffset` to read them, so the XML `baseMoodEffect` values only feed the tooltip range. Ticket 07 should expose these two fields.
- Pure rules `Judging.AllFit` and `Judging.OffSideMood` have xunit coverage (36 tests pass).
- The ticket's "stage 2" is two off-side items, stage index 1.

- 2026-12-02: in game, run 20261202-233811-makers-mood-s1-a0a9846a: makers-mood 9/9 pass after the label-check and six-item setup fixes.
