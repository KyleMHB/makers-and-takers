# Makers and Takers

A RimWorld mod for 1.6 and 1.7 that adds a Gear origin precept and two Ideology memes, Self-made and Gleaner. Self-made colonies trust the weapons and apparel they crafted. Gleaner colonies trust gear made by anyone else.

Requires Ideology and Harmony.

## Features

- Every weapon and piece of apparel is colony-made, made outside the colony, or neutral. Neutral gear fits either belief.
- Gear that fits a pawn's belief gets a bonus to armour, insulation, accuracy, melee damage and ranged damage. Gear that does not fit gets a penalty. Liked is +5% and -5%, Loved is +15% and -10%.
- At the Loved level, pawns lose 2 mood per off-side item (up to 5) and gain 4 mood while everything they wear and wield fits.
- Self-made Loved colonists take pride when the colony sells gear it made. Gleaner Loved pawns enjoy stripping gear from enemies. Gifts do not count as selling.
- Colonists prefer apparel that fits their belief. Apparel policies get "allow colony-made" and "allow from outside the colony" filters.
- Every value is a mod setting. Text ships in English, Simplified Chinese and Russian.

## Usage

Add a Gear origin precept in the ideoligion editor. The Loved levels need their meme, and each meme excludes the other side's precepts.

Gear is colony-made when a bill finishes it at your benches. Starting gear, ideoligion relics and items no loaded recipe can make are neutral. Only the weapon a pawn wields is judged, not sidearms in inventory.

## Compatibility

- Safe to add mid-game. Gear the colony owns at that point becomes neutral.
- A mod that adds a recipe for an item, such as a persona weapon, can turn it from neutral to outside gear on the next load.
- Removing the mod makes ideoligions that held its precepts log errors for the missing precept.
- Combat Extended is not supported.
- Not patched: stat-caching performance mods, Simple Sidearms, mods that replace apparel scoring, and autonomous fabricators outside the bill system.

## Building from source

```
dotnet build Source/MakersAndTakers.csproj -c Release
dotnet build Source/MakersAndTakers.csproj -c Release -p:RimWorldVersion=1.6
```

The first command builds for 1.7 and the second for 1.6. Paths default to the author's `E:` install. Override them with `-p:RimWorldPath=... -p:HarmonyPath=... -p:TranslateTool=...`. To copy the mod into your RimWorld Mods folder, run `powershell -ExecutionPolicy Bypass -File deploy.ps1`.

## License

Released under the **GNU General Public License v3.0**. See [`LICENSE`](LICENSE) for the complete terms.

Commercial use is allowed. Distributed modified versions must remain under GPLv3 and make corresponding source available as required by the license.

## Links

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3849989778), or support me on Ko-fi.

[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-1b2838?style=for-the-badge&logo=steam&logoColor=white)](https://steamcommunity.com/sharedfiles/filedetails/?id=3849989778)
[![GitHub Repository](https://img.shields.io/badge/GitHub-Repository-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/KyleMHB/makers-and-takers)
[![Support me on Ko-fi](https://img.shields.io/badge/Support_me_on_Ko--fi-72a4f2?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/I7L525WMJ6)
