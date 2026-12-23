using System;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace Pudding.Slimes
{
    // Register titanium once, with the normal ElementChunk and its existing ingredient tag.
    public sealed class RefinedTitaniumOre : IOreConfig
    {
        public SimHashes ElementID => VentMatter.Metal;
        public GameObject CreatePrefab() => EntityTemplates.CreateSolidOreEntity(
            ElementID, new List<Tag> { GameTags.IndustrialIngredient });
    }

    // Supply both the UI and pickup before GeneratedOre snapshots the animation file.
    [HarmonyPatch(typeof(GeneratedOre), nameof(GeneratedOre.LoadGeneratedOre))]
    internal static class MineralArt
    {
        static readonly string[] Banks = {
            "pudding_tinore_kanim", "pudding_titaniumore_kanim", "pudding_tin_kanim", "pudding_titanium_kanim"
        };
        internal static readonly string[] Ids = {
            SlimeField.TinOre, SlimeField.TitaniumOre, FieldMinerals.Tin, BionicParts.Titanium
        };
        static readonly SimHashes[] Keys = Array.ConvertAll(Ids, id => (SimHashes)Hash.SDBMLower(id));
        internal static int Index(SimHashes id) => Array.IndexOf(Keys, id);

        static void Prefix()
        {
            for (int i = 0; i < Keys.Length; ++i) Bind(Keys[i], Banks[i]);
            // RockSurface and DewMaterials already own their terrain textures.
            Bind(DewMaterials.Crust, "pudding_frostrock_kanim");
            Bind(DewMaterials.Crystal, "pudding_fluorite_kanim");
            Bind(Chemistry.ValeSoil.SoilHash, "pudding_gelsoil_kanim");
            Bind(Gelstone.Id, "pudding_gelstone_kanim");
            Chemistry.ValeMatter.BindArt();
        }

        static void Bind(SimHashes id, string key)
        {
            var element = ElementLoader.FindElementByHash(id);
            var substance = element?.substance;
            if (substance == null || substance.elementID != id || !element.IsSolid) return;
            if (!Assets.TryGetAnim(key, out var bank) || bank == null)
            {
                Debug.LogWarning("[PuddingSlimes] Missing mineral animation " + key);
                return;
            }
            if (substance.anim == bank) return;
            substance.anim = bank;
            substance.Anims = new[] { bank };
        }
    }

    // GroundRenderer clones this private material for edges and natural backwalls.
    [HarmonyPatch(typeof(GroundRenderer), "InitOpaqueMaterial")]
    internal static class MineralSurface
    {
        static readonly Texture2D[] Tiles = new Texture2D[MineralArt.Ids.Length];
        static void Postfix(Material material, Element element)
        {
            int index = MineralArt.Index(element.id);
            if (index < 0 || material == null || material == element.substance.material) return;
            try
            {
                if (Tiles[index] == null)
                    Tiles[index] = ValleyArt.Load(MineralArt.Ids[index] + ".png");
                material.mainTexture = Tiles[index];
                material.SetColor("_Color", Color.white);
                material.SetColor("_ColourTint", Color.white);
                material.SetColor("_CrackedColor", index % 2 == 0
                    ? new Color(.23f,.29f,.34f) : new Color(.26f,.21f,.33f));
                if (material.HasProperty("_ShineMask")) material.SetTexture("_ShineMask", null);
                material.DisableKeyword("SHINY");
                material.EnableKeyword("MATTE");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PuddingSlimes] " + MineralArt.Ids[index] + " terrain: " + ex.Message);
            }
        }
    }
}
