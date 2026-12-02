using HarmonyLib;
using Verse;

namespace MakersAndTakers;

public class MakersAndTakersMod : Mod
{
    public const string HarmonyId = "kylemhb.makersandtakers";

    public MakersAndTakersMod(ModContentPack content) : base(content)
    {
        new Harmony(HarmonyId).PatchAll(typeof(MakersAndTakersMod).Assembly);
    }
}
