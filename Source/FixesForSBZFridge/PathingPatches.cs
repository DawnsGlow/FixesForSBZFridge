using HarmonyLib;
using RimWorld;
using System.Runtime.CompilerServices;
using Verse;
using Verse.AI;
using static FixesForSBZFridge.Cache;

namespace FixesForSBZFridge
{
    public static class Reachability_CanReach
    {
        public static void Prefix(LocalTargetInfo dest, ref PathEndMode peMode, Map ___map)
        {
            if (peMode == PathEndMode.OnCell)
            {
                if (dest.Thing?.def.category == ThingCategory.Item && WallFridgeGrid[___map].ContainsKey(dest.Cell))
                    peMode = PathEndMode.Touch;
            }
        }
    }

    public static class ReachabilityWithinRegion_ThingFromRegionListerReachable
    {
        public static void Prefix(Thing thing, Region region, ref PathEndMode peMode)
        {
            peMode = ChangePathEndModeForFridges(thing, region, peMode);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PathEndMode ChangePathEndModeForFridges(Thing thing, Region region, PathEndMode peMode)
        {
            if (peMode == PathEndMode.OnCell)
            {
                if (thing.def.category == ThingCategory.Item && WallFridgeGrid[region.Map].ContainsKey(thing.Position))
                    peMode = PathEndMode.Touch;
            }
            return peMode;
        }
    }

    [HarmonyPatch(typeof(GenClosest), nameof(GenClosest.ClosestThingReachable))]
    public static class GenClosest_ClosestThingReachable
    {
        [HarmonyPrefix]
        public static void Prefix(ThingRequest thingReq, ref PathEndMode peMode, TraverseParms traverseParams)
        {
            if (traverseParams.pawn == null)
                return;

            //Fix Drug pathing to wall fridge
            if (peMode == PathEndMode.OnCell && thingReq.group == ThingRequestGroup.Drug)
            {
                peMode = PathEndMode.ClosestTouch;
                return;
            }

            // Fix Animals eating food from wall fridge
            if (!traverseParams.pawn.RaceProps.Animal)
                return;

            if (traverseParams.pawn.Faction == Faction.OfPlayer
               || (traverseParams.pawn.HostFaction != null && traverseParams.pawn.HostFaction.PlayerRelationKind > FactionRelationKind.Hostile))
            {
                peMode = PathEndMode.ClosestTouch;
            }
        }
    }
}
