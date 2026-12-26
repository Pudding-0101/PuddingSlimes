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
    public sealed class TradeAccount:KMonoBehaviour,ISaveLoadable
    {
        [Serialize] int points;
        [Serialize] int day=-1;
        [Serialize] int completed;
        readonly TradeStation[] owners=new TradeStation[Offers];
        internal int Points=>points;
        internal int Day=>day;
        internal int Completed=>completed;
        internal void Sync(int today)
        {
            if(day==today)return;
            day=today;
            completed=0;
            Array.Clear(owners,0,owners.Length);
        }
        internal TradeStation Owner(int grade)=>owners[grade-1];
        internal bool Claim(TradeStation station,int quoteDay,int grade)
        {
            if(!Available(quoteDay,day,completed,grade))return false;
            if(Owner(grade)!=null && Owner(grade)!=station)return false;
            owners[grade-1]=station;
            return true;
        }
        internal void Release(TradeStation station)
        {
            for(int i=0;i<owners.Length;i++)if(owners[i]==station)owners[i]=null;
        }
        internal bool CanSettle(TradeStation station,int kind,int key,int lots,int quoted)
            =>CanAfford(points,kind,key,lots,station?.LegacyTerms==true) && (kind!=Barter ||
                (Available(quoted,day,completed,key) && Owner(key)==station));
        // Recheck and settle on the simulation thread. Never debit when a
        // delivery starts: cancellation or losing power must not cost points.
        internal bool Settle(TradeStation station,int kind,int key,int lots,int quoted)
        {
            if(!CanSettle(station,kind,key,lots,quoted))return false;
            points+=Change(kind,key,lots,station?.LegacyTerms==true);
            if(kind==Barter)completed|=1<<(key-1);
            return true;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class TradeStation:KMonoBehaviour,ISim200ms
    {
        [Serialize] int kind,key,lots,quoted;
        [Serialize] bool repeat;
        [Serialize] float elapsed;
        // Old in-flight jobs finish once at their saved catalogue's terms.
        [Serialize] bool revisedTerms;
        internal bool LegacyTerms=>kind!=0 && !revisedTerms;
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
        internal static string Cargo(int sku)=>Wine(sku)?WineId(sku):Slurry(sku)?CoreProcessing.Slurry(sku):
            Extraction.Crystal(sku>=8,(sku-4)%4+1);
        internal bool Shipping=>kind==Sell || kind==Barter;
        internal bool CanReceive=>kind==Sell || (kind==Barter && GameClock.Instance!=null && quoted==GameClock.Instance.GetCycle());
        internal bool Connected=>Shipping && ports!=null && ports.Connected(key);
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
            if(!Valid(kind,key,lots) || ledger==null || (kind==Barter && !ledger.Claim(this,quoted,key))){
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
        internal bool Request(int mode,int index,int count,bool continuous,int day)
        {
            var ledger=Account;
            if(ledger==null || kind!=0 || !CanRequest(ledger.Points,mode,index,count,Researched))return false;
            if(mode==Barter && !ledger.Claim(this,day,index))return false;
            revisedTerms=true;
            kind=mode; key=index; lots=count; quoted=day;
            repeat=continuous && kind==Sell; elapsed=0;
            ConfigureDelivery();
            return true;
        }
        void ConfigureDelivery()
        {
            fetch.Pause(true,"Changing trade");
            if(kind==Buy)return;
            fetch.RequestedItemTag=Cargo(key);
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
            kind=key=lots=quoted=0;elapsed=0;repeat=false;
            Working(false);
            if(bin.items.Count!=0)bin.DropAll(do_disease_transfer:false);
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
            if(Shipping && bin.ExactMassStored()>Deposited+.001f){Cancel();return;}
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
            if(!Ready || (kind!=Buy && !(Deposited>=LotKg))){Working(false);return;}
            Working(true);
            elapsed+=dt;
            if(elapsed<Seconds)return;
            Product goods=default;
            Substance substance=null;
            if(kind!=Sell){
                goods=kind==Buy ? Purchase(key) : Quote(quoted,key);
                substance=ElementLoader.FindElementByHash(Material(goods))?.substance;
                if(substance==null){Cancel();return;}
            }
            // Consume only a complete, matching consignment. No part of a
            // shipment is spent while the station is waiting or disabled.
            if(kind!=Buy){
                fetch.Pause(true,"Settling trade");
                bin.ConsumeAndGetDisease(fetch.RequestedItemTag,LotKg,out float removed,out _,out _);
                if(removed<LotKg-.0001f){Cancel();return;}
            }
            if(!ledger.Settle(this,kind,key,lots,quoted)){Cancel();return;}
            if(substance!=null){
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
