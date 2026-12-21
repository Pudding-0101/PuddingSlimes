using System;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Assets.LoadAnims has registered both banks at this point. LoadAll has not
    // parsed the build tables yet, and FinalizeLoading has not released them.
    [HarmonyPatch(typeof(KAnimGroupFile), "Load")]
    internal static class TinVolcanoSkin
    {
        const string Gold = "geyser_molten_gold_kanim";
        const string Tin = "pudding_tin_volcano_kanim";

        // Keep ink, white glints, neutral smoke, blue tracker art and opacity.
        // Only warm metal shades enter the cool pewter ramp.
        internal static Color32 Silver(Color32 c)
        {
            int warmth = c.r - c.b;
            if (c.a == 0 || warmth <= 4 || c.g < c.b) return c;
            int y = (54*c.r + 183*c.g + 19*c.b + 128) >> 8;
            int shade = Math.Min(y, 255-y);
            int mix = Math.Min(64, (warmth-4)*4);
            int r = y - shade/10, b = y + shade/7;
            return new Color32((byte)((c.r*(64-mix)+r*mix+32)>>6),
                (byte)((c.g*(64-mix)+y*mix+32)>>6),
                (byte)((c.b*(64-mix)+b*mix+32)>>6), c.a);
        }

        static Texture2D Recolor(Texture2D source)
        {
            var tex = new Texture2D(source.width, source.height, TextureFormat.RGBA32, source.mipmapCount > 1);
            try
            {
                tex.name = Tin + "_" + source.name;
                tex.wrapMode = source.wrapMode;
                tex.filterMode = source.filterMode;
                tex.anisoLevel = source.anisoLevel;
                Color32[] pixels;
                if (source.isReadable) pixels = source.GetPixels32();
                else
                {
                    var previous = RenderTexture.active;
                    var rt = RenderTexture.GetTemporary(source.width, source.height, 0,
                        RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    try
                    {
                        Graphics.Blit(source, rt);
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0, false);
                        pixels = tex.GetPixels32();
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Silver(pixels[i]);
                tex.SetPixels32(pixels);
                tex.Apply(source.mipmapCount > 1, false);
                return tex;
            }
            catch
            {
                UnityEngine.Object.Destroy(tex);
                throw;
            }
        }

        static void Prefix()
        {
            if (!Assets.TryGetAnim(Tin, out var tin) || tin.mod == null) return;
            if (!Assets.TryGetAnim(Gold, out var gold) || gold == tin || gold.mod == tin.mod)
            {
                Debug.LogWarning("[PuddingSlimes] Tin volcano retaining fallback: no distinct gold bank.");
                return;
            }
            var skin = new KAnimFile.Mod();
            try
            {
                // Read-only references to the entire native motion and symbol data.
                skin.anim = gold.animBytes;
                skin.build = gold.buildBytes;
                if (skin.anim == null || skin.anim.Length == 0 || skin.build == null ||
                    skin.build.Length == 0 || gold.textureList.Count == 0)
                    throw new InvalidOperationException("incomplete gold bank");
                foreach (var source in gold.textureList) skin.textures.Add(Recolor(source));
            }
            catch (Exception ex)
            {
                foreach (var tex in skin.textures) UnityEngine.Object.Destroy(tex);
                Debug.LogWarning("[PuddingSlimes] Tin volcano retaining fallback: " + ex.Message);
                return;
            }
            // Preserve the mod object shared between the animation table and group.
            tin.mod.anim = skin.anim;
            tin.mod.build = skin.build;
            tin.mod.textures = skin.textures;
            Debug.Log("[PuddingSlimes] Tin volcano uses native gold motion with silver skin.");
        }
    }
}

