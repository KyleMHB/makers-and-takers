using HarmonyLib;
using MakersAndTakers.Events;
using MakersAndTakers.Model;
using UnityEngine;
using Verse;

namespace MakersAndTakers;

public class MakersAndTakersMod : Mod
{
    public const string HarmonyId = "kylemhb.makersandtakers";

    /// <summary>The values every rule reads: the saved mod settings, or the spec defaults until they load.</summary>
    public static OriginSettings Values { get; internal set; } = new OriginSettings();

    private readonly MakersAndTakersSettings settings;
    private Vector2 scroll;
    private float viewHeight = 1000f;

    public MakersAndTakersMod(ModContentPack content) : base(content)
    {
        settings = GetSettings<MakersAndTakersSettings>();
        Values = settings.values;
        new Harmony(HarmonyId).PatchAll(typeof(MakersAndTakersMod).Assembly);
    }

    public override string SettingsCategory() => "MakersAndTakers_Settings_Title".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        var view = new Rect(0f, 0f, inRect.width - 20f, viewHeight);
        Widgets.BeginScrollView(inRect, ref scroll, view);
        var list = new Listing_Standard();
        list.Begin(view);
        bool changed = false;
        foreach (var row in MakersAndTakersSettings.Rows)
        {
            float current = row.Get(settings.values);
            list.Label($"{row.LabelKey.Translate()}: {row.Format(current)}", tooltip: row.DescriptionKey.Translate());
            float moved = Mathf.Round(list.Slider(current, row.Min, row.Max) / row.Step) * row.Step;
            if (!Mathf.Approximately(moved, current)) { row.Set(settings.values, moved); changed = true; }
            list.Gap(6f);
        }
        if (list.ButtonText("MakersAndTakers_Settings_Reset".Translate())) { settings.ResetToDefaults(); changed = true; }
        viewHeight = list.CurHeight;
        list.End();
        Widgets.EndScrollView();
        // The thought defs hold the event memories' mood, so they are refreshed when a slider moves. Stats and the other
        // thoughts read the values live.
        if (changed) GearEvents.ApplySettings(settings.values);
    }
}
