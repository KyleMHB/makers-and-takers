# 01: Liked levels, end to end

Type: build
Status: resolved
Blocked by: none
Recommended model: opus

Opus because the origin mark goes into every save that has the mod, and the stat effect runs on every hit and shot. A wrong save shape or a slow check is costly and hard to undo later.

## What to build

From the [spec](../spec.md), sections "Judging rule", "Origin", "Craftable set", "Origin mark", "Stat effect", "Performance" and "Precepts and memes":

- The plain-C# judging rule (no RimWorld references): origin × belief × settings → fits, stat multiplier, counts towards the off-side mood count. Hardcode the spec's default numbers in one settings object that ticket 07 later fills from mod settings.
- A `Tests/` xunit project that compiles the rule directly, as Loot Scavenging's `Tests/` does with its `Source/Model/`. Cover every origin × belief pair.
- The origin comp, added in code at startup to every weapon and apparel ThingDef. It saves one byte (unmarked, ours, neutral) and sets ours in `Notify_RecipeProduced` when the worker is in the player's faction. Slaves and mechanoids count.
- The craftable set, built at startup from `RecipeDef.products`, and the relic check. Both make an item neutral before the mark is read.
- The StatPart on the stats listed in the spec, scaling positive values only, with a line in the stat explanation naming the belief and whether the item fits.
- The Gear origin IssueDef with the Self-made liked and Gleaner liked precepts. No memes yet.
- The per-ideoligion belief cache, refreshed when an ideoligion's precepts change. The StatPart never walks the precept list.
- The Makers and Takers Dev Tests batch in `DevTests/`, following Lumen Golems' and Loot Scavenging's batches as prior art (read AGENTS.md "Testing" first).

## Done when

- Both builds succeed, the translation check passes and the xunit tests pass.
- In game, a pawn with Self-made liked wearing armour crafted through a bill shows +5% sharp armour with an explanation line, and the same armour generated as loot shows −5%. Gleaner liked shows the reverse.
- A pawn with no Gear origin precept sees no change and no explanation line.
- An uncraftable item (a persona weapon, say) and a relic are neutral: no bonus or penalty for either belief.
- The ours mark survives save and reload, and stays after the crafter leaves the colony.
- The batch covers each of the above.

## Comments

2026-12-02, built on RimWorld 1.7.5026 (1.6 compile-checked only):

- Builds 1.7 and 1.6 succeed; translation check passed (run by hand and from the build); xunit 28/28 pass (`dotnet test Tests/MakersAndTakers.Tests.csproj`), covering every origin x belief pair, the origin order, settings scaling and the off-side cap of 5.
- Batch `makers-liked` (default set: Harmony, Core, all five DLCs): run `20261202-232430-makers-liked-s1-a2105f8d`, PASS, 12/12, no logged errors. Observed: Self-made crafted flak vest x1.05 sharp with "Gear origin (Self-made, colony-made): x105%", loot x0.95; Gleaner the reverse; no precept unchanged with no line; loot assault rifle medium accuracy x0.95 / x1.05; persona plasmasword and a relic revolver (also when marked ours) x1 with no line; a real tribalwear bill marks ours, x1.05, still after its crafter left; after save and load the marks and x1.05 hold, and the save has the origin key twice (once per marked item).
- Two setup corrections: the relic precept must be added to the ideoligion before its ThingDef is set (run `...232313`, NRE in case code); cloth stack trimmed to 75 and the unequipped persona weapon destroyed to clear a stack-limit error and a dangling-reference warning (run `...232349`).
- Placeholder issue icon `UI/Issues/Raiding`.
