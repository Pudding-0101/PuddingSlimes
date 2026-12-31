using System;
using System.Collections.Generic;

namespace Pudding.Slimes
{
    // An offer with a non-zero code is immutable for the rest of this cycle.
    // Item counts are prefab units for seeds/eggs and kilograms for elements.
    internal readonly struct Swap
    {
        internal readonly string Give,Receive;
        internal readonly int Amount,Reward;
        internal readonly bool Pieces;
        internal bool Valid=>Give!=null && Receive!=null && Amount>0 && Reward>0;
        internal Swap(string give,int amount,string receive,int reward,bool pieces)
        { Give=give;Amount=amount;Receive=receive;Reward=reward;Pieces=pieces; }
        internal Swap Reverse()=>new Swap(Receive,Reward,Give,Amount,Pieces);
    }

    internal static class BarterBook
    {
        internal const int Seeds=1,Materials=2,Eggs=3;
        internal static int Category(int slot)=>TradeTerms.Offer(slot)?1+(slot-1)%3:0;
        internal const int Crusher=1,Refinery=2,Centrifuge=4,Steel=8,Frosty=16;
        internal const int FirstTier=32;
        internal readonly struct Pair
        {
            internal readonly int Slot,Group,Required;
            internal readonly Swap Deal;
            internal Pair(int slot,int group,int required,Swap deal)
            {Slot=slot;Group=group;Required=required;Deal=deal;}
        }

