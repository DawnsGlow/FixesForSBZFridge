using FixesForSBZFridge;
using HarmonyLib;
using System.Reflection.Emit;
using Verse;

public static class Reachability_CanReachTranspiler
{
    // Inline the function call to benefit from Reachability.CanReach's early returns
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var codes = new List<CodeInstruction>(instructions);

        var mapField = AccessTools.Field(typeof(Reachability), "map");
        var prefix = AccessTools.Method(typeof(Reachability_CanReach), nameof(Reachability_CanReach.Prefix));

        bool injected = false;

        for (int i = 0; i < codes.Count; i++)
        {
            var instr = codes[i];

            // Find first use of peMode (arg3)
            if (!injected && (instr.opcode == OpCodes.Ldarg_3 || instr.opcode == OpCodes.Ldarga_S && (byte)instr.operand == 3))
            {
                injected = true;

                yield return new CodeInstruction(OpCodes.Ldarg_2);        // dest
                yield return new CodeInstruction(OpCodes.Ldarga_S, 3);    // ref peMode
                yield return new CodeInstruction(OpCodes.Ldarg_0);        // this
                yield return new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Reachability), "map"));
                yield return new CodeInstruction(OpCodes.Call, prefix);   // call Prefix
            }

            yield return instr;
        }
    }
}
