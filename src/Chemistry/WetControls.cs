using UnityEngine;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WetSeparation
    {
        static StatusItem processStatus;
        void InstallControls()
        {
            if(processStatus==null){
                processStatus=new StatusItem("PuddingWetProcess",Pick("化学处理","Chemical processing"),
                    Pick("蒸馏产物合计最高 5 kg/s，冷却液单独回流。水基在 105 ℃ 沸腾，醇基在 84 ℃ 沸腾。浓缩液直接出料，蒸气冷凝后回收溶剂。管道随产随排，瓶装攒满一批落地，主动切换配方会退回余量。沉降桶在沉降完成后排液。","Distillate and other products total up to 5 kg/s, excluding coolant. Water-based feed boils at 105 °C and ethanol-based feed at 84 °C. Concentrate leaves hot, while the vapor condenses to recover solvent. Pipes drain continuously, bottles drop in full lots, and recipe changes return leftovers. Settlers drain after settling."),
                    "",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                processStatus.resolveStringCallback=(_,data)=>((WetSeparation)data).Summary();
            }
            GetComponent<KSelectable>().AddStatusItem(processStatus,this);
        }
        string StageName(Phase stage)=>stage==Phase.Fill?Pick("注液","Filling"):
            !distiller?(Batch.Accelerated?Pick("絮凝沉淀","Flocculating"):Pick("自然沉淀","Settling")):
            stage==Phase.Heat?Pick("升温","Heating"):stage==Phase.Process?Pick("蒸馏","Distilling"):Pick("冷凝","Condensing");

        string CoolingMessage()
        {
            switch(coolingStop){
                case CoolingStop.NoInlet:return Pick("右中冷却液入口未接管","Connect the middle-right coolant inlet");
                case CoolingStop.NoReturn:return Pick("右上 3 号冷却回流口未接管","Connect top-right coolant return 3");
                case CoolingStop.ReturnFull:return Pick("右上 3 号回流受阻，检查管道及液体种类","Coolant return 3 blocked. Check flow and fluid type");
                case CoolingStop.NoFluid:return Pick("等待右中入口送入冷却液","Waiting for coolant at the middle-right inlet");
                case CoolingStop.TooHot:return Pick("冷却液过热，正在原温回流","Coolant too hot. Returning it unchanged");
                default:return Pick("检查冷却液及回流仓","Check coolant and return storage");
            }
        }
        string Summary()
        {
            string state=ProcessSummary();
            return distiller?state:FilterStatus+"\n"+state;
        }

        string ProcessSummary()
        {
            if(!power.IsOperational)return Pick("暂停 · 等待运行条件","Paused · Awaiting operation");
            if(waitCooling)return Pick("暂停 · ","Paused · ")+CoolingMessage();
            if(waitHeat)return Pick("暂停 · 加热预算不足","Paused · Insufficient process heat");
            if(waitMaterials)return Pick("暂停 · 检查批次物料及温度","Paused · Check contents and temperature");
            if(WasteMode)return WasteStatus();
            if(Recovery){
                if(flowKgS<=0 && !GasOutletReady)return Pick("等待氨气排出 · 检查顶部中央气管","Check top center gas outlet for ammonia");
                if(flowKgS<=0 && FlowFull())return Pick("等待清水排出","Waiting for Water outlet");
                return Fmt("氨水回收 {0:0.###} kg/s · 氨气 20% · 清水 80%","Recovery {0:0.###} kg/s · 20% Ammonia Gas · 80% Water",flowKgS);
            }
            if(PlantMode)return PlantStatus();
            if(SeaMode)return SeaStatus();
            if(WaitingForFloc)return Fmt("等待絮凝剂 · 库存 {0:0.###} kg，每批需 1 kg",
                "Waiting for Flocculant · {0:0.###} kg stored, 1 kg required",FlocStock);
            string speed=distiller && coolingRate>0 && coolingRate<.999f ?
                Pick("冷却限速 ","Cooling limited ")+coolingRate.ToString("P1")+" · ":"";
            if(FlowMode){
                string feed=EssenceMode?ValeGoods.Tiers[essenceTier-1]+" · "+Pick(Recipe.AgentZh,Recipe.AgentEn)+
                    " · 10%":EthanolBase?Pick("醇基营养液","Ethanol nutrient"):Pick("初级营养液","Nutrient");
                string state=FlowFull()?Pick("等待排液","Outlet blocked"):flowKgS>0?
                    flowKgS.ToString("0.###")+" kg/s":Pick("等待原料","Awaiting feed");
                if(!EssenceMode && flowKgS>0)
                    state+="\n"+Pick("浓缩液 ","Concentrate ")+GameUtil.GetFormattedTemperature(kettleK)+
                        "\n"+(EthanolBase?Pick("回收乙醇 ","Ethanol "):Pick("冷凝水 ","Water "))+
                        GameUtil.GetFormattedTemperature(condensateK)+Pick(" · 回流 "," · Return ")+GameUtil.GetFormattedTemperature(returnK);
                if(flowKgS>0 && consumer!=null)
                    state+=" · "+consumer.BaseWattageRating.ToString("0.#")+" W";
                return speed+feed+" · "+state;
            }
            var b=Batch;
            if(b.Stage==Phase.Empty)return (distiller?Pick("初级营养液 ","Nutrient "):EthanolBase?Pick("醇基稀释凝胶液 ","Ethanol-Diluted Gel "):Pick("稀释凝胶液 ","Diluted Gel "))+
                (distiller?ports.Stored(Feed):solution.ExactMassStored()).ToString("0.##")+" / "+(distiller?100:SettlingBatchKg)+" kg";
            if(b.Stage==Phase.Drain || b.Stage==Phase.Ready || b.Stage==Phase.Residue){
                if(distiller)return Pick("待排 · 浓缩液 ","Remaining · Concentrate ")+ports.Stored(Concentrate).ToString("0.##")+
                    Pick(" kg · 清水 "," kg · Water ")+ports.Stored(Water).ToString("0.##")+" kg · 95 °C";
                return Pick("待排 · 营养液 ","Remaining · Nutrient ")+ports.Stored(SettledLiquid).ToString("0.##")+
                    Pick(" kg · 底泥 "," kg · Sediment ")+sediment.ExactMassStored().ToString("0.##")+" kg";
            }
            return speed+StageName(b.Stage)+" · "+(100*b.Progress).ToString("0")+"% · "+b.Remaining.ToString("0.0")+" s";
        }
    }
}
