using HarmonyLib;
using System.Reflection;
using System.Reflection.Emit;

namespace FixesForSBZFridge
{
    // There is only one call to ReachabilityWithinRegion_ThingFromRegionListerReachable that might have PathEndMode.OnCell 
    public static class RegionProcessorClosestThingReachable_ProcessThingTranspiler
    {
        /*
        // The transpiler will change
        // ReachabilityWithinRegion.ThingFromRegionListerReachable(t.SpawnedParentOrMe, reg, peMode, traverseParams.pawn) to
        // ReachabilityWithinRegion.ThingFromRegionListerReachable(t.SpawnedParentOrMe,
        //                                                         reg,
        //                                                         ChangePathEndModeForFridges(t.SpawnedParentOrMe, reg, peMode),
        //                                                         traverseParams.pawn
        //                                                         )
        */
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var changeMethod = AccessTools.Method(
                typeof(ReachabilityWithinRegion_ThingFromRegionListerReachable),
                nameof(ReachabilityWithinRegion_ThingFromRegionListerReachable.ChangePathEndModeForFridges)
            );

            bool replaced = false;

            for (int i = 0; i < codes.Count; i++)
            {
                if (i > 0 &&
                    codes[i].opcode == OpCodes.Ldfld &&
                    codes[i].operand is FieldInfo fi &&
                    fi.Name == "peMode" &&
                    codes[i - 1].opcode == OpCodes.Ldarg_0)
                {
                    codes[i - 1] = new CodeInstruction(OpCodes.Ldarg_2);
                    codes[i] = new CodeInstruction(OpCodes.Ldarg_1);
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0));
                    codes.Insert(i + 2, new CodeInstruction(OpCodes.Ldfld, fi));
                    codes.Insert(i + 3, new CodeInstruction(OpCodes.Call, changeMethod));

                    replaced = true;
                    break;
                }
            }

            if (!replaced)
                throw new Exception("[FixesForSBZFridge] The transpiler patch for ProcessThing failed.");

            return codes;
        }
    }
}
