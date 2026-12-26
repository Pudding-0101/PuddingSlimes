using HarmonyLib;
using Pudding.Slimes.Chemistry;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // Keep Organics for native storage filters. In the resource description show
    // its usable category, and omit the engine's unset 10000 K melting point.
    [HarmonyPatch(typeof(Element),nameof(Element.FullDescription))]
    internal static class SludgeDescription
    {
        internal static string Format(string body,string template,string organic,string compostable,string temp)
        {
            if(string.IsNullOrEmpty(body) || string.IsNullOrEmpty(template))return body;
            foreach(var line in template.Split('\n')){
                if(line.Contains("{0}"))body=body.Replace(line.Replace("{0}",organic),line.Replace("{0}",compostable));
                if(temp!=null && line.Contains("{1}"))body=body.Replace(line.Replace("{1}",temp)+"\n","");
            }
            return body;
        }

        static void Postfix(Element __instance,ref string __result)
        {
            if(__instance.id!=SeaHeat.MudId || !__instance.HasTag(GameTags.Compostable))return;
            __result=Format(__result,STRINGS.ELEMENTS.ELEMENTDESCSOLID,GameTags.Organics.ProperName(),
                GameTags.Compostable.ProperName(),__instance.highTempTransition==null && __instance.highTemp>=10000f
                    ?GameUtil.GetFormattedTemperature(__instance.highTemp):null);
        }
    }

    // A normal transition panel only has a primary and a secondary output.
    // Preserve its header, source, temperature, and layout, showing all three real products.
    [HarmonyPatch(typeof(CodexTemperatureTransitionPanel),"ConfigureResults")]
    internal static class SeaTransition
    {
        internal static void Attach()
        {
            var sea=ElementLoader.FindElementByHash(SeaHeat.SeaId);
            if(sea?.highTempTransition==null || sea.highTempTransitionOreID!=SeaHeat.SolidId)return;
            foreach(var id in new[]{SimHashes.Sulfur,SeaHeat.MudId})
                if(CodexCache.entries.TryGetValue(CodexCache.FormatLinkID(id.ToString()),out var page) && !page.disabled)
                    GelTransition.AddHeat(page.contentContainers,STRINGS.CODEX.HEADERS.ELEMENTTRANSITIONSFROM,sea);
        }

        static bool Prefix(Element ___sourceElement,CodexTemperatureTransitionPanel.TransitionType ___transitionType,
            GameObject ___materialPrefab,GameObject ___resultsContainer,LocText ___headerLabel)
        {
            if(___sourceElement?.id!=SeaHeat.SeaId ||
                ___transitionType!=CodexTemperatureTransitionPanel.TransitionType.HEAT ||
                ___sourceElement.highTempTransitionOreID!=SeaHeat.SolidId)return true;
            var water=___sourceElement.highTempTransition;
            var sulfur=ElementLoader.FindElementByHash(SimHashes.Sulfur);
            var mud=ElementLoader.FindElementByHash(SeaHeat.MudId);
            if(water==null || sulfur==null || mud==null)return true;
            void Product(Element item,int kg)
            {
                var view=Util.KInstantiateUI(___materialPrefab,___resultsContainer,true).GetComponent<HierarchyReferences>();
                var art=Def.GetUISprite(item);
                var icon=view.GetReference<Image>("Icon");
                icon.sprite=art.first;
                icon.color=art.second;
                var title=view.GetReference<LocText>("Title");
                title.text=GameUtil.GetFormattedMass((float)kg/WetSeparation.SettlingBatchKg);
                title.color=Color.black;
                view.GetReference<ToolTip>("ToolTip").toolTip=item.name;
                view.GetReference<KButton>("Button").onClick+=()=>
                    ManagementMenu.Instance.codexScreen.ChangeArticle(CodexCache.FormatLinkID(item.id.ToString()));
            }
            Product(water,Seawater.WaterKg);
            Product(sulfur,Seawater.SulfurKg);
            Product(mud,SeaHeat.DryKg);
            ___headerLabel.SetText(___sourceElement.name+" → "+water.name+" + "+sulfur.name+" + "+mud.name);
            return false;
        }
    }
}
