using System.Runtime.CompilerServices;
using Verse;
using static FixesForSBZFridge.Helpers;

namespace FixesForSBZFridge
{
    internal static class Cache
    {
        internal static Dictionary<Map, HashSet<Building>> FridgeList = new();
        internal static Dictionary<Map, Dictionary<IntVec3, Building>> WallFridgeGrid = new();
        internal static Dictionary<Map, Dictionary<Building, Room[]>> FridgeAdjacentRooms = new();
        internal static Dictionary<Map, Dictionary<Building, IntVec3[]>> FridgeAdjacentPrisonCells = new();
        internal static Dictionary<Map, Dictionary<Room, HashSet<Building>>> RoomAdjacentFridges = new();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static bool TryGetFridgeAt(Map map, IntVec3 cell, out Building? fridge)
        {
            fridge = null;
            if (WallFridgeGrid.TryGetValue(map, out var mapCache))
            {
                return mapCache.TryGetValue(cell, out fridge);
            }
            return false;
        }

        internal static void AddFridge(Building fridge) 
        {
            if (!IsWallFridge(fridge))
                return;

            FridgeList[fridge.Map].Add(fridge);

            CellRect occupied = GenAdj.OccupiedRect(fridge);
            foreach (IntVec3 cell in occupied)
            {
                WallFridgeGrid[fridge.Map][cell] = fridge;
            }
        }

        internal static void RemoveFridge(Building fridge)
        {
            if (!IsWallFridge(fridge))
                return;

            Map map = fridge.Map;

            CellRect occupied = GenAdj.OccupiedRect(fridge);
            foreach (IntVec3 cell in occupied)
            {
                WallFridgeGrid[map].Remove(cell);
            }

            FridgeAdjacentRooms[map].Remove(fridge);
            FridgeAdjacentPrisonCells[map].Remove(fridge);
            foreach (var fridges in RoomAdjacentFridges[map].Values)
            {
                fridges.Remove(fridge);
            }

            FridgeList[map].Remove(fridge);
        }

        public static void HandleChangeOfRegionsAndRoomsForAllFridges(Map map)
        {
            RoomAdjacentFridges[map].Clear();
            foreach (var fridge in FridgeList[map])
            {
                HandleChangeOfRegionsAndRooms(fridge);
            }
        }

        internal static void HandleChangeOfRegionsAndRooms(Building fridge)
        {
            Map map = fridge.Map;
            RoomAdjacentFridges.TryGetValue(map, out var RoomFridgesMap);

            HashSet<Room> adjacentRoomsSet = new();
            foreach (IntVec3 cell in GenAdjFast.AdjacentCells8Way(fridge))
            {
                if (!cell.InBounds(map))
                    continue;

                Room? room = map.regionGrid.GetValidRegionAt(cell)?.Room;
                if (room != null)
                {
                    adjacentRoomsSet.Add(room);
                    if (!RoomFridgesMap.TryGetValue(room, out var _)) 
                        RoomFridgesMap[room] = new HashSet<Building>();
                }
            }

            FridgeAdjacentRooms.TryGetValue(map, out var FridgeRoomsMap);

            FridgeRoomsMap[fridge] = adjacentRoomsSet.ToArray();

            foreach (var room in RoomFridgesMap.Keys.ToArray())
            {
                if (!adjacentRoomsSet.Contains(room))
                    RoomFridgesMap[room].Remove(fridge);
            }

            foreach (Room room in adjacentRoomsSet)
            {
                RoomFridgesMap[room].Add(fridge);
            }

            HandleChangeOfPrisonCellStatusForRoom(fridge);
        }

        internal static void HandleChangeOfPrisonCellStatusForRoom(Building fridge)
        {
            Map map = fridge.Map;
            FridgeAdjacentPrisonCells.TryGetValue(map, out var FridgePrisonCellsMap);
            var prisonCells = new List<IntVec3>();

            foreach (IntVec3 cell in GenAdjFast.AdjacentCells8Way(fridge))
            {
                if (!cell.InBounds(map))
                    continue;

                Room? room = RegionAndRoomQuery.DistirctAtFast(cell, map)?.Room;
                if (room != null && room.IsPrisonCell)
                    prisonCells.Add(cell);
            }

            FridgePrisonCellsMap[fridge] = prisonCells.ToArray();
        }
    }

    public class CacheMapComponent : MapComponent
    {
        public CacheMapComponent(Map map) : base(map) 
        {
            Cache.FridgeList[map] = new HashSet<Building>();
            Cache.WallFridgeGrid[map] = new Dictionary<IntVec3, Building>();
            Cache.FridgeAdjacentRooms[map] = new Dictionary<Building, Room[]>();
            Cache.FridgeAdjacentPrisonCells[map] = new Dictionary<Building, IntVec3[]>();
            Cache.RoomAdjacentFridges[map] = new Dictionary<Room, HashSet<Building>>();
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();

            // Add Existing Fridges when save is loaded
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (IsWallFridge(building))
                {
                    Cache.AddFridge(building);
                }
            }

            Cache.HandleChangeOfRegionsAndRoomsForAllFridges(this.map);

            map.events.BuildingSpawned += Cache.AddFridge;
            map.events.RegionsRoomsChanged += () => Cache.HandleChangeOfRegionsAndRoomsForAllFridges(map);
        }

        public override void MapRemoved()
        {
            Cache.FridgeList.Remove(this.map);
            Cache.WallFridgeGrid.Remove(this.map);
            Cache.FridgeAdjacentPrisonCells.Remove(this.map);
            Cache.FridgeAdjacentRooms.Remove(this.map);
            Cache.RoomAdjacentFridges.Remove(this.map);
        }
    }
}
