using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // Attach provenance to the exact instances created by this mod, not to a machine or a
    // material. Vanilla recipes may use our ingredients and our recipes may output vanilla items.
    internal static class SlimeRecipeRibbon
    {
        private static readonly object Token = new object();
        private static readonly ConditionalWeakTable<ComplexRecipe, object> Marked =
            new ConditionalWeakTable<ComplexRecipe, object>();

        internal static void Mark(ComplexRecipe recipe) => Marked.Add(recipe, Token);

        internal static bool Owns(ComplexRecipe recipe) =>
            recipe != null && Marked.TryGetValue(recipe, out _);

        internal static bool WholeCategory(List<ComplexRecipe> recipes)
        {
            if (recipes == null || recipes.Count == 0) return false;
            foreach (var recipe in recipes) if (!Owns(recipe)) return false;
            return true;
        }

        internal static void Show(Image icon, bool visible)
        {
            if (icon == null) return;
            const string key = "PuddingSlimeRecipeBand";
            var child = icon.transform.Find(key);
            if (child != null)
            {
                if (child.gameObject.activeSelf != visible) child.gameObject.SetActive(visible);
                return;
            }
            if (!visible) return;
            var obj = new GameObject(key, typeof(RectTransform), typeof(LayoutElement));
            obj.layer = icon.gameObject.layer;
            obj.GetComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)obj.transform;
            rect.SetParent(icon.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            obj.AddComponent<SlimeRecipeBand>().raycastTarget = false;
        }
    }

    // Native list buttons have no DLCOverlay. A non-Image child prevents the added graphic
    // from changing the Image indices used by recipe controls. All distances follow icon size.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SlimeRecipeBand : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float side = Mathf.Min(r.width, r.height);
            if (side <= 0f) return;
            // The ribbon crosses from the left edge to the top, like a tech unlock.
            void Strip(float near, float far, Color32 tint)
            {
                float a = near * side, b = far * side;
                int i = vh.currentVertCount;
                vh.AddVert(new Vector3(r.xMin, r.yMax-a), tint, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin+a, r.yMax), tint, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin+b, r.yMax), tint, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin, r.yMax-b), tint, Vector2.zero);
                vh.AddTriangle(i, i+1, i+2);
                vh.AddTriangle(i, i+2, i+3);
            }
            Strip(.160f, .443f, new Color32(22, 13, 27, 72));
            Strip(.143f, .406f, new Color32(22, 13, 27, 255));
            Strip(.167f, .380f, SlimeUnlockRibbon.Pink);
            Strip(.167f, .213f, new Color32(255, 140, 183, 255));
        }
    }

    [HarmonyPatch(typeof(ComplexFabricatorSideScreen), nameof(ComplexFabricatorSideScreen.Initialize))]
    internal static class SlimeRecipeListBands
    {
        private static void Postfix(ComplexFabricator __0,
            Dictionary<GameObject, List<ComplexRecipe>> ___recipeCategoryToggleMap)
        {
            if (__0 == null || ___recipeCategoryToggleMap == null ||
                __0.sideScreenStyle != ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid) return;
            foreach (var entry in ___recipeCategoryToggleMap)
            {
                if (entry.Key == null || !SlimeRecipeRibbon.WholeCategory(entry.Value)) continue;
                // Initialize creates new buttons and binds this exact child to the recipe icon.
                var images = entry.Key.GetComponentsInChildrenOnly<Image>();
                if (images != null && images.Length > 2) SlimeRecipeRibbon.Show(images[2], true);
            }
        }
    }

    // The same header is reused when changing recipe or selecting a material alternative.
    [HarmonyPatch(typeof(SelectedRecipeQueueScreen), "RefreshIngredientDescriptors")]
    internal static class SlimeRecipeDetailBand
    {
        private static void Postfix(SelectedRecipeQueueScreen __instance, ComplexFabricator ___target,
            string ___selectedRecipeCategoryID, List<Tag> ___selectedMaterialOption,
            List<GameObject> ___materialSelectionContainers, Dictionary<GameObject,List<GameObject>> ___materialSelectionRowsByContainer)
        {
            bool show = false;
            List<ComplexRecipe> choices=null;
            if (___target != null && ___selectedMaterialOption != null && !string.IsNullOrEmpty(___selectedRecipeCategoryID))
            {
                choices = ___target.GetRecipesWithCategoryID(___selectedRecipeCategoryID);
                if (choices != null)
                    foreach (var recipe in choices)
                        if (recipe != null && recipe.ingredients.Length == ___selectedMaterialOption.Count &&
                            __instance.IsSelectedMaterials(recipe))
                        {
                            show = SlimeRecipeRibbon.Owns(recipe);
                            break;
                        }
            }
            SlimeRecipeRibbon.Show(__instance.recipeIcon, show);
            FiberArticle.Recipe(__instance.recipeIcon,choices,___materialSelectionContainers,___materialSelectionRowsByContainer);
        }
    }
}
