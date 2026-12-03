using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakersAndTakers.Events;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace MakersAndTakers.DevTests;

// Ticket 07: the settings window layout. Opens Options > Mod settings > Makers and Takers with non-default values, saves a
// screenshot into the run folder, then waits up to 90 s for someone (computer use) to click Reset to defaults and checks
// every value came back. Outside run-all: it needs a person or computer use to click. Restores the values and never writes.
public sealed class SettingsWindowBatch : MakersBatch
{
    private const string Shot = "makers.settings-window.screenshot", ResetCase = "makers.settings-window.reset-button";
    public override string Id => "makers-settings-window";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shot, Levels.Evidence, "the settings window is open with non-default values and a screenshot is saved"),
        new PlannedCase(ResetCase, Levels.Mechanical, "after Reset to defaults is clicked in the window every row is back at its default"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var values = MakersAndTakersMod.Values;
        var saved = MakersAndTakersSettings.Rows.ToDictionary(r => r.Key, r => r.Get(values));
        var defaults = new OriginSettings();
        try
        {
            // Longest likely text: the widest values and the largest negative.
            foreach (var row in MakersAndTakersSettings.Rows) row.Set(values, row.Max);
            values.offSideMoodPerItem = -10f;
            var mod = LoadedModManager.GetMod<MakersAndTakersMod>();
            var dialog = new Dialog_ModSettings(mod);
            Find.WindowStack.Add(dialog);
            yield return Wait.Frames(20);
            var c = ctx.Begin(Shot);
            string path = Path.Combine(TestRunner.EvidenceRoot, "makers-settings-window.png");
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 150 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(2);
            ctx.Setup("Screenshot: " + path);
            c.Step(File.Exists(path) && Find.WindowStack.IsOpen(dialog), "the window is open and the screenshot was written");
            c.Conclude();

            var r = ctx.Begin(ResetCase);
            bool AtDefaults() => MakersAndTakersSettings.Rows.All(row => Mathf.Approximately(row.Get(values), row.Get(defaults)));
            for (int i = 0; i < 45 && !AtDefaults(); i++) yield return Wait.Seconds(2, true);
            var wrong = MakersAndTakersSettings.Rows.Where(row => !Mathf.Approximately(row.Get(values), row.Get(defaults))).Select(row => row.Key);
            r.Observe("rowsNotAtDefault", string.Join(",", wrong));
            r.Step(AtDefaults(), "clicking Reset to defaults put every row back at its default");
            r.Conclude();
            dialog.Close(false);
        }
        finally
        {
            foreach (var row in MakersAndTakersSettings.Rows) row.Set(values, saved[row.Key]);
            GearEvents.ApplySettings(values);
        }
    }
}
