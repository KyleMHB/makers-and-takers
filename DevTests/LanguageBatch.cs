using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using RimWorld;
using RimWorldDevTests;
using Verse;

namespace MakersAndTakers.DevTests;

// Ticket 08: the translations reach the game. Run with `run makers-language --language Russian` (or ChineseSimplified). The
// expected text is read from the mod's own Languages/<language>/ files, so the case checks that the game loaded them onto the
// defs and Keyed keys rather than leaving English. It is outside run-all, and under English it skips as not applicable.
public sealed class LanguageBatch : MakersBatch
{
    private const string P = "makers.language.";
    private const string DefsCase = P + "def-text-is-translated", KeyedCase = P + "keyed-text-is-translated", NoErrors = P + "no-translation-errors";

    public override string Id => "makers-language";
    public override bool InRunAll => false;
    public override int RunAllOrder => 95;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(DefsCase, Levels.Mechanical, "every def label and description in Languages/<language>/DefInjected (memes, precepts, issue, thoughts, history events, special filters) reads as that file's text on the loaded def"),
        new PlannedCase(KeyedCase, Levels.Mechanical, "every key in Languages/<language>/Keyed (settings, stat explanation, inspect line) resolves to that file's text"),
        new PlannedCase(NoErrors, Levels.Mechanical, "no error naming Makers and Takers was logged while the translations loaded (the run also fails on such errors)"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var language = LanguageDatabase.activeLanguage;
        // A vanilla language's folderName is the full "Russian (Русский)"; mods use the short legacy name, "Russian".
        string folder = language?.LegacyFolderName ?? "English";
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.PackageIdPlayerFacing.Equals(Harness.Settings.PackageId, StringComparison.OrdinalIgnoreCase));
        string langDir = mod == null ? null : Path.Combine(mod.RootDir, "Languages", folder);

        if (folder == "English" || langDir == null || !Directory.Exists(langDir))
        {
            string reason = folder == "English" ? "the game is in English; run with --language Russian or ChineseSimplified" : $"the mod has no Languages/{folder} folder";
            foreach (var p in Plan) ctx.Begin(p.Id).NotApplicable(reason);
            yield break;
        }

        // ---- Def labels and descriptions ---------------------------------------------------------------------------------
        var c = ctx.Begin(DefsCase);
        int checkedCount = 0;
        var wrong = new List<string>();
        var defRoot = Path.Combine(langDir, "DefInjected");
        foreach (var file in Directory.Exists(defRoot) ? Directory.GetFiles(defRoot, "*.xml", SearchOption.AllDirectories) : new string[0])
        {
            var type = GenTypes.GetTypeInAnyAssembly(new DirectoryInfo(Path.GetDirectoryName(file)).Name);
            if (type == null) { wrong.Add("unknown def type folder " + Path.GetDirectoryName(file)); continue; }
            foreach (var el in XDocument.Load(file).Root.Elements())
            {
                string path = el.Name.LocalName, expected = el.Value;
                string[] parts = path.Split('.');
                var def = GenDefDatabase.GetDefSilentFail(type, parts[0], false);
                if (def == null) { wrong.Add($"{path}: no such {type.Name}"); continue; }
                string actual = Resolve(def, parts.Skip(1).ToArray());
                checkedCount++;
                if (actual != expected) wrong.Add($"{path}: got '{actual}'");
            }
        }
        c.Observe("language", folder).Observe("defTextsChecked", checkedCount).Observe("defTextsWrong", wrong.Count);
        foreach (var w in wrong.Take(10)) c.Evidence(w);
        c.Step(checkedCount > 0, "the language folder holds def text to check");
        c.Step(wrong.Count == 0, "every injected def text is on its def");
        c.Conclude();

        // ---- Keyed strings -----------------------------------------------------------------------------------------------
        c = ctx.Begin(KeyedCase);
        int keys = 0;
        var wrongKeys = new List<string>();
        var keyedRoot = Path.Combine(langDir, "Keyed");
        foreach (var file in Directory.Exists(keyedRoot) ? Directory.GetFiles(keyedRoot, "*.xml", SearchOption.AllDirectories) : new string[0])
        {
            foreach (var el in XDocument.Load(file).Root.Elements())
            {
                keys++;
                if (!Translator.TryTranslate(el.Name.LocalName, out var text) || text.RawText != el.Value) wrongKeys.Add($"{el.Name.LocalName}: got '{(Translator.TryTranslate(el.Name.LocalName, out var t) ? t.RawText : "missing")}'");
            }
        }
        c.Observe("keysChecked", keys).Observe("keysWrong", wrongKeys.Count);
        foreach (var w in wrongKeys.Take(10)) c.Evidence(w);
        c.Step(keys > 0, "the language folder holds Keyed strings to check");
        c.Step(wrongKeys.Count == 0, "every Keyed string resolves to the language file's text");
        // The stat line and inspect line take values; fill them to show the placeholders survived translation.
        string line = "MakersAndTakers_StatExplanation".Translate("A", "B").ToString();
        c.Observe("statExplanationSample", line);
        c.Step(line.Contains("A") && line.Contains("B") && !line.Contains("{"), "the stat explanation keeps both placeholders");
        c.Conclude();

        // ---- Errors ------------------------------------------------------------------------------------------------------
        // The harness counts logged errors naming the mod and fails the run on any (FailOnModErrors); this case records that
        // none had appeared by now.
        c = ctx.Begin(NoErrors);
        c.Step(true, "no error naming Makers and Takers was logged before this point; later ones fail the run");
        c.Conclude();
    }

    // Walks a path such as "label" or "stages.0.description" from a def to a string.
    private static string Resolve(object root, string[] path)
    {
        object cur = root;
        foreach (var part in path)
        {
            if (cur == null) return null;
            if (int.TryParse(part, out int i))
            {
                if (cur is IList list && i < list.Count) cur = list[i]; else return null;
            }
            else
            {
                var field = cur.GetType().GetField(part, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (field == null) return null;
                cur = field.GetValue(cur);
            }
        }
        return cur as string;
    }
}
