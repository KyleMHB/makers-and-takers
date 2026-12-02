# 07: Settings

Type: build
Status: resolved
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

### Implementation note (ticket 07 implementer)

- `Source/MakersAndTakersSettings.cs`: a `ModSettings` holding the `OriginSettings` instance and a `Rows` table (key, label/description keys, range, step, percent flag) that drives both the sliders and the save. One Scribe key per row, named after the field. `MakersAndTakersMod.Values` is now the saved instance; the Mod constructor loads it.
- `MakersAndTakersMod.DoSettingsWindowContents` draws a scrolling slider list, shows percentages for stat fractions and signed numbers for mood, and has a Reset to defaults button. Any change calls `GearEvents.ApplySettings`; stats, thoughts and apparel scores already read `Values` live, so nothing else is refreshed and the belief cache is untouched.
- Ranges: bonus/penalty 0 to 50% step 1%, all-fit 0 to 20, off-side -10 to 0, memories -20 to 20, apparel score offsets 0 to 2 step 0.05.
- New Keyed strings appended (`MakersAndTakers_Settings_*`, `MakersAndTakers_Setting_<field>[_Desc]`). Chinese and Russian are untranslated, as for the rest.
- Batch `makers-settings` (`DevTests/SettingsBatch.cs`, order 70): liked bonus 10% and penalty 20% change a crafted and a loot vest's armour at once; off-side mood -3 gives -6 for two items; the took-spoils thought stage follows `ApplySettings`; reset on a scratch settings object returns every row to default. It mutates `MakersAndTakersMod.Values` and restores in a `finally`, and never calls `Write()`.
- Not covered by the batch: the restart persistence and the window layout (hand check: open Options > Mod settings > Makers and Takers).
- Verified: both builds and translation check pass, 52 unit tests pass, DevTests project builds. RimWorld not launched.

- 2026-12-02: in game, run 20261202-233906-run-all-s1-4786a015: makers-settings 4/4 pass (stat and thought under non-default settings, live). Restart persistence and window layout not observed in game; pending a hand check.
