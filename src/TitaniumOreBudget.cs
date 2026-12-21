using System;
using System.Collections.Generic;
namespace Pudding.Slimes
{
    // Independent integration helper. The caller, not this class, owns map writes.
    internal static class TitaniumOreBudget
    {
        internal struct Candidate
        {
            internal readonly int Cell, Depth;
            internal readonly double Density;
            internal Candidate(int cell,int depthBelowSurface,double density)
            { Cell=cell;Depth=depthBelowSurface;Density=density; }
        }
        internal struct Deposit
        {
            internal readonly int Cell, Units10g;
            internal float Kg { get {return Units10g/100f;} }
            internal Deposit(int cell,int units10g){Cell=cell;Units10g=units10g;}
        }
        private static double Unit(uint a)
        {
            unchecked {
                a=(a^(a>>16))*0x7feb352dU;
                a=(a^(a>>15))*0x846ca68bU;
                return (a^(a>>16))/4294967296.0;
            }
        }
        internal static int Trait(IEnumerable<string> worldTraits)
        {
            int trait=0;
            if(worldTraits!=null) foreach(string raw in worldTraits)
            {
                if(String.IsNullOrEmpty(raw))continue;
                string s=raw.Replace('\\','/');
                s=s.Substring(s.LastIndexOf('/')+1).Split('.')[0];
                int n=s=="MetalRich"?1:s=="MetalPoor"?-1:0;
                if(n==0)continue;
                if(trait!=0&&trait!=n)throw new ArgumentException("MetalPoor and MetalRich are exclusive");
                trait=n;
            }
            return trait;
        }
        // First 40 entries are shallow samples, then the non-POI cells in
        // stable mineral-seam rank order. Use the same order for each trait.
        internal static Deposit[] Allocate(int seed,IEnumerable<string> worldTraits,IList<Candidate> ranked)
        {
            int trait=Trait(worldTraits);
            uint bits=unchecked((uint)seed);
            int lo=trait<0?18000:trait>0?21000:19000;
            int total=lo+(int)(Unit(bits^0xb4f1U)*(trait==0?2001:1001));
            double share=trait<0?.5:trait>0?Math.Log(1.5)/Math.Log(3.0):.42;
            int n=(int)((1180+40*Unit(bits^0x7153U))*Math.Pow(total/20000.0,share)+.5);
            if(ranked==null||ranked.Count<n)throw new ArgumentException("Insufficient ore candidates");
            var seen=new HashSet<int>();
            var w=new double[n];var rank=new int[n];var mass=new int[n];
            double sum=0;
            for(int i=0;i<n;i++){
                var cell=ranked[i];
                if(cell.Cell<0||!seen.Add(cell.Cell)||!(cell.Density>=0&&cell.Density<=1))
                    throw new ArgumentException("Invalid ore cell or density");
                rank[i]=i;
                double z=Math.Min(1,Math.Max(0,cell.Depth/53.0));
                sum+=w[i]=(.95+.10*z)*(1+.2*(cell.Density-.5));
            }
            double scale=total*100.0/sum;
            int remaining=total*100;
            for(int i=0;i<n;i++){
                double v=w[i]*scale;
                mass[i]=(int)v;w[i]=v-mass[i];remaining-=mass[i];
            }
            Array.Sort(rank,(a,b)=>w[b]==w[a]?a.CompareTo(b):w[b].CompareTo(w[a]));
            for(int i=0;i<remaining;i++)mass[rank[i]]++;
            var result=new Deposit[n];
            for(int i=0;i<n;i++)result[i]=new Deposit(ranked[i].Cell,mass[i]);
            return result;
        }
    }
}
