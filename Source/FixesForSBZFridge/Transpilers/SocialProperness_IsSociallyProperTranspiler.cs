using HarmonyLib;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace FixesForSBZFridge
{
    // Another code from rimfridge.
    public static class SocialProperness_IsSociallyProperTranspiler
    {
        [HarmonyTranspiler]
        static public IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> theInstructions,
            ILGenerator il
        )
        {
            /* Here we're looking for a piece of code that looks like:
                    ...
                    if (forPrisoner)
                    {
                        ...
                        Verse.GridsUtility.GetRoom(intVec, t.Map) == Verse.RegionAndRoomQuery.GetRoom(p)
                        ...
                    }
                    ...
                and replacing it with some code that looks like this:
                    ...
                    if (forPrisoner)
                    {
                        ...
                        Room room;
                            Verse.GridsUtility.GetRoom(intVec, t.Map) == (room = Verse.RegionAndRoomQuery.GetRoom(p))
                        ? true
                        : IsItemInFridgeAccessibleToPrisoner(t, room)
                        ...
                    }
                    bool propriety;
                    if (IsItemInFridgeAccessibleToPawn(t, p, ref propriety))
                    {
                        return propriety;
                    }
                    ...
            */

            const int forPrisonerArgument = 2;

            using IEnumerator<CodeInstruction> instructions = theInstructions.GetEnumerator();

            MethodInfo getRoomOfThing = typeof(RegionAndRoomQuery).GetMethod(
                nameof(RegionAndRoomQuery.GetRoom),
                new[] { typeof(Thing), typeof(RegionType) }
            );

            uint patchStage = 0;

            CodeInstruction instruction;
        findRelevantInstruction:
            if (!instructions.MoveNext()) goto noMoreInstructions;
            instruction = instructions.Current;

            yield return instruction;

            if (!instruction.IsLdarg(forPrisonerArgument))
            {
                goto findRelevantInstruction;
            }

            if (!instructions.MoveNext()) goto noMoreInstructions;
            instruction = instructions.Current;

            if ((instruction.opcode != OpCodes.Brfalse_S) & (instruction.opcode != OpCodes.Brfalse))
            {
                yield return instruction;
                goto findRelevantInstruction;
            }

            Label oldNotForPrisonerTargetLabel = (Label)instruction.operand;
            Label newNotForPrisonerTargetLabel = il.DefineLabel();

            instruction.operand = newNotForPrisonerTargetLabel;

            yield return instruction;
        findGetRoomOfThingCall:
            if (!instructions.MoveNext()) goto noMoreInstructions;
            instruction = instructions.Current;

            yield return instruction;

            if (!instruction.Calls(getRoomOfThing))
            {
                goto findGetRoomOfThingCall;
            }

            if (!instructions.MoveNext()) goto noMoreInstructions;
            instruction = instructions.Current;
        findCeqAfterGetRoomOfThingCall:
            if (instruction.opcode != OpCodes.Ceq)
            {
                yield return instruction;

                if (instruction.StoresLocal())
                {
                    instructions.MoveNext();
                    instruction = instructions.Current;

                    yield return instruction;

                    if (instruction.LoadsLocal())
                    {
                        instructions.MoveNext();
                        instruction = instructions.Current;
                        goto findCeqAfterGetRoomOfThingCall;
                    }
                }

                goto findRelevantInstruction;
            }

            ++patchStage;

            LocalBuilder roomLocal = il.DeclareLocal(typeof(Room));

            yield return CodeInstruction.StoreLocal(roomLocal.LocalIndex);
            yield return CodeInstruction.LoadLocal(roomLocal.LocalIndex);

            yield return instruction;

            Label callIsThingSociallyProperForPrisonerLabel = il.DefineLabel();
            Label useRoomCheckResultLabel = il.DefineLabel();

            yield return new CodeInstruction(OpCodes.Brfalse_S, callIsThingSociallyProperForPrisonerLabel);
            yield return new CodeInstruction(OpCodes.Ldc_I4_1);
            yield return new CodeInstruction(OpCodes.Br_S, useRoomCheckResultLabel);
            yield return new CodeInstruction(OpCodes.Ldarg_0).LabelWith(callIsThingSociallyProperForPrisonerLabel);
            yield return CodeInstruction.LoadLocal(roomLocal.LocalIndex);
            yield return new CodeInstruction(
                OpCodes.Call,
                typeof(SocialProperness_IsSociallyProper).GetMethod(
                    nameof(SocialProperness_IsSociallyProper.IsItemInFridgeAccessibleToPrisoner)
                )
            );

            instructions.MoveNext();
            instruction = instructions.Current;

            instruction.labels.Add(useRoomCheckResultLabel);

            yield return instruction;
        findNotForPrisonerTarget:
            if (!instructions.MoveNext()) goto noMoreInstructions;
            instruction = instructions.Current;

            if (!instruction.labels.Contains(oldNotForPrisonerTargetLabel))
            {
                yield return instruction;

                goto findNotForPrisonerTarget;
            }

            LocalBuilder proprietyLocal = il.DeclareLocal(typeof(bool));

            yield return new CodeInstruction(OpCodes.Ldarg_0).LabelWith(newNotForPrisonerTargetLabel);
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return CodeInstruction.LoadLocal(proprietyLocal.LocalIndex, true);
            yield return new CodeInstruction(
                OpCodes.Call,
                typeof(SocialProperness_IsSociallyProper).GetMethod(
                    nameof(SocialProperness_IsSociallyProper.IsItemInFridgeAccessibleToPawn)
                )
            );
            yield return new CodeInstruction(OpCodes.Brfalse_S, oldNotForPrisonerTargetLabel);
            yield return CodeInstruction.LoadLocal(proprietyLocal.LocalIndex);
            yield return new CodeInstruction(OpCodes.Ret);

            yield return instruction;

            goto findRelevantInstruction;
        noMoreInstructions:
            if ((patchStage != 0) & ((patchStage & 2) == 0))
            {
                yield break;
            }

            throw new Exception("[FixesForSBZFridge] The transpiler patch for `SocialProperness.IsSociallyProper` failed to apply, so we're falling back to a slower postfix patch.");
        }
    }

    internal static class CodeInstructionExtensions
    {
        internal static CodeInstruction LabelWith(this CodeInstruction instruction, Label label)
        {
            instruction.labels.Add(label);
            return instruction;
        }

        internal static bool StoresLocal(this CodeInstruction instruction)
        {
            return instruction.StoresLocal(out int actualIndex);
        }

        internal static bool StoresLocal(this CodeInstruction instruction, out int localIndex)
        {
            uint opcode = (ushort)instruction.opcode.Value;

            if (opcode == 0x0013) /* Stloc_S */
            {
                localIndex = instruction.operand is LocalBuilder l ? l.LocalIndex : (byte)instruction.operand;
                return true;
            }
            else if (opcode >= 0x000A) /* Stloc_0 */
            {
                if (opcode <= 0x000D) /* Stloc_3 */
                {
                    localIndex = (int)(opcode - 0x000A);
                    return true;
                }

                if (opcode == 0xFE0E) /* Stloc */
                {
                    localIndex = instruction.operand is LocalBuilder l ? l.LocalIndex : (ushort)instruction.operand;
                    return true;
                }
            }

            localIndex = -1;
            return false;
        }

        internal static bool LoadsLocal(this CodeInstruction instruction)
        {
            return instruction.LoadsLocal(out int actualIndex);
        }

        internal static bool LoadsLocal(this CodeInstruction instruction, out int localIndex)
        {
            uint opcode = (ushort)instruction.opcode.Value;

            if (opcode == 0x0011) /* Ldloc_S */
            {
                localIndex = instruction.operand is LocalBuilder l ? l.LocalIndex : (byte)instruction.operand;
                return true;
            }
            else if (opcode >= 0x0006) /* Ldloc_0 */
            {
                if (opcode <= 0x0009) /* Ldloc_3 */
                {
                    localIndex = (int)(opcode - 0x0006);
                    return true;
                }

                if (opcode == 0xFE0C) /* Ldloc */
                {
                    localIndex = instruction.operand is LocalBuilder l ? l.LocalIndex : (ushort)instruction.operand;
                    return true;
                }
            }

            localIndex = -1;
            return false;
        }
    }
}
