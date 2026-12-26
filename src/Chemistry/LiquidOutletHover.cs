using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // The selection tool and the pipe tool both start the native hover card
    // here. Put this short block above the normal pipe contents and building.
    [HarmonyPatch(typeof(HoverTextScreen),nameof(HoverTextScreen.BeginDrawing))]
    internal static class LiquidOutletHover
    {
        static void Postfix(HoverTextScreen __instance)
        {
            if(OverlayScreen.Instance==null || OverlayScreen.Instance.GetMode()!=OverlayModes.LiquidConduits.ID ||
                PlayerController.Instance==null || ClusterManager.Instance==null || __instance.drawer==null)return;
            var tool=PlayerController.Instance.ActiveTool;
            if(tool==null)return;
            var camera=Camera.main;
            if(camera==null)return;
            int cell=Grid.PosToCell(camera.ScreenToWorldPoint(KInputManager.GetMousePos()));
            if(!Grid.IsValidCell(cell) || Grid.WorldIdx[cell]!=ClusterManager.Instance.activeWorldId ||
                Grid.Visible[cell]==0)return;
            var go=Grid.Objects[cell,(int)ObjectLayer.Building];
            if(go==null)return;

            var live=go.GetComponent<ChemPorts>();
            var building=go.GetComponent<Building>();
            if(building==null)return;
            var ports=live;
            if(ports==null){
                var prefab=building.Def?.BuildingComplete;
                if(prefab==null)return;
                ports=prefab.GetComponent<ChemPorts>();
            }
            if(ports==null)return;
            var line=ports.OutputAtCell(building,cell);
            if(line==null || LiquidOutletIcons.Palette(line.outletNumber)==0)return;
            var style=tool.GetComponent<HoverTextConfiguration>();
            if(style==null)return;
            var header=style.Styles_Title.Standard??style.ToolTitleTextStyle;
            var body=style.Styles_BodyText.Standard??style.Styles_Instruction.Standard??header;
            if(header==null || body==null)return;
            bool preview=live==null;
            bool pipe=Game.Instance!=null && Game.Instance.liquidConduitFlow?.HasConduit(cell)==true;
            string product=Product(line.outlet,preview?null:Material(line),line.element==SimHashes.Water);
            string title=Heading(line.outletNumber,product);
            string route=line.outlet==LiquidOutlet.SettledWaste && !preview && live.GetComponent<WetSeparation>()?.PlantMode!=true
                ?Pick("仅用于植物混合液","Plant Blend only"):preview?Pick("建造中","Under construction"):
                Routing(ports.Mode(line.slot)==Route.Pipe,pipe,ports.Stored(line.slot));
            var drawer=__instance.drawer;
            drawer.BeginShadowBar();
            drawer.DrawText(title,header,LiquidOutletIcons.Tint(line.outletNumber,true));
            drawer.NewLine();
            drawer.DrawText(route,body);
            drawer.EndShadowBar();
        }

        static string Material(ChemLine line)
        {
            var id=line.element;
            if(line.outlet==LiquidOutlet.Mixture && (line.tank==null || line.tank.ExactMassStored()<=0))return null;
            // The coolant circuit accepts more than one element. Never display
            // the wildcard Vacuum or a liquid already in the external pipe.
            if(line.outlet==LiquidOutlet.CoolantReturn && line.tank!=null){
                foreach(var item in line.tank.items){
                    if(item==null)continue;
                    var e=item.GetComponent<PrimaryElement>();
                    if(e!=null && e.Mass>0){id=e.ElementID;break;}
                }
            }
            if(id==SimHashes.Vacuum)return null;
            if(ExtractOrder.Find(id,out var extract))
                return Pick("精华萃取液 ","Essence Extract ")+ValeGoods.Tiers[extract.Tier-1]+
                    " · "+Pick(extract.AgentZh,extract.AgentEn)+" · 10%";
            var element=ElementLoader.FindElementByHash(id);
            return element==null?null:STRINGS.UI.StripLinkFormatting(element.name);
        }

        internal static string Heading(int number,string product)
            =>Pick("出液口 ","Liquid outlet ")+number+" · "+product;

        internal static string Product(LiquidOutlet role,string material,bool water)
        {
            bool known=!string.IsNullOrEmpty(material);
            switch(role){
                case LiquidOutlet.Extract:return known?material:Pick("精华萃取液","Essence Extract");
                case LiquidOutlet.Raffinate:return Pick("萃余液","Raffinate");
                case LiquidOutlet.SettledWaste:return Pick("污染水","Polluted Water");
                case LiquidOutlet.Nutrient:return known?material:Pick("营养液、污染水或植物精油","Nutrients, Polluted Water or Plant Oil");
                case LiquidOutlet.Mixture:return known?material:Pick("稀释凝胶液或核心溶液","Diluted Gel or Core Solution");
                case LiquidOutlet.Concentrate:return known?material:
                    Pick("浓缩营养液或精华原浆","Concentrate or essence slurry");
                case LiquidOutlet.Condensate:
                    if(!known)return Pick("清水或回收溶剂","Water or recovered solvent");
                    return water?Pick("清水","Water"):Pick("回收溶剂 · ","Recovered solvent · ")+material;
                case LiquidOutlet.CoolantReturn:
                    return Pick("冷却液回流","Coolant return")+(known?" · "+material:"");
                default:return "";
            }
        }

        internal static string Routing(bool usePipe,bool pipePresent,float remaining)
        {
            string mode=usePipe
                ? (pipePresent?Pick("管道输出 · 已接管","Pipe output · Connected"):
                    Pick("管道输出 · 未接管","Pipe output · No pipe"))
                : (pipePresent?Pick("已接管 · 当前为瓶装落地","Pipe connected · Bottling selected"):
                    Pick("瓶装落地 · 未接管","Bottling · No pipe"));
            return remaining>0?mode+Pick(" · 待排 "," · Pending ")+remaining.ToString("0.###")+" kg":mode;
        }
    }
}
