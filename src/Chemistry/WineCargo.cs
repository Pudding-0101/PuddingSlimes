using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    [HarmonyPatch(typeof(GeneratedOre),nameof(GeneratedOre.LoadGeneratedOre))]
    internal static class WineCargo
    {
        static readonly Dictionary<SimHashes,WineSet.Style> byHash=new Dictionary<SimHashes,WineSet.Style>();
        static WineCargo()
        {
            foreach(var w in WineSet.All)
            foreach(string id in new[]{w.Id,w.Reserve}){
                byHash.Add(WetIds.HashOf(id),w);
                byHash.Add(WetIds.HashOf("PuddingFrozen"+id.Substring(7)),w);
            }
        }
        internal static bool Match(SimHashes id)=>byHash.ContainsKey(id);
        internal static WineSet.Style Style(SimHashes id)=>byHash.TryGetValue(id,out var found)?found:null;
        static void Postfix()
        {
            foreach(var pair in byHash){
                var element=ElementLoader.FindElementByHash(pair.Key);
                if(element==null)continue;
                var prefab=Assets.TryGetPrefab(element.tag);
                if(prefab!=null)prefab.AddOrGet<WineBottle>();
            }
        }
        internal static GameObject Bottle(SimHashes id,float kg,float k,byte germ,int count,Vector3 pos,double age=0)
        {
            if(!(kg>0))return null;
            if(WineSet.Hot(k) && Match(id))id=SimHashes.DirtyWater;
            pos.z=Grid.GetLayerZ(Grid.SceneLayer.Ore);
            var element=ElementLoader.FindElementByHash(id);
            var wine=Style(id);
            if(wine==null || !element.IsLiquid)
                return GeneratedOre.CreateChunk(element,kg,k,germ,count,pos).gameObject;
            var seconds=id==WetIds.HashOf(wine.Reserve)?WineSet.Cap:age;
            GameObject first=null;
            while(kg>0){
                float portion=WineSet.Portion(kg);
                int germs=WineSet.PortionGerms(count,portion,kg);
                var obj=GeneratedOre.CreateChunk(element,portion,k,germ,germs,pos).gameObject;
                obj.AddOrGet<WineBottle>().Age=seconds;
                if(first==null)first=obj;
                kg-=portion;count-=germs;
            }
            return first;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class WineBottle:KMonoBehaviour,ISim200ms
    {
        [Serialize] double seconds;
        bool gone;
        internal double Age {
            get=>WineSet.Clamp(seconds);
            set=>seconds=WineSet.Clamp(value);
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            var pe=GetComponent<PrimaryElement>();
            var w=WineCargo.Style(pe.ElementID);
            if(w==null)return;
            if(pe.ElementID==WetIds.HashOf(w.Reserve)||pe.ElementID==WetIds.HashOf("PuddingFrozen"+w.Reserve.Substring(7)))
                Age=WineSet.Cap;
            // Preserve old bottle metadata when splitting or merging. No loose-bottle
            // aging. Drinking and trade use the grade encoded by the element ID.
        }
        public void Sim200ms(float dt)
        {
            if(gone)return;
            var pe=GetComponent<PrimaryElement>();
            if(pe==null || !WineCargo.Match(pe.ElementID) || pe.Mass<=0 || !WineSet.Hot(pe.Temperature))return;
            var bin=GetComponent<Pickupable>()?.storage;
            gone=true;
            // Use the wine's own temperature, disease and remaining mass. Do not retag a saved prefab.
            WineCargo.Bottle(SimHashes.DirtyWater,pe.Mass,pe.Temperature,pe.DiseaseIdx,pe.DiseaseCount,transform.GetPosition());
            if(bin!=null)bin.ConsumeIgnoringDisease(gameObject);else gameObject.DeleteObject();
        }
    }

    [HarmonyPatch(typeof(Pickupable),nameof(Pickupable.Take))]
    internal static class SplitWine
    {
        static void Postfix(Pickupable __instance,ref Pickupable __result)
        {
            if(__result==null || __result==__instance || __instance==null || __result.PrimaryElement==null ||
                !WineCargo.Match(__result.PrimaryElement.ElementID))return;
            var src=__instance.GetComponent<WineBottle>();
            if(src!=null)__result.gameObject.AddOrGet<WineBottle>().Age=src.Age;
        }
    }

    [HarmonyPatch(typeof(Pickupable),nameof(Pickupable.TryAbsorb))]
    internal static class StackWine
    {
        static bool Prefix(Pickupable __instance,Pickupable other,ref bool __result)
        {
            if(other==null || __instance.PrimaryElement==null || !WineCargo.Match(__instance.PrimaryElement.ElementID))return true;
            var pe=__instance.PrimaryElement;
            // Keep late deliveries separate so a sealed or pipe-fed cask can return them.
            if(__instance.storage!=null && __instance.storage.GetComponent<WineStore>()?.ProtectBatch==true){
                __result=false;return false;
            }
            if(other.PrimaryElement!=null && other.PrimaryElement.ElementID==pe.ElementID &&
                (__instance.storage!=null || !pe.Element.IsLiquid || pe.Mass+other.PrimaryElement.Mass<=WineSet.BottleKg) &&
                (__instance.GetComponent<WineBottle>()?.Age??0)==(other.GetComponent<WineBottle>()?.Age??0))return true;
            __result=false;return false;
        }
    }

    // Share one scan for warm liquid packets, including stationary and sub-1 kg packets.
    [HarmonyPatch(typeof(ConduitFlow.SOAInfo),nameof(ConduitFlow.SOAInfo.BeginFrame))]
    internal static class WinePipe
    {
        // Run after temperatures have been published and before parallel network jobs.
        static void Postfix(ConduitFlow.SOAInfo __instance,ConduitFlow manager,
            List<ConduitFlow.ConduitContents> ___initialContents)
        {
            if(manager.conduitType!=ConduitType.Liquid)return;
            for(int i=0;i<__instance.NumEntries;i++){
                var packet=___initialContents[i];
                if(packet.mass<=0 || !WineSet.Hot(packet.temperature))continue;
                if(packet.element==SeaHeat.SeaId){
                    if(SeaHeat.SeparatePipe(manager,i,ref packet))___initialContents[i]=packet;
                    continue;
                }
                if(!WineCargo.Match(packet.element))continue;
                packet.element=SimHashes.DirtyWater;
                ___initialContents[i]=packet;
                __instance.GetConduit(i).SetContents(manager,packet);
            }
        }
    }
}
