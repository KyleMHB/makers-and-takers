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
        for (int i = 0; i < MakersAndTakersSettings.Rows.Count; i++)
        {
            var row = MakersAndTakersSettings.Rows[i];
            var rect = list.GetRect(Text.LineHeight + 6f);
            Widgets.DrawHighlightIfMouseover(rect);
            TooltipHandler.TipRegion(rect, row.DescriptionKey.Translate());
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect.LeftPart(0.7f), row.LabelKey.Translate());
            var field = new Rect(rect.xMax - FieldWidth - UnitWidth, rect.y + 2f, FieldWidth, rect.height - 4f);
            if (row.Percent) Widgets.Label(new Rect(field.xMax + 4f, rect.y, UnitWidth - 4f, rect.height), "%");
            Text.Anchor = TextAnchor.UpperLeft;
            if (DoNumberField(field, i, row)) changed = true;
            list.Gap(4f);
        }
        if (list.ButtonText("MakersAndTakers_Settings_Reset".Translate())) { settings.ResetToDefaults(); changed = true; }
        viewHeight = list.CurHeight;
        list.End();
        Widgets.EndScrollView();
        // The thought defs hold the event memories' mood, so they are refreshed when a value changes. Stats and the other
        // thoughts read the values live.
        if (changed) GearEvents.ApplySettings(settings.values);
    }

    private const float FieldWidth = 80f, UnitWidth = 24f;
    private readonly string[] buffers = new string[MakersAndTakersSettings.Rows.Count];
    private readonly float[] shown = new float[MakersAndTakersSettings.Rows.Count];

    /// <summary>
    /// One input box, in percent for fraction rows. The game's numeric field writes its text buffer back into the value
    /// whenever the box isn't focused, so the buffer is dropped when the value changed elsewhere (Reset to defaults, the
    /// values loading) and the box shows the new value instead of overwriting it.
    /// </summary>
    private bool DoNumberField(Rect rect, int i, SettingRow row)
    {
        float scale = row.Percent ? 100f : 1f;
        float before = Mathf.Round(row.Get(settings.values) * scale * 100f) / 100f;
        if (!Mathf.Approximately(before, shown[i])) buffers[i] = null;
        float edited = before;
        Widgets.TextFieldNumeric(rect, ref edited, ref buffers[i], row.Min * scale, row.Max * scale);
        shown[i] = edited;
        if (Mathf.Approximately(edited, before)) return false;
        row.Set(settings.values, edited / scale);
        return true;
    }
}
