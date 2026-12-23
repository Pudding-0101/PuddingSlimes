using System;
using UnityEngine;
using KSerialization;
using static Pudding.Slimes.SlimeText;
using static Pudding.Slimes.Chemistry.ChemLayouts;

namespace Pudding.Slimes.Chemistry
{
    public sealed partial class WetSeparation
    {
        [SerializeField] Storage residue;
        [Serialize] int essenceTier,solventKind,assay;
        [Serialize] bool legacyExtract;
        // Missing on 2.7 saves. Their 100+50 recipes used six grades per family.
        [Serialize] bool fourGradeFeed;
        [Serialize] double essenceLoad;
        [Serialize] EssenceStillBatch essence=new EssenceStillBatch();
        const float SlurryK=303.15f;
        const double HeatTime=4, SeparateTime=8, CoolTime=2;

        internal ExtractOrder Recipe=>new ExtractOrder(essenceTier,solventKind,assay,legacyExtract,essenceTier>0 && !fourGradeFeed);
        internal bool EssenceMode=>distiller && essenceTier!=0;
        internal bool RecipeEditable=>distiller && ports!=null && machine!=null && power!=null &&
            !Batch.Busy && FlowMode;
        bool EmptyProducts()=>vapor.ExactMassStored()==0 && residue.ExactMassStored()==0 &&
            ports.Stored(Concentrate)==0 && ports.Stored(Water)==0;

        internal void ChooseRecipe(ExtractOrder order)
        {
            if(!RecipeEditable || (order.Tier!=0 && !order.Valid) || Recipe.Same(order))return;
            if(!Recipe.Compatible(order)){
                ports.ReturnFeed(Feed);ports.ReturnFeed(Concentrate);ports.ReturnFeed(Water);
                ports.DropBottles(residue,WetIds.HashOf(ExtractOrder.Spent));
                if(ports.Stored(Feed)>0 || !EmptyProducts()){Gates();return;}
                flowRemainder=0;
            }
            ethanolBase=false;
            essenceTier=order.Tier;
            solventKind=order.Solvent;
            assay=order.Quality;
            legacyExtract=EssenceMode && order.Legacy;
            fourGradeFeed=!order.OldScale;
            waitCooling=waitHeat=waitMaterials=false;
            ConfigureFeed();
            Pose();
        }

        // Same tier and solvent only. The physical element includes both grade and
        // original charge size. Nothing in the controller can relabel an actual bottle.
        bool MatchExtract(SimHashes id)
        {
            if(!ExtractOrder.Find(id,out var r) || r.Tier!=essenceTier || r.Solvent!=solventKind)return false;
            assay=r.Quality;
            legacyExtract=r.Legacy;
            fourGradeFeed=!r.OldScale;
            return true;
        }
        void ConfigureFeed()
        {
            if(EssenceMode){
                // Old saves predate the recipe bit. Recover partial inputs from the
                // stored element and committed batches from their serialized lot.
                if(essence.State!=Phase.Empty)legacyExtract=essence.Legacy;
                else if(ports.Stored(Feed)>0){
                    foreach(var item in ports.Tank(Feed).items){
                        if(item==null)continue;
                        var pe=item.GetComponent<PrimaryElement>();
                        if(pe!=null && pe.Mass>0){MatchExtract(pe.ElementID);break;}
                    }
                }
                var r=Recipe;
                ports.SetMaterial(Feed,r.RichId,r.Charge);
                ports.SetMaterial(Concentrate,EssenceRecipe.SlurryHash(r.Tier),(float)r.EssenceKg);
                ports.SetMaterial(Water,r.Liquid,(float)r.RecoveredKg);
                residue.capacityKg=(float)(r.SolventKg-r.RecoveredKg);
            }else{
                ports.SetMaterial(Feed,NutrientId,100);
                ports.SetMaterial(Concentrate,WetIds.RichHash,5);
                ports.SetMaterial(Water,EthanolBase?SimHashes.Ethanol:SimHashes.Water,95);
            }
            ResetFlow();
            Gates();
        }

