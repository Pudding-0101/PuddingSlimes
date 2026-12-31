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
    static void CheckCluster()
    {
        const int token=BottledCluster.Key,price=888888;
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var cash=typeof(TradeAccount).GetField("points",flags);
        var sold=typeof(TradeAccount).GetField("clusterBought",flags);
        Check(sold!=null && sold.IsDefined(typeof(KSerialization.Serialize),false),"save receipt on account");
        TradeAccount Account(int balance,bool owned=false){
            var a=Blank<TradeAccount>();
            cash.SetValue(a,balance);sold.SetValue(a,owned);
            typeof(TradeAccount).GetField("owners",flags).SetValue(a,new TradeStation[Offers]);
            return a;
        }
        Check(BottledCluster.Cost==price && Purchase(token).Cost==price &&
            Purchase(token).Element=="PuddingBottledCluster" && Change(Buy,token,1)==-price,"cluster catalog");
        Check(BottledCluster.Decor==120 && BottledCluster.Radius==8,"display 240 plus 10");
        Check(Valid(Buy,token,1) && !Valid(Buy,token,0) && !Valid(Buy,token,2) &&
            !Valid(Sell,token,1) && !Valid(Barter,token,1) && Value(token)==0,"no batches, sale, barter");
        Check(ShopMax(int.MaxValue,token,_=>true)==0 && !CanRequest(price,Buy,token,1,_=>true),
            "ordinary shop path cannot bypass purchase dialog");
        var first=Blank<TradeStation>();var second=Blank<TradeStation>();
        var ledger=Account(price-1);
        int spawned=0;
        bool Spawn(){spawned++;return true;}
        Check(!ledger.CanBuyCluster && !ledger.DeliverCluster(Spawn) && !ledger.ClusterBought &&
            ledger.Points==price-1 && spawned==0,"insufficient credit");
        ledger=Account(price);
        Check(ledger.CanSettle(first,Buy,token,1,0) && ledger.CanSettle(second,Buy,token,1,0) &&
            !ledger.Settle(first,Buy,token,1,0) && !ledger.ClusterBought && ledger.Points==price,
            "balance, pending orders and regular settlement cannot grant a receipt");
        Check(!ledger.DeliverCluster(null) && !ledger.DeliverCluster(()=>false) && ledger.CanBuyCluster &&
            ledger.Points==price,"failed delivery retains credits and eligibility");
        try {ledger.DeliverCluster(()=>throw new InvalidOperationException("test"));}catch(InvalidOperationException){}
        Check(ledger.CanBuyCluster && ledger.Points==price && !ledger.ClusterBought,"recover from failed activation");
        Check(ledger.DeliverCluster(()=>{
            Check(!ledger.CanBuyCluster && !ledger.DeliverCluster(Spawn) && ledger.Points==price &&
                !ledger.ClusterBought,"no reentrant settlement or premature deduction");
            return Spawn();}) && ledger.Points==0 && ledger.ClusterBought && spawned==1,"deliver exactly once");
        ledger=Account(int.MaxValue);
        Check(ledger.CanSettle(first,Buy,token,1,0) && ledger.CanSettle(second,Buy,token,1,0) &&
            ledger.DeliverCluster(Spawn) && !ledger.CanSettle(second,Buy,token,1,0) &&
            !ledger.DeliverCluster(Spawn) && ledger.Points==int.MaxValue-price && spawned==2,"two stations, one receipt");
        ledger.Sync(50);ledger.Sync(51);
        var restored=Account(ledger.Points,ledger.ClusterBought);
        Check(!restored.DeliverCluster(Spawn) && restored.ClusterBought && !restored.CanBuyCluster &&
            spawned==2 && Account(price).CanBuyCluster,"save and cycle boundaries, independent saves");
        Check(ClusterReceipt.Title.Length>0 && ClusterReceipt.Task.Contains(" 888,888 ") &&
            ClusterReceipt.Caption==new ClusterReceipt().GetProgress(true),"receipt text");
        Console.WriteLine("PASS cluster purchase 888,888, one per save, two stations, failure and retry, decor 120/8");
    }
    static void CheckShop()
    {
        string[] items={"Sand","Algae","Carbon","Phosphorite","Cuprite","IronOre","GoldAmalgam","AluminumOre",
            "Glass","RefinedCarbon","Lime","BleachStone","Diamond","Cobaltite","PuddingTinOre","Wolframite","PuddingTitaniumOre"};
        string[] gates={"AirFilter","AlgaeHabitat","Generator","FertilizerMaker","RockCrusher","RockCrusher",
            "RockCrusher","RockCrusher","GlassForge","Kiln","RockCrusher","Chlorinator","DiamondPress","RockCrusher","RockCrusher","MetalRefinery","MetalRefinery"};
        int[] kg={100,50,100,50,100,100,100,100,25,20,10,10,10,100,100,100,100};
        int[] costs={50,100,100,100,120,200,600,600,250,200,400,150,500,120,120,800,800};
        int[] priorCosts={50,100,100,100,200,200,250,250,250,200,400,150,500,200,200,500,500};
        int[] originalKg={100,50,100,50,100,100,100,100,25,25,25,10};
        int[] originalCost={5,10,10,10,20,20,25,25,25,30,50,50};
        string[] oldIndustrial={"Polypropylene","Steel","Diamond"};
        bool All(string id)=>true;
        bool None(string id)=>false;
        Check(ShopFirst==22 && Shelf.Length==17 && ShelfCount(0)==4 && ShelfCount(1)==8 && ShelfCount(2)==5,"17 shop lots");
        Check(ShelfKey(-1,0)<0 && ShelfKey(0,4)<0 && ShelfKey(1,8)<0 && ShelfKey(2,5)<0 &&
            ShelfKey(3,0)<0 && ShelfKey(0,-1)<0,"no neighboring slot alias");
        for(int i=0;i<12;i++){
            var prior=Purchase(i);
            Check(prior.Element==(i<9?items[i]:oldIndustrial[i-9]) && prior.Kg==originalKg[i] &&
                prior.Cost==originalCost[i] && ShelfPosition(i)<0,"preserve stored purchase "+i);
            Check(Valid(Buy,i,2) && Change(Buy,i,2)==-2*originalCost[i] &&
                !CanRequest(int.MaxValue,Buy,i,1,All) && ShopMax(int.MaxValue,i,All)==0,"no legacy buy bypass");
        }
        var seen=new HashSet<int>();
        for(int i=0;i<items.Length;i++){
            int key=ShopFirst+i,group=ShelfGroup(i);
            int slot=ShelfSlot(group,i);
            var good=Purchase(key);
            Check(ShelfKey(group,slot)==key && seen.Add(key) && ShelfPosition(key)==i,"round trip "+key);
            Check(good.Element==items[i] && good.Kg==kg[i] && good.Cost==costs[i] && good.Unlock==gates[i],"catalogue "+i);
            var expected=items[i].StartsWith("Pudding")?(SimHashes)Hash.SDBMLower(items[i]):(SimHashes)Enum.Parse(typeof(SimHashes),items[i]);
            Check(TradeStation.Material(good)==expected,items[i]+" element");
            Check(!Valid(Sell,key,1) && !Valid(Barter,key,1) && !CanRequest(int.MaxValue,Buy,key,1,null),"no cross-mode orders");
            Check(ShopMax(int.MaxValue,key,None)==0 && !CanRequest(int.MaxValue,Buy,key,1,None),"no research");
            foreach(string gate in gates){
                bool Knows(string id)=>id==gate;
                Check(CanRequest(costs[i],Buy,key,1,Knows)==(gates[i]==gate),"required building "+key+" "+gate);
                Check(ShopMax(costs[i]*4,key,Knows)==(gates[i]==gate?4:0),"Max checks research");
            }
            int cap=(int)(PrimaryElement.MAX_MASS/kg[i]);
            Check(cap==LotLimit(key) && ShopMax(int.MaxValue,key,All)==cap &&
                !CanRequest(int.MaxValue,Buy,key,cap+1,All),"one native stack");
            foreach(int n in new[]{1,7,129,cap}){
                int total=n*costs[i];
                Check(CanRequest(total,Buy,key,n,All) && !CanRequest(total-1,Buy,key,n,All) &&
                    ShopMax(total,key,All)==n && Change(Buy,key,n)==-total,"manual lots "+key+" x"+n);
            }
        }
        foreach(int invalid in new[]{int.MinValue,-1,12,21,39,int.MaxValue})
            Check(!CanRequest(int.MaxValue,Buy,invalid,1,All) && LotLimit(invalid)==0,"bad key "+invalid);
        for(int k=1;k<=21;k++)
            Check(CanRequest(0,Sell,k,1,None) && CanRequest(0,Barter,k,1,None)==(k<=Offers),"shop locks do not gate cargo");
        const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic;
        var saved=Blank<TradeStation>();
        typeof(TradeStation).GetField("kind",priv).SetValue(saved,Sell);
        var version=typeof(TradeStation).GetField("revisedTerms",priv);
        Check(saved.LegacyTerms && version.IsDefined(typeof(KSerialization.Serialize),false),"existing serialized job");
        var ledger=Blank<TradeAccount>();
        Check(ledger.Settle(saved,Sell,3,1,0) && ledger.Points==50,"pre-update slurry price");
        version.SetValue(saved,true);
        Check(!saved.LegacyTerms && ledger.Settle(saved,Sell,3,1,0) && ledger.Points==290,"new slurry price");
        Check(ledger.Settle(null,Buy,ShelfKey(2,0),1,0) && ledger.Points==40,"debit new glass price");
        Check(!ledger.Settle(null,Buy,ShelfKey(0,0),1,0) && ledger.Points==40,"shared credits rechecked");
        Check(ShopMax(8740,ShelfKey(2,0),All)==34 && ShopMax(8740,ShelfKey(2,4),All)==17,"glass and diamond Max");
        var balanced=typeof(TradeStation).GetField("balancedOrePrices",priv);
        Check(balanced.IsDefined(typeof(KSerialization.Serialize),false),"serialized purchase terms");
        typeof(TradeStation).GetField("kind",priv).SetValue(saved,Buy);
        for(int i=0;i<items.Length;i++){
            int key=ShopFirst+i;
            typeof(TradeStation).GetField("key",priv).SetValue(saved,key);
            foreach(bool current in new[]{false,true}){
                balanced.SetValue(saved,current);
                int cost=current?costs[i]:priorCosts[i];
                Check(saved.LegacyTerms==(!current && costs[i]!=priorCosts[i]) &&
                    Purchase(key,saved.LegacyTerms).Cost==cost,"purchase display "+key);
                var funds=typeof(TradeAccount).GetField("points",priv);
                funds.SetValue(ledger,2*cost-1);
                Check(!ledger.Settle(saved,Buy,key,2,0) && ledger.Points==2*cost-1,"reject short payment "+key);
                funds.SetValue(ledger,2*cost);
                Check(ledger.Settle(saved,Buy,key,2,0) && ledger.Points==0,"settle saved price "+key);
            }
        }
        Console.WriteLine("PASS 17 researched products, 4/8/5 UI, actual element hashes, old and new purchases, slurry transition");
    }

    static void CheckBarter()
    {
        bool All(string id)=>true;
        var count=new int[4];
        var distinct=new HashSet<string>();
        var oreLots=new Dictionary<string,Product>();
        for(int slot=0;slot<ShelfCount(1);slot++){
            var ore=Purchase(ShelfKey(1,slot));
            oreLots.Add(ore.Element,ore);
        }
        int basic=0,rare=0;
        var expectedEggs=new HashSet<string>();
        foreach(var species in Species.All)expectedEggs.Add(species.Egg);
        for(int i=0;i<BarterBook.Pairs.Length;i++){
            var p=BarterBook.Pairs[i];
            var forward=BarterBook.Get(p.Slot,i+1);
            var reverse=BarterBook.Get(p.Slot,-i-1);
            Check(forward.Valid && reverse.Give==forward.Receive && forward.Give==reverse.Receive &&
                forward.Amount==reverse.Reward && forward.Reward==reverse.Amount,"bidirectional pair "+i);
            Check(!BarterBook.Get(p.Slot%3+1,i+1).Valid,"no cross-slot swap");
            Check(distinct.Add(string.CompareOrdinal(forward.Give,forward.Receive)<0?
                forward.Give+" "+forward.Receive:forward.Receive+" "+forward.Give),"unique pair");
            count[p.Slot]++;
            if(p.Slot!=2)Check(forward.Pieces && forward.Amount==1 && forward.Reward==1,"exchange one unit");
            if(p.Slot==3)Check(expectedEggs.Contains(forward.Give) && expectedEggs.Contains(forward.Receive),"Slime eggs only");
            if(p.Slot==2){
                Check(!forward.Pieces && forward.Amount<=1000 && forward.Reward<=1000,"mass exchange");
                foreach(var id in new[]{forward.Give,forward.Receive})
                    if(!id.StartsWith("Pudding"))Check(Enum.IsDefined(typeof(SimHashes),id),"element "+id);
                if(oreLots.TryGetValue(forward.Give,out var a) && oreLots.TryGetValue(forward.Receive,out var b)){
                    bool refined=a.Unlock=="MetalRefinery";
                    int expected=refined?1600:600;
                    Check(a.Unlock==b.Unlock && forward.Amount*a.Cost==expected*a.Kg &&
                        forward.Reward*b.Cost==expected*b.Kg,"barter price parity "+forward.Give+" / "+forward.Receive);
                    if(refined)rare++;else basic++;
                }
                if(forward.Give=="Steel")Check(forward.Receive=="UraniumOre" && forward.Amount==1000 &&
                    forward.Reward==100 && p.Required==(BarterBook.Refinery|BarterBook.Centrifuge|BarterBook.Steel),"steel offer");
            }
        }
        Check(basic==15 && rare==1,"15 basic ore pairs and 1 rare ore pair");
        Console.WriteLine("PASS ore parity: 15 pairs at 600, 1 pair at 1600 credits. Pending and new purchases checked.");
        Check(count[1]==25 && count[2]==38 && count[3]==30,"93 pairs");
        Check(!BarterBook.Get(1,int.MinValue).Valid && !BarterBook.Get(1,0).Valid && !BarterBook.Get(2,94).Valid,"invalid codes");
        Check(BarterBook.Pick(1,2,0,All)==0 && BarterBook.Pick(24,3,0,All)==0,"locked");
        Check(BarterBook.EggGates(24,x=>false)==0 && BarterBook.EggGates(25,x=>false)==32,"starter at displayed cycle 25");
        Check(BarterBook.EggGates(1,x=>x!="PuddingPuddingSlimeCrystal")==224,"Pudding is ultimate");
        var observed=new HashSet<int>();
        for(int day=1;day<=2000;day++)for(int slot=1;slot<=3;slot++){
            int code=BarterBook.Pick(day,slot,511,All);
            observed.Add(code);
            Check(code!=0 && BarterBook.Get(slot,code).Valid &&
                code==BarterBook.Pick(day,slot,511,All),"stable v4 offers");
            int low=BarterBook.Pick(day,slot,BarterBook.Crusher|BarterBook.FirstTier,All);
            var pair=BarterBook.Pairs[Math.Abs(low)-1];
            Check(pair.Slot==slot && (pair.Required&~(BarterBook.Crusher|BarterBook.FirstTier))==0,"gate isolation");
            var absent=BarterBook.Get(slot,BarterBook.Pick(day,slot,511,id=>id!="PuddingCoconut"));
            Check(absent.Give!="PuddingCoconut" && absent.Receive!="PuddingCoconut","missing prefabs excluded");
        }
        for(int cycle=1;cycle<=2000;cycle++){
            var seen=new HashSet<int>();
            for(int type=1;type<=3;type++){
                int firstCode=0,secondCode=0;
                for(int n=0;n<3;n++){
                    int row=(type-1)*3+n,slot=OfferKey(row);
                    int code=BarterBook.Pick(cycle,slot,511,All,firstCode,secondCode);
                    Check(OfferRow(slot)==row && BarterBook.Category(slot)==type && BarterBook.Get(slot,code).Valid &&
                        seen.Add(Math.Abs(code)),"distinct grouped quotes");
                    Check(BarterBook.Pick(cycle,slot,511,All,firstCode,secondCode)==code,"repeatable quote");
                    if(n==0)firstCode=code;else secondCode=code;
                }
            }
        }
        Check(observed.Count==186,"all 93 pairs, both directions");
        var fields=BindingFlags.Instance|BindingFlags.NonPublic;
        foreach(var name in new[]{"day","completed","seedCode","materialCode","eggCode","extraCodes"})
            Check(typeof(TradeAccount).GetField(name,fields).IsDefined(typeof(KSerialization.Serialize),false),"ledger save "+name);
        Check(typeof(TradeStation).GetField("swapCode",fields).IsDefined(typeof(KSerialization.Serialize),false),"station swap serialization");
        var ledger=Blank<TradeAccount>();
        typeof(TradeAccount).GetField("owners",fields).SetValue(ledger,new TradeStation[Offers]);
        var first=Blank<TradeStation>();
        var other=Blank<TradeStation>();
        ledger.Sync(24);
        Check(!ledger.Claim(null,24,1) && !ledger.Settle(null,Barter,1,1,24),"must own the order");
        Check(ledger.Claim(first,24,1) && !ledger.Claim(other,24,1),"two stations compete for one slot");
        ledger.Release(first);
        Check(ledger.Claim(other,24,1) && !ledger.Settle(first,Barter,1,1,24),"cancellation releases order");
        Check(ledger.Settle(other,Barter,1,1,24) && !ledger.Settle(other,Barter,1,1,24) &&
            !ledger.Claim(first,24,1) && ledger.Points==0,"shared order can settle once, no credits");
        Check(ledger.Claim(first,24,2),"independent slot");
        ledger.Sync(25);
        Check(!ledger.Settle(first,Barter,2,1,24) && ledger.Completed==0 && ledger.Claim(other,25,2),"new cycle expires old reservation");
        ledger.Sync(26);
        for(int slot=1;slot<=Offers;slot++){
            Check(ledger.Claim(first,26,slot) && !ledger.Claim(other,26,slot) &&
                ledger.Settle(first,Barter,slot,1,26) && !ledger.Claim(other,26,slot),"each deal settles once");
        }
        Check(ledger.Completed==511 && !Valid(Barter,10,1),"nine bit mask");
        Console.WriteLine("PASS barter, 25 seeds / 38 materials / 30 eggs, 186 directions, 2000 cycles");
    }
    static void CheckCarnivore()
    {
        var ids=new List<string>{"Meat","CookedMeat","AnotherModFood"};
        var requirement=new Database.EatXCaloriesFromY(400000,ids);
        var goal=Blank<Database.ColonyAchievement>();
        goal.requirementChecklist=new List<Database.ColonyAchievementRequirement>{requirement};
        Check(SlimeGoal.IncludeTenderCan(goal) && SlimeGoal.IncludeTenderCan(goal) && ids.Count==4 &&
            ids[3]=="PuddingTenderCan" && ids[2]=="AnotherModFood","Carnivore appends once");
        var ration=Blank<RationTracker>();
        ration.amountsConsumedByID=new Dictionary<string,float>{
            {"Meat",398000000f},{Goods.TenderGel,9000000f},{Goods.Jelly,1200000f},{FruitPrep.Meat,1600000f}};
        var field=typeof(WorldResourceAmountTracker<RationTracker>).GetField("instance",BindingFlags.Static|BindingFlags.NonPublic);
        var old=field.GetValue(null);
        try{
            field.SetValue(null,ration);
            Check(!requirement.Success(),"no credit for raw gel, jelly or coconut");
            ration.amountsConsumedByID[Goods.TenderCan]=1500000f;
            Check(ration.GetAmountConsumedForIDs(ids)==399500000f && !requirement.Success(),"partial can counted");
            ration.amountsConsumedByID[Goods.TenderCan]=Rules.TenderKcal*1000f;
            Check(ration.GetAmountConsumedForIDs(ids)==401000000f && requirement.Success(),"full can adds 3000 kcal");
        }finally{field.SetValue(null,old);}
        Console.WriteLine("PASS native RationTracker and Carnivore 398000 + 3000 kcal, no duplicate or non-meat credit");
    }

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
    static T Blank<T>()=>(T)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));
    static Klei.AI.Attribute Stat(string id)
    {
        var a=Blank<Klei.AI.Attribute>();a.Id=id;return a;
    }
    static Klei.AI.Amount Rate(string id)
    {
        var a=Blank<Klei.AI.Amount>();a.deltaAttribute=Stat(id);return a;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void CheckDrinkDispatch()
    {
        int start=checks;
        Check(typeof(IWorkerPrioritizable).IsAssignableFrom(typeof(TavernSeat)),"native recreation evaluator");
        Check(TavernRules.Offers(5,0,0)==7,"full bar posts all three seats");
        Check(TavernRules.DrinkPriority(true,out int tier) && tier==TUNING.RELAXATION.PRIORITY.TIER3,"juice and soda tier");
        Check(!TavernRules.DrinkPriority(false,out int denied) && denied==0,"no score for ineligible guest");
        // Exercise the game's actual ordering. Equal inputs below represent the same Duplicant.
        Chore.Precondition.Context Candidate(PriorityScreen.PriorityClass level,int score,int distance)=>
            new Chore.Precondition.Context{masterPriority=new PrioritySetting(level,5),
                consumerPriority=score,cost=distance,failedPreconditionId=-1};
        var old=Candidate(PriorityScreen.PriorityClass.basic,0,1);
        var water=Candidate(PriorityScreen.PriorityClass.high,TUNING.RELAXATION.PRIORITY.TIER2,5);
        var bar=Candidate(TavernRules.DrinkClass,tier,10);
        Check(old.CompareTo(water)<0 && bar.CompareTo(water)>0,"old class loses to water, restored drink tier wins");
        Check(bar.CompareTo(Candidate(PriorityScreen.PriorityClass.high,TUNING.RELAXATION.PRIORITY.TIER3,10))==0,
            "same ranking as an equal-distance soda fountain");
        Check(bar.CompareTo(Candidate(PriorityScreen.PriorityClass.high,tier,1))<0,"shorter route breaks ties");
        Check(bar.CompareTo(Candidate(PriorityScreen.PriorityClass.high,TUNING.RELAXATION.PRIORITY.TIER4,12))<0,
            "do not outrank native tier 4 recreation");
        Check(bar.CompareTo(Candidate(PriorityScreen.PriorityClass.personalNeeds,0,15))<0,"personal needs first");
        var blocked=bar;blocked.failedPreconditionId=1;
        Check(blocked.CompareTo(water)<0,"blocked seat cannot win");
        Console.WriteLine("PASS "+(checks-start)+" native recreation ranking and serving checks");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void CheckDrinks()
    {
        int start=checks;
        Check(TavernRules.DrinkSeconds==15 && TavernRules.Glass==.5f,"15 s per glass");
        Check(TavernRules.Toast(1,7,.98f)==1,"near miss is not a toast");
        for(int first=1;first<=7;first++)for(int last=1;last<=7;last++){
            if((first&last)==0)continue;
            int peak=TavernRules.Toast(1,first,1);
            int withLateGuest=TavernRules.Toast(peak,last,1);
            int expected=Math.Max(TavernRules.Count(first),TavernRules.Count(last));
            Check(withLateGuest==expected && DrinkBuffs.Company(withLateGuest)==expected-1,"shared toast only");
        }
        var db=Blank<Db>();
        db.effects=new ResourceSet<Klei.AI.Effect>();
        db.Attributes=Blank<Database.Attributes>();
        db.Attributes.Art=Stat("Art");db.Attributes.QualityOfLife=Stat("QualityOfLife");
        db.Attributes.Learning=Stat("Learning");db.Attributes.Strength=Stat("Strength");
        db.Attributes.Athletics=Stat("Athletics");
        db.Amounts=Blank<Database.Amounts>();db.Amounts.Stress=Rate("StressDelta");
        db.Amounts.HitPoints=Rate("HitPointsDelta");
        CellarBuildings.Effects(db);CellarBuildings.Effects(db);
        string[] attrs={"StressDelta","Learning","HitPointsDelta","Strength","Athletics"};
        float[] amounts={-5f/600,2,.15f,2,2};
        void Effect(string id,int seconds,string stat,float value,bool multiplier=false)
        {
            var effect=db.effects.TryGet(id);
            Check(effect!=null && effect.duration==seconds && effect.SelfModifiers.Count==1,id+" duration");
            var mod=effect.SelfModifiers[0];
            Check(mod.AttributeId==stat && Math.Abs(mod.Value-value)<.000001f && mod.IsMultiplier==multiplier,id+" attribute");
        }
        Check(db.effects.resources.Count==18,"one effect per ID including legacy finishes");
        for(int i=1;i<=3;i++)Effect("PuddingWineFinish"+i,600*i,"QualityOfLife",2);
        for(int i=1;i<=2;i++)Effect("PuddingWineToast"+i,600,"QualityOfLife",i);
        foreach(bool reserve in new[]{false,true}){
            int time=reserve?1800:600;
            Effect(DrinkBuffs.Finish(reserve),time,"QualityOfLife",reserve?4:2);
            Effect(DrinkBuffs.Tipsy(reserve),reserve?120:60,"Art",5);
            for(int i=0;i<5;i++)
                Effect(DrinkBuffs.Flavor(i,reserve),time,attrs[i],amounts[i]*(reserve?2:1),i==2);
        }
        var fx=Blank<Klei.AI.Effects>();
        var active=new List<Klei.AI.EffectInstance>();
        typeof(Klei.AI.Effects).GetField("effects",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(fx,active);
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(Klei.AI.Effects);
        type.GetField("effectImmunites",hidden).SetValue(fx,new List<Klei.AI.Effects.EffectImmunity>());
        var serialize=type.GetMethod("OnSerializing",hidden);
        var saved=type.GetField("saveLoadEffects",hidden);
        foreach(var effect in db.effects.resources){
            var instance=Blank<Klei.AI.EffectInstance>();instance.effect=effect;
            instance.shouldSave=true;instance.timeRemaining=effect.duration-7.5f;
            active.Add(instance);
            Check(DrinkBuffs.CoolingDown(fx)==(effect.Id.Contains("Finish")),effect.Id+" per-guest cooldown");
            bool tipsy=fx.HasEffect(new HashedString(DrinkBuffs.Tipsy(false))) ||
                       fx.HasEffect(new HashedString(DrinkBuffs.Tipsy(true)));
            Check(tipsy==effect.Id.Contains("Tipsy"),effect.Id+" native hash");
            serialize.Invoke(fx,null);
            var rows=(Klei.AI.Effects.SaveLoadEffect[])saved.GetValue(fx);
            Check(rows.Length==1 && rows[0].saved && db.effects.TryGet(rows[0].id)==effect &&
                rows[0].timeRemaining==effect.duration-7.5f,effect.Id+" saved time");
            active.Clear();
        }
        Check(!DrinkBuffs.CoolingDown(fx),"finish expired");
        Console.WriteLine("PASS "+(checks-start)+" native effect, serialization, cooldown and toast checks");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Verify()
    {
        CheckCluster();
        CheckShop();
        CheckBarter();
        CheckCarnivore();
        Check(SlimeUnlockRibbon.Owns(TradeStationConfig.ID),"trade ribbon");
        Check(Store.Length==12 && Offers==9 && WineSet.All.Length==WineCount && WineCount==5,"catalogue");
        foreach(string text in new[]{null,"","0","-1","2.5","-"," 3","1,000","1e2","4 kg","2147483648","99999999999999"})
            Check(ReadLots(text)==0,"reject invalid lot text "+text);
        Check(ReadLots("007")==7 && ReadLots("349")==349,"positive manual quantities");
        Check(LotLimit(-1)==0 && LotLimit(Store.Length)==0 && AffordableLots(-1,0)==0,"invalid purchase bounds");
        var resources=new HashSet<string>();
        var cargo=new HashSet<string>();
        for(int k=0;k<Store.Length;k++){
            var item=Store[k];
            Check(resources.Add(item.Element) && item.Kg>0 && item.Cost>0,"unique resource");
            Check(TradeStation.Material(item)==(SimHashes)Enum.Parse(typeof(SimHashes),item.Element),item.Element+" hash");
            int cap=LotLimit(k);
            Check(cap>10 && cap*item.Kg<=PrimaryElement.MAX_MASS && (cap+1)*item.Kg>PrimaryElement.MAX_MASS,"drop fits native stack");
            Check(AffordableLots(int.MaxValue,k)==cap && !Valid(Buy,k,cap+1) && !CanAfford(int.MaxValue,Buy,k,int.MaxValue),"large order limits");
            foreach(int n in new[]{1,2,3,5,7,10,13,129,cap}){
                int cost=item.Cost*n;
                Check(CanAfford(cost,Buy,k,n) && !CanAfford(cost-1,Buy,k,n) && Change(Buy,k,n)==-cost,"shop funds");
                Check(AffordableLots(cost,k)==n && AffordableLots(cost-1,k)==n-1,"Max uses current balance");
            }
        }
        int[] price={0,60,120,240,20,30,45,65,50,75,110,160};
        int[] raw={1,2,4,6};
        for(int k=1;k<price.Length;k++){
            string id=k<=3?"PuddingSlimeEssence"+k:(k<8?"PuddingSlimeCrystal":"PuddingRoyalCrystal")+raw[k%4];
            Check(cargo.Add(id) && TradeStation.Cargo(k)==id,id);
            Check(Liquid(k)==(k<=3) && Crystal(k)==(k>3) && !resources.Contains(id),"input route");
            Check(Change(Sell,k,1)==price[k] && Valid(Sell,k,1) && Valid(Barter,k,1)==(k<=Offers),"prices and eligible offers");
            Check(CanAfford(int.MaxValue-price[k],Sell,k,1) && !CanAfford(int.MaxValue-price[k]+1,Sell,k,1),"overflow");
        }
        string[] flavors={"Berry","Lemon","Coconut","Wheat","Blend"};
        int[] expected={120,100,80,80,140};
        for(int i=0;i<5;i++){
            double rate=expected[i]*KegBatch.Max/LotKg/KegBatch.Days(KegBatch.Max);
            Check(KegBatch.Min==LotKg && KegBatch.Max==5*LotKg && WineSet.CaskKg==10*LotKg,"1, 5 and 10 sale lots");
            Check(rate==expected[i]*1.25 && KegBatch.Min/KegBatch.Days(KegBatch.Min)==12.5,"keg revenue at 12.5 kg per cycle");
            foreach(bool reserve in new[]{false,true}){
                int key=12+i+(reserve?5:0);
                string id="PuddingWine"+flavors[i]+(reserve?"Reserve":"");
                int amount=expected[i]*(reserve?3:1);
                Check(WineKey(i,reserve)==key && Wine(key) && Reserve(key)==reserve,"wine key "+id);
                Check(cargo.Add(id) && TradeStation.Cargo(key)==id && Liquid(key) && !Crystal(key),"route "+id);
                Check(Valid(Sell,key,1) && Change(Sell,key,1)==amount && !Valid(Sell,key,5),"price "+id);
                var wineAccount=Blank<TradeAccount>();
                Check(Value(key)==amount && Value(key,true)==amount && wineAccount.Settle(null,Sell,key,1,0) &&
                    wineAccount.Points==amount,"wine quote and credited amount "+id);
                for(int n=2;n<=10;n++)
                    Check(wineAccount.Settle(null,Sell,key,1,0) && wineAccount.Points==amount*n,
                        "consecutive 10 kg wine sales "+id+" x"+n);
                Check(!Valid(Barter,key,1) && !Available(9,9,0,key) && !Valid(Buy,key,1),"sale only "+id);
                bool blocked=false;
                try{LegacyQuote(0,key);}catch(ArgumentOutOfRangeException){blocked=true;}
                Check(blocked,"forbid wine offers");
                Check(CanAfford(int.MaxValue-amount,Sell,key,1) && !CanAfford(int.MaxValue-amount+1,Sell,key,1),"wine overflow");
            }
        }
        for(int k=1;k<=21;k++)Check(SaleKey(SaleGroup(k),SaleSlot(k),Reserve(k))==k,"restore UI "+k);
        Check(!Valid(Sell,22,1) && !Valid(Sell,0,1) && !Valid(Buy,12,1) && !Valid(Buy,0,0) &&
            !Valid(Buy,0,-1) && !Valid(Barter,1,2) && !Valid(Sell,1,2),"invalid lots");
        var account=Blank<TradeAccount>();
        typeof(TradeAccount).GetField("points",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(account,8740);
        Check(AffordableLots(account.Points,8)==349 && account.CanSettle(null,Buy,8,349,0),"glass quote");
        Check(account.Settle(null,Buy,8,7,0) && account.Points==8565,"seven lots cost 175 credits");
        Check(!account.Settle(null,Buy,8,349,0) && account.Points==8565,"shared balance changed before settlement");
        Check(!account.Settle(null,Buy,8,int.MaxValue,0) && account.Points==8565,"oversized order cannot debit");
        Console.WriteLine("PASS manual shop lots, all 12 legacy products, Max, stored quantities, shared balance and native stack limit");
        Check(AdvancedInlets.Limit(LotKg,6.25f,3.75f,1,20)==3.75f,"partial rail");
        Check(AdvancedInlets.Limit(LotKg,0,10,1,2)==2 && AdvancedInlets.Limit(LotKg,10,0,1,20)==0,"partial liquid and full bin");
        Check(WineSet.CaskKg==100 && CaskRules.Target(0)==100 && CaskRules.Target(100)==100,"default 100% / 100 kg");
        {
            float locked=0;
            double age=0;
            CaskRules.State Step(float kg,float dt=0,bool manual=false,bool reserve=false)
                =>CaskRules.UpdateBatch(ref locked,ref age,kg,100,reserve,dt,manual);
            Check(!CaskRules.CanSeal(true,false,0,0) && !CaskRules.CanSeal(false,false,0,5) &&
                !CaskRules.CanSeal(true,true,0,30),"empty, bar and mature wine cannot seal");
            Check(Step(0,0,true)==CaskRules.State.Empty && locked==0,"lost contents before click");
            Check(Step(30,600)==CaskRules.State.Filling && CaskRules.CanSeal(true,false,locked,30),"30 kg waiting at 100%");
            Check(Step(30,0,true)==CaskRules.State.Sealed && locked==30 && age==0,"manual partial seal");
            var lemon=WetIds.HashOf(WineSet.All[1].Id);
            Check(CaskFeed.Intake(1,true,locked>0,100,30,70,lemon,293.15f,10,.2f)==0 &&
                !CaskFeed.Manual(true,locked>0,false),"manual seal blocks both pipe and bottle deliveries");
            Check(!CaskRules.CanSeal(true,false,locked,30) && Step(30,600)==CaskRules.State.Aging && age==600,"button disabled, one cycle aged");
            Check(Step(30,0,true)==CaskRules.State.Aging && age==600,"repeated click cannot reset the clock");
            Check(Step(31)==CaskRules.State.ReturnExcess && locked==30 && age==600,"reject late refill");
            Check(Step(28)==CaskRules.State.Aging && locked==28 && age==600,"early 2 kg draw preserves age");
            Check(CaskFeed.Intake(1,true,locked>0,100,28,72,lemon,293.15f,10,.2f)==0 &&
                !CaskFeed.Manual(true,locked>0,false),"early draw cannot reopen either route");
            float saved=locked;double time=age;
            Check(CaskRules.Update(ref saved,ref time,28,100,false,0)==CaskRules.State.Aging && time==600 && saved==28,
                "manual seal persists below automatic threshold");
            Check(Step(28,29400)==CaskRules.State.Convert && age==WineSet.Cap,"remaining wine matures in 50 cycles");
            Check(Step(28,0,false,true)==CaskRules.State.Reserve && !CaskRules.CanSeal(true,true,locked,28),"reserve remains locked");
            Check(Step(0)==CaskRules.State.Empty && age==0 && Step(30)==CaskRules.State.Filling && Step(100)==CaskRules.State.Sealed,
                "next batch still seals at 100%");
            Check(Step(0)==CaskRules.State.Empty && Step(.5f,0,true)==CaskRules.State.Sealed && locked==.5f,
                "partial bottle can seal below the slider minimum");
            Console.WriteLine("PASS 30 kg manual seal, no refills, early draw, reload, maturation and automatic 100% next batch");
        }
        Check(CaskRules.Target(1)==1 && CaskRules.Target(60)==60 && CaskRules.Target(200)==100,"target range");
        {
            float locked=0; double age=0;
            var wineId=WetIds.HashOf(WineSet.All[0].Id);
            Check(CaskRules.Update(ref locked,ref age,300,100,false,0)==CaskRules.State.Sealed && locked==300,
                "old unsealed batch above the new limit seals in full");
            locked=1000;age=12345;
            Check(CaskRules.Update(ref locked,ref age,1000,100,false,0)==CaskRules.State.Aging && locked==1000 && age==12345,
                "preserve old sealed batch on reload");
            Check(CaskRules.Update(ref locked,ref age,998,100,false,17655)==CaskRules.State.Convert && locked==998,
                "legacy remainder matures normally");
            Check(CaskRules.Update(ref locked,ref age,0,100,false,0)==CaskRules.State.Empty && age==0 &&
                CaskRules.Update(ref locked,ref age,100,100,false,0)==CaskRules.State.Sealed && locked==100,"next batch at new cap");
            Check(CaskFeed.Intake(0,true,false,100,99.75f,.25f,wineId,293.15f,10,.2f)==.25f &&
                CaskFeed.Intake(0,true,false,100,100,900,wineId,293.15f,10,.2f)==0,"100 kg hard inlet cap");
            Console.WriteLine("PASS 100 kg incoming wine, preserved legacy 300/1000 kg batches and age");
        }
        for(int percent=1;percent<=100;percent++){
            float goal=percent,locked=0,remaining=goal-Math.Min(2f,goal/2f);
            double elapsed=0;
            CaskRules.State Tick(float mass,float dt,int p,bool reserve=false)
                =>CaskRules.Update(ref locked,ref elapsed,mass,p,reserve,dt);
            Check(Tick(goal-.5f,60000,percent)==CaskRules.State.Filling && elapsed==0 && locked==0,"below target never ages");
            Check(Tick(goal,1,percent)==CaskRules.State.Sealed && elapsed==0 && locked==goal,"seal on threshold");
            Check(Tick(goal,15000,100)==CaskRules.State.Aging && elapsed==15000,"threshold change cannot unseal");
            Check(Tick(remaining,0,100)==CaskRules.State.Aging && locked==remaining && elapsed==15000,"early draw keeps clock");
            Check(Tick(goal,2,1)==CaskRules.State.ReturnExcess && elapsed==15000 && locked==remaining,"late delivery rejected");
            Check(Tick(remaining,14999,1)==CaskRules.State.Aging && elapsed==29999,"last second is ordinary");
            float saved=locked;double savedTime=elapsed;
            Check(CaskRules.Update(ref saved,ref savedTime,remaining,100,false,0)==CaskRules.State.Aging && savedTime==29999,"restore no time gain");
            Check(Tick(remaining,1,1)==CaskRules.State.Convert && elapsed==30000 && locked==remaining,"50 cycles converts only remainder");
            Check(Tick(remaining,600000,1,true)==CaskRules.State.Reserve && elapsed==30000,"reserve capped");
            Check(Tick(0,0,1,true)==CaskRules.State.Empty && elapsed==0 && locked==0,"empty reserve resets");
            Check(Tick(.5f,600,1)==CaskRules.State.Filling && elapsed==0,"new batch never inherits age");
            Tick(goal,0,percent);Tick(goal,29000,percent);
            Check(Tick(0,0,percent)==CaskRules.State.Empty && elapsed==0 && locked==0,"empty early resets");
        }
        Check(WineSet.All.Length==5 && cargo.Count==21,"ten independent liquid IDs");
        Check(SaleCount(Collectibles)==6 && SaleCount(Foods)==8 && SaleCount(6)==0,"piece groups");
        int[] newKeys={HatSale,MugSale,CustardSale,103,104,105,106};
        string[] newIds={"PuddingSantaHat","artifact_officemug","PuddingCaramelCustard",
            "artifact_pudding_slime_figurine","artifact_pudding_crystal_goblet","artifact_pudding_royal_jewel","artifact_pudding_reserve_case"};
        int[] newPrices={100,300,60,360,480,800,600};
        var newLedger=Blank<TradeAccount>();
        const BindingFlags savedFields=BindingFlags.Instance|BindingFlags.NonPublic;
        for(int j=0;j<newKeys.Length;j++){
            int id=newKeys[j],value=newPrices[j];
            var job=Blank<TradeStation>();
            foreach(var pair in new[]{("kind",Sell),("key",id),("lots",1)})
                typeof(TradeStation).GetField(pair.Item1,savedFields).SetValue(job,pair.Item2);
            typeof(TradeStation).GetField("revisedTerms",savedFields).SetValue(job,true);
            Check(job.InputId==newIds[j] && cargo.Add(job.InputId),"distinct item "+id);
            Check(job.ByPiece && job.Shipping && !job.UsesPipe && job.Required==1,"one unit on solid route "+id);
            Check(SaleKey(SaleGroup(id),SaleSlot(id),false)==id && SaleKey(SaleGroup(id),SaleSlot(id),true)==id,"restore selection "+id);
            Check(SingleSale(id) && CanRequest(0,Sell,id,1,null) && !Valid(Sell,id,2) && !Valid(Barter,id,1) && !Valid(Buy,id,1),"sell only "+id);
            Check(CanAfford(int.MaxValue-value,Sell,id,1) && !CanAfford(int.MaxValue-value+1,Sell,id,1),"credit overflow "+id);
            int beforeSale=newLedger.Points;
            Check(newLedger.Settle(job,Sell,id,1,0) && newLedger.Points==beforeSale+value,"one sale "+id);
            float unit=j==1 || j>=3?25f:1f;
            Check(AdvancedInlets.Limit(job.Required,0,unit,unit,10)==1 &&
                AdvancedInlets.Limit(job.Required,1,unit,unit,1)==0,"only one item per delivery "+id);
        }
        var dishes=new HashSet<string>();
        for(int i=0;i<Meals.Length;i++){
            int key=SaleKey(Foods,i,false);
            if(i>0)Check(cargo.Add(TradeStation.Cargo(key)),"unique meal ID");
            Check(dishes.Add(TradeStation.Cargo(key)) && SaleSlot(key)==i && SaleGroup(key)==Foods &&
                SingleSale(key) && Value(key)>0 && Valid(Sell,key,1) && !Valid(Barter,key,1) &&
                !Valid(Buy,key,1) && !Liquid(key),"food sale roundtrip "+i);
        }
        Check(dishes.SetEquals(new[]{Goods.Caramel,Goods.Plain,Goods.RoyalFood,Goods.TenderCan,
            FruitKitchen.Amber,FruitKitchen.Toast,FruitKitchen.Dew,FruitKitchen.Punch}),"mod quality 3+ prepared food only");
        Check(newLedger.Points==2700 && cargo.Count==35,"new cargo total");
        Check(FieldCurio.All.Length==4 && SlimeField.Home.Length==4,"four distinct native artifact prefabs");
        for(int n=0;n<4;n++){
            var relic=FieldCurio.All[n];
            Check(relic.sale==103+n && relic.id==newIds[3+n] && relic.credits==newPrices[3+n],"artifact identity "+n);
            Check(SaleGroup(relic.sale)==Collectibles && SaleSlot(relic.sale)==2+n,"artifact tab "+n);
            for(int r=0;r<60;r++)
                Check(FieldCurio.Select(SlimeField.Home[n].Prefab,r,718)==(r%3==0?relic:null),"field round "+n+"/"+r);
        }
        int[] draws=new int[4];
        int repeats=0;
        foreach(var world in new[]{int.MinValue,-10,0,1,2,3,100,int.MaxValue}){
            var found=new HashSet<string>();
            FieldCurio previous=null;
            for(int r=0;r<1000;r++){
                var relic=FieldCurio.Select(SlimeField.Mixed.Prefab,r,world);
                Check(relic!=null && FieldCurio.Sale(relic.sale)==relic,"one collectible per mixed draw "+r);
                Check(relic==FieldCurio.Select(SlimeField.Mixed.Prefab,r,world),"replay saved harvest "+r);
                if(previous==relic)repeats++;
                previous=relic;found.Add(relic.id);draws[relic.sale-FieldCurio.First]++;
            }
            Check(found.Count==4,"all four available on mixed starts");
        }
        foreach(int n in draws)Check(n>1700 && n<2300,"mixed draw count "+n);
        Check(repeats>1500 && repeats<2500,"independent draws allow repeats");
        Console.WriteLine("PASS 8000 mixed draws: "+string.Join(", ",draws)+"; adjacent repeats "+repeats);
        foreach(var other in new[]{null,"","HarvestableSpacePOI_SwampyOreField","HarvestableSpacePOI_ForestyOreField",
            "HarvestableSpacePOI_PuddingGelsField2","PuddingGelsField","HarvestableSpacePOI_PuddingUnknownField"})
            Check(FieldCurio.Select(other,0,0)==null,"foreign POI "+other);
        Check(FieldCurio.Select(SlimeField.Mixed.Prefab,-1,0)==null,"invalid count");
        Check(SaleKey(Collectibles,6,false)==-1 && SaleKey(Foods,-1,false)==-1 && SaleKey(Foods,Meals.Length,false)==-1 &&
            !Valid(Sell,99,1) && !Valid(Sell,107,1),"no alias on invalid selection");
        for(int k=1;k<=21;k++)Check(!SingleSale(k),"old lots unchanged "+k);
        foreach(int h in new[]{540,600,720,768,900,1080,1440})
        foreach(int top in new[]{122,197,234}){
            int pitch=top==122?82:58;
            int rows=TradeScreen.RowsForHeight(top,pitch,h);
            Check(rows>=1 && rows<=4 && top+pitch*rows+94<=h-145,"trade list height "+h);
        }
        Console.WriteLine("PASS collectible and food sales, 25 kg Office Mug unit, saved selection, price safety and adaptive layout");
        for(int day=0;day<1000;day++){
            var colonies=new HashSet<int>();
            var goods=new HashSet<string>();
            int mask=0;
            for(int k=1;k<=3;k++){
                int partner=Partner(day,k);
                var offered=LegacyQuote(day,k);
                var repeat=LegacyQuote(day,k);
                int oldIndex=4*(k-1)+(day%4+k+day/4%3)%4;
                var old=Store[oldIndex];
                int basePrice=k==1?10:k==2?25:50;
                int premium=125+5*((day%6+k*3+day/6%5)%6);
                int amount=(int)Math.Ceiling(old.Kg*basePrice*premium/(100.0*old.Cost));
                Check(offered.Element==old.Element && offered.Kg==amount,"same offer after price revision");
                Check(partner>=0 && partner<6 && colonies.Add(partner),"three colonies");
                Check(goods.Add(offered.Element) && resources.Contains(offered.Element) && offered.Kg>0,"three offers");
                Check(offered.Kg==repeat.Kg && repeat.Element==offered.Element,"stable quote");
                Check(Available(day,day,mask,k) && Change(Barter,k,1)==0,"barter");
                mask|=1<<(k-1);
                Check(!Available(day,day,mask,k) && !Available(day,day+1,0,k) && Available(day+1,day+1,0,k),"once and expiry");
            }
        }
        CheckDrinkDispatch();
        CheckDrinks();
        Check(TavernRules.Seats==3 && TavernRules.Glass==.5f,"three 500 g seats");
        Check(TavernRules.Offers(.5f,0,0)==2,"center first");
        Check(TavernRules.Offers(.5f,4,2)==4,"serve guest ahead of incoming order");
        Check(TavernRules.Offers(1,4,1)==5,"keep reservations");
        Check(TavernRules.Direction(1,3)==-1 && TavernRules.Direction(1,6)==1,"turn toward partner");
        for(int busy=0;busy<8;busy++)for(int posted=0;posted<8;posted++){
            foreach(float kg in new[]{0f,.499f,.5f,.999f,1f,1.499f,1.5f,5f}){
                int available=Math.Min((int)(kg*2),3);
                int offers=TavernRules.Offers(kg,busy,posted);
                int standing=TavernRules.Count(busy);
                Check((offers&~7)==0 && TavernRules.Count(offers)==available,"only full glasses");
                Check(TavernRules.Count(offers&busy)==Math.Min(standing,available),"keep seated guests");
                int keep=Math.Min(Math.Max(0,available-standing),TavernRules.Count(posted&~busy));
                Check(TavernRules.Count(offers&posted&~busy)==keep,"keep incoming guests next");
                Check(TavernRules.Offers(kg,offers&busy,offers)==offers,"stable dispatch");
                if(offers!=0){
                    int rest=offers&(offers-1);
                    Check((TavernRules.Offers(kg-.5f,rest,0)&rest)==rest,"finish one, retain remaining guests");
                }
            }
        }
        Console.WriteLine("PASS "+checks+" tavern, cask and trade checks, 1000 cycles, "+cargo.Count+" cargo IDs, 12 legacy and 17 active products.");
    }
}
