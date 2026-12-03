using System;
using System.Collections.Generic;
using MakersAndTakers.Model;
using Verse;

namespace MakersAndTakers;

/// <summary>One setting row: how it reads and writes the settings object, its range, and how its value is shown.</summary>
public sealed class SettingRow
{
    public string Key;
    public string LabelKey;
    public string DescriptionKey;
    public Func<OriginSettings, float> Get;
    public Action<OriginSettings, float> Set;
    public float Min, Max, Step;
    /// <summary>Fractions are shown as percentages, mood values as signed whole numbers.</summary>
    public bool Percent;

    public string Format(float value) => Percent ? (value * 100f).ToString("0.#") + "%" : value.ToString("+0.##;-0.##;0");
}

/// <summary>Saves the values <see cref="MakersAndTakersMod.Values"/> serves, one key per setting row.</summary>
public class MakersAndTakersSettings : ModSettings
{
    public OriginSettings values = new OriginSettings();

    public static readonly List<SettingRow> Rows = new List<SettingRow>
    {
        Row("likedBonus", true, 0f, 0.5f, 0.01f, v => v.likedBonus, (v, x) => v.likedBonus = x),
        Row("likedPenalty", true, 0f, 0.5f, 0.01f, v => v.likedPenalty, (v, x) => v.likedPenalty = x),
        Row("lovedBonus", true, 0f, 0.5f, 0.01f, v => v.lovedBonus, (v, x) => v.lovedBonus = x),
        Row("lovedPenalty", true, 0f, 0.5f, 0.01f, v => v.lovedPenalty, (v, x) => v.lovedPenalty = x),
        Row("allFitMood", false, 0f, 20f, 1f, v => v.allFitMood, (v, x) => v.allFitMood = x),
        Row("offSideMoodPerItem", false, -10f, 0f, 1f, v => v.offSideMoodPerItem, (v, x) => v.offSideMoodPerItem = x),
        Row("soldOurWorkMemory", false, -20f, 20f, 1f, v => v.soldOurWorkMemory, (v, x) => v.soldOurWorkMemory = x),
        Row("tookSpoilsMemory", false, -20f, 20f, 1f, v => v.tookSpoilsMemory, (v, x) => v.tookSpoilsMemory = x),
        Row("likedApparelScore", false, 0f, 2f, 0.05f, v => v.likedApparelScore, (v, x) => v.likedApparelScore = x),
        Row("lovedApparelScore", false, 0f, 2f, 0.05f, v => v.lovedApparelScore, (v, x) => v.lovedApparelScore = x),
    };

    private static SettingRow Row(string key, bool percent, float min, float max, float step, Func<OriginSettings, float> get, Action<OriginSettings, float> set) =>
        new SettingRow
        {
            Key = key, LabelKey = "MakersAndTakers_Setting_" + key, DescriptionKey = "MakersAndTakers_Setting_" + key + "_Desc",
            Get = get, Set = set, Min = min, Max = max, Step = step, Percent = percent,
        };

    /// <summary>Puts every value back to the spec default, in place so every reader of <see cref="MakersAndTakersMod.Values"/> sees it.</summary>
    public void ResetToDefaults()
    {
        var defaults = new OriginSettings();
        foreach (var row in Rows) row.Set(values, row.Get(defaults));
    }

    public override void ExposeData()
    {
        var defaults = new OriginSettings();
        foreach (var row in Rows)
        {
            float value = row.Get(values), fallback = row.Get(defaults);
            Scribe_Values.Look(ref value, row.Key, fallback);
            row.Set(values, value);
        }
    }
}
