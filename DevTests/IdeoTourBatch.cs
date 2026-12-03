using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Guided screenshots of the meme chooser and the Ideoligion screen, for checking the icons and the tooltip copy.
// Tooltips only draw under the real mouse, so each stage names itself in <savedata>/tour/stage.txt and waits until
// someone hovers the item and creates <savedata>/tour/go; the frame is then captured with its tooltip. A stage left
// unanswered for four minutes is captured anyway. Outside run-all; restores the ideoligion's memes.
public sealed class IdeoTourBatch : MakersBatch
{
    private const string Tour = "makers.tour.ideo";
    public override string Id => "makers-ideo-tour";
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Tour, Levels.Evidence, "the meme chooser and the Ideoligion screen are captured under each meme"),
    };

    private static string TourDir => Path.Combine(GenFilePaths.SaveDataFolderPath, "tour");

    private static IEnumerable<Wait> Stage(BatchContext ctx, string name, List<string> written)
    {
        Directory.CreateDirectory(TourDir);
        string go = Path.Combine(TourDir, "go");
        if (File.Exists(go)) File.Delete(go);
        File.WriteAllText(Path.Combine(TourDir, "stage.txt"), name);
        float end = Time.realtimeSinceStartup + 240f;
        while (!File.Exists(go) && Time.realtimeSinceStartup < end) yield return Wait.Frames(10);
        if (File.Exists(go)) File.Delete(go);
        yield return Wait.Frames(3);
        string path = Path.Combine(TestRunner.EvidenceRoot, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 150 && !(File.Exists(path) && new FileInfo(path).Length > 0); i++) yield return Wait.Frames(2);
        ctx.Setup("Screenshot: " + path);
        if (File.Exists(path)) written.Add(path);
    }

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var believer = Believer(ctx);
        var ideo = believer.Ideo;
        var selfMeme = DefDatabase<MemeDef>.GetNamed("GearOrigin_SelfMade");
        var gleanMeme = DefDatabase<MemeDef>.GetNamed("GearOrigin_Gleaner");
        var savedMemes = ideo.memes.ToList();
        var written = new List<string>();
        Find.Selector.ClearSelection();
        var c = ctx.Begin(Tour);
        c.Subject(believer);
        try
        {
            ideo.memes.Add(gleanMeme);
            SetBelief(ctx, ideo, GleanerLoved);
            var chooser = new Dialog_ChooseMemes(ideo, MemeCategory.Normal);
            Find.WindowStack.Add(chooser);
            yield return Wait.Frames(10);
            foreach (var w in Stage(ctx, "memes-gleaner-tip", written)) yield return w;
            foreach (var w in Stage(ctx, "memes-selfmade-tip", written)) yield return w;
            chooser.Close(false);
            yield return Wait.Frames(5);

            IdeoUIUtility.SetSelected(ideo);
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Ideos, false);
            yield return Wait.Frames(20);
            foreach (var w in Stage(ctx, "ideo-gleaner-meme-tip", written)) yield return w;
            foreach (var w in Stage(ctx, "ideo-gleaner-precept-tip", written)) yield return w;

            ideo.memes.Remove(gleanMeme);
            ideo.memes.Add(selfMeme);
            SetBelief(ctx, ideo, SelfMadeLoved);
            yield return Wait.Frames(20);
            foreach (var w in Stage(ctx, "ideo-selfmade-meme-tip", written)) yield return w;
            foreach (var w in Stage(ctx, "ideo-selfmade-precept-tip", written)) yield return w;
            Find.MainTabsRoot.EscapeCurrentTab(false);
            File.WriteAllText(Path.Combine(TourDir, "stage.txt"), "done");
            c.Step(written.Count == 6, "all six screenshots were written");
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
