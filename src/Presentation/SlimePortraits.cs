using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Use the original UI layer before the animation packer fits it into a
    // small, offset atlas slot. A custom portrait bypasses Def's own sprite
    // cache and naming, so the sprites below are cached and named here instead.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(Def),nameof(Def.GetSpriteFromKAnimFile))]
    internal static class SlimePortraits
    {
        private static readonly Dictionary<KAnimFile,Texture2D> art = new Dictionary<KAnimFile,Texture2D>();
        // Keyed by the loaded texture instance so a rebuilt texture never reuses
        // a stale sprite; a destroyed sprite is recreated, never returned as null.
        private static readonly Dictionary<Texture2D,Sprite> centeredSprites = new Dictionary<Texture2D,Sprite>();
        private static readonly Dictionary<Texture2D,Sprite> cornerSprites = new Dictionary<Texture2D,Sprite>();
        internal static void Register(KAnimFile file, string animName)
        {
            if (file == null || art.ContainsKey(file)) return;
            var name = animName.Substring(0,animName.Length - "_kanim".Length);
            Texture2D texture = null;
            try
            {
                var path = Path.Combine(Path.GetDirectoryName(PrincessCinema.DirectoryPath),"portraits",name+".png");
                var data = File.ReadAllBytes(path);
                texture = new Texture2D(2,2,TextureFormat.RGBA32,true);
                if (!ImageConversion.LoadImage(texture,data,true)) throw new InvalidDataException(name);
                texture.name = name+"_portrait";
                texture.wrapMode = TextureWrapMode.Clamp;
                art.Add(file,texture);
                if (art.Count == 32) Debug.Log("[PuddingSlimes] Registered 32 slime portraits");
            }
            catch (Exception e)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("[PuddingSlimes] Using atlas for "+name+": "+e.Message);
            }
        }

        private static bool Prefix(KAnimFile animFile, string animName, string symbolName, bool centered, ref Sprite __result)
        {
            if (animName != "ui" || (!string.IsNullOrEmpty(symbolName) && symbolName != "ui") ||
                animFile == null || !art.TryGetValue(animFile,out var image) || image == null) return true;
            var cache = centered ? centeredSprites : cornerSprites;
            if (cache.TryGetValue(image,out var sprite) && sprite != null)
            {
                __result = sprite;
                return false;
            }
            sprite = Sprite.Create(image,new Rect(0,0,image.width,image.height),
                centered ? new Vector2(.5f,.5f) : Vector2.zero,100f,0u,SpriteMeshType.FullRect);
            // A failed create keeps the original method as the fallback.
            if (sprite == null) return true;
            sprite.name = image.name + (centered ? "_ui_centered" : "_ui_corner");
            cache[image] = sprite;
            __result = sprite;
            return false;
        }
    }
}
