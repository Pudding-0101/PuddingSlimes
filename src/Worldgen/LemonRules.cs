namespace Pudding.Slimes
{
    // One shared description of the tree for prefab setup, animation selection and tests.
    internal static partial class LemonRules
    {
        internal const string Tree = "PuddingLemonTree", Branch = "PuddingLemonTreeBranch",
            Seed = "PuddingLemonTreeSeed", Fruit = "PuddingLemon";
        internal const string Bank = "pudding_lemon_tree_kanim";
        internal const int Quality = 0, Kcal = 600, FreshCycles = 8, WoodKg = 75;
        internal const float Cycle = 600f, FruitTime = 5 * Cycle, WoodyTime = 4.5f * Cycle;
        // Define PUDDING_LEMON_CULTIVATION only together with a partial class supplying
        // the approved trunk duration, consumption rates and temperature range.
#if !PUDDING_LEMON_CULTIVATION
        internal static float TrunkTime => throw new System.InvalidOperationException("Trunk duration pending");
        internal static float NutrientKg => throw new System.InvalidOperationException("Nutrient rate pending");
        internal static float SulfurKg => throw new System.InvalidOperationException("Sulfur rate pending");
        internal static float MinTemp => throw new System.InvalidOperationException("Temperature pending");
        internal static float MaxTemp => throw new System.InvalidOperationException("Temperature pending");
#endif
        internal struct Site
        {
            internal readonly int X,Y;
            internal readonly string Prefix;
            internal Site(int x,int y,string key) { X=x; Y=y; Prefix="branch_"+key+"_"; }
        }
        internal static readonly Site[] Sites = {
            new Site(-1,1,"b"), new Site(-1,2,"c"), new Site(0,2,"d"),
            new Site(1,2,"e"), new Site(1,1,"f")
        };
        internal static int Index(int x,int y)
        {
            for (int i=0;i<Sites.Length;i++)
                if (Sites[i].X==x && Sites[i].Y==y) return i;
            return -1;
        }
        internal static bool IsWood(bool picked,float maturity)
            => picked || maturity>=WoodyTime/FruitTime;
    }
}
