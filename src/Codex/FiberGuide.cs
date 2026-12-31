using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;
using P=Pudding.Slimes.PuddingPuffpodConfig;

namespace Pudding.Slimes
{
    internal static partial class ValeChemBook
    {
        // Use the same links on both ends, including the mesh installed outside ComplexRecipe.
        internal static string FiberNote(string id,Func<string,string> link)
        {
            switch(id){
                case FiberFilter.Id:
                    return Fmt("• 制作　在{0}用 10 kg {1}编织 20 秒，得到 1 张滤网。\n• 安装　{2}自动请求配送。所有配方共用同一张滤网，切换配方不会恢复耐久。\n• 耐久　每完成一批消耗 2%。全新滤网可处理 50 批，常规原液共 5,000 kg，混合废液共 7,500 kg。\n• 更换　耗尽后滤网消失，最后一批仍可排料。下一批须等新网送到。拆下的滤网保留剩余耐久，只有全新滤网可以堆叠。",
                        "• Weave 10 kg of {1} into one mesh at the {0} in 20 s.\n• The {2} requests a mesh automatically. All recipes share it. Switching recipes preserves wear.\n• Each completed batch uses 2% durability. A new mesh treats 50 batches (5,000 kg of regular feed or 7,500 kg of Mixed Effluent).\n• A spent mesh disappears. The last batch can drain, but the next needs a replacement. Removed meshes retain their durability. Only unused meshes stack.",
                        link(CraftingTableConfig.ID),link(P.FiberId),link(WetIds.Settle));
                case P.FiberId:
                    return Fmt("• 采收　人工种植的{0}每 4 周期产出 40 kg，可继续采收。植物纤维不能替代芦苇纤维。\n• 编织　{1}每 20 秒用 10 kg 植物纤维制成 1 张{2}。一次收成可织 4 张。\n• 制油　{3}用 38 kg 植物纤维、2 kg {4}和 60 kg 清水，40 秒制成 100 kg {5}。送入{6}静置 300 秒可分离出 25 kg {7}。\n• 包装　{8}每批用 1 kg 植物纤维作包装，20 秒产出 50 kg {9}。",
                        "• A domesticated {0} yields 40 kg every 4 cycles and regrows. Plant Fiber cannot replace Reed Fiber.\n• The {1} weaves 10 kg into one {2} in 20 s. One harvest supplies four meshes.\n• The {3} processes 38 kg of Plant Fiber, 2 kg of {4} and 60 kg of Water into 100 kg of {5} in 40 s. The {6} separates 25 kg of {7} from this batch in 300 s.\n• The {8} uses 1 kg of Plant Fiber as packaging per 50 kg batch of {9}. Each batch takes 20 s.",
                        link(P.PlantId),link(CraftingTableConfig.ID),link(FiberFilter.Id),link(MilkPressConfig.ID),
                        link(FruitPrep.Peel),link(PlantBlend.Id),link(WetIds.Settle),link(Solvents.PlantOil),link(AdvancedMix.Id),link(PopTrial.Powder));
                case CraftingTableConfig.ID:
                    return Fmt("用 10 kg {0}编织 20 秒，得到 1 张{1}，供{2}使用。",
                        "Weave 10 kg of {0} into one {1} in 20 s for the {2}.",link(P.FiberId),link(FiberFilter.Id),link(WetIds.Settle));
                case MilkPressConfig.ID:
                    return Fmt("将 38 kg {0}、2 kg {1}和 60 kg 清水粉碎 40 秒，得到 100 kg {2}。送往{3}分离植物精油。",
                        "Process 38 kg of {0}, 2 kg of {1} and 60 kg of Water in 40 s to make 100 kg of {2}. Send it to the {3} to extract Plant Oil.",
                        link(P.FiberId),link(FruitPrep.Peel),link(PlantBlend.Id),link(WetIds.Settle));
                case AdvancedMix.Id:
                    return Fmt("每批{0}需要 1 kg {1}作包装。包装材料计入原料，每批成品仍为 50 kg。",
                        "Each 50 kg batch of {0} requires an additional 1 kg of {1} for packaging.",link(PopTrial.Powder),link(P.FiberId));
                case WetIds.Settle:
                    return Fmt("所有配方共用 1 张{0}。在{1}用 10 kg {2}编织。每完成一批消耗 2% 耐久，耗尽后自动请求更换。点击操作面板的滤网状态可查看详情。",
                        "All recipes share one {0}. Weave it at the {1} from 10 kg of {2}. Each finished batch uses 2% durability. The tank requests a replacement when needed. Click the filter status for details.",
                        link(FiberFilter.Id),link(CraftingTableConfig.ID),link(P.FiberId));
                default:return null;
            }
        }

