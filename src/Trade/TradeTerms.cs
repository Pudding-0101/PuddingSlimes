using System;
using System.Globalization;
using Pudding.Slimes.Chemistry;

namespace Pudding.Slimes
{
    // Persist the grade or catalogue index, never a translated display name.
    // Published SKU indices are append-only. The wine ranges follow the stable WineSet order.
    internal static class TradeTerms
    {
        internal const int LotKg=10, Offers=3, Seconds=3;
        internal const int Sell=1, Buy=2, Barter=3;
        internal const int WineBase=12, WineCount=5, ReserveFactor=3;
        // Per 10 kg. No age multiplier until the cask converts to a different element.
        static readonly int[] WineValues={60,50,30,40,70};
        internal static bool Wine(int key)=>key>=WineBase && key<WineBase+2*WineCount;
        internal static int WineKey(int style,bool reserve)
        {
            if(style<0 || style>=WineCount)throw new ArgumentOutOfRangeException(nameof(style));
            return WineBase+style+(reserve?WineCount:0);
        }
        internal static bool Reserve(int key)=>Wine(key) && key>=WineBase+WineCount;
        internal static int StyleIndex(int key)=>(key-WineBase)%WineCount;
        internal static string WineId(int key)=>WineSet.All[StyleIndex(key)].Element(Reserve(key));
        internal static bool Slurry(int key)=>key>=1 && key<=Offers;
        // The sell page has four groups. Only the first three use the old slot arithmetic.
        internal static int SaleKey(int group,int slot,bool reserve)=>
            group==3?WineKey(slot,reserve):group==0?slot+1:4*group+slot;
        internal static int SaleGroup(int key)=>Wine(key)?3:Crystal(key)?key/4:0;
        internal static int SaleSlot(int key)=>Wine(key)?StyleIndex(key):Crystal(key)?key%4:Math.Max(0,key-1);
        internal struct Product
        {
            internal readonly string Element,Unlock;
            internal readonly int Kg,Cost;
            internal Product(string element,int kg,int cost,string unlock=null)
            {Element=element;Kg=kg;Cost=cost;Unlock=unlock;}
        }
        // Frozen IDs 0..11. Existing purchases and daily barter retain the original goods and prices.
        internal static readonly Product[] Store={
            new Product("Sand",100,5), new Product("Algae",50,10),
            new Product("Carbon",100,10), new Product("Phosphorite",50,10),
            new Product("Cuprite",100,20), new Product("IronOre",100,20),
            new Product("GoldAmalgam",100,25), new Product("AluminumOre",100,25),
            new Product("Glass",25,25), new Product("Polypropylene",25,30),
            new Product("Steel",25,50), new Product("Diamond",10,50)
        };
        // Keep wine keys 12..21 sale-only. New purchases have their own append-only IDs.
        internal const int ShopFirst=22;
        internal static readonly Product[] Shelf={
            new Product("Sand",100,50,"AirFilter"),
            new Product("Algae",50,100,"AlgaeHabitat"),
            new Product("Carbon",100,100,"Generator"),
            new Product("Phosphorite",50,100,"FertilizerMaker"),
            new Product("Cuprite",100,200,"RockCrusher"),
            new Product("IronOre",100,200,"RockCrusher"),
            new Product("GoldAmalgam",100,250,"RockCrusher"),
            new Product("AluminumOre",100,250,"RockCrusher"),
            new Product("Glass",25,250,"GlassForge"),
            new Product("RefinedCarbon",20,200,"Kiln"),
            new Product("Lime",10,400,"RockCrusher"),
            new Product("BleachStone",10,150,"Chlorinator"),
            new Product("Diamond",10,500,"DiamondPress")
        };
        internal static int ShelfPosition(int key)=>key>=ShopFirst && key<ShopFirst+Shelf.Length?key-ShopFirst:-1;
        internal static int ShelfCount(int group)=>group==2?Shelf.Length-8:group==0 || group==1?4:0;
        internal static int ShelfGroup(int pos)=>Math.Min(pos/4,2); // diamond is the fifth industrial item
        internal static int ShelfKey(int group,int slot)
            =>slot>=0 && slot<ShelfCount(group)?ShopFirst+group*4+slot:-1;
        internal static Product Purchase(int key)
        {
            if(key>=0 && key<Store.Length)return Store[key];
            int i=ShelfPosition(key);
            return i<0?default:Shelf[i];
        }
        internal static bool Unlocked(int key,Func<string,bool> known)
        {
            int pos=ShelfPosition(key);
            return pos>=0 && known!=null && known(Shelf[pos].Unlock);
        }
        internal static int ShopMax(int credits,int key,Func<string,bool> known)
            =>Unlocked(key,known)?AffordableLots(credits,key):0;

