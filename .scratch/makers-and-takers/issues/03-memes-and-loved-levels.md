# 03: Memes and Loved levels

Type: build
Status: ready-for-agent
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
