using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal enum RecipeField { Mode, Tier, Solvent, Catalyst }

    internal readonly partial struct ExtractOrder
    {
        // Mode zero is the nutrient recipe. Legacy is read-only for extractors.
        internal int Mode=>Tier==0?0:Legacy?2:Previous?3:1;
        internal ExtractOrder With(RecipeField field,int value)
        {
            switch(field){
                case RecipeField.Mode:
                    if(value>=0 && value<=3)
                        return new ExtractOrder(value==0?0:Tier==0?1:Tier,Solvent,
                            (value>1)==OldScale?Quality:0,value==2,value==3);
                    break;
                case RecipeField.Tier:
                    if(value>=1 && value<=3)return new ExtractOrder(value,Solvent,Quality,Legacy,Previous);
                    break;
                case RecipeField.Solvent:
                    if(value>=0 && value<=2)return new ExtractOrder(Tier,value,Quality,Legacy,Previous);
                    break;
                case RecipeField.Catalyst:
                    if(value>=0 && value<=(OldScale?12:Extraction.LastSlot))return new ExtractOrder(Tier,Solvent,value,Legacy,Previous);
                    break;
            }
            return this;
        }
    }

    public sealed partial class LiquidControlScreen
    {
        sealed class Choice
        {
            internal RecipeField field;
            internal int value;
            internal bool historical;
            internal Image image;
            internal Button button;
            internal TextMeshProUGUI text;
        }
        readonly List<Choice> choices=new List<Choice>();
        RectTransform modeBar,selector;
        TextMeshProUGUI summary,result,gradeHint;
        LocalExtraction extractor;
        bool shownEditable;
        ExtractOrder shownOrder;
        bool HasRecipe=>extractor!=null || (separator!=null && !separator.IsSettler);
        bool Editable=>extractor!=null?extractor.RecipeEditable:separator.RecipeEditable;
        ExtractOrder CurrentOrder=>extractor!=null?extractor.Order:separator.Recipe;

        void PickRecipe(Choice c)
        {
            if(!isActiveAndEnabled || ports==null || !ports.CanConfigure || !HasRecipe || !Editable)return;
            var now=CurrentOrder;
            if(now.Tier==0 && c.field!=RecipeField.Mode)return;
            var next=now.With(c.field,c.value);
            if(now.Same(next))return;
            if(extractor!=null)extractor.ChooseRecipe(next);
            else separator.ChooseRecipe(next);
            SetTarget(ports.gameObject);
        }

        int RefreshRecipe()
        {
            if(!HasRecipe){
                if(modeBar!=null)modeBar.gameObject.SetActive(false);
                if(selector!=null)selector.gameObject.SetActive(false);
                return 0;
            }
            if(selector==null)BuildChoices();
            shownOrder=CurrentOrder;
            shownEditable=Editable;
            bool still=extractor==null;
            var o=shownOrder;
            modeBar.gameObject.SetActive(still);
            selector.gameObject.SetActive(o.Valid);
            int offset=still?34:0;
            selector.offsetMin=new Vector2(5,-offset-202);
            selector.offsetMax=new Vector2(-5,-offset);
            foreach(var c in choices){
                if(c.field==RecipeField.Catalyst && c.value!=0){
                    bool visible=o.OldScale==c.historical;
                    c.button.gameObject.SetActive(visible);
                    if(!visible)continue;
                    if(c.historical)c.text.text=o.With(c.field,c.value).Percent;
                }
                bool on=c.field==RecipeField.Mode?o.Mode==c.value:
                    c.field==RecipeField.Tier?o.Tier==c.value:
                    c.field==RecipeField.Solvent?o.Solvent==c.value:o.Quality==c.value;
                c.button.interactable=shownEditable;
                c.image.color=on?Accent:new Color32(225,225,232,255);
                c.text.color=on?Color.white:Ink;
            }
            if(!o.Valid)return offset;
            var split=o.Split;
            gradeHint.text=o.OldScale?Pick("旧液浓度","Old concentration"):still?Pick("原料催化档","Feed catalyst"):Pick("催化结晶","Catalyst");
            summary.text=(still?Pick("浓度 ","Concentration "):Pick("萃取率 ","Yield "))+o.Percent+" · "+
                (shownEditable?(o.OldScale?Pick("旧版配比","Old formula"):o.QualityName):Pick("本批配方已锁定","Batch locked"));
            result.text=still
                ?Pick("原浆 ","Slurry ")+o.EssenceKg.ToString("0.###")+Pick(" kg · 回收 "," kg · Return ")+o.RecoveredKg+
                    Pick(" kg · 废液 "," kg · Waste ")+(o.SolventKg-o.RecoveredKg)+" kg"
                :Pick("每 100 kg 原液 → ","Per 100 kg → ")+split.ExtractMass.ToString("0.###")+Pick(" kg 萃取液 · "," kg extract · ")+
                    Pick("萃余液 ","Raffinate ")+split.RaffinateMass.ToString("0.###")+" kg";
            return offset+202;
        }

        void BuildChoices()
        {
            modeBar=Rect(transform,"Distillation",5,-5,3,31);
            selector=Rect(transform,"Recipe",5,-5,0,202);
            var modes=new[]{Pick("营养液","Nutrient"),Pick("精华","Essence"),Pick("旧 10＋2","Old 10+2"),Pick("旧 100＋50","Old 100+50")};
            for(int i=0;i<modes.Length;i++)AddChoice(modeBar,RecipeField.Mode,i,modes[i],0,i,modes.Length,0);
            for(int i=0;i<3;i++){
                AddChoice(selector,RecipeField.Tier,i+1,ValeGoods.Tiers[i],5,i,3,58);
                var o=new ExtractOrder(1,i,0);
                AddChoice(selector,RecipeField.Solvent,i,Pick(o.AgentZh,o.AgentEn),37,i,3,58);
            }
            Label(selector,"Tier",Pick("等级","Tier"),6,-3,5,28,13);
            Label(selector,"Agent",Pick("萃取剂","Solvent"),6,-3,37,28,13);
            gradeHint=Label(selector,"Catalyst","",6,-90,69,25,13);
            AddChoice(selector,RecipeField.Catalyst,0,Pick("无催化","None"),69,2,3,0);
            for(int kind=0;kind<2;kind++){
                int y=100+kind*31;
                Label(selector,"Kind"+kind,kind==0?Pick("史莱姆","Slime"):Pick("皇家","Royal"),6,-3,y,28,13);
                for(int i=0;i<Extraction.Grades;i++)
                    AddChoice(selector,RecipeField.Catalyst,1+kind*Extraction.Grades+i,
                        Pick(ValeGoods.GradesZh[i],ValeGoods.GradesEn[i]),y,i,Extraction.Grades,58);
                // Old inputs are selected by their concentration, never by a removed crystal.
                for(int i=0;i<6;i++){
                    AddChoice(selector,RecipeField.Catalyst,1+kind*6+i,"",y,i,6,58);
                    choices[choices.Count-1].historical=true;
                }
            }
            summary=Label(selector,"Yield","",5,-4,162,20,13);
            result=Label(selector,"Forecast","",5,-4,182,20,12);
            foreach(var text in new[]{summary,result}){
                text.enableAutoSizing=true;
                text.fontSizeMin=10;
                text.fontSizeMax=text.fontSize;
            }
        }

        void AddChoice(RectTransform parent,RecipeField field,int value,string label,int top,int col,int count,int indent)
        {
            float lo=(float)col/count,hi=(float)(col+1)/count;
            var r=Rect(parent,field.ToString()+value,0,0,top,28);
            r.anchorMin=new Vector2(lo,1);
            r.anchorMax=new Vector2(hi,1);
            r.offsetMin=new Vector2(indent*(1-lo)+1,-top-28);
            r.offsetMax=new Vector2(indent*(1-hi)-1,-top);
            var choice=new Choice{field=field,value=value};
            choice.image=Clickable(r,()=>PickRecipe(choice));
            choice.button=r.GetComponent<Button>();
            choice.text=Label(r,"Option",label,0,0,0,28,13,true);
            choice.text.enableAutoSizing=true;
            choice.text.fontSizeMin=10;
            choice.text.fontSizeMax=13;
            if(field==RecipeField.Catalyst){
                var tip=r.gameObject.AddComponent<ToolTip>();
                tip.SizingSetting=ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
                tip.WrapWidth=290;
                tip.OnToolTip=()=>{
                    if(ports==null || !HasRecipe || !shownOrder.Valid)return "";
                    var order=shownOrder.With(field,value);
                    string hint=extractor==null?Pick("匹配原料，无需额外结晶。","Match the feed. No additional crystal needed."):
                        value==0?Pick("无需结晶。","No crystal required."):Pick("需要 1 kg 结晶，可重复使用。","Requires 1 kg of reusable crystal.");
                    return (order.OldScale?order.QualityName:order.QualityName+" · "+order.Percent)+"\n"+hint;
                };
            }
            choices.Add(choice);
        }
    }
}
