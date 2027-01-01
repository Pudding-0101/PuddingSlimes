using System.Collections.Generic;
using HarmonyLib;
using Pudding.Slimes.Chemistry;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class BionicLeash
    {
        static readonly HashSet<string> royalMachines=new HashSet<string>{
            "PuddingBasicChemicalStation","PuddingAdvancedChemicalStation","ChemicalRefinery",
            "Apothecary","AdvancedApothecary","OrbitalResearchCenter","ClothingAlterationStation",
            "GenericFabricator",BionicParts.Bench,BionicParts.Assembly,BionicParts.Ruin
        };
        static readonly HashSet<string> scienceJobs=new HashSet<string>{
            "ResearchCenter","NuclearResearchCenterWorkable","RoyalLab","Telescope",
            "ClusterTelescopeWorkable","ClusterTelescopeIdentifyMeteorWorkable",
            "ArtifactAnalysisStationWorkable","GeneticAnalysisStationWorkable",
            "GeoTunerWorkable","GeoTunerSwitchGeyserWorkable","MissionControlWorkable",
            "MissionControlClusterWorkable","Studyable","POITechItemUnlockWorkable",
            "FossilExcavationWorkable","FossilMineWorkable","MajorDigSiteWorkable","MinorDigSiteWorkable"
        };
        static readonly HashSet<string> industrialJobs=new HashSet<string>{
            "CrystalHarvest","OilRefinery","OilWellCap","IceKettleWorkable",
            "FoodDehydratorWorkableEmpty","EmptyConduitWorkable","EmptySolidConduitWorkable",
            "EmptyMilkSeparatorWorkable"
        };
        static bool ResearchJob(Component site)=>site!=null && (site is IResearchCenter || scienceJobs.Contains(site.GetType().Name) ||
            site is ComplexFabricator && site.gameObject.PrefabID()=="OrbitalResearchCenter");
        internal static bool RoyalMachineId(string id)=>royalMachines.Contains(id);

        // Both the scheduler and the skill indicator use the same job sets.
        internal static bool HasBionicJob(Workable w)=>w is CompostWorkable || w is Deconstructable || ResearchJob(w) || industrialJobs.Contains(w.GetType().Name) ||
            w is TinkerStation || w is Tinkerable || w is KegFinish || w is FoodSmokerWorkableEmpty ||
            w is SpiceGrinderWorkable || w.GetComponent<ComplexFabricator>()!=null;

        bool QualifiedFor(Workable work)
        {
            if(work is CompostWorkable)return tier>=3 && Priority(4)>0 && CanStaff(work);
            if(work is Deconstructable d)return tier>=2 && Priority(2)>0 && d.allowDeconstruction && CanStaff(d);
            if(ResearchJob(work))return tier==4 && researchRank>0;
            if(industrialJobs.Contains(work.GetType().Name))return tier==4 && Priority(4)>0;
            if(work is KegFinish || work is FoodSmokerWorkableEmpty || work is SpiceGrinderWorkable)
                return tier>=2 && Priority(BionicRules.Cooking)>0;
            if(work is TinkerStation station)
                return Priority(3)>0 && FarmStationReady(station) || Priority(4)>0 && PowerStationReady(station);
            if(work is Tinkerable crop){
                if(crop.addedEffect=="PowerTinker")
                    return Priority(4)>0 && Skill(4)>=BionicRules.PowerSkill &&
                        crop.tinkerMaterialTag==PowerControlStationConfig.TINKER_TOOLS && CanStaff(crop,PowerControlStationConfig.ROLE_PERK);
                return Priority(3)>0 && (crop.tinkerMaterialTag==FarmStationConfig.TINKER_TOOLS && crop.addedEffect=="FarmTinker" ||
                    crop.tinkerMaterialTag==AdvancedToolsConfig.ID && crop.addedEffect==AdvancedFarmConfig.Boost);
            }
            var f=work.GetComponent<ComplexFabricator>();
            if(f==null || f.Workable!=work)return false;
            int stat=StationSkill(f);
            if((tier==4 && ResearchJob(f)?researchRank:Priority(stat))<=0)return false;
            return stat==BionicRules.Cooking?CanCook(f):SupportedMachine(f,Skill(4)) || RoyalMachine(f);
        }

        int skillAnchor=-1,skillWorld;
        bool fullSkillMap;
        HashSet<int> savedSkillCells;
        bool HasStand(int at)=>fullSkillMap?distance.ContainsKey(at):savedSkillCells.Contains(at);

        internal bool CoversSkill(Workable work)
        {
            if(battery==null || !gameObject.activeInHierarchy || PoweredOff || piloting || BlockWork ||
                !battery.HasEnergy || battery.Stranded || battery.InTransit || gameObject.HasTag(GameTags.Stored))return false;
            int site=Grid.PosToCell(work.gameObject),unit=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(site) || !Grid.IsValidCell(unit) || Grid.WorldIdx[unit]!=Grid.WorldIdx[site] ||
                !InReach(site) || !QualifiedFor(work))return false;
            if(savedSkillCells==null)savedSkillCells=new HashSet<int>();
            if(skillAnchor<0 || skillAnchor!=anchor || skillWorld!=Grid.WorldIdx[site] ||
                !HasStand(anchor) || !HasStand(unit))return false;
            var offsets=work.GetOffsets();
            if(offsets==null || offsets.Count==0)return HasStand(site);
            foreach(var offset in offsets){
                int at=site+offset.x+offset.y*width;
                if(HasStand(at) && (!(work is Tinkerable) || Reach(at,site)))return true;
            }
            return false;
        }
    }

    // Only sites lacking a native operator are monitored. No references are
    // shared between saves. Refresh the original status on eligibility changes.
    public sealed class BionicSkillWatch : KMonoBehaviour, ISim1000ms
    {
        sealed class Site
        {
            internal Workable work;
            internal bool covered;
        }
        readonly List<Site> sites=new List<Site>(1);
        static readonly System.Action<object,object> refresh=(System.Action<object,object>)
            AccessTools.Field(typeof(Workable),"UpdateStatusItemDispatcher").GetValue(null);

        static bool Covered(Workable work)
        {
            foreach(var frame in BionicSlots.Active)
                if(frame!=null && frame.TryGetComponent<BionicLeash>(out var unit) && unit.CoversSkill(work))return true;
            return false;
        }
        internal static bool Include(bool native,Workable work)
        {
            if(work is null || !BionicLeash.HasBionicJob(work))return native;
            if(native){
                var watch=work.GetComponent<BionicSkillWatch>();
                if(watch!=null)watch.Forget(work);
                return true;
            }
            var monitor=work.gameObject.AddOrGet<BionicSkillWatch>();
            bool covered=Covered(work);
            foreach(var s in monitor.sites)
                if(s.work==work)return s.covered=covered;
            monitor.sites.Add(new Site{work=work,covered=covered});
            return covered;
        }
        void Forget(Workable work)
        {
            for(int i=sites.Count-1;i>=0;i--)if(sites[i].work==work)sites.RemoveAt(i);
        }
        public void Sim1000ms(float dt)
        {
            for(int i=sites.Count-1;i>=0;i--){
                var s=sites[i];var work=s.work;
                if(work==null || string.IsNullOrEmpty(work.requiredSkillPerk)){sites.RemoveAt(i);continue;}
                if(work.GetWorker()==null && s.covered!=Covered(work))refresh(work,null);
            }
        }
        protected override void OnCleanUp(){sites.Clear();base.OnCleanUp();}
    }
}