        internal static void AddFiberNotes(Dictionary<string,CodexEntry> buildings)
        {
            foreach(string id in new[]{CraftingTableConfig.ID,MilkPressConfig.ID,AdvancedMix.Id,WetIds.Settle}){
                string key=Key(id);
                if(!buildings.TryGetValue(key,out var page) && !CodexCache.entries.TryGetValue(key,out page))continue;
                if(page==null || page.disabled)continue;
                page.contentContainers.Add(Block(Pick("植物纤维与滤网","Plant Fiber and Filtration"),FiberNote(id,Link)));
            }
        }
    }

    internal static class FiberArticle
    {
        internal static void Recipe(Image header,List<ComplexRecipe> choices,List<GameObject> slots,
            Dictionary<GameObject,List<GameObject>> rows)
        {
            if(choices==null || choices.Count==0 || !choices.TrueForAll(ValeChemBook.ProcessRecipe)){
                Bind(header,null);
                return;
            }
            var first=choices[0];
            // Match the icon chosen by the native recipe header. Leave custom art alone.
            bool input=first.nameDisplay==ComplexRecipe.RecipeNameDisplay.Ingredient;
            string Head(ComplexRecipe r){
                if(r.nameDisplay==ComplexRecipe.RecipeNameDisplay.Custom)return null;
                var parts=input?r.ingredients:r.results;
                return parts.Length>0?parts[0].material.Name:null;
            }
            string id=Head(first);
            Bind(header,id!=null && choices.TrueForAll(r=>Head(r)==id)?id:null);
            if(slots==null || rows==null)return;
            for(int i=0;i<slots.Count && i<first.ingredients.Length;i++){
                var material=first.ingredients[i].material;
                if(!choices.TrueForAll(r=>r.ingredients.Length>i && r.ingredients[i].material==material))continue;
                if(!rows.TryGetValue(slots[i],out var list) || list.Count!=1)continue;
                Bind(list[0].GetComponent<HierarchyReferences>().GetReference<Image>("Icon"),material.Name);
            }
        }

        // Only the icon is a shortcut. Keep the rest of the row for material selection.
        internal static void Bind(Graphic graphic,string id)
        {
            if(graphic==null)return;
            const string name="PuddingMaterialArticle";
            var prior=graphic.transform.Find(name);
            string key=ValeChemBook.ArticleKey(id);
            if(key==null){
                if(prior!=null)prior.gameObject.SetActive(false);
                return;
            }
            if(prior!=null){
                var previous=prior.GetComponent<Button>();
                previous.onClick.RemoveAllListeners();
                previous.onClick.AddListener(()=>ManagementMenu.Instance.OpenCodexToEntry(key));
                prior.gameObject.SetActive(true);
                return;
            }
            var hit=new GameObject(name,typeof(RectTransform),typeof(LayoutElement),typeof(RawImage),typeof(Button));
            hit.layer=graphic.gameObject.layer;
            var rect=(RectTransform)hit.transform;
            rect.SetParent(graphic.transform,false);
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            hit.GetComponent<LayoutElement>().ignoreLayout=true;
            var image=hit.GetComponent<RawImage>();
            image.color=Color.clear;
            var button=hit.GetComponent<Button>();
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.targetGraphic=image;
            button.onClick.AddListener(()=>ManagementMenu.Instance.OpenCodexToEntry(key));
        }
    }
}
