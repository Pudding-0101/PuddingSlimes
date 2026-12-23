using System;
using System.Collections.Generic;
using UnityEngine;
using KSerialization;
using TUNING;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    // Carry the assay in the material identity. Vanilla pipes split and merge
    // on that identity, with no parallel per-cell stock to lose across saves.
    internal readonly partial struct ExtractOrder
    {
        internal const string Spent="PuddingRaffinate";
        internal readonly int Tier,Solvent,Quality;
        internal readonly bool Legacy,Previous;
        internal bool OldScale=>Legacy || Previous;
        internal ExtractOrder(int t,int s,int q,bool legacy=false):this(t,s,q,legacy,false){}
        internal ExtractOrder(int t,int s,int q,bool legacy,bool previous)
        {Tier=t;Solvent=s;Quality=q;Legacy=legacy;Previous=previous && !legacy;}
        internal bool Valid=>Tier>=1 && Tier<=3 && Solvent>=0 && Solvent<=2 &&
            Quality>=0 && Quality<=(OldScale?12:Extraction.LastSlot);
        internal bool Same(ExtractOrder other)=>Tier==other.Tier && Solvent==other.Solvent &&
            Quality==other.Quality && Legacy==other.Legacy && Previous==other.Previous;
        internal int Concentration=>Extraction.Assay(Agent,Quality,OldScale);
        internal string Percent=>(Concentration/100m).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"%";
        internal bool Compatible(ExtractOrder other)=>Valid && other.Valid && Tier==other.Tier &&
            Solvent==other.Solvent && Legacy==other.Legacy && Concentration==other.Concentration;
        // Different charge ratios cannot share an element even when their percentages match.
        // Reuse older 100+50 IDs at identical concentrations, including the 100% endpoint.
        internal string Id {get{
            string stem="PuddingRichExtract";
            if(Legacy)return stem+Tier+"S"+Solvent+"Q"+Quality;
            string batch=stem+"Batch"+Tier+"S"+Solvent+"Q";
            if(Previous)return batch+Quality;
            int c=Concentration;
            for(int q=0;q<=12;q++)if(Extraction.Assay(Agent,q,true)==c)return batch+q;
            return stem+"Grade"+Tier+"S"+Solvent+"C"+c;
        }}
        internal int Icon=>Quality==0 || OldScale?Quality:
            (Quality>Extraction.Grades?6:0)+Extraction.PrefabGrade(1+(Quality-1)%Extraction.Grades);
        internal bool Representative=>!OldScale && Solvent==0 && Quality==0;
        // Resolve incoming pipe packets once per distinct material, including pre-upgrade saves.
        internal static System.Collections.Generic.IEnumerable<ExtractOrder> AllOrders()
        {
            for(int v=0;v<3;v++)
            for(int t=1;t<=3;t++)for(int s=0;s<3;s++)for(int q=0;q<=(v==2?Extraction.LastSlot:12);q++)
                yield return new ExtractOrder(t,s,q,v==0,v==1);
        }
        static class Lookup
        {
            internal static readonly System.Collections.Generic.Dictionary<SimHashes,ExtractOrder> ByHash
                =new System.Collections.Generic.Dictionary<SimHashes,ExtractOrder>();
            static Lookup(){
                foreach(var order in AllOrders()){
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
        internal string Catalyst=>Quality==0?null:Extraction.Prefab(Icon>6,1+(Icon-1)%6);
        internal string AgentZh=>Solvent==0?"乙醇":Solvent==1?"植物精油":"皇家溶剂";
        internal string AgentEn=>Solvent==0?"Ethanol":Solvent==1?"Plant Oil":"Royal Solvent";
        internal string QualityName=>OldScale?Pick("旧液 ","Old extract ")+Percent:
            Quality==0?Pick("无催化","No catalyst"):
            (Quality>Extraction.Grades?Pick("皇家","Royal "):Pick("史莱姆","Slime "))+" · "+
            Pick(ValeGoods.GradesZh[(Quality-1)%Extraction.Grades],ValeGoods.GradesEn[(Quality-1)%Extraction.Grades]);
        internal int FeedKg=>Legacy?CoreProcessing.SolutionKg:Extraction.FeedKg;
        internal double SolventKg=>Legacy?Solvents.LegacyKgPerBatch:Solvents.KgPerBatch;
        internal double RecoveredKg=>SolventKg*StillYield.SolventRecovery;
        internal Extraction.Split Split {get{
            if(!Valid || !Extraction.TrySplit(FeedKg,Legacy?CoreProcessing.PowderKg:Extraction.ActiveKg,
                SolventKg,Agent,Catalyst,out var s,Previous))throw new ArgumentException("Invalid extract order");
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
        internal const double Seconds=22;
        const int Steps=32768; // multiples of 0.25 kg / 32768 are exact in these float tanks
        readonly ChemLot[] inputs=new ChemLot[2],outputs=new ChemLot[2];
        readonly ExtractOrder order;
        readonly SimHashes solution,solvent,extract,waste;
        readonly float richKg,spentKg;
        internal ExtractStream(ExtractOrder v)
        {
            if(!v.Valid || v.OldScale)throw new ArgumentException("Continuous extractor requires a current recipe");
            order=v;solution=v.FeedId;solvent=v.Liquid;extract=v.RichId;waste=WetIds.HashOf(ExtractOrder.Spent);
            richKg=v.Charge;spentKg=(float)v.Split.RaffinateMass;
        }
        internal bool Full(ChemPorts p)=>p.Stored(2)>=richKg || p.Stored(3)>=spentKg;
        internal void BottleFull(ChemPorts p)
        {
            if(p.Stored(2)>=richKg)p.Bottle(2);
            if(p.Stored(3)>=spentKg)p.Bottle(3);
        }
        internal float Tick(ChemPorts p,float dt,ref double remainder)
        {
            if(!(dt>0) || !ChemMath.Valid(dt) || p.Material(0)!=solution || p.Material(1)!=solvent ||
                p.Material(2)!=extract || p.Material(3)!=waste)return 0;
            double budget=dt/Seconds*Steps+remainder;
            double available=Math.Min(p.Stored(0)/(double)Extraction.FeedKg,p.Stored(1)/order.SolventKg);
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
            if(!ChemInventory.Convert(inputs,outputs,true))return 0;
            remainder=fraction>=limit?0:budget-Math.Floor(budget);
            return feed;
        }
    }
    internal static partial class ValeMatter
    {
        static Material[] AddExtraction(Material[] basic)
        {
            var list=new List<Material>(basic){
                new Material(Solvents.PlantOil,"植物精油","Plant Oil","基础萃取率 55%。","Base extraction rate 55%.","plant_oil",167,193,97),
                new Material(Solvents.Royal,"皇家溶剂","Royal Solvent","基础萃取率 80%。配合完美皇家结晶可达 100%。","80% base extraction, 100% with a Perfect Royal Crystal.","royal_solvent",244,160,87),
                new Material(ExtractOrder.Spent,"萃余液","Raffinate","不再含有精华的废液。","Spent solution containing no remaining essence.","raffinate",117,101,84)
            };
            var seen=new HashSet<string>();
            foreach(var v in ExtractOrder.AllOrders()){
                if(!seen.Add(v.Id))continue;
                int t=v.Tier,s=v.Solvent;
                string mark=" "+ValeGoods.Tiers[t-1];
                string zh=(v.Legacy?"旧配比精华萃取液":"精华萃取液")+mark;
                string en=(v.Legacy?"Legacy Essence Extract":"Essence Extract")+mark;
                if(!v.Representative){
                    zh+=" · "+v.AgentZh+" "+v.Percent;
                    en+=" · "+v.AgentEn+" "+v.Percent;
                }
                list.Add(new Material(v.Id,zh,en,
                    "供蒸馏器制取同级精华原浆。浓度沿用萃取率。","Distill into slurry of the same tier. Concentration records the extraction rate.",
                    "extract_"+t+"_s"+s,(byte)(71+t*35),(byte)(188-s*28),(byte)(197-t*13),v.Icon));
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
        [Serialize] ExtractorBatch batch=new ExtractorBatch();
        [SerializeField] Storage crystal;
        [SerializeField] ManualDeliveryKG fetch;
        ChemPorts ports; ChemProcess machine; Operational power;
        internal ExtractOrder Order=>new ExtractOrder(tier,agent,quality,batch.Legacy,!fourGrades);
        internal bool RecipeEditable=>ports!=null && batch!=null && batch.State==Phase.Empty;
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
            ports=bridge;machine=GetComponent<ChemProcess>();power=GetComponent<Operational>();
            if(batch==null)batch=new ExtractorBatch();
            if(tier<1 || tier>3)tier=1;
            if(agent<0 || agent>2)agent=0;
            if(quality<0 || quality>(fourGrades?Extraction.LastSlot:12))quality=0;
            if(!ChemMath.Valid(substep) || substep>=1)substep=0;
            UpgradeIdle();
            return true;
        }
        void UpgradeIdle()
        {
            if(fourGrades || batch.State!=Phase.Empty)return;
            quality=Extraction.MigrateSlot(quality);
            fourGrades=true;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(!ResolveSetup())return;
            Apply();
            TrialFacilities.Status(gameObject,ref status,"PuddingExtract","{Label}",
                Pick("核心溶液与萃取剂按 2∶1 连续消耗。结晶可重复使用。改配方时剩余产物装瓶退回。","Solution and solvent are consumed continuously at 2 to 1. Crystals are reused. Changing recipes bottles the remaining products."),
                (_,obj)=>((LocalExtraction)obj).Summary(),this);
        }
        string Summary()
        {
            var v=Order;
            string prefix=ValeGoods.Tiers[tier-1]+" · "+Pick(v.AgentZh,v.AgentEn)+" · "+v.Percent+" · ";
            if(batch.State!=Phase.Empty)return prefix+Pick("旧批次处理中","Completing old batch");
            if(!power.IsOperational)return prefix+Pick("已暂停","Paused");
            if(stream.Full(ports))return prefix+Pick("等待排液","Outlet blocked");
            if(!CatalystReady())return prefix+Pick("等待结晶","Awaiting catalyst");
            return prefix+(feedRate>0?Pick("原液 ","Feed ")+feedRate.ToString("0.##")+" kg/s":
                Pick("等待原液或萃取剂","Awaiting solution or solvent"));
        }
        bool CatalystReady()=>quality==0 || crystal.GetMassAvailable(fetch.RequestedItemTag)>=1;
        internal void Apply()
        {
            var v=Order;
            stream=v.OldScale?null:new ExtractStream(v);
            feedRate=0;
            ports.SetMaterial(0,v.FeedId,Extraction.FeedKg);
            ports.SetMaterial(1,v.Liquid,Solvents.KgPerBatch);
            ports.SetMaterial(2,v.RichId,v.OldScale?Extraction.ExtractCapacity:v.Charge);
            ports.SetMaterial(3,WetIds.HashOf(ExtractOrder.Spent),v.OldScale?Extraction.FeedKg:(float)v.Split.RaffinateMass);
            fetch.Pause(true,"Catalyst selection");
            fetch.RequestedItemTag=v.Catalyst??Extraction.Crystal(false,1);
            UpdatePorts();
        }
        void UpdatePorts()
        {
            bool input=power.IsOperational && stream!=null && !stream.Full(ports);
            bool output=power.IsOperational && (stream!=null || batch.State==Phase.Drain);
            ports.Gate(0,input);ports.Gate(1,input);ports.Gate(2,output);ports.Gate(3,output);
            fetch.Pause(!input||quality==0,"Catalyst slot");
        }
        internal void ChooseRecipe(ExtractOrder order)
        {
            if(!RecipeEditable || !order.Valid || order.OldScale || Order.Same(order))return;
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
            if(stream!=null){
                UpdatePorts();
                float feed=0;
                if(run){
                    stream.BottleFull(ports);
                    if(CatalystReady())feed=stream.Tick(ports,dt,ref substep);
                    stream.BottleFull(ports);
                }
                feedRate=feed>0?feed/dt:0;
                bool working=feed>0;
                if(power.IsActive!=working)power.SetActive(working);
                UpdatePorts();
                if(working)animation=(animation+feed*ExtractStream.Seconds/(2*Extraction.FeedKg))%1;
                if(TowerMotion.TryExtractor(working?ExtractorVisual.Mix:ExtractorVisual.Idle,!run,
                    animation,0,0,out var loop)){
                    if(!working && run)animation=(animation+dt*.5)%1;
                    machine.Pose(loop.Clip,loop.Loop?ChemMath.Frame(animation,loop.Frames):loop.Frame,loop.Frames);
                }
                return;
            }
            // Only old saves enter this path. Finish their in-flight charge once.
            bool active=run && batch.State!=Phase.Empty && batch.State!=Phase.Drain;
            if(active)batch.TickGraded(batch.Ticket,dt,true,(rich,waste)=>Order.Recipe.Separate(ports,rich,waste,303.15f));
            if(power.IsActive!=active)power.SetActive(active);
            UpdatePorts();
            if(run && batch.State==Phase.Drain){
                ports.Bottle(2);ports.Bottle(3);
                if(batch.Finish(batch.Ticket,ports.Stored(2),ports.Stored(3))){
                    UpgradeIdle();Apply();
                }
            }
            if(batch.Pose(!run,ports.Stored(2),ports.Stored(3),out var pose))
                machine.Pose(pose.Clip,pose.Frame,pose.Frames);
        }
    }
}
