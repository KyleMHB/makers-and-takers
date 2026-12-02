# 03: Memes and Loved levels

Type: build
Status: resolved
Blocked by: 01
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Precepts and memes":

- The Self-made and Gleaner MemeDefs, with labels, descriptions and placeholder icons.
- The Self-made loved and Gleaner loved precepts in the Gear origin issue: +15% for fitting gear, −10% for off-side gear, through the judging rule and the belief cache from ticket 01.
- Each loved precept has `requiredMemes` set to its meme; each meme lists its loved precept in `requireOne`.
- Each side's precepts list the other side's meme in `conflictingMemes`; the memes exclude each other with `exclusionTags`.

## Done when

- Both builds succeed and the translation check passes.
- In the ideoligion editor, choosing the Self-made meme forces Self-made loved; the Gleaner meme and Gleaner precepts can't be added alongside it; loved levels aren't offered without their meme. The same holds the other way round.
- In game, a Self-made loved pawn wearing crafted armour shows +15%, and loot shows −10%. Gleaner loved shows the reverse.
- The batch covers the loved stat values.

## Comments

Built (not yet run in game). Defs: `Defs/MemeDefs/GearOrigin_Memes.xml` (GearOrigin_SelfMade, GearOrigin_Gleaner; vanilla placeholder icons, shared exclusion tag `GearOriginSide`, `requireOne` their loved precept, minimal naming and myth rules), `Defs/PreceptDefs/GearOrigin_Loved.xml` (requiredMemes, associatedMemes, conflictingMemes). The liked precepts gained `conflictingMemes` for the other side. Loved values come from `Judging` (+15% / -10%). Batch `makers-loved` (`DevTests/LovedLevelsBatch.cs`) checks def wiring, the ideoligion's `foundation.CanAdd` and `PreceptIsRequired` under each meme, and the stat values for crafted and loot vests and a rifle under both loved precepts. Both builds, translation check and 28 xunit tests pass; DevTests compile. Ticket 04/05 can add PreceptComps to the loved precepts.

- 2026-12-02: in game, run 20261202-233224-makers-loved-s1-ddfda21d, makers-loved 6/6 pass; makers-liked regression 12/12 pass. Editor rules checked through the ideo foundation APIs, not by clicking the editor.
