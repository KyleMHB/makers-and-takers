# 07: Settings

Type: build
Status: ready-for-agent
Blocked by: 03, 04, 05, 06
Recommended model: sonnet

## What to build

From the [spec](../spec.md), section "Settings":

- A mod settings window with sliders for every row of the spec's settings table: liked and loved bonus and penalty, loved all-fit mood, off-side mood per item, sold our work, took spoils, and the apparel score offsets from ticket 06.
- The sliders fill the settings object the judging rule, thoughts and score offset already read. A reset-to-defaults button.
- Changing a slider changes stat values and thought strengths without a reload. The belief cache doesn't need clearing for this, since it caches beliefs, not numbers.

## Done when

- Both builds succeed and the translation check passes.
- In game, moving the liked bonus slider to +10% changes a crafted item's armour on a Self-made liked pawn at once, and the value survives a restart.
- Moving the off-side mood slider changes the thought's mood value at its current stage.
- The batch covers one stat and one thought under non-default settings.

## Comments
