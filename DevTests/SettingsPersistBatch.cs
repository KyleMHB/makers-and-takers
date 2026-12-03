using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakersAndTakers.Events;
using RimWorld;
using RimWorldDevTests;
using Verse;
using static MakersAndTakers.DevTests.GearKit;

namespace MakersAndTakers.DevTests;

// Ticket 07: settings survive a restart. Two batches that must run in separate game launches (run write, close-session, run
// check). They write to the runner's own save-data folder only; both refuse to write if the settings path is outside
// work/userdata. Outside run-all so a normal run never leaves non-default settings behind.
public abstract class SettingsPersistBase : MakersBatch
{
    public override bool InRunAll => false;
    public override int SegmentCount => 1;

    protected const float Bonus = 0.17f, OffSide = -4f;

    protected static string SettingsFile() =>
        Directory.GetFiles(GenFilePaths.ConfigFolderPath, "Mod_*MakersAndTakers*.xml").FirstOrDefault()
        ?? Path.Combine(GenFilePaths.ConfigFolderPath, "(missing)");

    protected static bool InRunnerFolder() => GenFilePaths.ConfigFolderPath.Replace('\\', '/').Contains("work/userdata/makers");
}

public sealed class SettingsPersistWriteBatch : SettingsPersistBase
{
    private const string Case = "makers.settings-persist.write";
    public override string Id => "makers-persist-write";
    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Case, Levels.Mechanical, "liked bonus 17% and off-side mood -4 are written to the runner's settings file"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var c = ctx.Begin(Case);
        c.Observe("configFolder", GenFilePaths.ConfigFolderPath);
        if (!Kit.Require(ctx, Case, (InRunnerFolder(), "the config folder is the runner's own save-data folder"))) yield break;
        var values = MakersAndTakersMod.Values;
        values.likedBonus = Bonus;
        values.offSideMoodPerItem = OffSide;
        GearEvents.ApplySettings(values);
        LoadedModManager.GetMod<MakersAndTakersMod>().WriteSettings();
        var file = SettingsFile();
        c.Observe("file", file);
        var text = File.Exists(file) ? File.ReadAllText(file) : "";
        c.Step(text.Contains("<likedBonus>0.17") && text.Contains("<offSideMoodPerItem>-4</offSideMoodPerItem>"),
            "the settings file on disk holds likedBonus 0.17 and offSideMoodPerItem -4");
        c.Conclude();
    }
}

public sealed class SettingsPersistCheckBatch : SettingsPersistBase
{
    private const string Case = "makers.settings-persist.after-restart";
    public override string Id => "makers-persist-check";
    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Case, Levels.Mechanical, "in a fresh launch (--mods persist, which seeds the file the write batch produced) the mod's loaded values are the 17% and -4 written by the previous launch; then defaults are written back"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        yield return Wait.Ticks(1);
        var c = ctx.Begin(Case);
        if (!Kit.Require(ctx, Case, (InRunnerFolder(), "the config folder is the runner's own save-data folder"))) yield break;
        var values = MakersAndTakersMod.Values;
        c.Expect("likedBonus", Bonus).Observe("likedBonus", values.likedBonus);
        c.Expect("offSideMoodPerItem", OffSide).Observe("offSideMoodPerItem", values.offSideMoodPerItem);
        c.Step(Near(values.likedBonus, Bonus), "liked bonus loaded as 17% after the restart");
        c.Step(Near(values.offSideMoodPerItem, OffSide), "off-side mood loaded as -4 after the restart");
        // Restore: defaults back to the runner's file so later runs start clean.
        var mod = LoadedModManager.GetMod<MakersAndTakersMod>();
        mod.GetSettings<MakersAndTakersSettings>().ResetToDefaults();
        GearEvents.ApplySettings(MakersAndTakersMod.Values);
        mod.WriteSettings();
        c.Conclude();
    }
}
