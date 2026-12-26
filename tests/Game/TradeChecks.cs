using System;
using System.Runtime.CompilerServices;
using System.Reflection;
using System.IO;
using System.Collections.Generic;
using Pudding.Slimes;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.TradeTerms;

class TradeChecks
{
    static int checks;
    static void Check(bool valid,string msg)
    {
        if(!valid)throw new Exception(msg);
        checks++;
    }
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            string f=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(f)?Assembly.LoadFrom(f):null;
        };
        Verify();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Verify()
    {
        Check(SlimeUnlockRibbon.Owns(TradeStationConfig.ID),"trade ribbon");
        Check(Store.Length==12 && Offers==3 && FutureWines.Length==5,"catalogue");
        var resources=new HashSet<string>();
        var cargo=new HashSet<string>();
        for(int k=0;k<Store.Length;k++){
            var item=Store[k];
            Check(resources.Add(item.Element) && item.Kg>0 && item.Cost>0,"unique resource");
            Check(TradeStation.Material(item)==(SimHashes)Enum.Parse(typeof(SimHashes),item.Element),item.Element+" hash");
            foreach(int n in new[]{1,5,10}){
                int cost=item.Cost*n;
                Check(CanAfford(cost,Buy,k,n) && !CanAfford(cost-1,Buy,k,n) && Change(Buy,k,n)==-cost,"shop funds");
            }
        }
        int[] price={0,10,25,50,20,30,45,65,50,75,110,160};
        int[] raw={1,2,4,6};
        for(int k=1;k<price.Length;k++){
            string id=k<=3?"PuddingSlimeEssence"+k:(k<8?"PuddingSlimeCrystal":"PuddingRoyalCrystal")+raw[k%4];
            Check(cargo.Add(id) && TradeStation.Cargo(k)==id,id);
            Check(Liquid(k)==(k<=3) && Crystal(k)==(k>3) && !resources.Contains(id),"input route");
            Check(Change(Sell,k,1)==price[k] && Valid(Sell,k,1) && Valid(Barter,k,1)==(k<=3),"prices and eligible offers");
            Check(CanAfford(int.MaxValue-price[k],Sell,k,1) && !CanAfford(int.MaxValue-price[k]+1,Sell,k,1),"overflow");
        }
        Check(!Valid(Sell,12,1) && !Valid(Sell,0,1) && !Valid(Buy,12,1) && !Valid(Buy,0,2),"no wine or invalid lots");
        Check(AdvancedInlets.Limit(LotKg,6.25f,3.75f,1,20)==3.75f,"partial rail");
        Check(AdvancedInlets.Limit(LotKg,0,10,1,2)==2 && AdvancedInlets.Limit(LotKg,10,0,1,20)==0,"partial liquid and full bin");
        for(int day=0;day<1000;day++){
            var colonies=new HashSet<int>();
            var goods=new HashSet<string>();
            int mask=0;
            for(int k=1;k<=Offers;k++){
                int partner=Partner(day,k);
                var offered=Quote(day,k);
                var repeat=Quote(day,k);
                Check(partner>=0 && partner<6 && colonies.Add(partner),"three colonies");
                Check(goods.Add(offered.Element) && resources.Contains(offered.Element) && offered.Kg>0,"three offers");
                Check(offered.Kg==repeat.Kg && repeat.Element==offered.Element,"stable quote");
                Check(Available(day,day,mask,k) && Change(Barter,k,1)==0,"barter");
                mask|=1<<(k-1);
                Check(!Available(day,day,mask,k) && !Available(day,day+1,0,k) && Available(day+1,day+1,0,k),"once and expiry");
            }
        }
        Console.WriteLine("PASS "+checks+" trade checks, 1000 cycles, 11 cargo IDs, 12 native product hashes.");
    }
}
