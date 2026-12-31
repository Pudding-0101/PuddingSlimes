using System;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using TUNING;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.TradeTerms;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed class TradeStationConfig:IBuildingConfig
    {
        public const string ID="PuddingTradeStation";
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(ID,3,3,"pudding_trade_station_kanim",
                60,40f,new[]{200f},new[]{"RefinedMetal"},1600f,BuildLocationRule.OnFloor,
                BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.DefaultAnimState="idle"; b.AudioCategory="Metal";
            b.RequiresPowerInput=true;
            b.EnergyConsumptionWhenActive=120f;
            b.PowerInputOffset=new CellOffset(0,0);
            b.InputConduitType=b.OutputConduitType=ConduitType.None;
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){}
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>ChemLayouts.Preview(go);
        public override void DoPostConfigureComplete(GameObject go)
        {
            var bin=ChemLayouts.Bin(go,LotKg);
            bin.allowItemRemoval=false;
            var fetch=TrialFacilities.Delivery(go,bin,CoreProcessing.Slurry(1));
            fetch.allowPause=false;
            TradeInputs.Install(go);
            go.AddOrGet<StationMotion>();
            go.AddOrGet<TradeStation>();
        }
    }

    [HarmonyPatch(typeof(SaveGame),"OnPrefabInit")]
    static class AddTradeAccount
    {
        static void Postfix(SaveGame __instance)=>__instance.gameObject.AddOrGet<TradeAccount>();
    }

    // One financial record per save. Reservations are reconstructed from
    // the stations' saved jobs; they are not persistent Unity references.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class TradeAccount:KMonoBehaviour,ISaveLoadable
    {
        [Serialize] int points;
        [Serialize] int day=-1;
        [Serialize] int completed;
        [Serialize] int seedCode,materialCode,eggCode;
        [Serialize] int[] extraCodes=new int[Offers-3];
        readonly TradeStation[] owners=new TradeStation[Offers];
        internal int Points=>points;
        internal int Day=>day;
        internal int Completed=>completed;
        internal void Sync(int today)
        {
            if(extraCodes==null || extraCodes.Length!=Offers-3)Array.Resize(ref extraCodes,Offers-3);
            if(day==today)return;
            day=today;
            completed=0;
            seedCode=materialCode=eggCode=0;
            Array.Clear(extraCodes,0,extraCodes.Length);
            Array.Clear(owners,0,owners.Length);
        }
        internal int Code(int slot)=>slot==1?seedCode:slot==2?materialCode:slot==3?eggCode:slot>=4 && slot<=Offers?extraCodes[slot-4]:0;
        // Roll each slot once, across all stations. A locked slot can open when
        // its first group becomes available, without changing the other two.
        internal void PrepareOffers()
        {
            if(day<0)return;
            for(int slot=1;slot<=Offers;slot++){
                if(Code(slot)!=0 || Owner(slot)!=null || !Available(day,day,completed,slot))continue;
                int cycle=day+1; // GameUtil.GetCurrentCycle uses the displayed, one-based cycle.
                int category=BarterBook.Category(slot);
                int roll=BarterBook.Pick(cycle,slot,BarterBook.Access(category,cycle),BarterBook.Exists,
                    Code(slot-3),Code(slot-6));
                if(slot==1)seedCode=roll;
                else if(slot==2)materialCode=roll;
                else if(slot==3)eggCode=roll;
                else extraCodes[slot-4]=roll;
            }
        }
        internal TradeStation Owner(int grade)=>owners[grade-1];
        internal bool Claim(TradeStation station,int quoteDay,int grade)
        {
            if(ReferenceEquals(station,null) || !Available(quoteDay,day,completed,grade))return false;
            // A reservation belongs to the exact component that claimed it. Cancel,
            // OnCleanUp and day rollover release it independently of Unity's native handle.
            var owner=Owner(grade);
            if(!ReferenceEquals(owner,null) && !ReferenceEquals(owner,station))return false;
            owners[grade-1]=station;
            return true;
        }
        internal void Release(TradeStation station)
        {
            for(int i=0;i<owners.Length;i++)if(ReferenceEquals(owners[i],station))owners[i]=null;
        }
        internal bool CanSettle(TradeStation station,int kind,int key,int lots,int quoted)
            =>!deliveringCluster && (key!=BottledCluster.Key || (kind==Buy && !clusterBought)) &&
                CanAfford(points,kind,key,lots,station?.LegacyTerms==true) && (kind!=Barter ||
                (!ReferenceEquals(station,null) && Available(quoted,day,completed,key) && ReferenceEquals(Owner(key),station)));
        // Recheck and settle on the simulation thread. Never debit when a
        // delivery starts: cancellation or losing power must not cost points.
        internal bool Settle(TradeStation station,int kind,int key,int lots,int quoted)
        {
            // A cluster requires a receipt for the spawned item, never a cash-only settlement.
            if(key==BottledCluster.Key || !CanSettle(station,kind,key,lots,quoted))return false;
            points+=Change(kind,key,lots,station?.LegacyTerms==true);
            if(kind==Barter)completed|=1<<(key-1);
            return true;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class TradeStation:KMonoBehaviour,ISim200ms
    {
        [Serialize] int kind,key,lots,quoted;
        [Serialize] bool repeat;
        [Serialize] float elapsed;
        // Old in-flight jobs finish once at their saved catalogue's terms.
        [Serialize] bool revisedTerms;
        [Serialize] bool balancedOrePrices;
        // Zero on pre-upgrade in-progress slurry trades only. New jobs must match
        // the corresponding account quote, including the direction of exchange.
        [Serialize] int swapCode;
        Swap swap;
        internal Swap CurrentSwap=>swap;
        internal bool ByPiece=>kind==Barter?swap.Pieces:kind==Sell && SingleSale(key);
        internal float Required=>kind==Barter?swap.Amount:ByPiece?1f:LotKg;
        internal bool UsesPipe=>kind==Barter?swapCode==0:kind==Sell && Liquid(key);
        internal string InputId=>kind==Barter?swap.Give:Cargo(key);
        internal bool LegacyTerms=>kind==Buy
            ? !balancedOrePrices && Purchase(key).PriorCost>0
            : kind!=0 && !revisedTerms;
        Storage bin;
        ManualDeliveryKG fetch;
        TradeInputs ports;
        Operational power;
        TradeAccount account;
        bool active;
        internal int Kind=>kind;
        internal int Key=>key;
        internal int Lots=>lots;
        internal bool Repeat=>repeat;
        internal int Percent=>Math.Min(100,(int)(elapsed*100/Seconds));
        internal bool Ready=>power!=null && power.IsOperational;
        internal float Deposited=>kind==0 || kind==Buy ? 0:bin.GetAmountAvailable(fetch.RequestedItemTag);
        internal static string Cargo(int sku)=>FieldCurio.Sale(sku) is FieldCurio art?art.id:
            sku==HatSale?Extras.Hat:sku==MugSale?"artifact_officemug":
            FoodSale(sku)?Meals[SaleSlot(sku)].id:Wine(sku)?WineId(sku):Slurry(sku)?CoreProcessing.Slurry(sku):
            Extraction.Crystal(sku>=8,(sku-4)%4+1);
        internal bool Shipping=>kind==Sell || kind==Barter;
        internal bool CanReceive=>kind==Sell || (kind==Barter && GameClock.Instance!=null && quoted==GameClock.Instance.GetCycle());
        internal bool Connected=>Shipping && ports!=null && ports.Connected(UsesPipe);
        internal TradeAccount Account
        {
            get{
                if(account==null)account=SaveGame.Instance?.GetComponent<TradeAccount>();
                if(account!=null && GameClock.Instance!=null)account.Sync(GameClock.Instance.GetCycle());
                return account;
            }
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            bin=GetComponent<Storage>();
            fetch=GetComponent<ManualDeliveryKG>();
            ports=GetComponent<TradeInputs>();
            power=GetComponent<Operational>();
            power.SetActive(false);
            if(kind==0)return;
            var ledger=Account;
            if(!Valid(kind,key,lots) || ledger==null ||
                (key==BottledCluster.Key && (repeat || !ledger.CanBuyCluster)) || (kind==Barter &&
                (quoted!=ledger.Day || !ResolveSwap(ledger,swapCode,true) || !ledger.Claim(this,quoted,key)))){
                Cancel();return;
            }
            if(!(elapsed>=0 && elapsed<=Seconds))elapsed=0;
            ConfigureDelivery();
        }
        protected override void OnCleanUp()
        {
            if(account!=null)account.Release(this);
            base.OnCleanUp();
        }
        // Look up the actual research item, not a placed building or a discovered material.
        // A missing entry must not unlock a product.
        internal static bool Researched(string id)
        {
            if(string.IsNullOrEmpty(id) || Research.Instance==null)return false;
            var db=Db.Get();
            var item=db?.TechItems?.TryGet(id);
            if(item!=null)return item.IsComplete();
            return db?.Techs?.TryGetTechForTechItem(id)?.IsComplete() ?? false;
        }
        bool ResolveSwap(TradeAccount ledger,int code,bool restoring)
        {
            if(restoring && code==0){
                if(!Slurry(key))return false;
                var legacy=LegacyQuote(quoted,key);
                swap=new Swap(Cargo(key),LotKg,legacy.Element,legacy.Kg,false);
            }else{
                if(code==0 || ledger.Code(key)!=code)return false;
                swap=BarterBook.Get(key,code);
            }
            return swap.Valid && BarterBook.Exists(swap.Give) && BarterBook.Exists(swap.Receive);
        }
        internal bool Request(int mode,int index,int count,bool continuous,int day,int displayedCode)
        {
            var ledger=Account;
            if(ledger==null || kind!=0 || !CanRequest(ledger.Points,mode,index,count,Researched))return false;
            if(mode==Sell && SingleSale(index) && !BarterBook.Exists(Cargo(index)))return false;
            if(mode==Barter){
                if(day!=ledger.Day || !Available(day,ledger.Day,ledger.Completed,index))return false;
                key=index;
                if(!ResolveSwap(ledger,displayedCode,false) || !ledger.Claim(this,day,index)){
                    key=0;swap=default;return false;
                }
                swapCode=displayedCode;
            }
            revisedTerms=true;
            balancedOrePrices=true;
            kind=mode; key=index; lots=count; quoted=day;
            repeat=continuous && kind==Sell; elapsed=0;
            ConfigureDelivery();
            return true;
        }
        void ConfigureDelivery()
        {
            fetch.Pause(true,"Changing trade");
            if(kind==Buy)return;
            if(kind==Sell && ByPiece && !BarterBook.Exists(InputId)){Cancel();return;}
            // One Office Mug is 25 kg. Request mass for delivery, but settle exactly one prefab unit.
            float mass=ByPiece?FetchChore.GetMassPerUnit(InputId)*Required:Required;
            if(!(mass>0) || float.IsInfinity(mass)){Cancel();return;}
            bin.capacityKg=fetch.capacity=fetch.refillMass=mass;
            fetch.RequestedItemTag=InputId;
            RefreshSource();
        }
        internal void RefreshSource()
        {
            if(fetch!=null)fetch.Pause(!Shipping || Connected,"Trade delivery route");
        }
        void Working(bool on)
        {
            if(active==on)return;
            active=on;
            power.SetActive(on);
        }
        internal void Cancel()
        {
            fetch.Pause(true,"Trade closed");
            if(account!=null)account.Release(this);
            kind=key=lots=quoted=swapCode=0;swap=default;elapsed=0;repeat=false;
            Working(false);
            if(bin.items.Count!=0)bin.DropAll(do_disease_transfer:false);
            bin.capacityKg=fetch.capacity=fetch.refillMass=LotKg;
        }
        internal static SimHashes Material(Product product)=>(SimHashes)Hash.SDBMLower(product.Element);
        public void Sim200ms(float dt)
        {
            if(kind==0){
                // A courier may already be handing off the last parcel at cancellation.
                if(bin.items.Count!=0)bin.DropAll(do_disease_transfer:false);
                return;
            }
            var ledger=Account;
            if(ledger==null || !ledger.CanSettle(this,kind,key,lots,quoted)){Cancel();return;}
            if(Shipping && bin.ExactMassStored()>bin.GetMassAvailable(fetch.RequestedItemTag)+.001f){Cancel();return;}
            // Do not pay for hot bottles during the tick before WineBottle converts them.
            if(kind==Sell && Wine(key)){
                foreach(var obj in bin.items){
                    if(obj==null)continue;
                    var pe=obj.GetComponent<PrimaryElement>();
                    if(pe==null || pe.ElementID!=WetIds.HashOf(Cargo(key)) || WineSet.Hot(pe.Temperature)){
                        Cancel();return;
                    }
                }
            }
            if(!Ready || (kind!=Buy && !(Deposited>=Required))){Working(false);return;}
            Working(true);
            elapsed+=dt;
            if(elapsed<Seconds)return;
            if(kind==Buy && key==BottledCluster.Key){
                bool delivered=ledger.DeliverCluster(SpawnCluster);
                Cancel();
                if(delivered)Game.Instance.Trigger((int)GameHashes.CheckColonyAchievements);
                return;
            }
            Product goods=default;
            Substance substance=null;
            GameObject item=null;
            if(kind==Barter && swap.Pieces){
                item=Assets.TryGetPrefab(swap.Receive);
                if(!item || !item.GetComponent<PrimaryElement>()){Cancel();return;}
            }else if(kind!=Sell){
                goods=kind==Buy?Purchase(key,LegacyTerms):new Product(swap.Receive,swap.Reward,0);
                substance=ElementLoader.FindElementByHash(Material(goods))?.substance;
                if(substance==null){Cancel();return;}
            }
            // Consume only a complete, matching consignment. No part of a
            // shipment is spent while the station is waiting or disabled.
            if(kind!=Buy){
                fetch.Pause(true,"Settling trade");
                bin.ConsumeAndGetDisease(fetch.RequestedItemTag,Required,out float removed,out _,out _);
                if(removed<Required-.0001f){Cancel();return;}
            }
            if(!ledger.Settle(this,kind,key,lots,quoted)){Cancel();return;}
            if(item!=null){
                var position=Grid.CellToPosCCC(Grid.PosToCell(this),Grid.SceneLayer.Ore)+new Vector3(.7f,0f,0f);
                var output=Util.KInstantiate(item,position);
                output.GetComponent<PrimaryElement>().Units=swap.Reward;
                output.SetActive(true);
            }else if(substance!=null){
                var position=Grid.CellToPosCCC(Grid.PosToCell(this),Grid.SceneLayer.Ore)+new Vector3(.7f,0f,0f);
                substance.SpawnResource(position,goods.Kg*lots,293.15f,byte.MaxValue,0);
            }
            if(repeat){
                revisedTerms=true;
                elapsed=0;
                Working(false);
                RefreshSource();
            }else Cancel();
        }
    }
}
