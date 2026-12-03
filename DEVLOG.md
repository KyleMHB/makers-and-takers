# Makers and Takers Devlog

<!-- Agent read route: read the newest entries; find others by searching `^## ` headings or `Post: not drafted`. -->

## 2026-12-03: Number boxes in the mod settings

- Kind: before-after
- What changed: The mod settings window uses number boxes instead of sliders, so players can type an exact value. Bonuses and penalties are entered as a percentage. Released in 0.1.3.
- Before: `f7180de:docs/images/workshop/settings.png` (sliders, default values)
- After: `docs/images/workshop/settings.png` at `cd1ef72` (number boxes, default values), from batch `makers-preview-shots` run `20261203-203729-makers-preview-shots-s1-d334362a`
- Asset: not built
- Post: not drafted

## 2026-12-03: Selling our work is now a point of pride

- Kind: mistake-fixed
- What changed: Self-made Loved colonists used to be upset (-3) when the colony sold gear it made. After a player pointed out that a colony of craftspeople would be proud that others pay for their work, the memory is now "others paid for our work" at +3.
- Before: `Defs/ThoughtDefs/GearOrigin_EventThoughts.xml` at `504318a` (-3, "colony-made gear sold")
- After: the same file, +3, "others paid for our work"
- Asset: `work/posts/2026-12-03-sale-pride/precept-self-made.png` (copy of `docs/images/workshop/precept-self-made.png`, shows the new value)
- Post: posted on Discord, 2026-12-03 (`work/posts/2026-12-03-sale-pride/post.md`)

## 2026-12-03: Hand-drawn Gleaner icon

- Kind: before-after
- What changed: The Gleaner meme icon is now a hand-drawn loot sack with swords, replacing the scripted draft.
- Before: `9071a4e~1:Textures/UI/Memes/MakersAndTakers/Gleaner.png` (scripted by `scripts/draw-icons.py`, 2026-12-03)
- After: `Textures/UI/Memes/MakersAndTakers/Gleaner.png`, committed in `9071a4e`, 2026-12-03
- Asset: not built
- Post: not drafted

## 2026-12-03: Own icons for the memes and the Gear origin issue

- Kind: before-after
- What changed: The Self-made and Gleaner memes and the Gear origin issue have their own icons in place of borrowed vanilla ones: a hammer on an anvil, a loot sack holding a sword and helmet, and a tunic with a sword. The Workshop preview now shows the same colony-made flak vest's sharp armour before and after Self-made: 80% becomes 92% with a Gear origin line.
- Before: vanilla `UI/Memes/Individualist`, `UI/Memes/Raider` and `UI/Issues/Raiding` (`4fc178b:Defs/MemeDefs/GearOrigin_Memes.xml`, `4fc178b:Defs/PreceptDefs/GearOrigin_Issue.xml`)
- After: `Textures/UI/Memes/MakersAndTakers/SelfMade.png`, `Gleaner.png`, `Textures/UI/Issues/MakersAndTakers/GearOrigin.png` and `About/Preview.png`, 2026-12-03. Captures from batch `makers-preview-shots` (run `20261203-081323-makers-preview-shots-s1-bf0de351`): `preview-before.png`, `preview-after.png`, `ideo-selfmade.png` and `ideo-gleaner.png` in `C:\Users\Kyle\AppData\Local\Temp\claude\0af14ed274225d9d\5c1bcf44-bd10-4569-a313-23850dd9a3d3\scratchpad\art\captures` (temporary folder; rerun the batch if it is gone)
- Asset: `About/Preview.png`; contact sheet `C:\Users\Kyle\AppData\Local\Temp\claude\0af14ed274225d9d\5c1bcf44-bd10-4569-a313-23850dd9a3d3\scratchpad\art\contact-sheet-icons.png` (temporary folder; rebuild with the `contact-sheet` skill if it is gone)
- Post: not drafted

## 2026-12-02: Gear origin works in game

- Kind: milestone
- What changed: Colony-made and outside gear now play differently. Self-made and Gleaner colonies get better or worse armour, insulation, accuracy and damage depending on who made each item, with mood for the loved levels, apparel preferences and policy filters.
- Asset: `work/posts/2026-12-03-gear-origin-works/before-after.png` (copy of `About/Preview.png`, in-game captures from run 20261203-081323-makers-preview-shots-s1-bf0de351)
- Post: drafted (`work/posts/2026-12-03-gear-origin-works/post.md`)

## 2026-12-02: Makers and Takers is designed

- Kind: announcement
- What changed: Two Ideology memes, Self-made and Gleaner, and a Gear origin precept that make colony-made or outside gear better. Nothing is built yet.
- Asset: `specs/assets/makers-and-takers/1-gear-origin.png` in `KyleMHB/mod-ideas`
- Post: drafted (`specs/assets/makers-and-takers/post.md` in `KyleMHB/mod-ideas`)
