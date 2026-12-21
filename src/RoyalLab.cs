using KSerialization;
using UnityEngine;
using System.Collections.Generic;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class RoyalLab : Workable, ISim200ms, IResearchCenter
    {
        [Serialize] private Dictionary<string,float> seconds=new Dictionary<string,float>();
        private Operational power;
        private Storage stock;
        private ManualDeliveryKG fetch;
        private Chore task;
        private string project;
        public string GetResearchType() => RoyalKnowledge.Point;
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            workerStatusItem=Db.Get().DuplicantStatusItems.Researching;
            attributeConverter=Db.Get().AttributeConverters.ResearchSpeed;
            skillExperienceSkillGroup=Db.Get().SkillGroups.Research.Id;
            skillExperienceMultiplier=TUNING.SKILLS.ALL_DAY_EXPERIENCE;
            attributeExperienceMultiplier=TUNING.DUPLICANTSTATS.ATTRIBUTE_LEVELING.ALL_DAY_EXPERIENCE;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            power=GetComponent<Operational>();
            stock=GetComponent<Storage>();
            fetch=GetComponent<ManualDeliveryKG>();
            Components.ResearchCenters.Add(this);
        }
        protected override void OnCleanUp()
        {
            Components.ResearchCenters.Remove(this);
            task?.Cancel("Research lab removed");
            base.OnCleanUp();
        }
        private ResearchSideScreen display;
        internal void Attach(ResearchSideScreen screen)
        {
            display=screen;
            UpdateDisplay(Research.Instance.GetActiveResearch());
        }
        private void UpdateDisplay(TechInstance active)
        {
            if(display==null || stock==null) return;
            if(SelectTool.Instance==null || SelectTool.Instance.selected==null ||
                SelectTool.Instance.selected.GetComponent<RoyalLab>()!=this) { display=null; return; }
            float mass=stock.GetAmountAvailable(RoyalLabConfig.Gel);
            int left=Remaining(active);
            string state=left==0 ? SlimeText.Pick("当前没有待完成的皇族研究","No Royal Research pending") :
                !power.IsOperational ? SlimeText.Pick("暂停，请检查电源和自动化信号","Paused. Check power and Automation.") :
                mass<5 ? SlimeText.Pick("需要至少 5 kg 皇家凝胶","Requires at least 5 kg of Royal Gel") :
                power.IsActive ? SlimeText.Pick("正在研究","Researching") : task==null ? SlimeText.Pick("等待分配研究点数","Awaiting research point allocation") : SlimeText.Pick("等待掌握高级研究的复制人","Waiting for a Duplicant with Advanced Research");
            string title=active?.tech.Name ?? SlimeText.Pick("未选定科技","No technology selected");
            if(active!=null && active.tech.costsByResearchTypeID.TryGetValue(RoyalKnowledge.Point,out float total))
                title+="  "+(total-left)+" / "+total+SlimeText.Pick(" 点"," points");
            display.DescriptionText.text=title+"\n"+state+SlimeText.Pick("\n本点进度 ","\nCurrent point ")+GetPercentComplete().ToString("P0")+
                SlimeText.Pick("\n皇家凝胶 ","\nRoyal Gel ")+mass.ToString("0.##")+" / 50 kg";
        }
        private static int Remaining(TechInstance active)
        {
            const string id=RoyalKnowledge.Point;
            if(active==null || !active.tech.costsByResearchTypeID.TryGetValue(id,out float cost) ||
                !RoyalKnowledge.Open || active.IsComplete() || !active.tech.ArePrerequisitesComplete()) return 0;
            active.progressInventory.PointsByTypeID.TryGetValue(id,out float paid);
            return Mathf.Max(0,Mathf.CeilToInt(cost-paid));
        }
        private bool Ready => power.IsOperational && stock.GetAmountAvailable(RoyalLabConfig.Gel)>=5;
        public void Sim200ms(float dt)
        {
            var active=Research.Instance.GetActiveResearch();
            int left=Remaining(active);
            string id=left>0 ? active.tech.Id:null;
            float capacity=Mathf.Min(50,left*5);
            if(project!=id || capacity<fetch.capacity) fetch.AbortDelivery("Research demand changed");
            fetch.capacity=capacity;
            fetch.Pause(left==0,"No royal research");
            if(task!=null && (id!=project || !Ready || left==0))
            {
                task.Cancel("Research suspended");
                task=null;
            }
            project=id;
            UpdateDisplay(active);
            if(task!=null || left==0 || !Ready) return;
            foreach(var center in Components.ResearchCenters.Items)
                if(center is RoyalLab other && other.project==id && other.task!=null && --left==0) return;
            SetWorkTime(float.PositiveInfinity);
            task=new WorkChore<RoyalLab>(Db.Get().ChoreTypes.Research,this,
                on_end:c=>{ if(c==task) task=null; },is_preemptable:true);
        }
        public override float GetPercentComplete() =>
            project!=null && seconds.TryGetValue(project,out float value) ? value/60f:0;
        protected override void OnStartWork(WorkerBase worker)
        {
            base.OnStartWork(worker);
            power.SetActive(true);
        }
        protected override bool OnWorkTick(WorkerBase worker,float dt)
        {
            var active=Research.Instance.GetActiveResearch();
            if(!Ready || Remaining(active)==0 || active.tech.Id!=project) return true;
            seconds.TryGetValue(project,out float value);
            // StandardWorker supplies time already adjusted for research speed.
            seconds[project]=value+dt;
            if(seconds[project]<60f) return false;
            seconds[project]=0;
            stock.ConsumeIgnoringDisease(RoyalLabConfig.Gel,5f);
            Research.Instance.AddResearchPoints(RoyalKnowledge.Point,1);
            return true;
        }
        protected override void OnStopWork(WorkerBase worker)
        {
            power.SetActive(false);
            base.OnStopWork(worker);
        }
    }
}

