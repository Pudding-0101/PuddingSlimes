using System;
using System.Globalization;
using Pudding.Slimes.Chemistry;

namespace Pudding.Slimes
{
    // Persist the grade or catalogue index, never a translated display name.
    // Published SKU indices are append-only. The wine ranges follow the stable WineSet order.
    internal static class TradeTerms
    {
        internal const int LotKg=10, Offers=9, Seconds=3;
        internal const int Sell=1, Buy=2, Barter=3;
        internal const int WineBase=12, WineCount=5, ReserveFactor=3;
        // Per 10 kg. No age multiplier until the cask converts to a different element.
        static readonly int[] WineValues={120,100,80,80,140};
        internal static bool Wine(int key)=>key>=WineBase && key<WineBase+2*WineCount;
        internal static int WineKey(int style,bool reserve)
        {
            if(style<0 || style>=WineCount)throw new ArgumentOutOfRangeException(nameof(style));
            return WineBase+style+(reserve?WineCount:0);
        }
        internal static bool Reserve(int key)=>Wine(key) && key>=WineBase+WineCount;
        internal static int StyleIndex(int key)=>(key-WineBase)%WineCount;
        internal static string WineId(int key)=>WineSet.All[StyleIndex(key)].Element(Reserve(key));
        internal static bool Slurry(int key)=>key>=1 && key<=3;
        internal static bool Offer(int key)=>key>=1 && key<=Offers;
        // Transpose the three rounds in the UI. Old save slots 1,2,3 stay seed, material, egg.
        internal static int OfferKey(int row)=>1+row/3+3*(row%3);
        internal static int OfferRow(int key)=>OfferKey(key-1)-1;
        // Append only. Slot zero retains the original caramel pudding sale ID.
        const int FoodBase=200;
        // Only finished recipes from this mod with food quality +3 or better.
        internal static readonly (string id,int credits)[] Meals={
            (Goods.Caramel,60),(Goods.Plain,36),(Goods.RoyalFood,80),(Goods.TenderCan,30),
            (FruitKitchen.Amber,24),(FruitKitchen.Toast,32),(FruitKitchen.Dew,4),(FruitKitchen.Punch,6)
        };
        internal static bool FoodSale(int key)=>key==CustardSale || key>=FoodBase && key<FoodBase+Meals.Length-1;
        static int FoodSlot(int key)=>key==CustardSale?0:key-FoodBase+1;
        // Keep sale keys 1..21 and all existing shop/legacy keys stable.
        internal const int HatSale=100,MugSale=101,CustardSale=102;
        internal const int Collectibles=4,Foods=5,SaleGroups=6;
        internal static bool SingleSale(int key)=>key==HatSale || key==MugSale || FoodSale(key) || FieldCurio.Sale(key)!=null;
        internal static int SaleCount(int group)=>group==0?3:group==1 || group==2?4:
            group==3?WineCount:group==Collectibles?2+FieldCurio.All.Length:group==Foods?Meals.Length:0;
        internal static int SaleKey(int group,int slot,bool reserve)=>
            slot<0 || slot>=SaleCount(group)?-1:group==Collectibles?(slot==0?HatSale:slot==1?MugSale:FieldCurio.All[slot-2].sale):
            group==Foods?(slot==0?CustardSale:FoodBase+slot-1):group==3?WineKey(slot,reserve):group==0?slot+1:4*group+slot;
        internal static int SaleGroup(int key)=>FoodSale(key)?Foods:SingleSale(key)?Collectibles:
            Wine(key)?3:Crystal(key)?key/4:0;
        internal static int SaleSlot(int key)=>FoodSale(key)?FoodSlot(key):FieldCurio.Sale(key)!=null?key-FieldCurio.First+2:SingleSale(key)?(key==MugSale?1:0):
            Wine(key)?StyleIndex(key):Crystal(key)?key%4:Math.Max(0,key-1);
        internal struct Product
        {
            internal readonly string Element,Unlock;
            internal readonly int Kg,Cost,PriorCost;
            internal Product(string element,int kg,int cost,string unlock=null,int priorCost=0)
            {Element=element;Kg=kg;Cost=cost;Unlock=unlock;PriorCost=priorCost;}
        }
        // Frozen IDs 0..11. Retain pre-upgrade purchases and in-flight slurry swaps only.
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
            new Product("Cuprite",100,120,"RockCrusher",priorCost:200),
            new Product("IronOre",100,200,"RockCrusher"),
            new Product("GoldAmalgam",100,600,"RockCrusher",priorCost:250),
            new Product("AluminumOre",100,600,"RockCrusher",priorCost:250),
            new Product("Glass",25,250,"GlassForge"),
            new Product("RefinedCarbon",20,200,"Kiln"),
            new Product("Lime",10,400,"RockCrusher"),
            new Product("BleachStone",10,150,"Chlorinator"),
            new Product("Diamond",10,500,"DiamondPress"),
            new Product("Cobaltite",100,120,"RockCrusher",priorCost:200),
            new Product("PuddingTinOre",100,120,"RockCrusher",priorCost:200),
            new Product("Wolframite",100,800,"MetalRefinery",priorCost:500),
            new Product("PuddingTitaniumOre",100,800,"MetalRefinery",priorCost:500)
        };
        internal static int ShelfPosition(int key)=>key>=ShopFirst && key<ShopFirst+Shelf.Length?key-ShopFirst:-1;
        // Display order is independent of the serialized SKU. Never renumber existing orders.
        static readonly int[][] Categories={
            new[]{0,1,2,3},new[]{4,5,6,7,13,14,15,16},new[]{8,9,10,11,12}
        };
        internal static int ShelfCount(int group)=>group>=0 && group<Categories.Length?Categories[group].Length:0;
        internal static int ShelfGroup(int pos)
        {
            for(int i=0;i<Categories.Length;i++)if(Array.IndexOf(Categories[i],pos)>=0)return i;
            return -1;
        }
        internal static int ShelfSlot(int group,int pos)=>ShelfCount(group)>0?Array.IndexOf(Categories[group],pos):-1;
        internal static int ShelfKey(int group,int slot)
            =>slot>=0 && slot<ShelfCount(group)?ShopFirst+Categories[group][slot]:-1;
        internal static Product Purchase(int key,bool legacy=false)
        {
            if(key==BottledCluster.Key)return new Product(BottledCluster.Id,1,BottledCluster.Cost);
            if(key>=0 && key<Store.Length)return Store[key];
            int i=ShelfPosition(key);
            if(i<0)return default;
            var g=Shelf[i];
            return legacy && g.PriorCost>0?new Product(g.Element,g.Kg,g.PriorCost,g.Unlock):g;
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
            FieldCurio.Sale(grade) is FieldCurio item?item.credits:
            grade==HatSale?100:grade==MugSale?300:FoodSale(grade)?Meals[FoodSlot(grade)].credits:
            !legacy && Slurry(grade)?SlurryPrices[grade]:Wine(grade)?WineValues[StyleIndex(grade)]*(Reserve(grade)?ReserveFactor:1):
            grade>0 && grade<Prices.Length?Prices[grade]:0;
        internal static bool Liquid(int key)=>Slurry(key) || Wine(key);
        internal static bool Crystal(int key)=>key>=4 && key<=11;
        // One order creates one ore stack. ONI clamps an oversized stack on load.
        internal static int LotLimit(int key)
        {
            if(key==BottledCluster.Key)return 1;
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
            return lots==1 && (kind==Sell && Value(key)>0 || kind==Barter && Offer(key));
        }
        internal static bool Available(int day,int today,int mask,int grade)
            =>day==today && Offer(grade) && (mask & (1<<(grade-1)))==0;
        // Legacy orders can be settled, but they cannot be used to request a new purchase.
        internal static bool CanRequest(int credits,int kind,int key,int lots,Func<string,bool> known)
            =>(kind!=Buy || Unlocked(key,known)) && CanAfford(credits,kind,key,lots);
        internal static bool CanAfford(int credits,int kind,int key,int lots,bool legacy=false)
        {
            if(credits<0 || !Valid(kind,key,lots))return false;
            return kind==Buy ? lots<=credits/Purchase(key,legacy).Cost : kind!=Sell || credits<=int.MaxValue-Value(key,legacy);
        }
        internal static int Change(int kind,int key,int lots,bool legacy=false)
            =>kind==Buy ? checked(-Purchase(key,legacy).Cost*lots) : kind==Sell ? Value(key,legacy):0;

        // The day and grade determine a quote. Reopening a screen, reloading,
        // or building another station must never reroll it.
        internal static int Partner(int day,int grade)=>(day%6+2*(grade-1)+(grade-1)/3)%6;
        internal static Product LegacyQuote(int day,int grade)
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
