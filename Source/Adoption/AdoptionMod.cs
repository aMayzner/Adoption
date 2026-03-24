using HarmonyLib;
using Verse;

namespace Adoption
{
    [StaticConstructorOnStartup]
    public static class AdoptionMod
    {
        static AdoptionMod()
        {
            new Harmony("anna.adoption").PatchAll();
        }
    }
}
