using HarmonyLib;
using Verse;
using Verse.AI;
using static FixesForSBZFridge.Helpers;

namespace FixesForSBZFridge
{
    internal class OtherPatches
    {
        [HarmonyPatch(typeof(Building))]
        [HarmonyPatch("DeSpawn")]
        public static class Building_DeSpawn_Patch
        {
            public static void Prefix(Building __instance, DestroyMode mode)
            {
                if (!IsWallFridge(__instance))
                    return;

                Cache.RemoveFridge(__instance);
            }
        }
    }
}
