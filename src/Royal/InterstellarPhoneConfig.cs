using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed class InterstellarPhoneConfig : IBuildingConfig
    {
        public const string ID="PuddingInterstellarPhone";
        internal static string Name => SlimeText.Pick("星际电话亭","Interstellar Phone Booth");
        internal const string Art="pudding_interstellar_phone_kanim";
        public override string[] GetRequiredDlcIds()=>DlcManager.EXPANSION1;
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(ID,1,2,Art,30,10f,
                BUILDINGS.CONSTRUCTION_MASS_KG.TIER4,MATERIALS.RAW_METALS,1600f,
                BuildLocationRule.OnFloor,noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.BONUS.TIER1);
            b.DefaultAnimState="off";
            b.ViewMode=OverlayModes.Power.ID;
            b.Floodable=b.Overheatable=b.RequiresPowerInput=true;
            b.AudioCategory="Metal";
            b.PowerInputOffset=new CellOffset(0,0);
            b.EnergyConsumptionWhenActive=120f;
            b.SelfHeatKilowattsWhenActive=.5f;
            b.RequiredSkillPerkID=Db.Get().SkillPerks.CanUseRanchStation.Id;
            b.AddSearchTerms(STRINGS.SEARCH_TERMS.RANCHING);
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            go.GetComponent<KPrefabID>().AddTag(RoomConstraints.ConstraintTags.RanchStationType);
            go.AddOrGetDef<RocketUsageRestriction.Def>();
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<SkillPerkMissingComplainer>().requiredSkillPerk=Db.Get().SkillPerks.CanUseRanchStation.Id;
            go.AddOrGet<InterstellarCall>();
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class PhonePlan
    {
        static void Prefix()
        {
            const string id=InterstellarPhoneConfig.ID;
            string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
            Strings.Add(key+"NAME",InterstellarPhoneConfig.Name);
            Strings.Add(key+"DESC",SlimeText.Pick("听筒里偶尔会传来一声遥远的咕噜。","Every so often, a distant gurgle comes through the receiver."));
            Strings.Add(key+"EFFECT",SlimeText.Pick("可作为畜舍的养殖设施。剧情救出的公主好感度满 100 后会前来求助。牧民按养殖工作及电话亭优先级接单，抱起公主，用免提联系妈妈。","Counts as a ranching building in a Stable. At 100 Affinity, the rescued Princess comes here for help. A Rancher picks her up and calls Mom on speakerphone. The Rancher's work priorities and the booth's priority determine when the errand gets done."));
            ModUtil.AddBuildingToPlanScreen("Farm",id,"ranching","EggIncubator");
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id]="ranching";
        }
    }

    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class PhoneTech
    {
        static void Postfix(Db __instance)
        {
            var tech=__instance.Techs.Get("AnimalControl");
            if(!tech.unlockedItemIDs.Contains(InterstellarPhoneConfig.ID))
                tech.AddUnlockedItemIDs(InterstellarPhoneConfig.ID);
        }
    }

    // As with a critter condo, reserve on behaviour entry and release on exit.
    // Keep the owner reference transient so loading cannot resurrect a worker.
    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    public sealed class InterstellarCall : Workable, ISim200ms
    {
        internal static readonly List<InterstellarCall> All=new List<InterstellarCall>();
        private RoyalCall guest;
        private Chore task;
        private Operational power;
        private KBatchedAnimController art;
        private WorkerBase helper;
        private bool lowered,stopping;
        internal bool Powered => power!=null && power.IsOperational;
        internal bool Available => Powered && guest==null && task==null && worker==null;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            requiredSkillPerk=Db.Get().SkillPerks.CanUseRanchStation.Id;
            workerStatusItem=Db.Get().DuplicantStatusItems.Ranching;
            skillExperienceSkillGroup=Db.Get().SkillGroups.Ranching.Id;
            requireMinionToWork=true;
            lightEfficiencyBonus=false;
            resetProgressOnStop=true;
            showProgressBar=true;
            SetOffsets(new[]{new CellOffset(0,0)});
            SetWorkTime(40f);
            overrideAnims=new[]{Assets.GetAnim("anim_react_pip_kanim")};
            synchronizeAnims=false;
            workAnims=new HashedString[]{"hug_dupe_pre","hug_dupe_loop"};
            workAnimPlayMode=KAnim.PlayMode.Loop;
            workingPstComplete=workingPstFailed=new HashedString[]{"hug_dupe_pst"};
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            power=GetComponent<Operational>();
            art=GetComponent<KBatchedAnimController>();
            art.Play("off",KAnim.PlayMode.Loop);
            All.Add(this);
        }
        protected override void OnCleanUp()
        {
            All.Remove(this);
            // Sibling components can already be torn down. StopCall may re-enter Release.
            art=null;
            power=null;
            if(guest!=null) guest.StopCall();
            // A destroyed booth can compare equal to null in the guest's callback.
            if(guest!=null || task!=null || helper!=null) Release(guest);
            base.OnCleanUp();
        }
        internal bool Reserve(RoyalCall owner)
        {
            if(owner==null || !Available) return false;
            guest=owner;
            return true;
        }
        internal bool Owns(RoyalCall owner) => guest!=null && guest==owner;
        internal void Release(RoyalCall owner)
        {
            if(owner!=guest) return;
            var old=task;
            if(!stopping) task=null;
            guest=null;
            helper=null;
            if(power!=null) power.SetActive(false);
            if(art!=null && art.AnimFiles!=null) art.Play("off",KAnim.PlayMode.Loop);
            if(!stopping) old?.Cancel("Princess left booth");
        }
        private bool Present(WorkerBase w) => w!=null && worker==w && !w.gameObject.HasTag(GameTags.Dead) &&
            w.GetMyWorldId()==this.GetMyWorldId() && Grid.PosToCell(w.gameObject)==Grid.PosToCell(gameObject);
        public void Sim200ms(float dt)
        {
            if(guest==null)
            {
                if(task!=null || helper!=null) Release(guest);
                return;
            }
            if(!Powered || (worker!=null && (!Present(helper) || !guest.AwaitingAt(this))))
            {
                guest.StopCall();
                return;
            }
            if(task!=null || worker!=null || !guest.AwaitingAt(this)) return;
            art.Play("on_receiving",KAnim.PlayMode.Loop);
            task=new WorkChore<InterstellarCall>(Db.Get().ChoreTypes.Ranch,this,
                on_end:c=>{ if(task==c) task=null; },allow_in_red_alert:false,
                schedule_block:Db.Get().ScheduleBlockTypes.Work,only_when_operational:true,
                is_preemptable:true,allow_prioritization:true);
        }
        protected override void OnStartWork(WorkerBase w)
        {
            if(guest==null || !guest.AwaitingAt(this) || !Present(w)) return;
            helper=w;
            lowered=false;
            guest.Lift(w);
            power.SetActive(true);
            art.Play("on_pre");
            art.Queue("on_loop",KAnim.PlayMode.Loop);
        }
        private void Lower(WorkerBase w)
        {
            if(lowered || helper==null || helper!=w || guest==null) return;
            lowered=true;
            guest.Lower();
            art.Play("on_pst");
        }
        public override HashedString[] GetWorkPstAnims(WorkerBase w,bool success)
        {
            Lower(w);
            return base.GetWorkPstAnims(w,success);
        }
        protected override void OnStopWork(WorkerBase w)
        {
            Lower(w);
            helper=null;
            if(power!=null) power.SetActive(false);
            // Let the ending chore unwind. Sim200ms cancels any surviving handle.
            stopping=true;
            try { if(guest!=null) guest.StopCall(); }
            finally { stopping=false; }
        }
        protected override void OnCompleteWork(WorkerBase w)
        {
            if(helper!=w || !Present(w) || guest==null || !guest.AwaitingAt(this)) return;
            Lower(w);
            var owner=guest;
            guest=null;
            helper=null;
            power.SetActive(false);
            art.Play("off",KAnim.PlayMode.Loop);
            owner.FinishCall();
        }
    }
}
