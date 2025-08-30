using Verse;

namespace FixesForSBZFridge
{
    internal static class Constants
    {
        internal const string ModID = "dawnsglow.fixesforsbzfridge";
        internal const string SBZFridgeModID = "sbz.NeatStorageFridge";
        internal const ushort PrisonPathingCost = 800;
    }

    internal static class Helpers
    {
        private static readonly HashSet<string> WallFridgeDefs = new()
        {
            "sbz_SingleWallFridge",
            "sbz_DoubleWallFridge"
        };

        internal static bool IsWallFridge(Building building) => building != null && WallFridgeDefs.Contains(building.def.defName);
    }
}
