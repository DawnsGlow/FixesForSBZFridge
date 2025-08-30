using HarmonyLib;
using RimWorld;
using System.Reflection;
using System.Reflection.Emit;
using Verse;
using static FixesForSBZFridge.Cache;

// Credit to Rimfridge. This code is based on Rimfridge's Code.
namespace FixesForSBZFridge
{
    [HarmonyPatch(
        typeof(TradeUtility),
        nameof(TradeUtility.AllLaunchableThingsForTrade),
        new[] { typeof(Map), typeof(ITrader) }
    )]
    public static class FridgeItemsTradeableAtCommsConsole
    {
        [HarmonyPostfix]
        public static IEnumerable<Thing> Postfix(IEnumerable<Thing> originalThings, Map map, ITrader trader)
        {
            foreach (Thing thing in originalThings) yield return thing;

            if (!FridgeList.TryGetValue(map, out var fridges) || fridges.Count == 0)
                yield break;

            foreach (var fridge in fridges)
            {
                if (fridge is Building_Storage storage)
                {
                    var slotGroup = storage.GetSlotGroup();
                    if (slotGroup == null) continue;

                    foreach (Thing refrigeratedItem in slotGroup.HeldThings)
                    {
                        if (refrigeratedItem.def.category == ThingCategory.Item && 
                            TradeUtility.PlayerSellableNow(refrigeratedItem, trader))
                        {
                            yield return refrigeratedItem;
                        }
                    }
                }
            }
        }
    }

    [HarmonyPatch]
    public static class CommsConsoleWorksWithoutTradeBeaconIfFridgeExists
    {
        static public bool FridgesAllowCommsToBeInitiated(PassingShip passingShip)
        {
            Map map = passingShip.Map;

            if (!FridgeList.TryGetValue(map, out var fridges) || fridges.Count == 0)
                return false;

            foreach (var fridge in fridges)
            {
                var powerComp = fridge.GetComp<CompPowerTrader>();
                if (powerComp == null || powerComp.PowerOn)
                    return true;
            }

            return false;
        }

        [HarmonyTargetMethods]
        static public IEnumerable<MethodBase> FindDelegates()
        {
            foreach (Type nestedType in typeof(PassingShip).GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Static))
            {
                foreach (MethodInfo method in nestedType.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (method.ReturnType == typeof(void) && method.GetParameters().Length == 0)
                    {
                        yield return method;
                    }
                }
            }
        }

        [HarmonyTranspiler]
        static public IEnumerable<CodeInstruction> FridgesAllowCommsToBeInitiated_Transpiler(IEnumerable<CodeInstruction> instructions,MethodBase method)
        {
            FieldInfo? passingShipCapture = null;

            foreach (FieldInfo field in method.DeclaringType.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType == typeof(PassingShip))
                {
                    if (passingShipCapture != null)
                    {
                        goto irrelevantMethod;
                    }

                    passingShipCapture = field;
                }
            }

            if (passingShipCapture == null)
            {
                goto irrelevantMethod;
            }

            CodeInstruction? previous = null;

            foreach (CodeInstruction instruction in instructions)
            {
                if (
                        instruction.LoadsConstant("MessageNeedBeaconToTradeWithShip")
                    && previous != null
                    && previous.Branches(out Label? foundBeaconsLabel)
                    && foundBeaconsLabel.HasValue
                )
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, passingShipCapture);
                    yield return new CodeInstruction(
                        OpCodes.Call,
                        typeof(CommsConsoleWorksWithoutTradeBeaconIfFridgeExists).GetMethod(
                            nameof(FridgesAllowCommsToBeInitiated)
                        )
                    );
                    yield return new CodeInstruction(OpCodes.Brtrue, foundBeaconsLabel.Value);
                }

                yield return instruction;

                previous = instruction;
            }

            yield break;
        irrelevantMethod:
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
            }
        }
    }
}
