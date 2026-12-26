using System.Collections.Generic;
using HarmonyLib;
using STRINGS;

namespace Pudding.Slimes
{
    // RecoverGel runs only for loose debris. Give the native widget its own
    // source element so the simulation never gains a second melting rule.
    internal static class GelTransition
    {
        internal static void Attach()
        {
            var cache=CodexCache.entries;
            if(!cache.TryGetValue(CodexCache.FormatLinkID(Goods.Gel),out var gelPage) || gelPage.disabled)return;
            var gel=ElementLoader.FindElementByHash(SlimeGelMaterial.HashId);
            var product=ElementLoader.FindElementByHash(SlimeGelMaterial.RecoveryProduct);
            if(gel==null || gel.disabled || product==null || product.disabled || !product.IsLiquid)return;
            var source=Preview(gel,product);
            Add(gelPage.contentContainers,CODEX.HEADERS.ELEMENTTRANSITIONSTO,source);
            if(cache.TryGetValue(CodexCache.FormatLinkID(product.id.ToString()),out var productPage) && !productPage.disabled)
                Add(productPage.contentContainers,CODEX.HEADERS.ELEMENTTRANSITIONSFROM,source);
        }

        internal static Element Preview(Element gel,Element product)=>new Element{
            id=gel.id,tag=gel.tag,idx=gel.idx,name=gel.name,state=gel.state,substance=gel.substance,
            highTemp=SlimeGelMaterial.RecoveryK,highTempTransitionTarget=product.id,highTempTransition=product,
            // An unloaded Element defaults to Vacuum, which the panel displays as a second product.
            highTempTransitionOreID=0
        };

        // Mucin can already have a "Transitions From" group. Reuse the exact
        // container bound to its collapse toggle, keeping other sources intact.
        internal static void Add(List<ContentContainer> rows,string title,Element source)=>
            AddHeat(rows,title,source,SlimeText.Pick("只有散放在地面上的史莱姆凝胶才会转化。储存中的凝胶不受影响。",
                "Only loose Slime Gel on the ground converts. Stored gel is unaffected."));

        internal static void AddHeat(List<ContentContainer> rows,string title,Element source,string note=null)
        {
            ContentContainer group=null;
            foreach(var row in rows){
                if(row.content==null)continue;
                foreach(var widget in row.content){
                    if(widget is CodexCollapsibleHeader header &&
                        AccessTools.Field(typeof(CodexCollapsibleHeader),"label")?.GetValue(header) as string==title)
                        group=AccessTools.Field(typeof(CodexCollapsibleHeader),"contents")?.GetValue(header) as ContentContainer;
                }
                if(group!=null)break;
            }
            if(group==null){
                group=new ContentContainer(new List<ICodexWidget>(),ContentContainer.ContentLayout.Vertical);
                var heading=new ContentContainer(new List<ICodexWidget>{
                    new CodexSpacer(),new CodexCollapsibleHeader(title,group)
                },ContentContainer.ContentLayout.Vertical);
                int at=rows.FindIndex(r=>r.content!=null && r.content.Exists(w=>w is CodexCollapsibleHeader));
                if(at<0)at=rows.Count;
                rows.Insert(at,heading);
                rows.Insert(at+1,group);
            }
            foreach(var widget in group.content)
                if(widget is CodexTemperatureTransitionPanel panel &&
                    AccessTools.Field(typeof(CodexTemperatureTransitionPanel),"sourceElement")?.GetValue(panel) is Element e &&
                    e.id==source.id && e.highTempTransition?.id==source.highTempTransition.id)return;
            group.content.Add(new CodexTemperatureTransitionPanel(source,CodexTemperatureTransitionPanel.TransitionType.HEAT));
            if(!string.IsNullOrEmpty(note))group.content.Add(new CodexText(note));
        }
    }
}
