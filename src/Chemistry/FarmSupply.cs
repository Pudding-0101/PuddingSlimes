using System;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes.Chemistry
{
    internal static class FarmSupply
    {
        internal const string PlanCategory="Farm",PlanSection="farming";
        internal static void RegisterBuildings(){
            void Name(string id,string name,string desc,string effect){
                string key="STRINGS.BUILDINGS.PREFABS."+id.ToUpperInvariant()+".";
                Strings.Add(key+"NAME",name);Strings.Add(key+"DESC",desc);Strings.Add(key+"EFFECT",effect);
            }
            Name(AdvancedFarmConfig.ID,Pick("高级农业站","Advanced Farm Station"),
                Pick("在温室内制作高级微肥。","Produces advanced micronutrient fertilizer in a Greenhouse."),
                Pick("每份需要 5 kg 肥料、3 kg 尿素和 2 kg 管输氨水。生长加成翻倍，持续时间同普通微肥，效果不叠加。",
                "Uses 5 kg Fertilizer, 3 kg Urea and 2 kg piped Aqueous Ammonia per dose. Doubles the growth bonus with normal duration. Does not stack."));
            ModUtil.AddBuildingToPlanScreen(PlanCategory,AdvancedFarmConfig.ID,PlanSection,"FarmStation");
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[AdvancedFarmConfig.ID]=PlanSection;
        }
        internal static void Port(GameObject go,ConduitType type,CellOffset pos){
            go.AddComponent<ConduitSecondaryInput>().portInfo=new ConduitPortInfo(type,pos);
        }
    }

    internal static class FarmRules
    {
        internal const float FertilizerCapacity=50, UreaCapacity=30, SolutionCapacity=20;
        internal static string StockInfo=>Pick("肥料低于 25 kg 时补至 50 kg，尿素低于 15 kg 时补至 30 kg。氨水由液管补至 20 kg。",
            "Restock Fertilizer to 50 kg below 25 kg and Urea to 30 kg below 15 kg. A liquid pipe supplies up to 20 kg of Aqueous Ammonia.");
        internal static void ConfigureStock(ManualDeliveryKG fertilizer,ManualDeliveryKG urea)
        {
            ChemPorts.SetDeliveryLimits(fertilizer,FertilizerCapacity,true);
            ChemPorts.SetDeliveryLimits(urea,UreaCapacity,true);
        }
        internal static bool Ready(bool fertilizer,float urea,float solution)=>fertilizer && urea>=3 && solution>=2;
        internal static bool Run(bool operational,bool open,float pending,float ammonia,float carbon)=>
            operational && open && pending==0 && ammonia>=8.5f && carbon>=11;
        internal static float Bonus(float value,string id)=>id=="MaturityDelta" || id=="Maturity2Delta"?2*value:value;
        internal static bool PreferAdvanced(bool basic,bool found,bool ready)=>found && (!basic || ready);
    }

    public sealed class FarmFeed:KMonoBehaviour
    {
        Operational power;
        Storage stock;
        ConduitFlow flow;
        FlowUtilityNetwork.NetworkItem inlet;
        int cell;
        protected override void OnSpawn(){
            base.OnSpawn();
            stock=GetComponent<Storage>();
            power=GetComponent<Operational>();
            flow=Game.Instance.liquidConduitFlow;
            var b=GetComponent<Building>();
            cell=Grid.OffsetCell(b.NaturalBuildingCell(),b.GetRotatedOffset(AdvancedFarmConfig.Water));
            inlet=new FlowUtilityNetwork.NetworkItem(ConduitType.Liquid,Endpoint.Sink,cell,gameObject);
            Game.Instance.liquidConduitSystem.AddToNetworks(cell,inlet,true);
            flow.AddConduitUpdater(Intake);
            GetComponent<KSelectable>().AddStatusItem(AdvancedFarmConfig.Stock(),stock);
        }
        protected override void OnCleanUp(){
            if(Game.Instance!=null && flow!=null){
                flow.RemoveConduitUpdater(Intake);
                Game.Instance.liquidConduitSystem.RemoveFromNetworks(cell,inlet,true);
            }
            base.OnCleanUp();
        }
        void Intake(float dt){
            if(dt<=0 || !power.IsOperational || !flow.HasConduit(cell))return;
            var packet=flow.GetContents(cell);
            if(packet.mass<=0 || packet.element!=AmmoniaMatter.Aqueous)return;
            float room=Math.Min(stock.RemainingCapacity(),FarmRules.SolutionCapacity-stock.GetMassAvailable(packet.element));
            float take=Math.Min(packet.mass,room);
            if(take<=0 || packet.mass-take==packet.mass)return;
            var got=flow.RemoveElement(cell,take);
            if(got.mass>0)stock.AddElement(got.element,got.mass,got.temperature,got.diseaseIdx,got.diseaseCount,false,false);
        }
    }
}
