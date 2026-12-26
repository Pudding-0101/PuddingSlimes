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
        internal bool Popped=>popped;
        internal bool CanFinish=>batch>=0 && (popped || bleed || (progress>=1 && gas<=0));
        PrimaryElement Must=>outStorage?.FindFirst(BrewingGoods.Must)?.GetComponent<PrimaryElement>();
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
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
            Subscribe((int)GameHashes.RefreshUserMenu,Menu);
            TrialFacilities.Status(gameObject,ref status,"PuddingBrew","{Label}",
                Pick("排气格低于 2 kg 正常排气，2～3 kg 排气减半，达到 3 kg 或淹没时堵塞。80% 降速，100% 爆塞损失 20%。",
                     "Venting halves at 2 kg per cell and stops at 3 kg or under liquid. Slows at 80% pressure. A blown cork costs 20%."),
                (_,o)=>((WineKeg)o).Label(),this);
        }
        void Menu(object data)
        {
            OutputButton();
            if(batch<0)return;
            CellarBuildings.Button(gameObject,Pick("手动泄压","Release pressure"),()=>{
                if(batch>=0 && !popped && gas>0)bleed=true;
            },Pick("由厨师排出积存的二氧化碳。","Ask a cook to vent accumulated CO₂."),!popped && !bleed && gas>0);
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
                CanFinish?Pick("等待出酒","Ready to draw"):gas>=.8*FermentRule.Limit?Pick("超压","Overpressure"):
                FermentRule.Rate(p.Temperature)==0?Pick("温度不适","Temperature paused"):Pick("发酵","Fermenting");
            return Pick(w.Name,w.En)+" · "+stage+" "+progress.ToString("P0")+
                $" · {netKg:0.##} kg · "+Pick("全速剩余 ","Remaining at full speed ")+$"{(1-progress)*Days:0.##}"+
                Pick(" 周期"," cycles")+" · "+RouteName+" · "+(p.Temperature-273.15f).ToString("0.#")+
                " ℃  "+Pick("桶压 ","Pressure ")+(gas/FermentRule.Limit).ToString("P0");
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
        int VentCell=>Grid.OffsetCell(Grid.PosToCell(this),0,2);
        void Vent(PrimaryElement p,double kg)
        {
            if(!(kg>0))return;
            int cell=VentCell;
            if(!Grid.IsValidCell(cell)||Grid.Solid[cell])cell=Grid.PosToCell(this);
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
                bool block=!Grid.IsValidCell(cell)||Grid.Solid[cell]||Grid.Element[cell].IsLiquid;
                double rate=FermentRule.VentFactor(block,block?3:Grid.Mass[cell]);
                double loss=FermentRule.Tick(Days,GasBudget,p.Temperature,dt,rate,ref progress,ref gas,out bool pop);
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
    public sealed class KegFinish:Workable,ISim200ms
    {
        WineKeg keg;Chore chore;int job;
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            SetOffsets(new[]{new CellOffset(0,0)});
            requireMinionToWork=true;showProgressBar=true;resetProgressOnStop=true;synchronizeAnims=false;
            requiredSkillPerk=Db.Get().SkillPerks.CanElectricGrill.Id;
            overrideAnims=new[]{Assets.GetAnim("anim_interacts_cookstation_kanim")};
        }
        protected override void OnSpawn(){base.OnSpawn();keg=GetComponent<WineKeg>();}
        public void Sim200ms(float dt)
        {
            if(keg==null)return;
            if(chore!=null && keg.Job!=job)chore.Cancel("Keg changed state");
            if(chore!=null || worker!=null || keg.Job==0)return;
            job=keg.Job;SetWorkTime(job==3?8f:5f);
            chore=new WorkChore<KegFinish>(Db.Get().ChoreTypes.Cook,this,on_end:c=>{if(chore==c)chore=null;},
                schedule_block:Db.Get().ScheduleBlockTypes.Work,allow_prioritization:true);
        }
        protected override void OnCompleteWork(WorkerBase w){keg.Finish(job);base.OnCompleteWork(w);}
        protected override void OnCleanUp(){chore?.Cancel("Keg removed");base.OnCleanUp();}
    }
}
