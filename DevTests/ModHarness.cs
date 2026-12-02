using System;
using System.Collections.Generic;
using System.Linq;
using RimWorldDevTests;

namespace MakersAndTakers.DevTests;

/// <summary>
/// A Makers and Takers batch. Batches are found by reflection, so a new feature adds a file with a subclass and edits
/// nothing here. <see cref="RunAllOrder"/> places it in run-all; leave <see cref="InRunAll"/> true unless it's a showcase.
/// </summary>
public abstract class MakersBatch : Batch
{
    public virtual int RunAllOrder => 100;
    public virtual bool InRunAll => true;
}

public sealed class ModHarness : HarnessSettings
{
    public override string DisplayName => "Makers and Takers";
    public override string ArgPrefix => "makers";
    public override string PackageId => "kylemhb.makersandtakers";
    public override Type ProductionType => typeof(MakersAndTakersMod);
    public override string IdentityPrefix => "MakersTest-";
    public override string EvidenceFolder => "MakersAndTakersTests";
    public override string ColonyName => "Makers and Takers Test Colony";
    public override string ErrorMarker => "MakersAndTakers";
    public override bool FailOnModErrors => true;
    // Keep equal to deploy.ps1's folders and devtests.json's runtimeFolders and runtimeFiles.
    public override string[] RuntimeFolders => new[] { "About", "1.6", "1.7", "Defs", "Patches", "Languages", "Textures" };
    public override string[] RuntimeFiles => new[] { "LoadFolders.xml", "LICENSE" };

    private static List<MakersBatch> Found() => typeof(ModHarness).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(MakersBatch).IsAssignableFrom(t))
        .Select(t => (MakersBatch)Activator.CreateInstance(t))
        .OrderBy(b => b.RunAllOrder).ThenBy(b => b.Id, StringComparer.Ordinal)
        .ToList();

    public override IEnumerable<Batch> CreateBatches() => Found();

    public override IEnumerable<string> RunAll => Found().Where(b => b.InRunAll).Select(b => b.Id);
}
