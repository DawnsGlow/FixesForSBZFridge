using HarmonyLib;
using RimWorld;
using System.Runtime.CompilerServices;
using Verse;
using static FixesForSBZFridge.Cache;
using static FixesForSBZFridge.Constants;

namespace FixesForSBZFridge
{
    // Based on rimfridge's code. Credits to them.
    [HarmonyPatch(
        typeof(PathGridDoorsBlockedJob),
        nameof(PathGridDoorsBlockedJob.Execute),
        new Type[0]
    )]
    public static class IncreasePathCostThroughPrison
    {
        [HarmonyPostfix]
        public static void Postfix(PathGridDoorsBlockedJob __instance)
        {
            if (__instance.pawn == null
                || __instance.pawn.Faction is not { } faction || !faction.IsPlayer
                || __instance.pawn.HostFaction != null
                || __instance.pawn.IsSlave
               )
                return;

            Map map = __instance.map;

            if (!WallFridgeGrid[map].TryGetValue(__instance.dest, out var wallFridge))
                return;

            Room? pawnRoom = map.regionGrid.GetValidRegionAt(__instance.pawn.Position)?.Room;

            // If pawn is already in any of those prison rooms, skip adding cost entirely
            if (FridgeAdjacentRooms[map].TryGetValue(wallFridge, out var adjacentRooms))
            {
                foreach (Room r in adjacentRooms)
                {
                    if (r.IsPrisonCell && pawnRoom == r)
                        return;
                }
            }

            ref Unity.Collections.NativeArray<ushort> providerCost = ref __instance.providerCost;

            if (!FridgeAdjacentPrisonCells[map].TryGetValue(wallFridge, out var adjPrisonCells))
                return;

            for (int i = 0; i < adjPrisonCells.Length; i++)
                providerCost[CellIndicesUtility.CellToIndex(adjPrisonCells[i], map.Size.x)] += PrisonPathingCost;
        }
    }

    [HarmonyPatch(
        typeof(Room),
        nameof(Room.Notify_RoomShapeChanged),
        new Type[0]
    )]
    public static class TrackChangeOfPrisonCellStatusForRoom
    {
        [HarmonyPrefix]
        public static void Prefix(Room __instance, ref bool __state)
        {
            __state = __instance.IsPrisonCell;
        }

        [HarmonyPostfix]
        public static void Postfix(Room __instance, bool __state)
        {
            bool isPrisonCell = __instance.IsPrisonCell;

            if (isPrisonCell != __state)
            {
                if (
                            RoomAdjacentFridges.TryGetValue(__instance.Map, out var roomFridgesMap)
                        && roomFridgesMap.TryGetValue(__instance, out var fridges)
                        && fridges != null
                    )
                {
                    foreach (Building fridge in fridges)
                    {
                        HandleChangeOfPrisonCellStatusForRoom(fridge);
                    }
                }
            }
        }
    }

    public static class SocialProperness_IsSociallyProper
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsItemInFridgeAccessibleToPrisoner(Thing thing, Room roomOfPawn)
        {
            if (!WallFridgeGrid[thing.Map].TryGetValue(thing.Position, out var wallFridge))
                return false;

            if (RoomAdjacentFridges[thing.Map].TryGetValue(roomOfPawn, out var fridgesForRoom))
            {
                if (fridgesForRoom.Contains(wallFridge))
                    return true;
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsItemInFridgeAccessibleToPawn(Thing thing, Pawn pawn, ref bool propriety)
        {
            if (!WallFridgeGrid[thing.Map].TryGetValue(thing.Position, out var wallFridge))
                return false;

            if (!FridgeAdjacentRooms[thing.Map].TryGetValue(wallFridge, out var adjacentRooms))
                return false;

            if (thing.def == ThingDefOf.HemogenPack)
            {
                foreach (var room in adjacentRooms)
                {
                    if (!SocialProperness.BloodfeedingPrisonerInRoom(room))
                    {
                        propriety = true;
                        return true;
                    }
                }

                propriety = false;
                return true;
            }

            foreach (var room in adjacentRooms)
            {
                if (!room.IsPrisonCell)
                {
                    propriety = true;
                    return true;
                }
            }

            propriety = false;
            return true;
        }

        public static bool Postfix(bool isSociallyProper, Thing t, Pawn p, bool forPrisoner)
        {
            if (forPrisoner)
                return isSociallyProper || IsItemInFridgeAccessibleToPrisoner(t, RegionAndRoomQuery.GetRoom(p));

            bool propriety = false;
            if (IsItemInFridgeAccessibleToPawn(t, p, ref propriety))
                return propriety;

            return isSociallyProper;
        }
    }
}
