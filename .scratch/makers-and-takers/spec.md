# Makers and Takers

Status: ready-for-agent

Idea and grilling decisions: `KyleMHB/mod-ideas` issue #25. Game facts below were read from the installed RimWorld 1.7.5026 `Assembly-CSharp.dll` and Data defs on 2026-12-02; 1.6 signatures match, but 1.6 bodies were not checked.

## Problem Statement

Ideology lets a colony believe things about weapon types, apparel and materials, but nothing about who made its gear. A colony of proud smiths and a colony that lives off what it strips from raiders play the same. A player who wants either story has no belief to express it with, and no reward or pressure that follows from it.

## Solution

A "Gear origin" precept issue and two memes, **Self-made** and **Gleaner**, make the origin of each weapon and piece of apparel matter.

- Every weapon and piece of apparel is judged as **ours** (crafted by the player's colony), **outside** (made by anyone else) or **neutral** (fits either belief).
- A Self-made ideoligion makes ours gear better and outside gear worse. A Gleaner ideoligion does the reverse.
- "Better" scales the stats quality already scales: armour, insulation, accuracy, melee damage and ranged damage.
- At the strongest level, pawns gain or lose mood for each item they wear or wield.
- Pawns prefer apparel that fits their belief, and apparel policies can filter by origin.

## User Stories

1. As a player, I want to add a Gear origin precept to my ideoligion, so that my colony has a belief about where its gear comes from.
2. As a player, I want a Self-made liked level, so that colony-made gear is a little better without making my colony depend on it.
3. As a player, I want a Gleaner liked level, so that gear made by others is a little better.
4. As a player, I want a Self-made meme, so that I can build an ideoligion around craftsmanship and unlock the loved level.
5. As a player, I want a Gleaner meme, so that I can build an ideoligion around using what others made and unlock its loved level.
6. As a player, I want the Self-made meme to require the Self-made loved precept, so that the meme always means something in play.
7. As a player, I want the Gleaner meme to require the Gleaner loved precept, for the same reason.
8. As a player, I want the loved levels offered only with their meme, so that the strong effects are a real commitment.
9. As a player, I want each meme to rule out the other side's precepts, so that one ideoligion cannot hold both views.
10. As a player without either precept, I want no effect from this mod, so that adding it never changes ideoligions that don't use it.
11. As a Self-made player, I want weapons and apparel my colonists craft to be marked as ours, so that the game knows which gear we made.
12. As a player, I want slaves and mechanoids crafting for my colony to count as our crafters, so that any work done at our benches counts.
13. As a player, I want the ours mark to stay with an item for good, so that gear I sell and buy back, or recover from raiders, is still ours.
14. As a player, I want gear crafted by a colonist who later leaves or dies to stay ours, so that the mark records who made it, not who is here now.
15. As a player, I want raid loot, trader stock, quest rewards and royal gifts to count as outside, so that the belief applies to everything we didn't make.
16. As a player, I want my starting gear to be neutral, so that neither belief punishes my colony on day one.
17. As a player adding the mod to an existing save, I want everything my colony owns at that point to be neutral, so that the mod doesn't retroactively punish gear we had.
18. As a player, I want ideoligion relics to be neutral, so that my faith never penalises its own holy object.
19. As a player, I want items no recipe can make to be neutral, so that Self-made pawns aren't punished for gear they could never craft.
20. As a player, I want an item to stop being neutral when a mod adds a recipe for it, so that gear with a home-made alternative is judged normally.
21. As a player, I want gear that fits my pawn's belief to get a bonus to armour, insulation, accuracy and damage, so that the belief pays off in fights and weather.
22. As a player, I want gear that doesn't fit to get a penalty to those stats, so that the belief has a cost.
23. As a player, I want the bonus and penalty to show in an item's stat breakdown with the reason, so that I understand why its numbers changed.
24. As a player, I want an unworn item's tooltip to say how it would be judged, so that I can choose gear before equipping it.
25. As a pawn with a loved precept, I want a mood penalty for each off-side item I wear or wield, up to five, so that wearing the wrong gear feels wrong.
26. As a pawn with a loved precept, I want a mood bonus when everything I wear and wield fits, so that matching gear is rewarding.
26a. As a Self-made loved colony, I want pawns proud when outsiders pay for gear we made, so that the belief values our craft. (Changed 2026-12-03 from an upset memory, after player feedback that a colony of craftspeople would take pride in sales.)
26b. As a Gleaner loved pawn, I want a mood boost when I strip gear from an enemy, so that taking others' gear feels earned.
27. As a player, I want pawns to prefer apparel that fits their belief when they choose clothes, so that they don't undo my policies with their own choices.
28. As a player, I want an apparel policy filter for colony-made gear and one for outside gear, so that I can tell Self-made pawns to wear only our gear in one click.
29. As a player, I want neutral gear never removed by the outside filter, so that starting gear and relics aren't stripped by a Self-made policy.
30. As a player, I want sliders for every bonus, penalty and mood value, so that I can tune the balance.
31. As a modlist curator, I want those values in mod settings, so that I can ship a tuned pack without XML patches.
32. As a player, I want Self-made and Gleaner text in English, Simplified Chinese and Russian, so that the mod reads in my language.
33. As a player in a big colony, I want the stat check to cost nothing noticeable, so that fights don't slow down.

## Implementation Decisions

**Judging rule (plain C#, no RimWorld references).** A pure function takes the item's origin (ours / outside / neutral), the pawn's belief (none, Self-made liked or loved, Gleaner liked or loved) and the settings. It returns whether the item fits, the stat multiplier, and whether it counts towards the off-side mood count. This module is the unit-tested core.

**Origin, checked in this order:**
1. Neutral if no loaded recipe makes the item's def, or the item is a relic (`StyleSourcePrecept is Precept_Relic`).
2. Ours if it carries the ours mark.
3. Neutral if it carries the neutral mark.
4. Otherwise outside.

**Craftable set.** Built once at startup from every `RecipeDef.products` entry in the loaded defs, including the implied `Make_` recipes. Recomputed on every launch, so a recipe mod changes an item's status from the next load. Items only made by `specialProducts` (butchering, smelting) or surgery workers aren't weapons or apparel, so they don't matter.

**Origin mark.** A ThingComp added in code at startup to every weapon and apparel ThingDef, modded ones included. It saves one byte: unmarked, ours or neutral. Not a faction reference: ours means the player's faction, whatever it is called. It sets ours in `Notify_RecipeProduced(worker)` when the worker's faction is the player's. Every bill product passes through that hook (the only caller of `GenRecipe.MakeRecipeProducts` is the bill-finish toil), so this needs no Harmony patch.

**Neutral marking.**
- A GameComponent marks every weapon and apparel item on player home maps, and carried or worn by player pawns, as neutral in `StartedNewGame`. That covers starting colonists' gear and the scenario's starting items.
- The same pass runs once in `FinalizeInit` for a save that has never had the mod, recorded by a saved flag.

**Stat effect.** A StatPart added in code to the weapon and apparel stats that carry `StatPart_Quality`:
- ArmorRating_Sharp, Blunt and Heat;
- Insulation_Cold and Heat;
- AccuracyTouch, Short, Medium and Long;
- MeleeWeapon_DamageMultiplier and RangedWeapon_DamageMultiplier.

It finds the pawn through `(req.Thing as Apparel)?.Wearer` or `(req.Thing.ParentHolder as Pawn_EquipmentTracker)?.pawn`. It does nothing when the request has no Thing (the info card's abstract view) or no pawn. It scales positive values only, matching how quality treats them.

The cooldown stats carry no quality part in vanilla, so they are not touched. That follows grilling decision 2, which was to scale only what quality scales.

**Performance.** None of those stats is cached in vanilla: the temporary cache exists only for `cacheable` stats, and only when a caller passes a stale window. The StatPart therefore runs on every armour and accuracy read. To keep it constant-time:
- read the comp's byte;
- look up the pawn's belief from a per-ideoligion cache, refreshed when the ideoligion's precepts change;
- never walk the precept list on a query.

**Precepts and memes.**
- One IssueDef, Gear origin, with four PreceptDefs: Self-made liked, Self-made loved, Gleaner liked and Gleaner loved. No precept means no belief.
- Each loved precept has `requiredMemes` set to its meme.
- Each meme lists its loved precept in `requireOne`.
- Each side's precepts list the other side's meme in `conflictingMemes`.
- The two memes exclude each other with `exclusionTags`.

**Mood.**
- On each loved precept, a `PreceptComp_SituationalThought` adds an off-side thought. Its worker counts worn apparel plus the equipped weapon that don't fit, and returns stages 1 to 5, capped at 5. The first item's label is the reason, as in vanilla's human leather apparel thought.
- A second situational thought gives the bonus when the pawn wears or wields at least one item and every item fits. Neutral items fit.
- The stage mood values come from settings.

**Event thoughts (Loved only; Liked has no mood).**
- **Sold our work (Self-made loved).**
  - A mod HistoryEventDef is recorded once per completed trade in which the player sold at least one weapon or apparel item marked ours.
  - Vanilla records events for selling prisoners and organs inside `TradeDeal.TryExecute`, but none for items, so this needs a postfix there.
  - Self-made loved has a `PreceptComp_KnowsMemoryThought` for the event, so every pawn holding it gets a negative memory.
- **Took spoils (Gleaner loved).**
  - A mod HistoryEventDef is recorded when the strip job finishes on a pawn or corpse of a hostile faction that wore or carried any weapon or apparel. The stripping pawn is the doer.
  - Gleaner loved has a `PreceptComp_SelfTookMemoryThought` for it, so the stripper gets a positive memory.
- Both memories stack like vanilla event memories and expire in a few days. Their values are settings.

**Apparel choice.** The origin comp overrides `CompGetSpecialApparelScoreOffset`, which `JobGiver_OptimizeApparel.ApparelScoreRaw` already adds. It's positive for fitting apparel, negative for off-side apparel, and zero for pawns without the precept. No Harmony patch is needed.

**Weapon choice.** Vanilla colonists never pick or swap weapons on their own: the opportunistic pickup job giver exists only in lord duties. There is therefore nothing to change, and grilling decision 12's weapon half is satisfied by the mood and stat effects alone.

**Policy filters.**
- Two SpecialThingFilterDefs under the Apparel category, "colony-made" and "from outside the colony".
- The first matches ours. The second matches outside only, so neutral items are never filtered out.
- Both are shown in the apparel policy dialog, like the biocoded filters.

**Settings.** Sliders, with these defaults; the numbers were proposed in grilling and not yet confirmed:

| Setting | Default |
| --- | --- |
| Liked bonus | +5% |
| Liked penalty | -5% |
| Loved bonus | +15% |
| Loved penalty | -10% |
| Loved all-fit mood | +4 |
| Loved off-side mood, per item | -2, up to 5 items |
| Sold our work memory | +3 |
| Took spoils memory | +3 |
| Apparel score offsets | to be set during building |

**Text.** Every label and description is a translatable def field or a Keyed string with the `MakersAndTakers_` prefix. ChineseSimplified and Russian are done before release.

## Testing Decisions

- Tests check behaviour a player could observe: the stat value a pawn gets from an item, and the mood it feels. They don't check which hook or field produced it.
- **Seam 1, the judging rule.** xunit tests cover every origin × belief combination, the off-side count cap, and settings scaling. The project compiles the plain-C# rule directly, as Loot Scavenging's `Tests/` does with its `Source/Model/`.
- **Seam 2, the gear a pawn gets, in game.** RimWorld Dev Tests cases, with adapter and cases under `DevTests/`, following Lumen Golems and Loot Scavenging. A case:
  1. gives a pawn an ideoligion at a chosen level;
  2. equips it with gear from a known source: crafted through a bill, generated as loot, starting gear or a relic;
  3. asserts its stat values and thought stages.

  The same seam covers:
  - the apparel policy filters;
  - the apparel score offset;
  - a fresh new game marking starting gear neutral;
  - a loaded pre-mod save marking owned gear neutral;
  - the craftable rule;
  - the sold-our-work and took-spoils memories.
- **Performance.** A `perf` case times the StatPart over many armour reads at a stated scale. The harness `perf` batch must pass before release.
- Launching the game for tests is authorised; the terms are in AGENTS.md, "Testing".

## Out of Scope

- Bionics, implants, furniture, art and buildings.
- A crafter's own pride in gear they made ("proud maker"): it would need the mark to store the crafting pawn.
- Self-made role ties (Production specialist) and a Gleaner penalty for crafting gear: considered and left for later.
- Cooldown stats and any stat quality doesn't already scale.
- Combat Extended support. CE takes damage from ammo and uses its own accuracy and armour model, so it needs its own stat list and defaults later.
- Compatibility patches for:
  - stat-caching performance mods (RocketMan, Performance Optimizer);
  - Simple Sidearms;
  - mods that replace apparel scoring (Outfitted, Better Pawn Control);
  - production outside the bill path, such as autonomous fabricators.
- Origin effects for non-player factions' pawns. NPC ideoligions with the precept get the stat effect, and nothing extra is built for them.

## Further Notes

- **Duplicated pawns.** Anomaly's duplicator generates the duplicate with no gear, so no marks are copied. This was an open question and needs no handling.
- **Changing the mod list.** Adding a recipe mod can turn existing gear, such as an Empire-granted persona weapon, from neutral to outside on the next load. The Workshop description should say so.
- **Removing the mod.** Old ideoligions log errors for the missing precept, as with any Ideology mod. Leftover marks on items are ignored.
