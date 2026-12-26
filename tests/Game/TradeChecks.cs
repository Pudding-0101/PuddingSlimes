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
    static void CheckShop()
    {
        string[] items={"Sand","Algae","Carbon","Phosphorite","Cuprite","IronOre","GoldAmalgam","AluminumOre",
            "Glass","RefinedCarbon","Lime","BleachStone","Diamond"};
        string[] gates={"AirFilter","AlgaeHabitat","Generator","FertilizerMaker","RockCrusher","RockCrusher",
            "RockCrusher","RockCrusher","GlassForge","Kiln","RockCrusher","Chlorinator","DiamondPress"};
        int[] kg={100,50,100,50,100,100,100,100,25,20,10,10,10};
        int[] costs={50,100,100,100,200,200,250,250,250,200,400,150,500};
        int[] originalKg={100,50,100,50,100,100,100,100,25,25,25,10};
        int[] originalCost={5,10,10,10,20,20,25,25,25,30,50,50};
        string[] oldIndustrial={"Polypropylene","Steel","Diamond"};
        bool All(string id)=>true;
        bool None(string id)=>false;
        Check(ShopFirst==22 && Shelf.Length==13 && ShelfCount(0)==4 && ShelfCount(1)==4 && ShelfCount(2)==5,"13 shop lots");
        Check(ShelfKey(-1,0)<0 && ShelfKey(0,4)<0 && ShelfKey(1,4)<0 && ShelfKey(2,5)<0 &&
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
            int slot=i-group*4;
            var good=Purchase(key);
            Check(ShelfKey(group,slot)==key && seen.Add(key) && ShelfPosition(key)==i,"round trip "+key);
            Check(good.Element==items[i] && good.Kg==kg[i] && good.Cost==costs[i] && good.Unlock==gates[i],"catalogue "+i);
            Check(TradeStation.Material(good)==(SimHashes)Enum.Parse(typeof(SimHashes),items[i]),items[i]+" native element");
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
        foreach(int invalid in new[]{int.MinValue,-1,12,21,35,int.MaxValue})
            Check(!CanRequest(int.MaxValue,Buy,invalid,1,All) && LotLimit(invalid)==0,"bad key "+invalid);
        for(int k=1;k<=21;k++)
            Check(CanRequest(0,Sell,k,1,None) && CanRequest(0,Barter,k,1,None)==(k<=3),"shop locks do not gate cargo");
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
        Console.WriteLine("PASS 13 researched products, 4/4/5 UI, actual element hashes, old and new purchases, slurry transition");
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
        CheckShop();
        Check(SlimeUnlockRibbon.Owns(TradeStationConfig.ID),"trade ribbon");
        Check(Store.Length==12 && Offers==3 && WineSet.All.Length==WineCount && WineCount==5,"catalogue");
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
            Check(Change(Sell,k,1)==price[k] && Valid(Sell,k,1) && Valid(Barter,k,1)==(k<=3),"prices and eligible offers");
            Check(CanAfford(int.MaxValue-price[k],Sell,k,1) && !CanAfford(int.MaxValue-price[k]+1,Sell,k,1),"overflow");
        }
        string[] flavors={"Berry","Lemon","Coconut","Wheat","Blend"};
        int[] expected={60,50,30,40,70};
        for(int i=0;i<5;i++){
            double rate=expected[i]*KegBatch.Max/LotKg/KegBatch.Days(KegBatch.Max);
            Check(rate>0 && !double.IsInfinity(rate),"positive keg earnings");
            foreach(bool reserve in new[]{false,true}){
                int key=12+i+(reserve?5:0);
                string id="PuddingWine"+flavors[i]+(reserve?"Reserve":"");
                int amount=expected[i]*(reserve?3:1);
                Check(WineKey(i,reserve)==key && Wine(key) && Reserve(key)==reserve,"wine key "+id);
                Check(cargo.Add(id) && TradeStation.Cargo(key)==id && Liquid(key) && !Crystal(key),"route "+id);
                Check(Valid(Sell,key,1) && Change(Sell,key,1)==amount && !Valid(Sell,key,5),"price "+id);
                Check(!Valid(Barter,key,1) && !Available(9,9,0,key) && !Valid(Buy,key,1),"sale only "+id);
                bool blocked=false;
                try{Quote(0,key);}catch(ArgumentOutOfRangeException){blocked=true;}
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
        Check(WineSet.CaskKg==1000 && CaskRules.Target(0)==1000 && CaskRules.Target(100)==1000,"default 100% / 1000 kg");
        {
            float locked=0;
            double age=0;
            CaskRules.State Step(float kg,float dt=0,bool manual=false,bool reserve=false)
                =>CaskRules.UpdateBatch(ref locked,ref age,kg,100,reserve,dt,manual);
            Check(!CaskRules.CanSeal(true,false,0,0) && !CaskRules.CanSeal(false,false,0,5) &&
                !CaskRules.CanSeal(true,true,0,300),"empty, bar and mature wine cannot seal");
            Check(Step(0,0,true)==CaskRules.State.Empty && locked==0,"lost contents before click");
            Check(Step(300,600)==CaskRules.State.Filling && CaskRules.CanSeal(true,false,locked,300),"300 kg waiting at 100%");
            Check(Step(300,0,true)==CaskRules.State.Sealed && locked==300 && age==0,"manual partial seal");
            var lemon=WetIds.HashOf(WineSet.All[1].Id);
            Check(CaskFeed.Intake(1,true,locked>0,100,300,700,lemon,293.15f,10,.2f)==0 &&
                !CaskFeed.Manual(true,locked>0,false),"manual seal blocks both pipe and bottle deliveries");
            Check(!CaskRules.CanSeal(true,false,locked,300) && Step(300,600)==CaskRules.State.Aging && age==600,"button disabled, one cycle aged");
            Check(Step(300,0,true)==CaskRules.State.Aging && age==600,"repeated click cannot reset the clock");
            Check(Step(301)==CaskRules.State.ReturnExcess && locked==300 && age==600,"reject late refill");
            Check(Step(298)==CaskRules.State.Aging && locked==298 && age==600,"early 2 kg draw preserves age");
            Check(CaskFeed.Intake(1,true,locked>0,100,298,702,lemon,293.15f,10,.2f)==0 &&
                !CaskFeed.Manual(true,locked>0,false),"early draw cannot reopen either route");
            float saved=locked;double time=age;
            Check(CaskRules.Update(ref saved,ref time,298,100,false,0)==CaskRules.State.Aging && time==600 && saved==298,
                "manual seal persists below automatic threshold");
            Check(Step(298,29400)==CaskRules.State.Convert && age==WineSet.Cap,"remaining wine matures in 50 cycles");
            Check(Step(298,0,false,true)==CaskRules.State.Reserve && !CaskRules.CanSeal(true,true,locked,298),"reserve remains locked");
            Check(Step(0)==CaskRules.State.Empty && age==0 && Step(300)==CaskRules.State.Filling && Step(1000)==CaskRules.State.Sealed,
                "next batch still seals at 100%");
            Check(Step(0)==CaskRules.State.Empty && Step(.5f,0,true)==CaskRules.State.Sealed && locked==.5f,
                "partial bottle can seal below the slider minimum");
            Console.WriteLine("PASS 300 kg manual seal, no refills, early draw, reload, maturation and automatic 100% next batch");
        }
        Check(CaskRules.Target(1)==10 && CaskRules.Target(60)==600 && CaskRules.Target(200)==1000,"target range");
        for(int percent=1;percent<=100;percent++){
            float goal=10*percent,locked=0;
            double elapsed=0;
            CaskRules.State Tick(float mass,float dt,int p,bool reserve=false)
                =>CaskRules.Update(ref locked,ref elapsed,mass,p,reserve,dt);
            Check(Tick(goal-.5f,60000,percent)==CaskRules.State.Filling && elapsed==0 && locked==0,"below target never ages");
            Check(Tick(goal,1,percent)==CaskRules.State.Sealed && elapsed==0 && locked==goal,"seal on threshold");
            Check(Tick(goal,15000,100)==CaskRules.State.Aging && elapsed==15000,"threshold change cannot unseal");
            Check(Tick(goal-2,0,100)==CaskRules.State.Aging && locked==goal-2 && elapsed==15000,"early draw keeps clock");
            Check(Tick(goal,2,1)==CaskRules.State.ReturnExcess && elapsed==15000 && locked==goal-2,"late delivery rejected");
            Check(Tick(goal-2,14999,1)==CaskRules.State.Aging && elapsed==29999,"last second is ordinary");
            float saved=locked;double savedTime=elapsed;
            Check(CaskRules.Update(ref saved,ref savedTime,goal-2,100,false,0)==CaskRules.State.Aging && savedTime==29999,"restore no time gain");
            Check(Tick(goal-2,1,1)==CaskRules.State.Convert && elapsed==30000 && locked==goal-2,"50 cycles converts only remainder");
            Check(Tick(goal-2,600000,1,true)==CaskRules.State.Reserve && elapsed==30000,"reserve capped");
            Check(Tick(0,0,1,true)==CaskRules.State.Empty && elapsed==0 && locked==0,"empty reserve resets");
            Check(Tick(2,600,1)==CaskRules.State.Filling && elapsed==0,"new batch never inherits age");
            Tick(goal,0,percent);Tick(goal,29000,percent);
            Check(Tick(0,0,percent)==CaskRules.State.Empty && elapsed==0 && locked==0,"empty early resets");
        }
        Check(WineSet.All.Length==5 && cargo.Count==21,"ten independent liquid IDs");
        for(int day=0;day<1000;day++){
            var colonies=new HashSet<int>();
            var goods=new HashSet<string>();
            int mask=0;
            for(int k=1;k<=Offers;k++){
                int partner=Partner(day,k);
                var offered=Quote(day,k);
                var repeat=Quote(day,k);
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
        Console.WriteLine("PASS "+checks+" tavern, cask and trade checks, 1000 cycles, 21 cargo IDs, 12 legacy and 13 active products.");
    }
}
