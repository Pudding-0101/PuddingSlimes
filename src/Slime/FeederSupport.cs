using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // A feeder's filters are *critter prefab tags*, not the food IDs. Keep the vanilla
    // and third-party categories and leave the player's saved TreeFilterable choices alone.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CreatureFeederConfig),nameof(CreatureFeederConfig.ConfigurePost))]
    internal static class FeederSupport
    {
        internal const string Experiment="PuddingExperimentSlime";
        // Resin retains CreatureCalorieMonitor for hunger and the codex, but its
        // only meals now come from exposed liquid, never a storage inventory.
        internal static bool UsesFeeder(string id) => Species.Lookup(id)?.Key!="Resin";

        internal static void Merge<T>(List<T> current,IEnumerable<T> extra)
        {
            foreach(var tag in extra)if(!current.Contains(tag))current.Add(tag);
        }

        private static void Postfix(BuildingDef def)
        {
            var storage=def.BuildingComplete.GetComponent<Storage>();
            var diets=DietManager.CollectDiets(new[]{SlimeFamily.Id});
            foreach(var tag in diets.Keys)
                if(UsesFeeder(tag.Name) && !storage.storageFilters.Contains(tag)) storage.storageFilters.Add(tag);
            if(Assets.TryGetPrefab(Experiment)!=null)
                Merge(storage.storageFilters,new Tag[]{Experiment});
        }

        // The experiment uses a custom calories/resin budget, not CreatureCalorieMonitor.
        internal static bool AllowedSource(bool stored,string holder,bool inInventory)
            => holder==null ? !stored : holder==CreatureFeederConfig.ID && inInventory;

        internal static int FoodCell(Pickupable item)
        {
            if(!item)return -1;
            var storage=item.storage;
            if(!AllowedSource(item.gameObject.HasTag(GameTags.Stored),
                storage ? storage.gameObject.PrefabID().Name : null,
                storage && storage.items.Contains(item.gameObject)))return -1;
            if(!storage)return Grid.PosToCell(item);
            var feeder=storage.GetComponent<CreatureFeeder>();
            if(!feeder)return -1;
            var cell=feeder.GetTargetFeederCell();
            return Grid.XYToCell(cell.x,cell.y);
        }
    }

    // Reuse the game's discovery pass for existing saves and newly discovered foods.
    // This adds a filter category only, without giving either ultimate a second hunger monitor.
    [HarmonyPatch(typeof(DietManager),"Discover")]
    internal static class ExperimentFeederDiscovery
    {
        private static void Postfix(Tag tag)
        {
            if(!EdiblesManager.TryGetFoodInfo(tag.Name,out var food) || food.CaloriesPerUnit<=0 ||
                food.Id!=tag.Name || Assets.TryGetPrefab(FeederSupport.Experiment)==null)return;
            var prefab=Assets.TryGetPrefab(tag);
            if(prefab && prefab.GetComponent<Edible>() && prefab.GetComponent<Pickupable>())
                DiscoveredResources.Instance.Discover(tag,FeederSupport.Experiment);
        }
    }
}
