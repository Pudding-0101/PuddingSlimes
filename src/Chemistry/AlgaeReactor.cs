using KSerialization;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal readonly struct AlgaeRate
    {
        internal const float Watts=600;
        internal readonly float Speed,Algae,Foam,Carbon,Gas,Mud;
        internal AlgaeRate(bool nitrogen,float lux){
            Speed=1f+.25f*Mathf.Clamp01(lux/8000f);
            Gas=(nitrogen?.4f:.8f)*Speed;
            Algae=nitrogen?Gas/.15f:.5f*Speed;
            Foam=Algae*.04f;
            Carbon=nitrogen?0:Algae;
            Mud=Algae+Foam+Carbon-Gas;
        }
        internal static bool Suitable(float kelvin)=>kelvin>=283.15f && kelvin<=333.15f;
    }

    public sealed class AlgaeReactorConfig:IBuildingConfig
    {
        internal const string ID="PuddingAlgaeReactor";
        internal static string Notes=>Pick(
            "接通 600 W 电源，机温保持 10–60 °C。轨道可送料，未接输出轨道时底泥落地。切换模式前先排空共用气管中的旧气体。\n\n每秒用量和产量\n• 光合作用　500 g 藻类、20 g 泡沫凝胶和 500 g 二氧化碳，产出 800 g 氧气和 220 g 凝胶底泥。\n• 生物脱氮　约 2.667 kg 藻类和 106.7 g 泡沫凝胶，产出 400 g 氮气和约 2.373 kg 凝胶底泥。无需二氧化碳。\n\n顶部四格平均照度从 0 升至 8,000 lux，速率从 100% 线性增至 125%。最高每秒产 1 kg 氧气或 500 g 氮气。",
            "Supply 600 W and keep the reactor at 10–60 °C. Rails can deliver inputs. Sediment drops on the floor without an output rail. Clear the shared gas pipe before switching.\n\nRates per second\n• Photosynthesis    500 g of Algae, 20 g of Foam Gel and 500 g of Carbon Dioxide yield 800 g of Oxygen and 220 g of Gel Sediment.\n• Denitrification    About 2.667 kg of Algae and 106.7 g of Foam Gel yield 400 g of Nitrogen and about 2.373 kg of Gel Sediment. No Carbon Dioxide needed.\n\nAs average light across the top four tiles rises from 0 to 8,000 lux, speed rises linearly from 100% to 125%. Maximum output is 1 kg of Oxygen or 500 g of Nitrogen per second.");
        internal static void Register(){
            const string key="STRINGS.BUILDINGS.PREFABS.PUDDINGALGAEREACTOR.";
            Strings.Add(key+"NAME",Pick("藻类光合反应器","Algae Photobioreactor"));
            Strings.Add(key+"DESC",Pick("泡沫凝胶为藻类提供了附着的孔隙。","Algae cling to the pores of Foam Gel."));
            Strings.Add(key+"EFFECT",Notes);
            ModUtil.AddBuildingToPlanScreen("Oxygen",ID,"scrubbers","AlgaeHabitat");
            // Farm and Slimes reuse this button via SlimeBuildMenu. A second plan also duplicates the codex key.
            BUILDINGS.PLANSUBCATEGORYSORTING[ID]="scrubbers";
        }
        public override BuildingDef CreateBuildingDef(){
            var b=BuildingTemplates.CreateBuildingDef(ID,4,3,"pudding_algae_reactor_kanim",100,60f,
                new[]{400f,200f,100f},new[]{"RefinedMetal","Glass",FoamMatter.Foam},1600f,
                BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            b.PermittedRotations=PermittedRotations.FlipH;
            b.RequiresPowerInput=true;
            b.PowerInputOffset=new CellOffset(0,0);
            b.EnergyConsumptionWhenActive=AlgaeRate.Watts;
            b.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(1,0));
            b.OverheatTemperature=398.15f;
            b.DefaultAnimState="idle";
            b.AudioCategory="Metal";
            return b;
        }
        internal static CellOffset Port(int i)=>new CellOffset(i%2==0?-1:2,i<2?2:0);
        static void Ports(GameObject go){
            ChemLayouts.Preview(go);
            for(int i=0;i<4;i++){
                var p=new ConduitPortInfo(i<2?ConduitType.Gas:ConduitType.Solid,Port(i));
                if(i%2==0)go.AddComponent<ConduitSecondaryInput>().portInfo=p;
                else go.AddComponent<ConduitSecondaryOutput>().portInfo=p;
            }
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>Ports(go);
        public override void DoPostConfigureUnderConstruction(GameObject go)=>Ports(go);
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){
            Prioritizable.AddRef(go);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=false;
        }
        public override void DoPostConfigureComplete(GameObject go){
            Ports(go);
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<DropAllWorkable>();
            var bin=ChemLayouts.Bin(go,500);
            void Supply(Tag tag,float kg){
                var fetch=go.AddComponent<ManualDeliveryKG>();
                fetch.SetStorage(bin);
                fetch.RequestedItemTag=tag;
                fetch.capacity=kg;
                fetch.refillMass=kg*.5f;
                fetch.MinimumMass=.01f;
                fetch.choreTypeIDHash=Db.Get().ChoreTypes.MachineFetch.IdHash;
            }
            Supply(SimHashes.Algae.CreateTag(),400);
            Supply(FoamMatter.Foam,40);
            go.AddOrGet<AlgaeReactor>();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class AlgaeReactor:KMonoBehaviour,ISim200ms
    {
        [Serialize] internal bool Nitrogen;
        internal float Light,Output;
        internal string State;
        internal AlgaeRate Rate=>new AlgaeRate(Nitrogen,Light);
        readonly int[] cells=new int[4],top=new int[4];
        readonly FlowUtilityNetwork.NetworkItem[] ends=new FlowUtilityNetwork.NetworkItem[4];
        ConduitFlow gas;
        SolidConduitFlow rail;
        Storage bin;
        Operational power;
        PrimaryElement body;
        KBatchedAnimController anim;
        ManualDeliveryKG[] deliveries;
        bool automated;
        string clip;
        SimHashes Product=>Nitrogen?VentMatter.Nitrogen:SimHashes.Oxygen;
        static IUtilityNetworkMgr Network(int i)=>i<2?(IUtilityNetworkMgr)Game.Instance.gasConduitSystem:Game.Instance.solidConduitSystem;
        protected override void OnSpawn(){
            base.OnSpawn();
            gas=Game.Instance.gasConduitFlow;
            rail=Game.Instance.solidConduitFlow;
            bin=GetComponent<Storage>();
            power=GetComponent<Operational>();
            body=GetComponent<PrimaryElement>();
            anim=GetComponent<KBatchedAnimController>();
            deliveries=GetComponents<ManualDeliveryKG>();
            var b=GetComponent<Building>();
            int Cell(CellOffset pos)=>Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(pos));
            for(int i=0;i<4;i++){
                top[i]=Cell(new CellOffset(i-1,2));
                cells[i]=Cell(AlgaeReactorConfig.Port(i));
                ends[i]=new FlowUtilityNetwork.NetworkItem(i<2?ConduitType.Gas:ConduitType.Solid,
                    i%2==0?Endpoint.Sink:Endpoint.Source,cells[i],gameObject);
                Network(i).AddToNetworks(cells[i],ends[i],true);
            }
            gas.AddConduitUpdater(Intake);
            gas.AddConduitUpdater(Dispense,ConduitFlowPriority.Dispense);
            rail.AddConduitUpdater(Solids);
            SetDelivery();
        }
        protected override void OnCleanUp(){
            if(gas!=null){gas.RemoveConduitUpdater(Intake);gas.RemoveConduitUpdater(Dispense);}
            if(rail!=null)rail.RemoveConduitUpdater(Solids);
            if(Game.Instance!=null)for(int i=0;i<4;i++)
                if(ends[i]!=null)Network(i).RemoveFromNetworks(cells[i],ends[i],true);
            base.OnCleanUp();
        }
        void SetDelivery(){
            automated=rail.HasConduit(cells[2]);
            foreach(var d in deliveries)d.Pause(automated,"Algae rail");
        }
        void Intake(float dt){
            if(Nitrogen || !power.IsOperational || !gas.HasConduit(cells[0]))return;
            var p=gas.GetContents(cells[0]);
            if(p.element!=SimHashes.CarbonDioxide || p.mass<=0)return;
            float take=Mathf.Min(p.mass,2-bin.GetMassAvailable(p.element));
            if(take<=0)return;
            var got=gas.RemoveElement(cells[0],take);
            if(got.mass>0)bin.AddElement(got.element,got.mass,got.temperature,got.diseaseIdx,got.diseaseCount,true,false);
        }
        void Dispense(float dt){
            if(!gas.HasConduit(cells[1]))return;
            foreach(var obj in bin.items){
                if(!obj)continue;
                var p=obj.GetComponent<PrimaryElement>();
                if(!p || p.Mass<=0 || (p.ElementID!=SimHashes.Oxygen && p.ElementID!=VentMatter.Nitrogen))continue;
                float amount=gas.AddElement(cells[1],p.ElementID,p.Mass,p.Temperature,p.DiseaseIdx,p.DiseaseCount);
                if(amount>0)bin.ConsumeAndGetDisease(p.ElementID.CreateTag(),amount,out _,out _,out _);
                return;
            }
        }
        void Solids(float dt){
            if(automated!=rail.HasConduit(cells[2]))SetDelivery();
            if(!power.IsOperational || !automated)return;
            var h=rail.GetContents(cells[2]).pickupableHandle;
            if(!h.IsValid())return;
            var item=rail.GetPickupable(h);
            if(!item || !item.PrimaryElement)return;
            var id=item.PrimaryElement.ElementID;
            float cap=id==SimHashes.Algae?400:id==FoamMatter.FoamId?40:0;
            if(cap==0 || !item.gameObject.HasTag(id.CreateTag()) || item.PrimaryElement.Mass+bin.GetMassAvailable(id)>cap)return;
            var part=rail.RemovePickupable(cells[2]);
            if(part)bin.Store(part.gameObject,hide_popups:true,do_disease_transfer:false);
        }
        PrimaryElement Sediment(){
            foreach(var obj in bin.items)if(obj && obj.HasTag(WetIds.Mud))return obj.GetComponent<PrimaryElement>();
            return null;
        }
        bool Unload(PrimaryElement mud){
            if(!mud)return true;
            bool wired=rail.HasConduit(cells[3]);
            if(wired && rail.GetContents(cells[3]).pickupableHandle.IsValid())return false;
            var cargo=mud.GetComponent<Pickupable>();
            if(!cargo)return false;
            cargo.prevent_absorb_until_stored=wired;
            bin.Drop(mud.gameObject,do_disease_transfer:false);
            if(wired){
                cargo.transform.SetPosition(Grid.CellToPosCCC(cells[3],Grid.SceneLayer.SolidConduitContents));
                rail.AddPickupable(cells[3],cargo);
            }
            return true;
        }
        string Process(float dt,AlgaeRate r){
            var mud=Sediment();
            if(mud && (mud.Mass+r.Mud*dt>20 || !power.IsOperational || Output==0)){
                if(!Unload(mud))return Pick("底泥轨道堵塞","Sediment rail blocked");
                mud=null;
            }
            if(!power.IsOperational)return Pick("等待供电或自动化许可","Waiting for power or automation");
            float k=body.Temperature;
            if(!AlgaeRate.Suitable(k))return Pick("机温需在 10–60 °C","Requires 10–60 °C");
            if(!gas.HasConduit(cells[1]))return Pick("未接排气管","Connect gas outlet");
            var pipe=gas.GetContents(cells[1]);
            if((pipe.mass>0 && pipe.element!=Product) || bin.GetMassAvailable(Nitrogen?SimHashes.Oxygen:VentMatter.Nitrogen)>0)
                return Pick("等待排净异种气体","Clearing other gas");
            if(bin.GetMassAvailable(Product)+r.Gas*dt>1.00001f)return Pick("排气管堵塞","Gas outlet blocked");
            if(bin.GetMassAvailable(SimHashes.Algae.CreateTag())<r.Algae*dt)return Pick("缺少藻类","Needs Algae");
            if(bin.GetMassAvailable(FoamMatter.Foam)<r.Foam*dt)return Pick("缺少泡沫凝胶","Needs Foam Gel");
            if(!Nitrogen && bin.GetMassAvailable(SimHashes.CarbonDioxide)<r.Carbon*dt)
                return Pick("等待二氧化碳","Needs Carbon Dioxide");
            if(!mud){
                var prefab=Assets.TryGetPrefab(WetIds.Mud);
                if(!prefab)return Pick("底泥不可用","Sediment unavailable");
                var obj=GameUtil.KInstantiate(prefab,Grid.SceneLayer.Ore);
                obj.transform.SetPosition(transform.GetPosition());
                mud=obj.GetComponent<PrimaryElement>();
                mud.Units=r.Mud*dt;
                mud.Temperature=k;
                obj.GetComponent<Pickupable>().prevent_absorb_until_stored=true;
                obj.SetActive(true);
                bin.Store(obj,true,false,false);
            }else{
                mud.Temperature=(mud.Mass*mud.Temperature+r.Mud*dt*k)/(mud.Mass+r.Mud*dt);
                mud.Units+=r.Mud*dt;
            }
            bin.ConsumeAndGetDisease(SimHashes.Algae.CreateTag(),r.Algae*dt,out _,out var germs,out _);
            bin.ConsumeAndGetDisease(FoamMatter.Foam,r.Foam*dt,out _,out var gel,out _);
            germs=Klei.SimUtil.CalculateFinalDiseaseInfo(germs,gel);
            if(!Nitrogen){
                bin.ConsumeAndGetDisease(SimHashes.CarbonDioxide.CreateTag(),r.Carbon*dt,out _,out var carbon,out _);
                germs=Klei.SimUtil.CalculateFinalDiseaseInfo(germs,carbon);
            }
            int bugs=ChemMath.Germs(germs.count,r.Gas,r.Mud+r.Gas);
            mud.AddDisease(germs.idx,germs.count-bugs,"Algae");
            bin.AddElement(Product,r.Gas*dt,k,germs.idx,bugs,true,false);
            return null;
        }
        public void Sim200ms(float dt){
            if(dt<=0)return;
            Light=0;
            for(int i=0;i<4;i++)Light+=Grid.LightIntensity[top[i]]*.25f;
            var rate=Rate;
            State=Process(dt,rate);
            bool run=State==null;
            Output=run?rate.Gas:0;
            power.SetActive(run);
            string next=run?(Nitrogen?"nitrogen":"photo"):power.IsOperational?"idle":"off";
            if(clip!=next){clip=next;anim.Play(next,KAnim.PlayMode.Loop);}
            anim.PlaySpeedMultiplier=run?rate.Speed:1;
        }
    }
}