        // Separate egg tiers from the industrial crystal quality grades.
        internal static readonly string[][] Tiers={
            new[]{"Blue","Verdant","Mud","Frost","Amber","Tidal"},
            new[]{"Mossy","Smooth","Firefly","Cat"},
            new[]{"Resin","BlazingSteel","Gamma","Lightning"},
            new[]{"Starlight","Experiment","Pudding"}
        };
        static string Egg(string species)=>"Pudding"+species+"SlimeCrystal";
        internal static readonly Pair[] Pairs=Build();
        static Pair[] Build()
        {
            var all=new List<Pair>(93);
            int group=0;
            void Group(int slot,int gate,string[] ids,params int[] kg)
            {
                group++;
                for(int i=0;i<ids.Length;i++)for(int j=i+1;j<ids.Length;j++){
                    // This fruit-tree pair already appears in the earlier orchard pool.
                    if(ids[0]=="ForestTreeSeed" && ids[i]=="PuddingLemonTreeSeed" && ids[j]=="PuddingCoconut")continue;
                    int need=gate;
                    foreach(string id in new[]{ids[i],ids[j]}){
                        if(id=="SpaceTreeSeed" || id=="BlueGrassSeed")need|=Frosty;
                        if(id=="UraniumOre")need|=Centrifuge;
                    }
                    bool pieces=slot!=Materials;
                    all.Add(new Pair(slot,group,need,new Swap(ids[i],pieces?1:kg[i],ids[j],pieces?1:kg[j],pieces)));
                }
            }
            // Keep pair order stable: the signed one-based pair index is the stored quote.
            Group(Seeds,0,new[]{"ColdWheatSeed","BeanPlantSeed"});
            Group(Seeds,0,new[]{"BasicSingleHarvestPlantSeed","PrickleFlowerSeed","PuddingBubbleberryPlantSeed"});
            Group(Seeds,0,new[]{"MushroomSeed","PuddingGlowcapSeed"});
            Group(Seeds,0,new[]{"BasicFabricMaterialPlantSeed","PuddingPuffpodSeed"});
            Group(Seeds,0,new[]{"PuddingLemonTreeSeed","PuddingCoconut"});
            Group(Seeds,0,new[]{"SwampHarvestPlantSeed","SeaLettuceSeed","WormPlantSeed"});
            Group(Seeds,0,new[]{"PrickleGrassSeed","PuddingDewbellSeed","BulbPlantSeed","LeafyPlantSeed"});
            Group(Seeds,0,new[]{"OxyfernSeed","BlueGrassSeed"});
            Group(Seeds,0,new[]{"SpiceVineSeed","SwampLilySeed","SaltPlantSeed"});
            Group(Seeds,0,new[]{"ForestTreeSeed","SpaceTreeSeed","PuddingLemonTreeSeed","PuddingCoconut"});
            Group(Materials,Crusher,new[]{"Cuprite","IronOre","GoldAmalgam","AluminumOre","Cobaltite","PuddingTinOre"},500,300,100,100,500,500);
            Group(Materials,Refinery,new[]{"PuddingTitaniumOre","Wolframite","UraniumOre"},200,200,100);
            Group(Materials,Refinery,new[]{"Copper","Iron","Gold","Aluminum","Cobalt","PuddingTin"},500,300,100,100,500,500);
            Group(Materials,Refinery,new[]{"PuddingTitanium","Tungsten"},100,100);
            Group(Materials,Crusher,new[]{"PuddingGelstone","PuddingFluorite","PuddingFrostRock"},500,500,500);
            Group(Materials,Refinery|Steel,new[]{"Steel","UraniumOre"},1000,100);
            for(int i=0;i<Tiers.Length;i++)Group(Eggs,FirstTier<<i,Array.ConvertAll(Tiers[i],Egg));
            return all.ToArray();
        }
        internal static int EggGates(int cycle,Func<string,bool> known)
        {
            int flags=cycle>=25?FirstTier:0;
            for(int tier=0;tier<Tiers.Length;tier++){
                bool complete=true;
                foreach(var id in Tiers[tier])if(!known(Egg(id))){complete=false;break;}
                if(complete)flags|=FirstTier<<tier;
            }
            return flags;
        }
        internal static int Access(int slot,int cycle)
        {
            if(slot==Seeds)return DlcManager.IsContentSubscribed(DlcManager.DLC2_ID) &&
                    Game.IsDlcActiveForCurrentSave(DlcManager.DLC2_ID)?Frosty:0;
            if(slot==Eggs)return EggGates(cycle,Known);
            return (TradeStation.Researched("RockCrusher")?Crusher:0) |
                   (TradeStation.Researched("MetalRefinery")?Refinery:0) |
                   (TradeStation.Researched("UraniumCentrifuge")?Centrifuge:0) |
                   (Known("Steel")?Steel:0);
        }
        static bool Known(string id)=>DiscoveredResources.Instance!=null && DiscoveredResources.Instance.IsDiscovered(id);
        internal static bool Exists(string id)=>Assets.TryGetPrefab(id)!=null;
        internal static Swap Get(int slot,int code)
        {
            if(code==0 || code < -Pairs.Length || code>Pairs.Length)return default;
            var p=Pairs[Math.Abs(code)-1];
            if(p.Slot!=Category(slot))return default;
            return code>0?p.Deal:p.Deal.Reverse();
        }
        // Same day, pool order and direction as the v4 trading preview. Do not
        // advance the game's RNG when opening or scrolling a station.
        static uint Draw(int cycle,int slot,int n)
        {
            unchecked{
                uint t=(uint)(cycle*31337+slot*701+n*3911);
                t=(t^(t>>16))*0x7feb352dU;
                t=(t^(t>>15))*0x846ca68bU;
                return t^(t>>16);
            }
        }
        internal static int Pick(int cycle,int slot,int access,Func<string,bool> exists,int first=0,int second=0)
        {
            int category=Category(slot);
            var groups=new List<int>();
            var pool=new List<int>();
            for(int i=0;i<Pairs.Length;i++){
                var pair=Pairs[i];
                if(pair.Slot!=category || i+1==Math.Abs(first) || i+1==Math.Abs(second) || (pair.Required&access)!=pair.Required ||
                    !exists(pair.Deal.Give) || !exists(pair.Deal.Receive))continue;
                if(category!=Seeds && !groups.Contains(pair.Group))groups.Add(pair.Group);
                pool.Add(i+1);
            }
            if(pool.Count==0)return 0;
            if(groups.Count>1){
                int group=groups[(int)(Draw(cycle,slot,0)%(uint)groups.Count)];
                pool.RemoveAll(k=>Pairs[k-1].Group!=group);
            }
            int code=pool[(int)(Draw(cycle,slot,1)%(uint)pool.Count)];
            return (Draw(cycle,slot,2)&1)!=0?code:-code;
        }
    }
}
