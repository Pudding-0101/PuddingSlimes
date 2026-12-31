#if PUDDING_VALE_LOCAL
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Pudding.Slimes.Chemistry;
namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(Database.Techs),nameof(Database.Techs.PostProcess))]
    static class TrialChemistryChecks
    {
        static void Postfix(Database.Techs __instance)
        {
            int nodes=0,items=0;
            foreach(var tech in __instance.resources)
                if(tech.category==ChemistryResearch.Category){
                    nodes++;
                    items+=tech.unlockedItems.Count;
                }
            int extra=WetChemSettings.Ready(WetChemSettings.Reactor)?1:0;
            Debug.Log($"[PuddingSlimes] Chemistry research: {nodes}/{7+extra} technologies, {items}/{13+extra} building unlocks");
        }
    }

    // Verify the real registry once per launch, without loading a colony.
    [HarmonyPatch(typeof(Assets),"CreatePrefabs")]
    static class TrialChecks
    {
        static void Postfix(){
            var missing=new List<string>();
            string[] plants={ValeRules.Berry,ValeRules.Bell,ValeRules.Root,"PuddingLemonTree","PuddingPuffpod",Dewdrop.Palm};
            string[] extras={ValeRules.Fruit,ValeRules.Tuber,Goods.Coconut,LemonRules.Fruit,FruitPrep.Peeled,FruitPrep.Peel,FruitPrep.Meat,FruitPrep.Shell,"PuddingPlantFiber","PuddingLemonTreeBranch",
                "PuddingLemonTreeSeed","PuddingPuffpodSeed",WetIds.Dust,WetIds.Mud,WetIds.Floc,"PuddingFlux"};
            int p=0,items=0,liquids=0;
            if(Assets.TryGetPrefab("GeyserGeneric_"+Dewdrop.SpringId)==null)missing.Add(Dewdrop.SpringId);
            foreach(var id in plants)if(Assets.TryGetPrefab(id)!=null)p++;else missing.Add(id);
            foreach(var id in extras)if(Assets.TryGetPrefab(id)!=null)items++;else missing.Add(id);
            // Verify ONI's native ingredient / edible split on the actual registered prefabs.
            foreach(var id in new[]{LemonRules.Fruit,Goods.Coconut,FruitPrep.Peeled,FruitPrep.Meat}){
                var fruit=Assets.TryGetPrefab(id);
                if(fruit==null)continue;
                bool whole=id==LemonRules.Fruit || id==Goods.Coconut;
                if(fruit.HasTag(GameTags.CookingIngredient)!=whole ||
                   fruit.HasTag(GameTags.Edible)==whole || (fruit.GetComponent<Edible>()!=null)==whole ||
                   GameTags.DisplayAsCalories.Contains(fruit.PrefabID())==whole ||
                   (id==Goods.Coconut && fruit.GetComponent<PlantableSeed>()==null))
                    missing.Add(id+" (fruit classification)");
            }
            for(int i=1;i<=4;i++)foreach(bool royal in new[]{false,true}){
                string id=Extraction.Crystal(royal,i);
                if(Assets.TryGetPrefab(id)!=null)items++;else missing.Add(id);
            }
            for(int i=1;i<=3;i++)for(int j=0;j<3;j++){
                var r=new ExtractOrder(i,j,0);
                if(ElementLoader.FindElementByHash(r.RichId)?.IsLiquid==true)liquids++;else missing.Add(r.Id);
            }
            foreach(var id in new[]{ValeSoil.Soil,ValeMatter.Dirty,WetIds.Diluted,WetIds.Nutrient,WetIds.Rich,
                WetIds.AlcoholGel,WetIds.AlcoholFeed,"PuddingFrozenEthanolDilutedGel","PuddingFrozenEthanolNutrient",
                "PuddingFrozenDirtyGel","PuddingFrozenDilutedGel","PuddingFrozenBasicNutrient","PuddingFrozenConcentratedNutrient",
                PlantBlend.Id,Solvents.PlantOil,Solvents.Royal,ExtractOrder.Spent,"PuddingSlimeGel"})
                if(ElementLoader.FindElementByHash(WetIds.HashOf(id))==null)missing.Add(id);
            Debug.Log($"[PuddingSlimes] Content registry: plants {p}/{plants.Length}, items {items}/{extras.Length+8}, extract liquids {liquids}/9, missing: "+string.Join(",",missing));
        }
    }
    // Count the final derived orders only after ComplexRecipeManager.PostProcess.
    [HarmonyPatch(typeof(Assets),"CreatePrefabs")]
    static class TrialBuildingChecks
    {
        static void Postfix(){
            var missing=new List<string>();
            string[] buildings={WetIds.Mix,AdvancedMix.Id,WetIds.Settle,WetIds.Distill,WetIds.Reactor,PulseReactorConfig.ID,TrialFacilities.Bed,
                TrialFacilities.Royal,TrialFacilities.Extractor,ValeRules.Statue,PrepTableConfig.ID,TradeStationConfig.ID,
                KegConfig.ID,CaskConfig.ID,TavernConfig.ID};
            foreach(var id in buildings)
                if(Assets.GetBuildingDef(id)?.BuildingComplete==null)missing.Add(id);
            var recipes=ComplexRecipeManager.Get().recipes;
            int Count(string id)=>recipes.FindAll(r=>r.fabricators!=null && r.fabricators.Contains(id)).Count;
            Debug.Log($"[PuddingSlimes] Buildings {buildings.Length-missing.Count}/{buildings.Length}, prep orders {Count(PrepTableConfig.ID)}, basic orders {Count(WetIds.Mix)}, advanced {Count(AdvancedMix.Id)}, missing: "+string.Join(",",missing));
            if(System.IO.File.Exists(System.IO.Path.Combine(PrincessCinema.DirectoryPath,"check-ports.once"))){
                try{CheckMenuAndWater();}
                catch(Exception e){Debug.LogWarning("[PuddingSlimes] Menu/water FAIL "+e);}
                CheckPorts(TrialFacilities.Extractor,4);
                CheckPorts(WetIds.Distill,5);
                CheckPorts(WetIds.Settle,3);
                CheckPorts(AdvancedMix.Id,1);
                CheckPorts(TrialFacilities.Bed,1);
                CheckPorts(TrialFacilities.Royal,1);
            }
        }

        static void CheckMenuAndWater(){
            var ids=new HashSet<string>{WetIds.Mix,AdvancedMix.Id,WetIds.Settle,WetIds.Distill,WetIds.Reactor,PulseReactorConfig.ID,
                TrialFacilities.Bed,TrialFacilities.Royal,TrialFacilities.Extractor};
            var category=new HashedString(SlimeBuildMenu.Chemistry);
            var plans=TUNING.BUILDINGS.PLANORDER;
            if(plans.FindAll(p=>p.category==category).Count!=1 ||
               !PlanScreen.IconNameMap.TryGetValue(category,out var icon) || icon!=SlimeBuildMenu.ChemistryIcon)
                throw new InvalidOperationException("Chemistry tab or icon missing");
            var found=new HashSet<string>();
            foreach(var plan in plans)
                foreach(var row in plan.buildingAndSubcategoryData)
                    if(ids.Contains(row.Key) && (plan.category!=category || !found.Add(row.Key)))
                        throw new InvalidOperationException("Duplicate or misplaced "+row.Key);
            if(!found.SetEquals(ids))throw new InvalidOperationException("Chemistry count "+found.Count);
            var moss=Species.Lookup("PuddingMossySlime");
            foreach(string id in new[]{"PuddingMossySlime",moss.Baby}){
                var obj=Assets.TryGetPrefab(id);
                if(obj==null || obj.GetComponent<SlimeLife>()==null ||
                    !obj.GetComponent<Klei.AI.Modifiers>().initialAmounts.Contains(MossWater.Id))
                    throw new InvalidOperationException("Mossy hydration missing on "+id);
            }
            Debug.Log($"[PuddingSlimes] Menu/water PASS chemistry={ids.Count} refining=0 Mossy=2");
        }

        // Exercise the same patched AddPort as the overlay, on a disposable
        // inactive clone only. Check both tints in the game's own port entries.
        static int CheckOutletColours(GameObject clone,ChemPorts ports,GameObject prefab){
            var vis=clone.GetComponent<BuildingCellVisualizer>();
            var list=(System.Collections.IList)AccessTools.Field(typeof(EntityCellVisualizer),"ports").GetValue(vis);
            int count=0;
            foreach(var output in prefab.GetComponents<ISecondaryOutput>()){
                if(!output.HasSecondaryConduitType(ConduitType.Liquid))continue;
                var offset=output.GetSecondaryConduitOffset(ConduitType.Liquid);
                var line=ports.OutputAt(offset);
                if(line==null || line.outletNumber!=count+1)throw new InvalidOperationException("Wrong outlet number");
                vis.AddPort(EntityCellVisualizer.Ports.LiquidOut,offset,Color.green,Color.gray);
                var entry=list[list.Count-1];
                Color Read(string key)=>(Color)entry.GetType().GetField(key).GetValue(entry);
                if(Read("connectedTint")!=LiquidOutletIcons.Tint(line.outletNumber,true) ||
                   Read("disconnectedTint")!=LiquidOutletIcons.Tint(line.outletNumber,false))
                    throw new InvalidOperationException("Wrong outlet tint "+line.outlet);
                count++;
            }
            return count;
        }

        // Opt-in regression probe. Never activate the clone or enter a colony.
        static void CheckPorts(string id,int slots){
            GameObject clone=null;
            try{
                var prefab=Assets.GetBuildingDef(id).BuildingComplete;
                if(prefab.activeSelf)throw new InvalidOperationException("Expected an inactive building prefab");
                clone=UnityEngine.Object.Instantiate(prefab);
                var ports=clone.GetComponent<ChemPorts>();
                var extractor=clone.GetComponent<LocalExtraction>();
                var wet=clone.GetComponent<WetSeparation>();
                bool ok=extractor!=null?extractor.ResolveSetup():wet!=null?wet.ResolveSetup():
                    id==AdvancedMix.Id?ports.Resolve() && ports.Tank(ChemLayouts.MixedLiquid)==clone.GetComponent<AdvancedMixer>().outStorage:
                    clone.GetComponent<CrystalHarvest>().ResolveSetup();
                if(!ok)throw new InvalidOperationException("Could not bind clone");
                if(extractor!=null)extractor.Apply();
                var distinct=new HashSet<Storage>();
                for(int i=0;i<slots;i++){
                    var bin=ports.Tank(i);
                    if(bin.gameObject!=clone || !distinct.Add(bin))throw new InvalidOperationException("Invalid bin "+i);
                }
                foreach(var d in clone.GetComponents<ManualDeliveryKG>())
                    if(d.DebugStorage==null || d.DebugStorage.gameObject!=clone)throw new InvalidOperationException("Invalid delivery storage");
                int colours=CheckOutletColours(clone,ports,prefab);
                if(colours!=(id==TrialFacilities.Extractor || id==WetIds.Settle?2:id==WetIds.Distill?3:id==AdvancedMix.Id?1:0))
                    throw new InvalidOperationException("Unexpected outlet count "+colours);
                Debug.Log($"[PuddingSlimes] Port clone PASS {id} slots={slots} colours={colours}");
            }catch(Exception e){
                Debug.LogWarning("[PuddingSlimes] Port clone FAIL "+id+" "+e);
            }finally{
                if(clone!=null)UnityEngine.Object.Destroy(clone);
            }
        }
    }
}
#endif
