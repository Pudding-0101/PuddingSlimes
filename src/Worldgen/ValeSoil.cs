using System;
using System.Collections.Generic;

namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeSoil
    {
        internal const string Soil="PuddingGelSoil";
        internal static readonly SimHashes SoilHash=(SimHashes)Hash.SDBMLower(Soil);
        internal static double? DirtFraction {get;set;}
        static partial void Configure();
        static ValeSoil(){ Configure(); }

        internal static bool CanBerry => ValeRules.BerryReady &&
            ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(ValeRules.Nutrient))!=null;

        internal static IEnumerable<int> SelectSoil(List<int> cells,int width,double fraction)
        {
            if(width<=0 || cells.Count<2 || !(fraction>0 && fraction<1))yield break;
            // Only eligible natural Vale dirt. A stable spatial ranking leaves some ordinary soil.
            int total=Math.Min(cells.Count-1,(int)(fraction*cells.Count));
            uint Key(int i)
            {
                unchecked
                {
                    uint h=(uint)(i%width/3)*73856093u ^ (uint)(i/width/3)*19349663u;
                    h^=h>>16;h*=0x7feb352du;return h^(h>>15);
                }
            }
            cells.Sort((a,b)=>{int v=Key(a).CompareTo(Key(b));return v==0?a.CompareTo(b):v;});
            for(int i=0;i<total;i++)yield return cells[i];
        }
    }
}
