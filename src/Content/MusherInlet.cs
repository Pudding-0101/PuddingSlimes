using System.Collections.Generic;
using HarmonyLib;
using Pudding.Slimes.Chemistry;
using UnityEngine;

namespace Pudding.Slimes
{
    // BuildingLoader has already discarded the template's unused primary consumer.
    // An optional secondary port leaves the vanilla power and delivery requirements intact.
    [HarmonyPatch(typeof(MicrobeMusherConfig),nameof(MicrobeMusherConfig.DoPostConfigureComplete))]
    internal static class MusherPlumbing
    {
        [HarmonyPriority(Priority.Last)]
        static void Postfix(GameObject __0)
        {
            var go=__0;
            if(!go || !go.GetComponent<MicrobeMusher>())return;
            var def=go.GetComponent<BuildingComplete>().Def;
            if(def.InputConduitType==ConduitType.Liquid || go.GetComponent<MusherInlet>())return;
            foreach(var other in go.GetComponents<ISecondaryInput>())
                if(other.HasSecondaryConduitType(ConduitType.Liquid))return;
            foreach(var consumer in go.GetComponents<ConduitConsumer>())
                if(consumer.conduitType==ConduitType.Liquid)return;
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(ConduitType.Liquid,MusherInlet.Port);
            ChemLayouts.Preview(go);
            if(def.BuildingPreview)ChemLayouts.Preview(def.BuildingPreview);
            if(def.BuildingUnderConstruction)ChemLayouts.Preview(def.BuildingUnderConstruction);
            go.AddComponent<MusherInlet>();
            // Only advertise the optional port when this mod actually installed it.
            const string key="STRINGS.BUILDINGS.PREFABS.MICROBEMUSHER.EFFECT";
            if(Strings.TryGet(key,out var original)){
                string current=original;
                var updated=WithInletHint(current);
                if(updated!=current)Strings.Add(key,updated);
            }
        }

        internal static string WithInletHint(string current)
        {
            string hint=SlimeText.Pick("右下白口可接液管，按订单供应清水或粘蛋白。接管后，复制人不再搬运这两种液体。",
                "Connect a pipe to the white inlet at the bottom right to supply Water or Mucin as ordered. While connected, Duplicants stop delivering both liquids.");
            return string.IsNullOrEmpty(current)?hint:current.Contains(hint)?current:current+"\n\n"+hint;
        }
    }

    [SkipSaveFileSerialization]
    public sealed class MusherInlet:KMonoBehaviour
    {
        internal static readonly CellOffset Port=new CellOffset(1,0);
        FlowUtilityNetwork.NetworkItem endpoint;
        ConduitFlow flow;
        Operational op;
        MicrobeMusher musher;
        Tag water,mucin;
        int cell;
        bool connected,busy;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            musher=GetComponent<MicrobeMusher>();
            op=GetComponent<Operational>();
            water=SimHashes.Water.CreateTag();
            mucin=SimHashes.Mucus.CreateTag();
            var building=GetComponent<Building>();
            cell=Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(Port));
            if(!Grid.IsValidCell(cell))return;
            flow=Game.Instance.liquidConduitFlow;
            endpoint=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,cell,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(cell,endpoint,true);
            flow.AddConduitUpdater(Tick);
            SyncConnection();
        }

        protected override void OnCleanUp()
        {
            busy=true;
            if(flow!=null)flow.RemoveConduitUpdater(Tick);
            if(endpoint!=null && Game.Instance!=null)
                Game.Instance.liquidConduitSystem.RemoveFromNetworks(cell,endpoint,true);
            base.OnCleanUp();
        }

        internal void Filter(Dictionary<Tag,float> needs)
        {
            if(!connected)return;
            needs.Remove(water);
            needs.Remove(mucin);
        }

        void SyncConnection()
        {
            bool next=flow.HasConduit(cell);
            if(next==connected)return;
            connected=next;
            if(next){
                var tasks=musher.DebugFetchLists;
                for(int i=tasks.Count-1;i>=0;i--){
                    var task=tasks[i];
                    if(!task.MinimumAmount.ContainsKey(water) && !task.MinimumAmount.ContainsKey(mucin))continue;
                    tasks.RemoveAt(i);
                    task.Cancel("Microbe Musher liquid inlet connected");
                }
            }
            musher.SetQueueDirty();
        }

        internal static bool Supported(SimHashes type)=>type==SimHashes.Water || type==SimHashes.Mucus;
        internal static float Requested(ComplexRecipe.RecipeElement[] ingredients,int batches,Tag liquid)
        {
            if(batches<=0)return 0;
            float need=0;
            // The fabricator expands alternative ingredients into distinct, queued recipes.
            foreach(var part in ingredients)if(part.material==liquid)need+=part.amount*batches;
            return need;
        }

        void Tick(float dt)
        {
            if(busy || dt<=0 || !musher)return;
            busy=true;
            try{
                SyncConnection();
                if(!connected || !op.IsOperational || !musher.HasAnyOrder)return;
                var packet=flow.GetContents(cell);
                if(packet.mass<=0 || !Supported(packet.element))return;
                Tag liquid=packet.element==SimHashes.Water?water:mucin;
                var bin=musher.inStorage;
                if(!bin)return;
                float need=0;
                foreach(var recipe in musher.GetRecipes())
                    need+=Requested(recipe.ingredients,musher.GetRecipePrefetchCount(recipe),liquid);
                if(need<=0)return;
                float take=AdvancedInlets.Limit(need,bin.GetAmountAvailable(liquid),
                    bin.capacityKg-bin.ExactMassStored(),1f,packet.mass);
                if(take<=0 || packet.mass-take==packet.mass)return;
                var p=flow.RemoveElement(cell,take);
                if(p.mass>0)bin.AddLiquid(p.element,p.mass,p.temperature,p.diseaseIdx,p.diseaseCount,false,false);
            }finally{busy=false;}
        }
    }
}
