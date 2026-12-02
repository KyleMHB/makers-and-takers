# 08: Release readiness

Type: build
Status: ready-for-agent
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
