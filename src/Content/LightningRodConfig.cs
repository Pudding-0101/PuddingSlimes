using TUNING;
using UnityEngine;
using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed class LightningRodConfig : IBuildingConfig
    {
        public const string ID="PuddingLightningRod";
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(ID,1,2,"pudding_lightning_rod_kanim",30,30,
                new[]{100f},new[]{"RefinedMetal"},1600,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            def.SceneLayer=Grid.SceneLayer.BuildingBack;
            def.AudioCategory="Metal";
            def.LogicInputPorts=new List<LogicPorts.Port>{
                LogicPorts.Port.InputPort(LightningRod.Signal,new CellOffset(0,0),
                    Pick("放电信号","Discharge signal"),
                    Pick("红转绿（信号从红变为绿的瞬间）时消耗 1 次储能，范围内所有普通苦力怕史莱姆永久带电。持续保持绿色不会重复放电。",
                        "On a red-to-green transition (the moment the signal turns from red to green), spend one charge to permanently charge all uncharged Creeper Slimes in reach. Holding green does not repeat."),
                    Pick("保留储能，等待下一次绿色信号。","Keep stored charges and arm the next green signal."),false,false)};
            def.LogicOutputPorts=new List<LogicPorts.Port>{
                LogicPorts.Port.OutputPort(LightningRod.FullSignal,new CellOffset(0,1),
                    Pick("储能已满","Fully charged"),
                    Pick("已储存 10 次电荷。","All 10 charges are stored."),
                    Pick("储能不足 10 次。","Fewer than 10 charges are stored."),false,false)};
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){}
        private static void ShowRange(GameObject go)
        {
            var view=go.AddOrGet<RangeVisualizer>();
            const int r=StaticCharge.Radius;
            view.RangeMin=new Vector2I(-r,-r);
            view.RangeMax=new Vector2I(r,r);
            // Use the exact predicate per destination, rather than casting a second ray.
            view.TestLineOfSight=false;
            go.AddOrGet<LightningRange>();
        }
        public override void DoPostConfigurePreview(BuildingDef def,GameObject go)=>ShowRange(go);
        public override void DoPostConfigureComplete(GameObject go)
        {
            ShowRange(go);
            go.AddOrGet<LightningRod>();
        }
    }

    // Bind on the live instance. The placement ghost moves with the cursor.
    public sealed class LightningRange : KMonoBehaviour
    {
        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponent<RangeVisualizer>().BlockingCb=Blocked;
        }
        private bool Blocked(int cell)=>!StaticCharge.Reaches(Grid.PosToCell(gameObject),cell);
    }
}
