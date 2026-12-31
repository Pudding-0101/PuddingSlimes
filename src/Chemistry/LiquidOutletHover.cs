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

            var building=go.GetComponent<Building>();
            if(building==null || building.Def==null)return;
            string id=building.Def.PrefabID;
            if(id==StarFreightConfig.ID){
                if(Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(StarFreight.Offset(3)))==cell)
                    Draw(__instance,1,Heading(1,Pick("星际来液","Incoming interstellar liquid")),
                        go.GetComponent<StarFreight>()?.LiquidState()??Construction());
                return;
            }
            if(id==AdvancedFarmConfig.ID){
                if(Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(AdvancedFarmConfig.Water))!=cell)return;
                Draw(__instance,0,Pick("氨水入口","Aqueous ammonia inlet"),go.GetComponent<FarmFeed>()==null?Construction():
                    ReactorRoute(0,Connected(cell),true,0));
                return;
            }
            if(id==WetIds.Reactor){
                foreach(var port in ReactorLayout.Pipes){
                    if(port.Kind!=ConduitType.Liquid || port.Cell(building)!=cell)continue;
                    var reactor=go.GetComponent<GasReactor>();
                    if(port.Input && port.Offset.y==1){
                        Draw(__instance,0,Pick("清水入口 · 合成氨水","Water inlet · Aqueous ammonia"),
                            reactor==null?Construction():ReactorRoute(0,Connected(cell),reactor.LiquidMode,0));
                        return;
                    }
                    bool productPort=port.OutletNumber==1;
                    var tank=productPort || reactor==null?null:reactor.CoolantTank(port.Input);
                    string name=TankName(tank);
                    string label=port.Input?Pick("冷却液入口","Coolant inlet")+(name==null?"":" · "+name):
                        Heading(port.OutletNumber,productPort?(reactor?.WaterOutlet==true?Pick("清水","Water"):Pick("氨水","Aqueous Ammonia")):
                            Product(LiquidOutlet.CoolantReturn,name,false));
                    float pending=productPort?(reactor?.Pending(true)??0):(tank?.ExactMassStored()??0);
                    Draw(__instance,port.OutletNumber,label,reactor==null?Construction():
                        ReactorRoute(port.OutletNumber,Connected(cell),reactor.LiquidMode || reactor.UreaMode,pending));
                    return;
                }
                return;
            }
            if(id==KegConfig.ID || id==PrepTableConfig.ID){
                bool wine=id==KegConfig.ID;
                var offset=wine?WineKeg.Outlet:PrepLiquidPorts.Outlet;
                if(Grid.OffsetCell(building.NaturalBuildingCell(),building.GetRotatedOffset(offset))!=cell)return;
                bool connected=Connected(cell);
                string label,status;
                if(wine){
                    var keg=go.GetComponent<WineKeg>();
                    var waiting=keg?.Waiting;
                    label=waiting==null?Pick("酒液","Wine"):STRINGS.UI.StripLinkFormatting(waiting.Element.name);
                    status=keg==null?Construction():Routing(keg.PipeMode,connected,waiting?.Mass??0);
                }else{
                    var table=go.GetComponent<PrepTable>();
                    var tank=table?.outStorage;
                    label=TankName(tank)??Pick("果汁或麦汁","Juice or Wort");
                    status=table==null?Construction():Routing(connected,connected,tank?.ExactMassStored()??0);
                }
                Draw(__instance,1,Heading(1,label),status);
                return;
            }
            var live=go.GetComponent<ChemPorts>();
            var ports=live;
            if(ports==null){
                var prefab=building.Def?.BuildingComplete;
                if(prefab==null)return;
                ports=prefab.GetComponent<ChemPorts>();
            }
            if(ports==null)return;
            var line=ports.OutputAtCell(building,cell);
            if(line==null || LiquidOutletIcons.Palette(line.outletNumber)==0)return;
            bool preview=live==null;
            bool pipe=Connected(cell);
            string product=Product(line.outlet,preview?null:Material(line),line.element==SimHashes.Water);
            if(!preview && line.outlet==LiquidOutlet.Concentrate && live.GetComponent<WetSeparation>()?.Recovery==true){
                Draw(__instance,line.outletNumber,Pick("浓缩液出口","Concentrate"),Pick("氨水模式停用 · 请接顶部气管","Inactive during recovery · Connect the top gas outlet"));
                return;
            }
            string title=Heading(line.outletNumber,product);
            string route=line.outlet==LiquidOutlet.SettledWaste && !preview && live.GetComponent<WetSeparation>()?.PlantMode!=true
                ?Pick("仅用于植物混合液","Plant Blend only"):preview?Construction():
                Routing(ports.Mode(line.slot)==Route.Pipe,pipe,ports.Stored(line.slot));
            Draw(__instance,line.outletNumber,title,route);
        }

        static bool Connected(int cell)=>Game.Instance!=null && Game.Instance.liquidConduitFlow?.HasConduit(cell)==true;
        static string Construction()=>Pick("建造中","Under construction");

        internal static string ReactorRoute(int number,bool connected,bool liquid,float pending)
        {
            if(number==0)return connected?Pick("管道输入 · 已接管","Pipe input · Connected"):
                Pick("管道输入 · 未接管","Pipe input · No pipe");
            return Routing(true,connected,pending)+(number==1 && !liquid?
                Pick(" · 已选择氨气输出"," · Gas output selected"):"");
        }

        static string TankName(Storage tank)
        {
            if(tank!=null)foreach(var item in tank.items){
                if(item==null)continue;
                var p=item.GetComponent<PrimaryElement>();
                if(p!=null && p.Mass>0 && p.Element.IsLiquid)return STRINGS.UI.StripLinkFormatting(p.Element.name);
            }
            return null;
        }

        static void Draw(HoverTextScreen screen,int number,string title,string route)
        {
            var style=PlayerController.Instance.ActiveTool.GetComponent<HoverTextConfiguration>();
            if(style==null)return;
            var header=style.Styles_Title.Standard??style.ToolTitleTextStyle;
            var body=style.Styles_BodyText.Standard??style.Styles_Instruction.Standard??header;
            if(header==null || body==null)return;
            var drawer=screen.drawer;
            drawer.BeginShadowBar();
            drawer.DrawText(title,header,number==0?Color.white:LiquidOutletIcons.Tint(number,true));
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