        string ExtractSummary()
        {
            var r=Recipe;
            string text=(legacyExtract?Pick("旧配比精华 ","Legacy essence "):Pick("精华 ","Essence "))+
                ValeGoods.Tiers[essenceTier-1]+" · "+Pick(r.AgentZh,r.AgentEn)+" "+r.Percent;
            if(essence.State==Phase.Empty)return text+" · "+ports.Stored(Feed).ToString("0.###")+"/"+r.Charge.ToString("0.###")+" kg";
            if(essence.State==Phase.Drain || essence.State==Phase.Ready)
                return text+Pick(" · 待排原浆 "," · Slurry left ")+ports.Stored(Concentrate).ToString("0.###")+
                    Pick(" kg · 回收剂 "," kg · Solvent ")+ports.Stored(Water).ToString("0.###")+
                    Pick(" kg · 废液 "," kg · Waste ")+residue.ExactMassStored().ToString("0.###")+" kg";
            return text+" · "+StageName(essence.State)+" "+essence.Progress.ToString("P0");
        }

        // Account for sensible heat, especially when recovering low-SHC ethanol.
        // Keep the original 20 kDTU/s process load. The installed heater can make
        // up cold feed below the 30 C product target within its rated budget.
        bool EssenceHeat(ExtractOrder r)
        {
            if(!ReadHeat(ports.Tank(Feed),r.RichId.CreateTag(),r.Charge,out var initial)){
                waitMaterials=true;return false;
            }
            var slurry=ElementLoader.FindElementByHash(EssenceRecipe.SlurryHash(r.Tier));
            var agent=ElementLoader.FindElementByHash(r.Liquid);
            var waste=ElementLoader.FindElementByHash(WetIds.HashOf(ExtractOrder.Spent));
            if(!LiquidAt(slurry,SlurryK) || !LiquidAt(agent,SlurryK) || !LiquidAt(waste,SlurryK)){
                waitMaterials=true;return false;
            }
            double target=SlurryK*(slurry.specificHeatCapacity*r.EssenceKg+
                agent.specificHeatCapacity*r.RecoveredKg+waste.specificHeatCapacity*(r.SolventKg-r.RecoveredKg));
            double sensible=(initial-target)/(HeatTime+SeparateTime+CoolTime);
            if(!ChemMath.Valid(Math.Abs(sensible)) || 20-sensible>WetChemSettings.HeaterKDTUPerSecond){
                waitHeat=true;return false;
            }
            essenceLoad=20+Math.Max(0,sensible);
            return true;
        }
        bool RunEssence(float dt)
        {
            var b=essence;
            if(b.State==Phase.Empty){waitMaterials=true;return false;}
            if(b.State==Phase.Drain){
                ports.Bottle(Concentrate);ports.Bottle(Water);
                Recipe.Recipe.DropWaste(ports,residue,b.State,true);
                if(b.Finish(b.Ticket,ports.Stored(Concentrate),ports.Stored(Water),residue.ExactMassStored()))
                    essenceLoad=0;
                return false;
            }
            double step=dt;
            bool heating=(b.State==Phase.Heat || b.State==Phase.Process || b.State==Phase.Finish) && b.Progress<1;
            if(heating){
                if(!(essenceLoad>0) && !EssenceHeat(Recipe))return false;
                double duration=b.State==Phase.Heat?HeatTime:b.State==Phase.Process?SeparateTime:CoolTime;
                double left=duration*(1-b.Progress);
                step=left<=dt+1e-6?left:dt;
                if(!Exchange(ref step,essenceLoad,dt,out _))return false;
                // The saved machine advances in complete phases. Avoid an extra
                // coolant packet solely for double precision at a phase boundary.
                if(step>=left-1e-9)step+=1e-9;
            }
            b.Tick(b.Ticket,step,true,true,yield=>{
                waitMaterials=!Recipe.Recipe.Condense(ports,residue,yield,SlurryK);
                return !waitMaterials;
            });
            return heating;
        }
        void EssencePose()
        {
            bool held=!power.IsOperational||waitCooling||waitHeat||waitMaterials;
            var b=essence;
            switch(b.State){
                case Phase.Empty:machine.Pose(held?"off":"idle",0,held?1:48);break;
                case Phase.Fill:machine.Follow(held?"fill_hold":"fill",49,b.Progress);break;
                case Phase.Heat:machine.Follow(held?"heat_hold":"heat",49,b.Progress);break;
                case Phase.Process:machine.Follow(held?"paused":"distill",held?49:193,b.Progress);break;
                case Phase.Finish:
                    if(held)machine.Pose("paused",48,49);
                    else machine.Follow("cool",25,b.Progress);
                    break;
                case Phase.Ready:machine.Pose("ready",0,1);break;
                case Phase.Drain:machine.HoldOutputs(held?"hold_grid":"drain_grid",
                    ChemMath.Released(ports.Stored(Water),Recipe.RecoveredKg),
                    ChemMath.Released(ports.Stored(Concentrate),Recipe.EssenceKg),17,9);break;
            }
        }
    }
}
