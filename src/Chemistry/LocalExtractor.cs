using System;
using System.Collections.Generic;
using UnityEngine;
using KSerialization;
using TUNING;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    // Catalyst quality affects yield only. Pipes and bottles share nine stable identities.
    internal readonly partial struct ExtractOrder
    {
        internal const string Spent="PuddingRaffinate";
        internal readonly int Tier,Solvent,Quality;
        internal ExtractOrder(int t,int s,int q){Tier=t;Solvent=s;Quality=q;}
        internal bool Valid=>Tier>=1 && Tier<=3 && Solvent>=0 && Solvent<=2 &&
            Quality>=0 && Quality<=Extraction.LastSlot;
        internal bool Same(ExtractOrder other)=>Tier==other.Tier && Solvent==other.Solvent && Quality==other.Quality;
        internal int YieldHundredths=>Extraction.Assay(Agent,Quality);
        internal string Percent=>(YieldHundredths/100m).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        internal bool Compatible(ExtractOrder other)=>Valid && other.Valid && Tier==other.Tier && Solvent==other.Solvent;
        internal string Id=>"PuddingRichExtract"+Tier+"S"+Solvent;
        internal bool Representative=>Solvent==0;
        internal static System.Collections.Generic.IEnumerable<ExtractOrder> AllOrders()
        {
            for(int t=1;t<=3;t++)for(int s=0;s<3;s++)for(int q=0;q<=Extraction.LastSlot;q++)
                yield return new ExtractOrder(t,s,q);
        }
        static class Lookup
        {
            internal static readonly System.Collections.Generic.Dictionary<SimHashes,ExtractOrder> ByHash
                =new System.Collections.Generic.Dictionary<SimHashes,ExtractOrder>();
            static Lookup(){
                foreach(var order in AllOrders()){
                    if(order.Quality!=0)continue;
                    var hash=order.RichId;
                    if(ByHash.TryGetValue(hash,out var before) && !order.Compatible(before))
                        throw new InvalidOperationException("Extract ID collision: "+order.Id);
                    ByHash[hash]=order;
                }
            }
        }
        internal static bool Find(SimHashes id,out ExtractOrder order)=>Lookup.ByHash.TryGetValue(id,out order);
        internal string Agent=>Solvent==0?Solvents.Ethanol:Solvent==1?Solvents.PlantOil:Solvents.Royal;
        internal SimHashes Liquid=>Solvent==0?SimHashes.Ethanol:WetIds.HashOf(Agent);
        internal string Catalyst=>Quality==0?null:Extraction.Crystal(Quality>Extraction.Grades,1+(Quality-1)%Extraction.Grades);
        internal string AgentZh=>Solvent==0?"乙醇":Solvent==1?"植物精油":"皇家溶剂";
        internal string AgentEn=>Solvent==0?"Ethanol":Solvent==1?"Plant Oil":"Royal Solvent";
        internal string QualityName=>Quality==0?Pick("无催化","No catalyst"):
            (Quality>Extraction.Grades?Pick("皇家","Royal "):Pick("史莱姆","Slime "))+" · "+
            Pick(ValeGoods.GradesZh[(Quality-1)%Extraction.Grades],ValeGoods.GradesEn[(Quality-1)%Extraction.Grades]);
        internal double SolventKg=>Solvents.KgPerBatch;
        internal Extraction.Split Split {get{
            if(!Valid || !Extraction.TrySplit(Extraction.FeedKg,Extraction.ActiveKg,
                SolventKg,Agent,Catalyst,out var s))throw new ArgumentException("Invalid extract order");
            return s;
        }}
        internal double Rate=>Split.Rate;
        internal double EssenceKg=>Split.InExtract;
        internal float Charge=>(float)Split.ExtractMass;
        internal SimHashes FeedId=>WetIds.HashOf(CoreProcessing.Solution(Tier));
        internal SimHashes RichId=>WetIds.HashOf(Id);
        internal EssenceRecipe Recipe=>new EssenceRecipe(Tier,Agent,FeedId,Liquid,RichId,WetIds.HashOf(Spent));
    }
    // All mass is held by the physical port inventories. Only a sub-step clock
    // is carried between ticks. It can never authorize production without inputs.
    internal sealed class ExtractStream
    {
        internal const float CatalystKg=.5f; // per 100 kg of solution, in addition to the two liquid inputs
        internal const double Seconds=(Extraction.FeedKg+Solvents.KgPerBatch)/(double)Extraction.ProductKgS;
        const int Steps=32768; // multiples of 0.25 kg / 32768 are exact in these float tanks
        readonly ChemLot[] inputs=new ChemLot[2],outputs=new ChemLot[2];
        readonly ExtractOrder order;
        readonly SimHashes solution,solvent,extract,waste;
        readonly float richKg,spentKg;
        internal ExtractStream(ExtractOrder v)
        {
            if(!v.Valid)throw new ArgumentException("Continuous extractor requires a current recipe");
            order=v;solution=v.FeedId;solvent=v.Liquid;extract=v.RichId;waste=WetIds.HashOf(ExtractOrder.Spent);
            richKg=v.Charge;spentKg=(float)v.Split.RaffinateMass;
        }
        internal bool Full(ChemPorts p)=>p.Stored(2)>=richKg || p.Stored(3)>=spentKg;
        internal void BottleFull(ChemPorts p)
        {
            if(p.Stored(2)>=richKg)p.Bottle(2);
            if(p.Stored(3)>=spentKg)p.Bottle(3);
        }
        internal float Tick(ChemPorts p,float dt,ref double remainder,Storage crystal,ManualDeliveryKG fetch)
        {
            if(!(dt>0) || !ChemMath.Valid(dt) || p.Material(0)!=solution || p.Material(1)!=solvent ||
                p.Material(2)!=extract || p.Material(3)!=waste)return 0;
            double budget=dt/Seconds*Steps+remainder;
            double available=Math.Min(p.Stored(0)/(double)Extraction.FeedKg,p.Stored(1)/order.SolventKg);
            float stock=order.Quality==0?0:crystal.GetMassAvailable(fetch.RequestedItemTag);
            if(order.Quality!=0)available=Math.Min(available,stock/(double)CatalystKg);
            double room=Math.Min((richKg-(double)p.Stored(2))/richKg,(spentKg-(double)p.Stored(3))/spentKg);
            double limit=Math.Min(available,room);
            if(!(limit>0))return 0;
            // Limit both products together. A starved or obstructed tick earns no credit.
            double fraction=Math.Min(limit,Math.Floor(budget)/Steps);
            if(fraction<=0){remainder=budget;return 0;}
            float feed=(float)(fraction*Extraction.FeedKg);
            float rich=(float)(fraction*richKg),spent=(float)(fraction*spentKg);
            if(feed<=0 || p.Stored(0)-feed==p.Stored(0) || p.Stored(1)-feed*.5f==p.Stored(1))return 0;
            inputs[0]=new ChemLot(p.Tank(0),solution,feed);
            inputs[1]=new ChemLot(p.Tank(1),solvent,feed*.5f);
            outputs[0]=new ChemLot(p.Tank(2),extract,rich,303.15f);
            outputs[1]=new ChemLot(p.Tank(3),waste,spent,303.15f);
            if(!ChemInventory.CanConvert(inputs,outputs,true,out var total))return 0;
            // Only spend catalyst on a validated transfer, including a partial final dose.
            if(order.Quality!=0){
                float dose=(float)(fraction*CatalystKg);
                if(!(dose>0) || stock-dose==stock)return 0;
                crystal.ConsumeAndGetDisease(fetch.RequestedItemTag,dose,out _,out _,out _);
            }
            ChemInventory.Commit(inputs,outputs,true,total);
            remainder=fraction>=limit?0:budget-Math.Floor(budget);
            return feed;
        }
    }
    internal static partial class ValeMatter
    {
        static Material[] AddExtraction(Material[] basic)
        {
            var list=new List<Material>(basic){
                new Material(Solvents.PlantOil,"植物精油","Plant Oil","由植物混合液静置分层获得。基础萃取率 55%。","Separated from Plant Blend in a Settling Tank. Base extraction rate 55%.","plant_oil",167,193,97),
                new Material(Solvents.Royal,"皇家溶剂","Royal Solvent","基础萃取率 80%。配合完美皇家结晶可达 100%。","80% base extraction, 100% with a Perfect Royal Crystal.","royal_solvent",244,160,87),
                new Material(ExtractOrder.Spent,"萃余液","Raffinate","不含精华的废液。冻结或沸腾可分离出 10% 工业污泥。","Spent liquid with no remaining essence. Freezing or boiling separates out 10% Industrial Sludge.","raffinate",117,101,84)
            };
            var seen=new HashSet<string>();
            foreach(var v in ExtractOrder.AllOrders()){
                if(!seen.Add(v.Id))continue;
                int t=v.Tier,s=v.Solvent;
                string mark=" "+ValeGoods.Tiers[t-1];
                list.Add(new Material(v.Id,"精华萃取液"+mark+" · "+v.AgentZh,"Essence Extract"+mark+" · "+v.AgentEn,
                    "精华浓度固定为 10%。同等级、同溶剂的萃取液可合并。冻结或直接过热都会使精华失活。","Contains 10% essence. Only extracts of the same tier and solvent can mix. Freezing or overheating destroys the essence.",
                    "extract_"+t+"_s"+s,(byte)(71+t*35),(byte)(188-s*28),(byte)(197-t*13),0));
            }
            return list.ToArray();
        }
    }
    public sealed partial class ChemPorts
    {
        internal void ReturnFeed(int slot)
        {
            Gate(slot,false);
            if(Stored(slot)>0)Tank(slot).DropAll(vent_gas:false,dump_liquid:false,do_disease_transfer:false);
        }
    }
    public sealed class EssenceExtractorConfig:IBuildingConfig
    {
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(TrialFacilities.Extractor,3,3,"pudding_extractor_kanim",
                60,40,new[]{400f},new[]{"RefinedMetal"},1600,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.RequiresPowerInput=true;b.EnergyConsumptionWhenActive=240;b.PowerInputOffset=new CellOffset(0,1);
            b.SelfHeatKilowattsWhenActive=4f;
            b.AudioCategory="Metal";b.DefaultAnimState="idle";return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){Prioritizable.AddRef(go);}
        public override void DoPostConfigureComplete(GameObject go)
        {
            new ExtractOrder(1,0,0).Recipe.Extractor(go,10);
            go.AddOrGet<LocalExtraction>().Install();
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>Preview(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>Preview(go);
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class LocalExtraction:KMonoBehaviour,ISim200ms
    {
        [Serialize] int tier=1,agent,quality;
        [Serialize] bool fourGrades;
        [Serialize] double substep;
        ExtractStream stream;
        float feedRate;
        double animation;
        [SerializeField] Storage crystal;
        [SerializeField] ManualDeliveryKG fetch;
        ChemPorts ports; ChemProcess machine; Operational power;
        internal ExtractOrder Order=>new ExtractOrder(tier,agent,quality);
        internal bool RecipeEditable=>ports!=null;
        static StatusItem status;
        internal void Install()
        {
            crystal=Bin(gameObject,1);
            fetch=TrialFacilities.Delivery(gameObject,crystal,Extraction.Crystal(false,1));
        }
        internal bool ResolveSetup()
        {
            var bridge=GetComponent<ChemPorts>();
            if(bridge==null || !bridge.Resolve())return false;
            var config=bridge.Template<LocalExtraction>();
            if(config==null)return bridge.InvalidLayout("extractor template");
            crystal=bridge.Local(config.crystal);
            fetch=bridge.Local(config.fetch);
            if(crystal==null || fetch==null)return bridge.InvalidLayout("extractor catalyst slot");
            if(fetch.DebugStorage!=crystal)fetch.SetStorage(crystal);
            fetch.refillMass=ExtractStream.CatalystKg;
            ports=bridge;machine=GetComponent<ChemProcess>();power=GetComponent<Operational>();
            if(tier<1 || tier>3)tier=1;
            if(agent<0 || agent>2)agent=0;
            if(quality<0 || quality>(fourGrades?Extraction.LastSlot:12))quality=0;
            if(!ChemMath.Valid(substep) || substep>=1)substep=0;
            UpgradeIdle();
            return true;
        }
        void UpgradeIdle()
        {
            if(fourGrades)return;
            quality=Extraction.MigrateSlot(quality);
            fourGrades=true;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(!ResolveSetup())return;
            Apply();
            TrialFacilities.Status(gameObject,ref status,"PuddingExtract","{Label}",
                Pick("核心溶液与萃取剂按 2∶1 连续消耗。催化时每处理 100 kg 核心溶液消耗 500 g 结晶。改配方时剩余产物装瓶退回。","Solution and solvent are consumed continuously at 2 to 1. Catalysis consumes 500 g of crystal per 100 kg of Core Solution. Changing recipes bottles the remaining products."),
                (_,obj)=>((LocalExtraction)obj).Summary(),this);
        }
        string Summary()
        {
            var v=Order;
            string prefix=ValeGoods.Tiers[tier-1]+" · "+Pick(v.AgentZh,v.AgentEn)+" · "+v.Percent+" · ";
            if(!power.IsOperational)return prefix+Pick("已暂停","Paused");
            if(stream.Full(ports))return prefix+Pick("等待排液","Outlet blocked");
            if(!CatalystReady())return prefix+Pick("等待结晶","Awaiting catalyst");
            return prefix+(feedRate>0?Pick("总产出 ","Output ")+feedRate.ToString("0.##")+" kg/s":
                Pick("等待原液或萃取剂","Awaiting solution or solvent"));
        }
        bool CatalystReady()=>quality==0 || crystal.GetMassAvailable(fetch.RequestedItemTag)>0;
        internal void Apply()
        {
            var v=Order;
            stream=new ExtractStream(v);
            feedRate=0;
            ports.SetMaterial(0,v.FeedId,Extraction.FeedKg);
            ports.SetMaterial(1,v.Liquid,Solvents.KgPerBatch);
            ports.SetMaterial(2,v.RichId,v.Charge);
            ports.SetMaterial(3,WetIds.HashOf(ExtractOrder.Spent),(float)v.Split.RaffinateMass);
            ports.LimitProduct(2,(float)(v.Charge/ExtractStream.Seconds));
            ports.LimitProduct(3,(float)(v.Split.RaffinateMass/ExtractStream.Seconds));
            fetch.Pause(true,"Catalyst selection");
            fetch.RequestedItemTag=v.Catalyst??Extraction.Crystal(false,1);
            UpdatePorts();
        }
        void UpdatePorts()
        {
            bool input=power.IsOperational && stream!=null && !stream.Full(ports);
            bool output=power.IsOperational && stream!=null;
            ports.Gate(0,input);ports.Gate(1,input);ports.Gate(2,output);ports.Gate(3,output);
            fetch.Pause(!input||quality==0,"Catalyst slot");
        }
        internal void ChooseRecipe(ExtractOrder order)
        {
            if(!RecipeEditable || !order.Valid || Order.Same(order))return;
            // Explicit recipe changes evacuate real leftovers, never a nominal lot.
            ports.ReturnFeed(2);ports.ReturnFeed(3);
            if(ports.Stored(2)>0 || ports.Stored(3)>0){UpdatePorts();return;}
            substep=0;
            if(tier!=order.Tier){ports.ReturnFeed(0);tier=order.Tier;}
            if(agent!=order.Solvent){ports.ReturnFeed(1);agent=order.Solvent;}
            if(quality!=order.Quality){fetch.Pause(true,"Changing catalyst");crystal.DropAll();quality=order.Quality;}
            Apply();
        }
        public void Sim200ms(float dt)
        {
            if(ports==null)return;
            bool run=power.IsOperational;
            if(stream==null)return;
            UpdatePorts();
            float feed=0;
            if(run){
                stream.BottleFull(ports);
                if(CatalystReady())feed=stream.Tick(ports,dt,ref substep,crystal,fetch);
                stream.BottleFull(ports);
            }
            feedRate=feed>0?feed*1.5f/dt:0;
            bool working=feed>0;
            if(power.IsActive!=working)power.SetActive(working);
            UpdatePorts();
            if(working)animation=(animation+feed*ExtractStream.Seconds/(2*Extraction.FeedKg))%1;
            if(TowerMotion.TryExtractor(working?ExtractorVisual.Mix:ExtractorVisual.Idle,!run,
                animation,0,0,out var loop)){
                if(!working && run)animation=(animation+dt*.5)%1;
                machine.Pose(loop.Clip,loop.Loop?ChemMath.Frame(animation,loop.Frames):loop.Frame,loop.Frames);
            }
        }
    }
}
