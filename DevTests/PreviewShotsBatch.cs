using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakersAndTakers.Model;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Workshop preview captures. The same colony-made flak vest's info card with Armor - Sharp selected, first with no Gear
// origin belief and then under Self-made with its loved precept, plus the Ideoligion screen under each meme so the new
// icons can be checked. Screenshots go to the run's evidence folder. Outside run-all; restores the ideoligion's memes.
public sealed class PreviewShotsBatch : MakersBatch
{
    private const string Card = "makers.preview.info-card", Ideos = "makers.preview.ideo-screen", Settings = "makers.preview.settings";
    public override string Id => "makers-preview-shots";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Card, Levels.Evidence, "the crafted vest's info card is captured without a belief and under Self-made loved"),
        new PlannedCase(Ideos, Levels.Evidence, "the Ideoligion screen is captured under Self-made and under Gleaner"),
        new PlannedCase(Settings, Levels.Evidence, "the mod settings window is captured at its default values"),
    };

    private static IEnumerable<Wait> Shot(BatchContext ctx, string name, List<string> written)
    {
        string path = Path.Combine(TestRunner.EvidenceRoot, name + ".png");
        // The wait below watches for the file, so a shot left by an earlier run would end it before this one is written.
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 150 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(2);
        ctx.Setup("Screenshot: " + path);
        if (File.Exists(path)) written.Add(path);
    }

    private static IEnumerable<Wait> InfoCard(BatchContext ctx, Thing item, StatDef stat, string name, List<string> written)
    {
        var card = new Dialog_InfoCard(item);
        Find.WindowStack.Add(card);
        yield return Wait.Frames(10);
        StatsReportUtility.SelectEntry(stat);
        yield return Wait.Frames(10);
        foreach (var w in Shot(ctx, name, written)) yield return w;
        card.Close(false);
        yield return Wait.Frames(5);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var sharp = Stat("ArmorRating_Sharp");
        var selfMeme = DefDatabase<MemeDef>.GetNamed("GearOrigin_SelfMade");
        var gleanMeme = DefDatabase<MemeDef>.GetNamed("GearOrigin_Gleaner");
        var savedMemes = ideo.memes.ToList();
        var written = new List<string>();
        Find.Selector.ClearSelection();
        try
        {
            var vest = Craft(ctx, "Make_Apparel_FlakVest", believer);
            Equip(believer, vest);

            var c = ctx.Begin(Card);
            c.Subject(believer);
            SetBelief(ctx, ideo, null);
            StatsReportUtility.Reset();
            foreach (var w in InfoCard(ctx, vest, sharp, "preview-before", written)) yield return w;
            ideo.memes.Add(selfMeme);
            SetBelief(ctx, ideo, SelfMadeLoved);
            StatsReportUtility.Reset();
            foreach (var w in InfoCard(ctx, vest, sharp, "preview-after", written)) yield return w;
            c.Observe("line", OriginLine(Explanation(vest, sharp)) ?? "none");
            c.Step(written.Count == 2, "both info card screenshots were written");
            c.Conclude();

            c = ctx.Begin(Ideos);
            c.Subject(believer);
            IdeoUIUtility.SetSelected(ideo);
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Ideos, false);
            yield return Wait.Frames(20);
            foreach (var w in Shot(ctx, "ideo-selfmade", written)) yield return w;
            ideo.memes.Remove(selfMeme);
            ideo.memes.Add(gleanMeme);
            SetBelief(ctx, ideo, GleanerLoved);
            yield return Wait.Frames(20);
            foreach (var w in Shot(ctx, "ideo-gleaner", written)) yield return w;
            Find.MainTabsRoot.EscapeCurrentTab(false);
            c.Step(written.Count == 4, "both Ideoligion screen screenshots were written");
            c.Conclude();

            // The Workshop page shows the window as a player first sees it, so the shot uses the defaults.
            c = ctx.Begin(Settings);
            var values = MakersAndTakersMod.Values;
            var savedValues = MakersAndTakersSettings.Rows.ToDictionary(r => r.Key, r => r.Get(values));
            var defaults = new OriginSettings();
            try
            {
                foreach (var row in MakersAndTakersSettings.Rows) row.Set(values, row.Get(defaults));
                var dialog = new Dialog_ModSettings(LoadedModManager.GetMod<MakersAndTakersMod>());
                Find.WindowStack.Add(dialog);
                yield return Wait.Frames(20);
                // Window rect in screen pixels, for cropping the shot to the window.
                var rect = dialog.windowRect;
                float scale = Prefs.UIScale;
                c.Observe("windowRectPx", $"{rect.x * scale:0},{rect.y * scale:0},{rect.width * scale:0},{rect.height * scale:0}");
                foreach (var w in Shot(ctx, "settings-window", written)) yield return w;
                dialog.Close(false);
            }
            finally
            {
                foreach (var row in MakersAndTakersSettings.Rows) row.Set(values, savedValues[row.Key]);
            }
            c.Step(written.Count == 5, "the settings window screenshot was written");
            c.Conclude();
        }
        finally
        {
            SetBelief(ctx, ideo, null);
            ideo.memes.Clear();
            ideo.memes.AddRange(savedMemes);
        }
    }
}