        static readonly int[] SlurryPrices={0,60,120,240};
        static readonly int[] Prices={0,10,25,50,20,30,45,65,50,75,110,160};
        internal static int Value(int grade,bool legacy=false)=>
            !legacy && Slurry(grade)?SlurryPrices[grade]:Wine(grade)?WineValues[StyleIndex(grade)]*(Reserve(grade)?ReserveFactor:1):
            grade>0 && grade<Prices.Length?Prices[grade]:0;
        internal static bool Liquid(int key)=>Slurry(key) || Wine(key);
        internal static bool Crystal(int key)=>key>=4 && key<=11;
        // One order creates one ore stack. ONI clamps an oversized stack on load.
        internal static int LotLimit(int key)
        {
            var good=Purchase(key);
            if(good.Kg<=0 || good.Cost<=0 || !(PrimaryElement.MAX_MASS>=good.Kg))return 0;
            return (int)Math.Min(int.MaxValue/good.Cost,Math.Floor((double)PrimaryElement.MAX_MASS/good.Kg));
        }
        internal static int AffordableLots(int credits,int key)
        {
            int limit=LotLimit(key);
            return limit==0 || credits<=0?0:Math.Min(limit,credits/Purchase(key).Cost);
        }
        internal static int ReadLots(string text)
            =>int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out int n) && n>0?n:0;
        internal static bool Valid(int kind,int key,int lots)
        {
            if(kind==Buy)return lots>0 && lots<=LotLimit(key);
            return lots==1 && (kind==Sell && Value(key)>0 || kind==Barter && Slurry(key));
        }
        internal static bool Available(int day,int today,int mask,int grade)
            =>day==today && Slurry(grade) && (mask & (1<<(grade-1)))==0;
        // Legacy orders can be settled, but they cannot be used to request a new purchase.
        internal static bool CanRequest(int credits,int kind,int key,int lots,Func<string,bool> known)
            =>(kind!=Buy || Unlocked(key,known)) && CanAfford(credits,kind,key,lots);
        internal static bool CanAfford(int credits,int kind,int key,int lots,bool legacy=false)
        {
            if(credits<0 || !Valid(kind,key,lots))return false;
            return kind==Buy ? lots<=credits/Purchase(key).Cost : kind!=Sell || credits<=int.MaxValue-Value(key,legacy);
        }
        internal static int Change(int kind,int key,int lots,bool legacy=false)
            =>kind==Buy ? checked(-Purchase(key).Cost*lots) : kind==Sell ? Value(key,legacy):0;

        // The day and grade determine a quote. Reopening a screen, reloading,
        // or building another station must never reroll it.
        internal static int Partner(int day,int grade)=>(day%6+2*(grade-1))%6;
        internal static Product Quote(int day,int grade)
        {
            if(day<0 || !Slurry(grade))throw new ArgumentOutOfRangeException();
            int start=(grade-1)*4;
            int index=start+(day%4+grade+day/4%3)%4;
            var good=Store[index];
            // Keep the existing swaps independent of changes to sale prices.
            int percent=125+5*((day%6+grade*3+day/6%5)%6);
            int kg=(good.Kg*Prices[grade]*percent+good.Cost*100-1)/(good.Cost*100);
            return new Product(good.Element,kg,0);
        }
    }
}
