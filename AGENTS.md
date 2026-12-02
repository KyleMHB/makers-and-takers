# Project instructions

Read and follow `E:\Coding\Templates\AGENTS.md`. For RimWorld game knowledge read `E:\Coding\Rimworld\AGENTS.md` and its `GAME.md`.

Makers and Takers (packageId `kylemhb.makersandtakers`, working title) is a RimWorld mod for 1.6 and 1.7 that adds a "Gear origin" precept and two memes, Self-made and Gleaner, which make weapons and apparel better or worse depending on whether the colony crafted them. Requires Ideology and Harmony. The idea and its agreed design decisions are in `KyleMHB/mod-ideas` issue #25; announcement assets are in that repo's `specs/assets/makers-and-takers/`. Specs and tickets go in `.scratch/makers-and-takers/`.

## Terms

- **Self-made**: the meme and precept side that favours colony-made gear.
- **Gleaner**: the side that favours gear made by anyone else. Never "Mercantile": the belief is about using others' gear, not trade.
- **Ours / outside / neutral**: how an item is judged. Neutral fits either belief.

## Rules

- Player-facing text goes through `Translate()` with keys starting `MakersAndTakers_` (see the Templates RimWorld guide, "Translatable by default").
- The stat effect runs on hot paths (armour on every hit, accuracy on every shot). Keep it constant-time: read the item's mark and a cached precept level, never scan the ideoligion per query.

## Layout

- `Source/`: the mod's C#. Intermediates go to `work/obj/<version>/`.
- `1.6/Assemblies`, `1.7/Assemblies`: build output, selected by `LoadFolders.xml`.
- `Languages/English/Keyed/MakersAndTakers.xml`: English text.

## Commands

- Build 1.7: `dotnet build Source/MakersAndTakers.csproj -c Release`
- Build 1.6: `dotnet build Source/MakersAndTakers.csproj -c Release -p:RimWorldVersion=1.6` (net472 against `Krafs.Rimworld.Ref`; compile-checked only)
- Build paths default to the author's `E:` install; override with `-p:RimWorldPath=... -p:HarmonyPath=... -p:TranslateTool=...`.
- Translation check: runs after every build; by hand, `python ../RimWorldTranslate/rwtranslate.py --mod . check`
- Deploy to `RimWorld/Mods/Makers and Takers`: `powershell -ExecutionPolicy Bypass -File deploy.ps1`
- Enable the commit hook once per clone: `git config core.hooksPath .githooks`

## Testing

Authorized 2026-12-02, on the same terms as the Lumen repos: agents may launch RimWorld to run this mod's Dev Tests batches, and may use computer use for visual and UI checks and for failures the report and log can't explain. Prefer the shell launcher over computer use. Launches are serial, one agent at a time, across every repo that uses the shared runner. Each batch uses a fresh disposable quickstart in the shared runner's own save-data folder. Never touch the user's saves, active colony or `ModsConfig.xml`. Respect any explicit stop.

Reusable test execution lives in `E:/Coding/Rimworld/RimWorldDevTests`; this mod's cases and hooks stay in `DevTests/` (set up by ticket 01). Until this repo has its own test orchestration doc, follow Lumen Stones' [test orchestration](../Lumen%20Stones/docs/agents/test-orchestration.md) for the run contract, triage order, working rules, standing decisions and guardrails, reading its Lumen Stones commands and paths as this mod's equivalents. Before creating test cases, read its [test setup recipes](../Lumen%20Stones/docs/agents/test-setup-recipes.md). The judging rule's xunit tests live in `Tests/`. For this testing work, these rules replace the shared verification and no-test-harness rules. The DevTests DLL never goes into `1.7/Assemblies`; close the runner session when finished.

## Agent skills

### Issue tracker

For specs and tickets, use local Markdown under `.scratch/<feature>/`. See [issue tracker](docs/agents/issue-tracker.md).

### Triage labels

For triage status, use the five canonical labels. See [triage labels](docs/agents/triage-labels.md).
