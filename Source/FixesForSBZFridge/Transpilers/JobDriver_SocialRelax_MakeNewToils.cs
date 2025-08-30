using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;

namespace FixesForSBZFridge
{
    static class JobDriver_SocialRelax_MakeNewToils
    {
        public static MethodBase TargetMethod()
        {
            // Patch the MoveNext() of the compiler-generated iterator class
            return typeof(JobDriver_SocialRelax).GetNestedType("<MakeNewToils>d__12", BindingFlags.NonPublic | BindingFlags.Instance).GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            bool replaced = false;

            for (int i = 0; i < codes.Count; i++)
            {
                var c = codes[i];

                // Find Method Call: TargetIndex.C, PathEndMode.OnCell, bool, call GotoThing
                if (i + 3 < codes.Count &&
                    c.opcode == OpCodes.Ldc_I4_3 &&               // TargetIndex.C
                    codes[i + 1].opcode == OpCodes.Ldc_I4_1 &&   // PathEndMode.OnCell
                    codes[i + 2].opcode == OpCodes.Ldc_I4_0 &&   // bool argument
                    codes[i + 3].opcode == OpCodes.Call &&
                    codes[i + 3].operand is MethodInfo mi &&
                    mi.Name == "GotoThing")
                {
                    // Replace PathEndMode.OnCell (1) with ClosestTouch (3)
                    yield return c; // TargetIndex.C
                    yield return new CodeInstruction(OpCodes.Ldc_I4_3); // PathEndMode.ClosestTouch
                    yield return codes[i + 2]; // bool argument
                    yield return codes[i + 3]; // call GotoThing

                    replaced = true;
                    i += 3;
                    continue;
                }

                yield return c;
            }

            if (!replaced)
                throw new Exception("[FixesForSBZFridge] Transpiler did not replace PathEndMode.OnCell for TargetIndex.C. IL may have changed.");
        }
    }
}
