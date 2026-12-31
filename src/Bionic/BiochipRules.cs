// Optional independent design reference. Pure C#, no game patches or save hooks.
using System;
using System.Collections.Generic;

namespace Pudding.Design.Biochip
{
    public static class Rules
    {
        public const int Points = 10;
        public const string Bench = "PuddingSlimeWorkbench";
        public const string Chip = "PuddingBiochip";
        public const string Art = "pudding_item_biochip_kanim";
        public static readonly IList<string> Stats = Array.AsReadOnly(new[] {
            "Strength", "Digging", "Construction", "Botany", "Machinery", "Cooking", "Research", "Piloting"
        });

        public static bool Restore(ref int[] allocation)
        {
            // Earlier saves stored five or six attributes in this order.
            if(allocation?.Length==5 || allocation?.Length==6)Array.Resize(ref allocation,Stats.Count);
            return TryRemaining(allocation,out _);
        }

        // Any unspent points remain on this chip. Validate before changing state.
        public static bool TryRemaining(int[] allocation, out int remaining)
        {
            remaining = 0;
            if (allocation == null || allocation.Length != Stats.Count) return false;
            int budget = Points;
            foreach (int n in allocation)
            {
                if (n < 0 || n > budget) return false;
                budget -= n;
            }
            remaining = budget;
            return true;
        }

        public static bool TryChange(int[] allocation, string stat, int delta)
        {
            int free;
            if (!TryRemaining(allocation, out free)) return false;
            int i = Stats.IndexOf(stat);
            if (i < 0 || delta < -allocation[i] || delta > free) return false;
            allocation[i] += delta;
            return true;
        }

        // The panel edits one pool. Physical chips still carry their own saved points.
        public static bool AdjustPool(int[][] chips,int stat,int delta)
        {
            if(stat<0 || stat>=Stats.Count || (delta!=1 && delta!=-1))return false;
            for(int n=0;n<chips.Length;n++){
                int i=delta>0?n:chips.Length-1-n;
                if(TryChange(chips[i],Stats[stat],delta))return true;
            }
            return false;
        }

        // A typed value is the total for one stat, not a delta. Preserve the same
        // physical chip order as the +/- buttons so ejection keeps its allocation.
        public static bool SetTotal(int[][] chips,int stat,string text)
        {
            if(chips==null || chips.Length==0 || stat<0 || stat>=Stats.Count ||
                !int.TryParse(text,out int target))return false;
            int current=0,available=0;
            foreach(var allocation in chips){
                if(!TryRemaining(allocation,out int free))return false;
                current+=allocation[stat];
                available+=free;
            }
            target=Math.Max(0,Math.Min(target,current+available));
            int step=target>current?1:-1;
            for(int n=current;n!=target;n+=step)if(!AdjustPool(chips,stat,step))return false;
            return true;
        }

        // Suggested quantities only. For each order, count actual deliveries, not room gas.
        public enum Supply { Unknown, Bottle, Pipe, Ambient }
        public struct GasLot
        {
            public Supply Route;
            public string Element;
            public long Grams;
        }

        public static bool HasBottledNitrogen(IEnumerable<GasLot> lots, string registeredNitrogenId, long needGrams)
        {
            if (lots == null || String.IsNullOrEmpty(registeredNitrogenId) || needGrams <= 0) return false;
            foreach (GasLot lot in lots)
            {
                if (lot.Route != Supply.Bottle || lot.Grams <= 0 ||
                    !String.Equals(lot.Element, registeredNitrogenId, StringComparison.Ordinal)) continue;
                if (lot.Grams >= needGrams) return true;
                needGrams -= lot.Grams;
            }
            return false;
        }

        // Illustrative recipe. Pure readiness check, never removes resources or spawns items.
        public static bool CanWeld(bool powered, long titaniumGrams, long alloyGrams, long fluxGrams,
            IEnumerable<GasLot> lots, string registeredNitrogenId)
        {
            return powered && titaniumGrams >= 750 && alloyGrams >= 250 && fluxGrams >= 500 &&
                HasBottledNitrogen(lots, registeredNitrogenId, 1000);
        }
    }
}
