using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // The native panel splits its width equally between ingredients and products.
    // Keep the actual buttons, links, tooltips, formatted amounts and arrows.
    [HarmonyPatch(typeof(CodexRecipePanel),nameof(CodexRecipePanel.Configure))]
    internal static class CodexRecipeGrid
    {
        internal const float CellWidth=80, RowHeight=76;
        const float StationWidth=88, IconSize=48, LabelHeight=22;

        internal static bool Applies(ComplexRecipe r) =>
            r?.ingredients!=null && r.results!=null && r.ingredients.Length>0 && r.results.Length>0 &&
            (r.ingredients.Length>=3 || r.results.Length>=3) && ValeChemBook.ProcessRecipe(r);

        static int DivideUp(int count,int divisor)=>(count+divisor-1)/divisor;

        // Five columns plus the machine and two 20-wide arrows fit the 548-wide prefab.
        // Balance the rows, e.g. six items use 3+3, seven use 4+3.
        internal static int Columns(int count,int other)
        {
            int limit=other<=1?4:other==2 || count>other?3:2;
            return DivideUp(count,DivideUp(count,limit));
        }

        internal static void Tile(int index,int count,int columns,out float left,out float right,out float y)
        {
            int row=index/columns;
            int used=Math.Min(columns,count-row*columns);
            left=(index%columns+(columns-used)*.5f)/columns;
            right=left+1f/columns;
            y=((DivideUp(count,columns)-1)*.5f-row)*RowHeight;
        }

        // CodexScreen pools the three containers but destroys their children on
        // every Configure. Restore the original sizes even for a legacy Recipe.
        sealed class Original
        {
            internal float width,flex,height;
        }
        static readonly ConditionalWeakTable<LayoutElement,Original> originals=new ConditionalWeakTable<LayoutElement,Original>();

        static LayoutElement Restore(GameObject group)
        {
            var size=group.GetComponent<LayoutElement>();
            if(size!=null && originals.TryGetValue(size,out var saved)){
                size.preferredWidth=saved.width;
                size.flexibleWidth=saved.flex;
                size.minHeight=saved.height;
                originals.Remove(size);
            }
            return size;
        }

        static void Postfix(ComplexRecipe ___complexRecipe,GameObject ___ingredientsContainer,
            GameObject ___fabricatorContainer,GameObject ___resultsContainer)
        {
            var input=Restore(___ingredientsContainer);
            var machine=Restore(___fabricatorContainer);
            var output=Restore(___resultsContainer);
            if(!Applies(___complexRecipe) || input==null || machine==null || output==null)return;
            int a=___complexRecipe.ingredients.Length,b=___complexRecipe.results.Length;
            if(input.transform.childCount<a || machine.transform.childCount<1 || output.transform.childCount<b)return;
            Arrange(input,a,Columns(a,b),false);
            Arrange(machine,1,1,true);
            Arrange(output,b,Columns(b,a),false);
        }

        static void Arrange(LayoutElement size,int count,int columns,bool machine)
        {
            originals.Add(size,new Original{width=size.preferredWidth,flex=size.flexibleWidth,height=size.minHeight});
            size.preferredWidth=machine?StationWidth:CellWidth*columns;
            size.flexibleWidth=machine?0:columns;
            size.minHeight=RowHeight*DivideUp(count,columns);

            // ClearPanel uses deferred Destroy. Only the last 'count' children
            // belong to this card when navigating between articles in one frame.
            var group=size.transform;
            int first=group.childCount-count;
            for(int i=0;i<count;i++){
                var slot=(RectTransform)group.GetChild(first+i);
                var refs=slot.GetComponent<HierarchyReferences>();
                var layout=slot.GetComponent<LayoutElement>();
                if(refs==null || layout==null)continue;
                layout.ignoreLayout=true;
                Tile(i,count,columns,out float left,out float right,out float y);
                slot.anchorMin=new Vector2(left,.5f);
                slot.anchorMax=new Vector2(right,.5f);
                slot.pivot=new Vector2(.5f,.5f);
                slot.sizeDelta=new Vector2(-4,RowHeight);
                slot.anchoredPosition=new Vector2(0,y);

                var icon=refs.GetReference<Image>("Icon");
                icon.preserveAspect=true;
                var art=icon.rectTransform;
                art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,1);
                art.sizeDelta=new Vector2(IconSize,IconSize);
                art.anchoredPosition=new Vector2(0,-2);

                var label=refs.GetReference<LocText>(machine?"Time":"Amount");
                var text=label.rectTransform;
                text.anchorMin=Vector2.zero;
                text.anchorMax=Vector2.right;
                text.pivot=new Vector2(.5f,0);
                text.sizeDelta=new Vector2(0,LabelHeight);
                text.anchoredPosition=new Vector2(0,2);
                label.alignment=TextAlignmentOptions.Center;
                label.textWrappingMode=TextWrappingModes.NoWrap;
                label.enableAutoSizing=true;
                label.fontSizeMin=11;
                label.fontSizeMax=16;
            }
        }
    }
}
