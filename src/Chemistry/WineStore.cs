using System;
using Klei.AI;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal enum WineChange { Ready, Stored, Sealed, Serving }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class WineStore:KMonoBehaviour,ISim1000ms
    {
        [Serialize] int choice;
        // 0 manual (also legacy saves), 1 bottles, 2 pipe. Independent of the input permission.
        [Serialize] int outputMode;
        internal int OutputMode=>cask && outputMode>=1 && outputMode<=2?outputMode:0;
        internal void SetOutput(int mode){
            if(cask && !changing && mode>=0 && mode<=2)outputMode=mode;
        }
        internal static bool MatureOutput(bool isCask,bool locked,bool reserve,int mode,float dt)
            =>isCask && locked && reserve && (mode==1 || mode==2) && dt>0;
        bool CanDischarge(float dt)=>!changing && !receivingWine && bin!=null &&
            MatureOutput(cask,Locked,Reserve,outputMode,dt) &&
            (inletOperational==null || inletOperational.IsOperational);
        [Serialize] bool accepting;
        [Serialize] int sealPercent=100;
        [Serialize] float sealedKg;
        [Serialize] double batchSeconds;
        Storage bin;ManualDeliveryKG fetch;bool cask,changing;
        static StatusItem state,caskState;
        internal static void Install(GameObject go,float capacity)
        {
            var s=ChemLayouts.Bin(go,capacity);s.allowItemRemoval=false;
            var d=TrialFacilities.Delivery(go,s,WineSet.All[0].Id);
            if(capacity==WineSet.CaskKg)d.allowPause=false;
            else ChemPorts.SetDeliveryLimits(d,capacity,true);
            go.AddOrGet<WineStore>();
        }
        internal WineSet.Style W=>WineSet.All[choice%WineSet.All.Length];
        internal bool Reserve=>choice>=WineSet.All.Length;
        internal Tag Requested=>W.Element(Reserve);
        internal float Kg=>bin==null?0:bin.GetMassAvailable(WetIds.HashOf(W.Element(Reserve)));
        internal int FillPercent=>CaskRules.Percent(sealPercent);
        internal bool Locked=>cask && sealedKg>0;
        internal bool IsCask=>cask;
        internal bool Accepting=>accepting;
        internal bool CanSealNow=>!changing && !receivingWine && bin!=null && fetch!=null &&
            CaskRules.CanSeal(cask,Reserve,sealedKg,Kg);
        internal bool SealNow()
        {
            if(!CanSealNow)return false;
            // Filter spoiled or mismatched contents before sealing. Keep the automatic target intact.
            ProcessContents(0,true);
            if(!Locked)return false;
            Game.Instance.userMenu.Refresh(gameObject);
            return true;
        }
        internal WineChange ChangeState
        {
            get{
                if(Locked)return WineChange.Sealed;
                if(!cask && GetComponent<Tavern>()?.Busy==true)return WineChange.Serving;
                return !changing && bin!=null && bin.ExactMassStored()<=0?WineChange.Ready:WineChange.Stored;
            }
        }
        // A sealed cask can mature into a reserve, but never requests one as input.
        internal static bool CanChoose(bool isCask,WineChange state,int current,int next)
            =>state==WineChange.Ready && next!=current && next>=0 && next<(isCask?1:2)*WineSet.All.Length;

        internal bool ChooseWine(int next)
        {
            if(fetch==null || !CanChoose(cask,ChangeState,choice,next))return false;
            choice=next;
            accepting=false;
            Route();
            Refresh();
            Game.Instance.userMenu.Refresh(gameObject);
            return true;
        }
        internal void SetFill(int percent)
        {
            if(FillPercent==CaskRules.Percent(percent))return;
            sealPercent=CaskRules.Percent(percent);
            if(!cask || Locked || bin==null)return;
            // Abort an old, possibly larger request before applying the new threshold.
            fetch.Pause(true,"Cask fill limit changed");
            Sim1000ms(0);
            Route();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            bin=GetComponent<Storage>();fetch=GetComponent<ManualDeliveryKG>();cask=GetComponent<CaskSealSlider>()!=null;
            if(choice<0 || choice>=2*WineSet.All.Length)choice=0;
            sealPercent=FillPercent;
            batchSeconds=WineSet.Clamp(batchSeconds);
            fetch.SetStorage(bin);
            if(cask){
                fetch.allowPause=false;
                StartCaskInlet();
                bin.OnStorageChange+=OnCargo;
                TrialFacilities.Status(gameObject,ref caskState,"PuddingCaskBatch","{Contents}",
                    Pick("允许配送后，左下白口只收选定的普通酒，断管改送瓶装酒。达到设定比例自动封桶，也可点击「封桶陈化」提前封桶。封桶后停止两种进料。提前取出的是普通酒，余酒继续陈化，清空前不能补酒。满 50 周期成为珍品窖藏。",
                         "Allow deliveries for the selected standard wine. Use the lower left pipe or disconnect for bottles. Seals at the target fill or when you press Seal and Age. Both inputs stop. Early draws leave the rest aging. No refills until empty. Reserve at 50 cycles."),
                    (_,obj)=>((WineStore)obj).Label(),this);
            }else TrialFacilities.Status(gameObject,ref state,"PuddingWineStore","{Contents}",
                Pick("先选择酒种，再允许配送。取酒会暂停配送。","Select wine and enable deliveries. Drawing pauses deliveries."),
                (_,obj)=>((WineStore)obj).Label(),this);
            Subscribe((int)GameHashes.RefreshUserMenu,Menu);
            Sim1000ms(0);
            Route();
        }
        protected override void OnCleanUp()
        {
            if(cask){
                StopCaskInlet();
                if(bin!=null)bin.OnStorageChange-=OnCargo;
            }
            base.OnCleanUp();
        }
        void Route()
        {
            if(cask){
                if(Locked)accepting=false;
                // Physical capacity and the manual fetch limit are deliberately separate.
                bin.capacityKg=Locked?sealedKg:WineSet.CaskKg;
                fetch.capacity=fetch.refillMass=Locked?sealedKg:CaskRules.Target(FillPercent);
            }else{
                // The bar dispenses 0.5 kg glasses. A cask must still reach its seal target.
                ChemPorts.SetDeliveryLimits(fetch,bin.capacityKg,true);
            }
            if(fetch.RequestedItemTag!=Requested){fetch.Pause(true,"Switch wine");fetch.RequestedItemTag=Requested;}
            if(cask)SyncCaskDelivery(Piped);
            else fetch.Pause(!accepting,"Cellar orders");
        }
        void OnCargo(GameObject obj)
        {
            if(changing || bin==null)return;
            // A hauler may arrive just after a pipe is connected or the batch seals.
            // StackWine keeps those bottles distinct so the original batch is not diluted.
            if(obj!=null && bin.items.Contains(obj) && (!obj.HasTag(Requested) ||
                (!Locked && ProtectBatch) || CaskRules.Late(sealedKg,Kg))){
                changing=true;
                try{bin.Drop(obj,do_disease_transfer:false);}
                finally{changing=false;}
                return;
            }
            if(!Locked && CaskRules.Ready(Kg,FillPercent))Sim1000ms(0);
        }
        string Label()
        {
            string kg=Kg.ToString("0.###");
            string s=Pick(W.ZhTitle(Reserve),W.Title(Reserve))+"  "+kg;
            if(Locked){
                if(Reserve)return s+" kg · "+MatureLabel();
                string days=(Math.Floor(batchSeconds/6)/100).ToString("0.##");
                return s+" kg · "+SlimeText.Fmt("封桶陈化 {0}/50 周期","Sealed · {0}/50 cycles",days);
            }
            if(cask)s+=" / "+CaskRules.Target(FillPercent).ToString("0");
            return s+" kg"+(!accepting?Pick(" · 暂停配送"," · Paused"):cask?InletLabel():"");
        }
        void Menu(object data)
        {
            if(bin==null)return;
            CellarBuildings.Button(gameObject,Locked?Pick("已封桶","Sealed"):accepting?Pick("停止续入","Pause refills"):Pick("允许配送","Allow deliveries"),
                ()=>{if(!Locked){accepting=!accepting;Route();}},
                Locked?Pick("自动出酒完成后恢复配送。手动取空后暂停配送。","Automatic output resumes deliveries when empty. Manual emptying pauses them."):
                cask?Pick("左下白口只接收选定的普通酒。接管后暂停人工配送，断管改送瓶装酒。停止续入会同时关闭两种方式。",
                          "Use the lower left inlet for the selected standard wine. Disconnect for bottled deliveries. Pause refills to stop both routes."):
                     Pick("只接收选定酒款。","Only the selected wine is accepted."),!Locked);
            if(cask)CellarBuildings.Button(gameObject,Pick("取酒 2 kg","Draw 2 kg"),()=>Draw(false),
                Pick("不足 2 kg 时取出余量。提前取出的酒仍是普通酒，剩余部分继续陈化。",
                     "Draw up to 2 kg. Early draws are standard wine. The remainder continues aging."),Kg>0);
            CellarBuildings.Button(gameObject,Pick("全部取出","Draw all"),()=>Draw(true),
                Pick("将余酒装瓶落地，清空后暂停配送。","Bottle the remainder and pause deliveries."),bin.ExactMassStored()>0 && (cask || !GetComponent<Tavern>().Busy));
        }
        void Draw(bool all,bool automatic=false)
        {
            if(changing || (!cask && GetComponent<Tavern>().Busy))return;
            accepting=false;Route();Sim1000ms(0);
            if(!cask)bin.DropAll(false,false);
            else if(Kg>0){
                changing=true;
                try{
                    // Retain bottle age for compatibility. The liquid ID determines both price and buffs.
                    var id=WetIds.HashOf(W.Element(Reserve));
                    bin.ConsumeAndGetDisease(Requested,all?Kg:WineSet.Portion(Kg),out var actual,out var bugs,out var k);
                    if(actual>0)WineCargo.Bottle(id,actual,k,bugs.idx,bugs.count,transform.GetPosition()+new Vector3(0,.3f,0),batchSeconds);
                    Reconcile(0,autoSent:automatic?actual:0);
                }finally{changing=false;}
            }
            Refresh();
        }
        internal int Selection=>choice;
        void Refresh()
        {
            if(cask)CellarBuildings.Play(gameObject,Kg>0?"filled_"+(choice%WineSet.All.Length):"idle");
            else GetComponent<Tavern>()?.Refresh();
        }
        public void Sim1000ms(float dt)
        {
            ProcessContents(dt,false);
            // Draw runs a zero-time validation. Never dispatch from spawn, a slider or a manual draw.
            if(outputMode==1 && CanDischarge(dt))Draw(true,automatic:true);
        }
        void ProcessContents(float dt,bool manual)
        {
            if(bin==null || changing)return;
            // Also detect removal of the last pipe when there are no flow callbacks.
            if(cask)SyncCaskDelivery(Piped);
            changing=true;
            try{
                for(int i=bin.items.Count-1;i>=0;i--){
                    var obj=bin.items[i];if(obj==null)continue;
                    var p=obj.GetComponent<PrimaryElement>();
                    if(p==null || p.Mass<=0)continue;
                    if(!obj.HasTag(Requested)){bin.Drop(obj);continue;}
                    if(WineSet.Hot(p.Temperature))obj.AddOrGet<WineBottle>().Sim200ms(0);
                }
                if(cask)Reconcile(dt,manual);
            }finally{changing=false;}
            Refresh();
        }
        // Only a successful automatic transfer may reopen intake. Manual draws,
        // spoilage and zero-time reconciliation must leave an empty cask paused.
        internal static bool ResumeBatch(bool isCask,bool reserve,float previous,float sent,int output)
            =>isCask && reserve && previous>0 && sent>0 && (output==1 || output==2);
        void Reconcile(float dt,bool manual=false,float autoSent=0)
        {
            float mass=Kg;
            float previous=sealedKg;
            var mode=CaskRules.UpdateBatch(ref sealedKg,ref batchSeconds,mass,FillPercent,Reserve,dt,manual);
            if(mode==CaskRules.State.Empty){
                if(previous>0 || Reserve){
                    accepting=ResumeBatch(cask,Reserve,previous,autoSent,outputMode);
                    choice%=WineSet.All.Length;
                    Route();
                    if(accepting)Game.Instance.userMenu.Refresh(gameObject);
                }
                return;
            }
            if(mode==CaskRules.State.ReturnExcess){
                // Fallback for a direct storage write that bypassed delivery callbacks.
                bin.ConsumeAndGetDisease(Requested,mass-sealedKg,out var extra,out var disease,out var t);
                if(extra>0)WineCargo.Bottle(WetIds.HashOf(W.Element(Reserve)),extra,t,disease.idx,disease.count,transform.GetPosition());
                return;
            }
            if(previous!=sealedKg)Route();
            if(mode!=CaskRules.State.Convert)return;
            bin.ConsumeAndGetDisease(Requested,mass,out var actual,out var bugs,out var k);
            if(actual<=0)return;
            choice+=WineSet.All.Length;
            sealedKg=actual;Route();
            var p=bin.AddLiquid(WetIds.HashOf(W.Reserve),actual,k,bugs.idx,bugs.count,false,false);
            p.gameObject.AddOrGet<WineBottle>().Age=WineSet.Cap;
        }
        internal bool Serve(WorkerBase worker,int toastSize)
        {
            const float glass=TavernRules.Glass;
            if(Kg<glass || !TavernSeat.MayDrink(worker.gameObject))return false;
            int style=choice%WineSet.All.Length;
            bool reserve=Reserve;
            double mass=0;
            foreach(var obj in bin.items)
            {
                if(obj==null || !obj.HasTag(Requested))continue;
                var pe=obj.GetComponent<PrimaryElement>();
                if(WineSet.Hot(pe.Temperature))return false;
                double part=Math.Min(pe.Mass,glass-mass);
                mass+=part;if(mass>=glass)break;
            }
            if(mass<glass)return false;
            bin.ConsumeAndGetDisease(Requested,glass,out float used,out var germs,out var k);
            if(used<glass-.00001f)return false;
            worker.GetSMI<GermExposureMonitor.Instance>()?.TryInjectDisease(germs.idx,germs.count,Requested,Sickness.InfectionVector.Digestion);
            DrinkBuffs.Grant(worker.gameObject,style,reserve,toastSize);
            MoreFoodDrinks.Served(worker.gameObject,used);
            Refresh();return true;
        }
    }
}
