using HarmonyLib;
using Verse;
using static FixesForSBZFridge.Constants;

namespace FixesForSBZFridge
{
    [StaticConstructorOnStartup]
    public static class FixesForSBZFridgeMod
    {
        static FixesForSBZFridgeMod()
        {
            if (ModLister.GetActiveModWithIdentifier(SBZFridgeModID) != null)
            {
                var harmony = new Harmony(ModID);
                harmony.PatchAll();
                Patcher.PatchMethods(harmony);
            }
            else
            {
                Log.Message("[FixesForSBZFridge] sbz.NeatStorageFridge not found, skipping patches.");
            }
        }
    }
}
