using System;
using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class WineKeg:ComplexFabricator,ISim200ms
    {
        [Serialize] int batch=-1;
        [Serialize] double progress,gas,netKg;
        [Serialize] bool popped,bleed;
        static StatusItem status;
        float heatDtuPerSecond;
        internal bool Popped=>popped;
        internal bool CanFinish=>batch>=0 && (popped || bleed || (progress>=1 && gas<=0));
        PrimaryElement Must=>outStorage?.FindFirst(BrewingGoods.Must)?.GetComponent<PrimaryElement>();
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            SetKegStatusItems();
            choreType=Db.Get().ChoreTypes.Cook;
            fetchChoreTypeIdHash=Db.Get().ChoreTypes.CookFetch.IdHash;
        }
        protected override void OnSpawn()
        {
            SetupBatches();
            base.OnSpawn();
            StartOutlet();
            workable.AttributeConverter=Db.Get().AttributeConverters.CookingSpeed;
            workable.WorkerStatusItem=Db.Get().DuplicantStatusItems.Cooking;
            workable.SkillExperienceSkillGroup=Db.Get().SkillGroups.Cooking.Id;
            TrialFacilities.Status(gameObject,ref status,"PuddingBrew","{Label}",
                KegPressure.Guidance,(_,o)=>((WineKeg)o).Label(),this);
            // Without a tooltip resolver the native status reuses Label() for the hint.
            status.resolveTooltipCallback=KegPressure.ResolveTooltip;
        }
        internal double StoredGas=>gas;
        internal bool VentRequested=>bleed;
        internal bool CanVent=>batch>=0 && gas>0 && !popped && !bleed;
        internal void RequestVent()
        {
            if(CanVent)bleed=true;
        }
        internal static string FermentationStage(float kelvin,double pressure)
        {
            double rate=FermentRule.Rate(kelvin);
            if(rate==0)return kelvin>303.15f
                ?Pick("发酵暂停，酒醪需降温至 30 ℃","Paused. Cool the must to 30 °C")
                :Pick("发酵暂停，酒醪需升温至 10 ℃","Paused. Warm the must to 10 °C");
            if(pressure>=FermentRule.SlowAt)return Pick("超压减速","Overpressure slowdown");
            return rate<1?Pick("半速发酵","Fermenting at half speed"):Pick("发酵","Fermenting");
        }
        // Preserve which side of a rate boundary the must is on after rounding.
        internal static string MustTemperature(float kelvin)
        {
            double c=Math.Round(kelvin-273.15f,1);
            if((c==10 && kelvin<283.15f) || (c==15 && kelvin<288.15f))return "< "+c.ToString("0");
            if((c==25 && kelvin>298.15f) || (c==30 && kelvin>303.15f))return "> "+c.ToString("0");
            return c.ToString("0.#");
        }
        string Label()
        {
            var p=Must;
            if(batch<0 || p==null){
                var hold=Waiting;
                if(hold!=null)return Pick("待排酒液 ","Wine pending ")+$"{hold.Mass:0.###} kg · "+RouteName+
                    (pipe && (flow==null || !flow.HasConduit(outlet))?Pick(" · 未接管"," · Disconnected"):"");
                return Filling()+" · "+RouteName;
            }
            var w=WineSet.All[batch];
            string stage=popped?Pick("等待重封","Reseal needed"):bleed?Pick("等待泄压","Vent requested"):
                CanFinish?Pick("等待出酒","Ready to draw"):progress>=1?Pick("等待排气","Venting remaining gas"):
                FermentationStage(p.Temperature,gas);
            return Pick(w.Name,w.En)+" · "+stage+" "+progress.ToString("P0")+
                $" · {netKg:0.##} kg · "+Pick("全速剩余 ","Remaining at full speed ")+$"{(1-progress)*Days:0.##}"+
                Pick(" 周期"," cycles")+" · "+RouteName+" · "+MustTemperature(p.Temperature)+
                " ℃  "+Pick("桶压 ","Pressure ")+KegPressure.Percent(gas)+"%"+
                Pick(" · 自产热 "," · Self-heat ")+$"{heatDtuPerSecond:0.#} DTU/s";
        }
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)=>
            Next(recipe) && base.HasIngredients(recipe,storage);

        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            // The cook completes inoculation here. The stored object is real must, never a finished wine
            // waiting for a timer, so removing a keg early cannot yield a finished bottle.
            var result=new List<GameObject>();
            int i=Array.FindIndex(WineSet.All,w=>recipe.results[0].material==(Tag)w.Id);
            if(i<0)return base.SpawnOrderProduct(recipe);
            if(batch>=0)return result;
            foreach(var ingredient in recipe.ingredients)
                if(buildStorage.GetAmountAvailable(ingredient.material)+.00001f<ingredient.amount)return result;
            batch=i;progress=gas=0;bleed=popped=false;
            ClearKegShortage();
            var germs=Klei.SimUtil.DiseaseInfo.Invalid;
            float mass=0,heat=0;
            foreach(var ingredient in recipe.ingredients){
                var pe=buildStorage.FindFirst(ingredient.material).GetComponent<PrimaryElement>();
                float unit=pe.MassPerUnit;
                buildStorage.ConsumeAndGetDisease(ingredient.material,ingredient.amount,out var count,out var disease,out var k);
                float kg=count*unit;
                mass+=kg;heat+=kg*k;germs=Klei.SimUtil.CalculateFinalDiseaseInfo(germs,disease);
            }
            // The selected fill may already refer to the next order. Use this recipe's locked mass.
            initialKg=recipe.results[0].amount;
            netKg=Math.Round(mass-GasBudget,4);
            cursor=(Array.IndexOf(orders,recipe)+1)%orders.Length;
            var must=Goods.Drop(BrewingGoods.Must,transform.GetPosition(),mass,heat/mass);
            must.GetComponent<PrimaryElement>().AddDisease(germs.idx,germs.count,"Wine inoculation");
            outStorage.Store(must,true,false,false);
            SetQueueDirty();
            Sim200ms(0);
            return result;
        }
        // Use the structure thermal simulation. The cook's operational flag describes
        // inoculation and tapping, not fermentation. Do not also heat the must or gas.
        void HeatKeg(double before,float dt)
        {
            if(!(dt>0) || !(progress>before))return;
            float heat=(float)FermentRule.HeatKiloDtu(Days,before,progress);
            if(!(heat>0))return;
            var temperatures=GameComps.StructureTemperatures;
            var handle=temperatures.GetHandle(gameObject);
            if(!temperatures.IsValid(handle) || !temperatures.IsVersionValid(handle))return;
            temperatures.ProduceEnergy(handle,heat,Pick("发酵","Fermentation"),dt);
            heatDtuPerSecond=1000f*heat/dt;
        }
        int VentCell=>Grid.OffsetCell(Grid.PosToCell(this),0,2);
        // Grid.Solid is also true for walkable airflow and mesh tiles. The
        // simulation element and gas barrier determine whether CO2 can enter.
        internal static bool VentOpen(bool gasOrVacuum,byte properties)
            =>gasOrVacuum && (properties & (byte)Sim.Cell.Properties.GasImpermeable)==0;
        static bool CanVentInto(int cell)
        {
            if(!Grid.IsValidCell(cell))return false;
            var e=Grid.Element[cell];
            return VentOpen(e.IsGas || e.id==SimHashes.Vacuum,Grid.Properties[cell]);
        }
        void Vent(PrimaryElement p,double kg)
        {
            if(!(kg>0))return;
            int cell=VentCell;
            if(!CanVentInto(cell))cell=Grid.PosToCell(this);
            float actual=Math.Min((float)kg,p.Mass);
            SimMessages.AddRemoveSubstance(cell,SimHashes.CarbonDioxide,CellEventLogger.Instance.ElementEmitted,
                actual,p.Temperature,byte.MaxValue,0);
        }
        void Clear()
        {
            batch=-1;initialKg=netKg=progress=gas=0;popped=bleed=false;SetQueueDirty();
            CellarBuildings.Play(gameObject,"idle");
        }
        void Draw(PrimaryElement p,bool bad)
        {
            var id=bad?SimHashes.DirtyWater:WetIds.HashOf(WineSet.All[batch].Id);
            WineCargo.Bottle(id,p.Mass,p.Temperature,p.DiseaseIdx,p.DiseaseCount,transform.GetPosition()+new Vector3(.7f,.3f,0));
            outStorage.ConsumeIgnoringDisease(p.gameObject);Clear();
        }
        public new void Sim200ms(float dt)
        {
            heatDtuPerSecond=0;
            if(dt>0)base.Sim200ms(dt);
            if(batch<0){
                if(!pipe && outStorage!=null && outStorage.items.Count>0)BottleRemainder();
                return;
            }
            var p=Must;
            if(p==null || batch>=WineSet.All.Length){Clear();return;}
            if(WineSet.Hot(p.Temperature)){Draw(p,true);return;}
            if(netKg<=0)netKg=Math.Max(0,p.Mass-(1-progress)*GasBudget-gas);
            if(!popped){
                int cell=VentCell;
                bool block=!CanVentInto(cell);
                double rate=FermentRule.VentFactor(block,block?3:Grid.Mass[cell]);
                double before=progress;
                double loss=FermentRule.Tick(Days,GasBudget,p.Temperature,dt,rate,ref progress,ref gas,out bool pop);
                HeatKeg(before,dt);
                Vent(p,loss);
                if(pop){
                    popped=true;bleed=false;
                    // Unreleased future fermentation gas is not wine.
                    float waste=(float)(.2*netKg);netKg*=.8;
                    var bugs=Klei.SimUtil.GetPercentOfDisease(p,waste/p.Mass);
                    WineCargo.Bottle(SimHashes.DirtyWater,waste,p.Temperature,bugs.idx,bugs.count,transform.GetPosition());
                    p.ModifyDiseaseCount(-bugs.count,"Blown cork");
                }
                // Recompute from double-precision inventory rather than subtracting thousands of rounded puffs.
                p.Mass=(float)FermentRule.Remaining(netKg,progress,gas,GasBudget);
                if(gas<=0)bleed=false;
            }
            CellarBuildings.Play(gameObject,popped?"popped":gas>=.6*FermentRule.Limit?"pressure":CanFinish?"ready":"ferment");
        }
        internal int Job=>!CanFinish?0:popped?1:bleed?2:3;
        internal void Finish(int job)
        {
            var p=Must;
            if(p==null || Job!=job || batch<0)return;
            if(WineSet.Hot(p.Temperature)){Draw(p,true);return;}
            if(job==1)popped=false;
            else if(job==2){Vent(p,gas);gas=0;p.Mass=(float)FermentRule.Remaining(netKg,progress,gas,GasBudget);bleed=false;}
            else if(job==3){if(pipe)OpenTap(p);else Draw(p,false);}
        }
    }
    public sealed partial class KegFinish:Workable,ISim200ms
    {
        WineKeg keg;Chore chore;int job;
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            SetOffsets(new[]{new CellOffset(0,0)});
            requireMinionToWork=true;showProgressBar=true;resetProgressOnStop=true;synchronizeAnims=false;
            requiredSkillPerk=Db.Get().SkillPerks.CanElectricGrill.Id;
            cooking=overrideAnims=new[]{Assets.GetAnim("anim_interacts_cookstation_kanim")};
        }
        protected override void OnSpawn(){base.OnSpawn();keg=GetComponent<WineKeg>();}
        public void Sim200ms(float dt)
        {
            if(keg==null)return;
            if(chore!=null && keg.Job!=job){
                var old=chore;chore=null;
                old.Cancel("Keg changed state");
            }
            if(chore!=null || worker!=null || keg.Job==0)return;
            job=keg.Job;SelectMotion();SetWorkTime(job==3?8f:5f);
            chore=new WorkChore<KegFinish>(Db.Get().ChoreTypes.Cook,this,on_end:c=>{if(chore==c)chore=null;},
                schedule_block:Db.Get().ScheduleBlockTypes.Work,allow_prioritization:true);
            BionicKitchen.Register(chore);
        }
        internal bool ReadyForSlime(Chore task)=>chore==task && keg!=null && job!=0 && keg.Job==job;
        internal void StartSlimeVent(){
            if(ventMotion && job==2 && cloud==null)cloud=KegVenting.StartCloud(Grid.PosToCell(this));
        }
        internal void StopSlimeVent()=>ClearCloud();
        internal void FinishForSlime(Chore task){
            if(!ReadyForSlime(task))return;
            chore=null;
            keg.Finish(job);
        }
        protected override void OnCompleteWork(WorkerBase w){keg.Finish(job);base.OnCompleteWork(w);}
        protected override void OnCleanUp(){ClearCloud();chore?.Cancel("Keg removed");base.OnCleanUp();}
    }
}
