using System;

namespace Pudding.Slimes
{
    // Persist the grade or catalogue index, never a translated display name.
    // Published SKU indices are append-only. Wine has no commodity IDs yet.
    internal static class TradeTerms
    {
        internal const int LotKg=10, Offers=3, Seconds=3;
        internal const int Sell=1, Buy=2, Barter=3;
        internal static readonly string[] FutureWines={
            "Sparkling Bubbleberry","Light Lemon Wine","Young Coconut Wine","Sleet Wheat Ale","Berry Lemon Wine"
        };
        internal struct Product
        {
            internal readonly string Element;
            internal readonly int Kg,Cost;
            internal Product(string element,int kg,int cost){Element=element;Kg=kg;Cost=cost;}
        }
        internal static readonly Product[] Store={
            new Product("Sand",100,5), new Product("Algae",50,10),
            new Product("Carbon",100,10), new Product("Phosphorite",50,10),
            new Product("Cuprite",100,20), new Product("IronOre",100,20),
            new Product("GoldAmalgam",100,25), new Product("AluminumOre",100,25),
            new Product("Glass",25,25), new Product("Polypropylene",25,30),
            new Product("Steel",25,50), new Product("Diamond",10,50)
        };
        static readonly int[] Prices={0,10,25,50,20,30,45,65,50,75,110,160};
        internal static int Value(int grade)=>grade>0 && grade<Prices.Length?Prices[grade]:0;
        internal static bool Liquid(int key)=>key>=1 && key<=3;
        internal static bool Crystal(int key)=>key>=4 && key<=11;
        internal static bool Valid(int kind,int key,int lots)
        {
            if(kind==Buy)return key>=0 && key<Store.Length && (lots==1 || lots==5 || lots==10);
            return lots==1 && (kind==Sell && Value(key)>0 || kind==Barter && Liquid(key));
        }
        internal static bool Available(int day,int today,int mask,int grade)
            =>day==today && Liquid(grade) && (mask & (1<<(grade-1)))==0;
        internal static bool CanAfford(int credits,int kind,int key,int lots)
        {
            if(credits<0 || !Valid(kind,key,lots))return false;
            return kind==Buy ? credits>=Store[key].Cost*lots : kind!=Sell || credits<=int.MaxValue-Value(key);
        }
        internal static int Change(int kind,int key,int lots)
            =>kind==Buy ? -Store[key].Cost*lots : kind==Sell ? Value(key):0;

        // The day and grade determine a quote. Reopening a screen, reloading,
        // or building another station must never reroll it.
        internal static int Partner(int day,int grade)=>(day%6+2*(grade-1))%6;
        internal static Product Quote(int day,int grade)
        {
            if(day<0 || !Liquid(grade))throw new ArgumentOutOfRangeException();
            int start=(grade-1)*4;
            int index=start+(day%4+grade+day/4%3)%4;
            var good=Store[index];
            // A direct swap trades convenience for a premium over the shop.
            int percent=125+5*((day%6+grade*3+day/6%5)%6);
            int kg=(good.Kg*Value(grade)*percent+good.Cost*100-1)/(good.Cost*100);
            return new Product(good.Element,kg,0);
        }
    }
}
