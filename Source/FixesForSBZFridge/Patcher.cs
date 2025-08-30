using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;
using Verse.AI;

namespace FixesForSBZFridge
{
    internal class Patcher
    {
        internal static void PatchMethods(Harmony harmony)
        {
            MethodInfo SocialProperness_IsSociallyProperMethod = typeof(SocialProperness).GetMethod(nameof(SocialProperness.IsSociallyProper),new Type[] { typeof(Thing), typeof(Pawn), typeof(bool), typeof(bool) });
            MethodInfo Reachability_CanReachMethod = AccessTools.Method(typeof(Reachability), nameof(Reachability.CanReach), new Type[] { typeof(IntVec3), typeof(LocalTargetInfo), typeof(PathEndMode), typeof(TraverseParms) });

            try
            {
                // Try transpiler patch
                harmony.Patch(SocialProperness_IsSociallyProperMethod, transpiler: new HarmonyMethod(typeof(SocialProperness_IsSociallyProperTranspiler).GetMethod(nameof(SocialProperness_IsSociallyProperTranspiler.Transpiler))));
            } 
            catch(Exception e)
            {
                // Fallback to postfix patch if transpiler doesn't work
                Log.Message(e);
                Log.Warning("[FixesForSBZFridge] Transpiler for SocialProperness.IsSociallyProperMethod failed. Falling back to slower postfix patch");
                harmony.Patch(SocialProperness_IsSociallyProperMethod, postfix: new HarmonyMethod(typeof(SocialProperness_IsSociallyProper).GetMethod(nameof(SocialProperness_IsSociallyProper.Postfix))));
            }

            try
            {
                harmony.Patch(AccessTools.Method(typeof(RegionProcessorClosestThingReachable), "ProcessThing", new System.Type[] { typeof(Region), typeof(Thing) }), transpiler: new HarmonyMethod(typeof(RegionProcessorClosestThingReachable_ProcessThingTranspiler).GetMethod(nameof(RegionProcessorClosestThingReachable_ProcessThingTranspiler.Transpiler))));
            }
            catch(Exception e) 
            {
                Log.Message(e);
                Log.Warning("[FixesForSBZFridge] Transpiler for RegionProcessorClosestThingReachable.ProcessThing failed. Falling back to slower prefix patch");
                harmony.Patch(AccessTools.Method(typeof(ReachabilityWithinRegion), nameof(ReachabilityWithinRegion.ThingFromRegionListerReachable), new System.Type[] { typeof(Thing), typeof(Region), typeof(PathEndMode), typeof(Pawn) }), prefix: new HarmonyMethod(typeof(ReachabilityWithinRegion_ThingFromRegionListerReachable).GetMethod(nameof(ReachabilityWithinRegion_ThingFromRegionListerReachable.Prefix))));
            }

            try
            {
                harmony.Patch(Reachability_CanReachMethod, transpiler: new HarmonyMethod(typeof(Reachability_CanReachTranspiler).GetMethod(nameof(Reachability_CanReachTranspiler.Transpiler))));
            }
            catch(Exception e)
            {
                Log.Message(e);
                Log.Warning("[FixesForSBZFridge] Transpiler for Reachability.CanReach failed. Falling back to slower prefix patch");
                harmony.Patch(Reachability_CanReachMethod, prefix: new HarmonyMethod(typeof(Reachability_CanReach).GetMethod(nameof(Reachability_CanReach.Prefix))));
            }

            try
            {
                harmony.Patch(JobDriver_SocialRelax_MakeNewToils.TargetMethod(), transpiler: new HarmonyMethod(typeof(JobDriver_SocialRelax_MakeNewToils).GetMethod(nameof(JobDriver_SocialRelax_MakeNewToils.Transpiler))));
            }
            catch(Exception e)
            {
                Log.Error(e.ToString());
                Log.Error("[FixesForSBZFridge] Failed to patch JobDriver_SocialRelax_MakeNewToils. Recreational drugs will not be used from wall fridge.");
            }
        }
    }
}
