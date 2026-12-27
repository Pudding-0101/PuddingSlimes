using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    [HarmonyPatch(typeof(Vista),"OnSpawn")]
    internal static class DewdropVista
    {
        static Sprite art;
        internal static bool Matches(string world,string prefab) =>
            ((world==Dewdrop.Home || world==Dewdrop.Wreck) && prefab=="SwampVista") ||
            (world==Dewdrop.ClassicHome && prefab=="ForestVista");

        static Sprite Load()
        {
            if(art!=null) return art;
            var path=Path.Combine(Path.GetDirectoryName(typeof(DewdropVista).Assembly.Location),"DewdropVista.png");
            var data=File.ReadAllBytes(path);
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
            try
            {
                tex.wrapMode=TextureWrapMode.Clamp;
                if(!ImageConversion.LoadImage(tex,data,true)) throw new InvalidDataException(path);
                art=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
                if(art==null) throw new InvalidDataException(path);
                return art;
            }
            catch { UnityEngine.Object.Destroy(tex); throw; }
        }

        static void Postfix(Vista __instance,VistaLayers ___vistaLayers)
        {
            if(!__instance.anchorToPrintingPod || ___vistaLayers==null) return;
            try
            {
                var world=__instance.GetMyWorld();
                if(world==null || !Matches(world.worldName,__instance.prefabName)) return;
                var v=___vistaLayers;
                var frame=v.border!=null && v.border.sprite!=null?v.border:v.mask;
                if(frame==null || frame.sprite==null || v.layers==null) return;
                var sprite=Load();
                // Follow the native vista transform, including its menu scale transitions.
                // Leave shared sprites untouched so VistaLayers.Unload balances its cache.
                var bounds=frame.sprite.bounds;
                var go=new GameObject("DewdropVista");
                go.layer=frame.gameObject.layer;
                go.transform.SetParent(frame.transform,false);
                go.transform.localPosition=bounds.center;
                go.transform.localScale=new Vector3(bounds.size.x/sprite.bounds.size.x,
                    bounds.size.y/sprite.bounds.size.y,1f);
                var renderer=go.AddComponent<SpriteRenderer>();
                renderer.sortingLayerID=frame.sortingLayerID;
                renderer.sortingOrder=frame.sortingOrder;
                renderer.sprite=sprite;
                foreach(var layer in v.layers) if(layer!=null) layer.enabled=false;
                if(v.mask!=null) v.mask.enabled=false;
                if(v.border!=null) v.border.enabled=false;
                Debug.Log("[PuddingSlimes] DewdropVista applied "+world.worldName);
            }
            catch(Exception e){ Debug.LogWarning("[PuddingSlimes] DewdropVista "+e.Message); }
        }
    }
}
