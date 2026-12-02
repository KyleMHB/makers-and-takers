# 08: Release readiness

Type: build
Status: resolved
Blocked by: 01, 02, 03, 04, 05, 06, 07
Recommended model: sonnet

## What to build

From the [spec](../spec.md), sections "Performance" and "Text":

- A `perf` case that times the StatPart over many armour and accuracy reads at a stated scale (say, 50 pawns in full gear), and the harness `perf` batch passing.
- Simplified Chinese and Russian translations of every def label, description and Keyed string, with the `rimworld-translate` skill.

## Done when

- Both builds succeed and the translation check passes for all three languages.
- The `perf` case passes and its comment records the scale and the time per read.
- Switching the game to Chinese or Russian shows the precepts, memes, thoughts, filters and settings in that language.

## Comments

Implementer note: `DevTests/PerfBatch.cs` (batch `makers-perf`, case `perf.stat-part`) times one pass of 250 uncached stat reads (50 unspawned pawns in full gear: 4 apparel armour reads plus 1 rifle accuracy read each, half the gear marked ours) through the stat worker, with the StatPart on and then taken off the judged stats, and reports the difference. Budget: under 0.5 ms added per pass. Result, run 20261202-234654-run-all-s1-be8f3cf2: PASS at 50 pawns, 250 reads per pass (200 sharp armour, 50 medium accuracy): 0.0534 ms per pass with the part, 0.0403 ms without, so 0.0131 ms added per pass, 0.00005 ms (50 ns) added per read, against the 0.5 ms budget. Harness `perf` batch, run 20261202-234743-perf-s1-9e125b89 (mod set perf): PASS. `DevTests/LanguageBatch.cs` (batch `makers-language`, outside run-all, skips as not applicable under English) checks translated def and Keyed text under `--language Russian` or `ChineseSimplified`. Run it with the `default` mod set (`run makers-perf`); the harness `perf` batch runs in the `perf` mod set. Simplified Chinese and Russian translations of all 78 texts added under `Languages/`, glossary in `translation/glossary.md`; `rwtranslate check` passes for all three languages. Not run in game: the perf case and the in-game language switch.

- 2026-12-02: in game, makers-language passes 3/3 in Russian (run 20261202-235208-makers-language-s1-357aa616) and ChineseSimplified (run 20261202-235241-makers-language-s1-48de7312); no translation errors from the mod. Harness perf batch passed (run 20261202-234743-perf-s1-9e125b89).
