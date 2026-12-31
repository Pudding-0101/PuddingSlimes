using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static class ReactorLabels
    {
        internal static string Production(ReactionState state,bool liquid)
        {
            switch(state){
                case ReactionState.Automation:return Pick("自动化已暂停","Automation paused");
                case ReactionState.Offline:return Pick("未供电或已禁用","Unpowered or disabled");
                case ReactionState.Nitrogen:return Pick("缺少氮气","Needs nitrogen");
                case ReactionState.Hydrogen:return Pick("缺少氢气","Needs hydrogen");
                case ReactionState.Iron:return Pick("缺少精炼铁","Needs iron");
                case ReactionState.Water:return Pick("缺少清水 · 请接原料水口","Connect the Water feed");
                case ReactionState.Product:return liquid?Pick("氨水出口不通","Liquid outlet blocked"):Pick("氨气出口不通","Gas outlet blocked");
                case ReactionState.Cooling:return Pick("等待冷却","Waiting for cooling");
                case ReactionState.Heating:return Pick("预热中","Heating");
                case ReactionState.Compressing:return Pick("加压中","Compressing");
                case ReactionState.Running:return Pick("正在合成氨","Synthesizing ammonia");
                case ReactionState.Paused:return Pick("已暂停","Paused");
                default:return Pick("准备中","Preparing");
            }
        }

        internal static string Cooling(CoolerState state)
        {
            switch(state){
                case CoolerState.Inlet:return Pick("缺少冷却液","Needs coolant");
                case CoolerState.Return:return Pick("回流口不通","Return blocked");
                case CoolerState.Hot:return Pick("冷却液过热","Coolant too hot");
                case CoolerState.Limited:return Pick("冷量不足","Cooling limited");
                case CoolerState.Bypass:return Pick("旁通循环","Bypassing");
                case CoolerState.Exchanging:return Pick("正常换热","Exchanging heat");
                default:return Pick("停止循环","Stopped");
            }
        }
        internal static string Temperature(double k)=>k>0?(k-273.15).ToString("0.#")+" °C":"—";
        internal static string Efficiency(double rate)=>(100*rate/ReactorCycle.Nameplate).ToString("0.#")+"%";
        internal static string OutputTip(bool liquid,bool flip)
        {
            string side=flip?Pick("左侧","left"):Pick("右侧","right");
            return liquid?Fmt("{0}下方绿口输出氨水。每 1 kg 氨需从独立清水口供给 4 kg 水，冷却液不参与配料。",
                "The lower green port on the {0} delivers aqueous ammonia. Supply 4 kg of Water per kg of ammonia through the separate inlet. Coolant stays in its own loop.",side):
                Fmt("{0}顶部绿口输出氨气。切换形态后，存量仍从各自的管口排出。",
                    "The top green port on the {0} delivers gas. Stored product keeps its original outlet after a switch.",side);
        }
    }

    public sealed class ReactorScreen:SideScreenContent
    {
        GasReactor machine;
        TMP_FontAsset font;
        Button synth,urea,pause,gas,fluid;
        GameObject products;
        TextMeshProUGUI status,temperature,pressure,efficiency,watts,cooling;
        RectTransform fill;
        float next;
        static readonly Color Ink=new Color32(54,53,66,255), Paper=new Color32(231,232,238,255),
            Active=new Color32(136,60,95,255), Good=new Color32(25,112,104,255), Alert=new Color32(165,63,40,255);
        public override string GetTitle()=>Pick("反应控制","Reactor controls");
        public override int GetSideScreenSortOrder()=>10;
        public override bool IsValidForTarget(GameObject go)=>go!=null && go.GetComponent<GasReactor>()!=null;
        public override void ClearTarget()=>machine=null;
        public override void SetTarget(GameObject go)
        {
            machine=go==null?null:go.GetComponent<GasReactor>();
            if(machine==null)return;
            if(synth==null)Build();
            Refresh();
        }
        void Update(){if(machine!=null && Time.unscaledTime>=next)Refresh();}
        void Choose(System.Action apply)
        {
            if(!isActiveAndEnabled || machine==null)return;
            apply();
            Refresh();
        }
        static void Select(Button item,bool on)
        {
            Color color=on?Active:Paper;
            if(item.targetGraphic.color==color)return;
            item.targetGraphic.color=color;
            item.GetComponentInChildren<TextMeshProUGUI>(true).color=on?Color.white:Ink;
        }
        void Refresh()
        {
            next=Time.unscaledTime+.2f;
            Select(synth,!machine.Paused && !machine.UreaMode);
            Select(urea,!machine.Paused && machine.UreaMode);
            products.SetActive(machine.UreaMode);
            gas.gameObject.SetActive(!machine.UreaMode);
            fluid.gameObject.SetActive(!machine.UreaMode);
            Select(pause,machine.Paused);
            Select(gas,!machine.LiquidMode);Select(fluid,machine.LiquidMode);
            var s=machine.Last;
            if(machine.UreaMode){
                status.text=machine.UreaStatus();
                status.color=machine.Paused?Ink:s.State==ReactionState.Running?Good:Alert;
                temperature.text=s.ChamberK>0?ReactorLabels.Temperature(s.ChamberK):"—";
                pressure.text=s.Pressure.ToString("0.##")+" MPa";
                efficiency.text=machine.UreaProgress.ToString("P0");
                fill.anchorMax=new Vector2(machine.UreaProgress,1);
                watts.text=(machine.Paused?0:s.Watts).ToString("0")+" W";
                cooling.text=Pick("可选旁通","Optional bypass");cooling.color=Ink;
                return;
            }
            bool pending=machine.Paused || s.State==ReactionState.Paused || s.Liquid!=machine.LiquidMode;
            status.text=machine.Paused?Pick("已暂停","Paused"):
                pending?Pick("等待切换","Switching"):
                ReactorLabels.Production(s.State,s.Liquid);
            status.color=pending?Ink:s.State==ReactionState.Running?Good:Alert;
            temperature.text=ReactorLabels.Temperature(s.ChamberK);
            pressure.text=s.ChamberK>0?s.Pressure.ToString("0.##")+" MPa":"—";
            double rate=pending?0:s.Rate;
            efficiency.text=ReactorLabels.Efficiency(rate);
            fill.anchorMax=new Vector2(Mathf.Clamp01((float)(rate/ReactorCycle.Nameplate)),1);
            watts.text=(pending?0:s.Watts).ToString("0")+" W";
            cooling.text=ReactorLabels.Cooling(s.Cooler);
            cooling.color=s.Cooler==CoolerState.Exchanging?Good:
                s.Cooler==CoolerState.Bypass || s.Cooler==CoolerState.Idle?Ink:Alert;
        }

        void Build()
        {
            var layout=gameObject.AddOrGet<LayoutElement>();
            layout.flexibleWidth=1;layout.minHeight=layout.preferredHeight=244;
            var sample=DetailsScreen.Instance.GetComponentInChildren<LocText>(true);
            if(sample!=null)font=sample.font;
            synth=Option("Ammonia",0,.34f,5,Pick("合成氨","Ammonia"),()=>{machine.ChooseUrea(false);machine.SelectRecipe(true);},
                ()=>Pick("氮气和氢气按质量比 14∶3 进料。每合成 100 kg 氨，消耗 500 g 精炼铁，产出等量铁锈。",
                    "Uses nitrogen and hydrogen in a 14 to 3 mass ratio. Each 100 kg of ammonia uses 500 g of iron and yields the same mass of rust."));
            urea=Option("Urea",.34f,.68f,5,Pick("合成尿素","Urea"),()=>{machine.ChooseUrea(true);machine.SelectRecipe(true);},
                ()=>Pick("上口接 8.5 kg 氨气，下口接 11 kg 二氧化碳。预热至 180 °C、加压至 15 MPa 后反应 60 秒，产出 15 kg 尿素，液体绿口排出 4.5 kg 清水。无需催化剂和冷却液。",
                    "Feed 8.5 kg ammonia gas above and 11 kg carbon dioxide below. Heat to 180 °C and compress to 15 MPa, then react for 60 s to produce 15 kg Urea and 4.5 kg Water. No catalyst or coolant required."));
            products=Box("UreaProducts",.27f,1,7,40,30);
            Label(products,Pick("尿素 + 清水","Urea + Water"),TextAlignmentOptions.Center);
            pause=Option("Pause",.68f,1,5,Pick("暂停","Pause"),()=>machine.SelectRecipe(machine.Paused),
                ()=>Pick("暂停或恢复合成。保留原料，通电时冷却液继续循环。","Pause or resume synthesis. Retains reactants and allows powered coolant circulation."));
            Label(Box("Phase",0,.27f,7,40,30),Pick("输出","Output"),TextAlignmentOptions.Left);
            gas=Option("Gas",.27f,.635f,40,Pick("氨气","Gas"),()=>machine.ChooseOutput(false),()=>ReactorLabels.OutputTip(false,machine.Mirrored));
            fluid=Option("Liquid",.635f,1,40,Pick("氨水","Solution"),()=>machine.ChooseOutput(true),()=>ReactorLabels.OutputTip(true,machine.Mirrored));
            status=Row("State",75,Pick("状态","Status"),()=>
                machine.UreaMode?Fmt("氨气 {0:0.##}/8.5 kg\n二氧化碳 {1:0.##}/11 kg\n待排液体 {2:0.##} kg","Ammonia {0:0.##}/8.5 kg\nCarbon dioxide {1:0.##}/11 kg\nLiquid waiting {2:0.##} kg",machine.AmmoniaKg,machine.CarbonKg,machine.Pending(true)):
                Fmt("精炼铁剩余 {0:0.###} kg\n待排氨气 {1:0.###} kg\n待排液体 {2:0.###} kg",
                "Iron left  {0:0.###} kg\nGas waiting  {1:0.###} kg\nLiquid waiting  {2:0.###} kg",machine.IronLeft,machine.Pending(false),machine.Pending(true)));
            temperature=Row("Temperature",101,Pick("反应腔温度","Chamber"),()=>machine.UreaMode?Pick("反应腔预热至 180 °C。","Heat the chamber to 180 °C."):Pick("加热目标 450 °C。反应腔与机身隔热。","Heating target 450 °C. The chamber is insulated from the casing."));
            pressure=Row("Pressure",127,Pick("釜内压力","Pressure"),()=>machine.UreaMode?Fmt("目标压力 15 MPa，当前容积 {0:0.#} L","Target 15 MPa, volume {0:0.#} L",machine.Last.Litres):Fmt("目标压力 20 MPa\n当前有效容积 {0:0.##} L","Target pressure 20 MPa\nEffective volume  {0:0.##} L",machine.Last.Litres));
            efficiency=Row("Throughput",153,Pick("生产效率","Efficiency"),()=>machine.UreaMode?Pick("温度和压力达标后计时 60 秒。","The 60 s reaction starts at target temperature and pressure."):Fmt("实际产量 {0:0.#} g/s\n额定产量 {1} g/s","Actual output  {0:0.#} g/s\nRated output  {1} g/s",machine.Last.Rate*(machine.Last.Liquid?5000:1000),machine.LiquidMode?1250:250));
            var track=Box("Track",0,1,7,179,5);
            track.AddComponent<Image>().color=new Color32(193,193,205,255);
            var bar=Box("Production",0,1,0,0,5,track.transform).AddComponent<Image>();
            bar.color=new Color32(44,146,139,255);fill=bar.rectTransform;
            watts=Row("Power",187,Pick("实际功耗","Power"),PowerHint);
            cooling=Row("Cooling",213,Pick("冷却回路","Cooling"),CoolingHint);
        }
        string PowerHint()
        {
            var s=machine.Last;
            return Fmt("基础 {0:0} W\n压缩 {1:0} W\n加热 {2:0} W\n合计上限 2,000 W",
                "Base  {0:0} W\nCompression  {1:0} W\nHeating  {2:0} W\nMaximum  2,000 W",
                s.Watts>0?(machine.UreaMode?ReactorCycle.UreaWatts:ReactorCycle.BaseWatts):0,s.Dt>0?s.Compression/s.Dt:0,s.Dt>0?s.Heating/ReactorCycle.Heater/s.Dt:0);
        }
        string CoolingHint()
        {
            var s=machine.Last;
            if(machine.UreaMode)return Pick("无需冷却液，允许旁通。","Coolant is optional and passes through.");
            return Fmt("流量 {0:0.##} kg/s\n入口 {1}　回流 {2}\n换热 {3:0.#} kDTU/s\n产物温度 {4}",
                "Flow  {0:0.##} kg/s\nInlet  {1}   Return  {2}\nHeat transfer  {3:0.#} kDTU/s\nProduct  {4}",
                machine.CoolantRate,ReactorLabels.Temperature(s.CoolK),ReactorLabels.Temperature(s.ReturnK),
                s.Dt>0?s.HeatRemoved/s.Dt:0,ReactorLabels.Temperature(s.ProductK));
        }
        GameObject Box(string id,float a,float b,int inset,int y,int h,Transform parent=null)
        {
            var go=new GameObject(id,typeof(RectTransform)){layer=gameObject.layer};
            var rect=(RectTransform)go.transform;rect.SetParent(parent==null?transform:parent,false);
            rect.anchorMin=new Vector2(a,1);rect.anchorMax=new Vector2(b,1);
            rect.offsetMin=new Vector2(inset,-y-h);rect.offsetMax=new Vector2(-inset,-y);return go;
        }
        TextMeshProUGUI Label(GameObject go,string text,TextAlignmentOptions align)
        {
            var label=go.AddComponent<TextMeshProUGUI>();if(font!=null)label.font=font;
            label.text=text;label.color=Ink;label.raycastTarget=false;label.alignment=align;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.enableAutoSizing=true;label.fontSizeMin=9;label.fontSizeMax=14;return label;
        }
        void Hint(GameObject go,Func<string> text)
        {
            var t=go.AddComponent<ToolTip>();t.WrapWidth=275;
            t.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
            t.OnToolTip=()=>machine==null?"":text();
        }
        TextMeshProUGUI Row(string id,int y,string text,Func<string> hint)
        {
            var go=Box(id,0,1,0,y,26);go.AddComponent<Image>().color=Color.clear;Hint(go,hint);
            Label(Box("Label",0,.40f,7,0,26,go.transform),text,TextAlignmentOptions.Left);
            return Label(Box("Reading",.40f,1,7,0,26,go.transform),"",TextAlignmentOptions.Right);
        }
        Button Option(string id,float left,float right,int top,string label,System.Action apply,Func<string> hint)
        {
            var go=Box(id,left,right,3,top,30);
            var image=go.AddComponent<Image>();var b=go.AddComponent<Button>();b.targetGraphic=image;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>Choose(apply));
            Label(Box("Caption",0,1,3,0,30,go.transform),label,TextAlignmentOptions.Center);
            Hint(go,hint);return b;
        }
    }
}
