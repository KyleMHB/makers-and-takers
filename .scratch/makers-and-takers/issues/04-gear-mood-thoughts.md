# 04: Gear mood thoughts

Type: build
Status: ready-for-agent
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
