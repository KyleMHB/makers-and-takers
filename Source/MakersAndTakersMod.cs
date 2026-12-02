using HarmonyLib;
using MakersAndTakers.Model;
using Verse;

namespace MakersAndTakers;

public class MakersAndTakersMod : Mod
{
    public const string HarmonyId = "kylemhb.makersandtakers";

    /// <summary>The values every rule reads. Spec defaults until the mod settings (ticket 07) fill it.</summary>
    public static OriginSettings Values { get; internal set; } = new OriginSettings();

    public MakersAndTakersMod(ModContentPack content) : base(content)
    {
        new Harmony(HarmonyId).PatchAll(typeof(MakersAndTakersMod).Assembly);
    }
}
