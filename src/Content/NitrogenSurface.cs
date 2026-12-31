using System;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class NitrogenSurface
    {
        internal static readonly SimHashes Ice=(SimHashes)Hash.SDBMLower("PuddingSolidNitrogen");
        internal static Color32 Tint(int phase) => phase==0 ? new Color32(202,211,249,255)
            : phase==1 ? new Color32(127,161,231,255) : new Color32(167,171,218,255);

        // The native liquid renderer consumes up to six gradient stops and a caustics flag.
        internal static void SetLiquid(Substance liquid)
        {
            liquid.Gradient.colorKeys=new[]{
                new GradientColorKey(new Color32(211,235,255,255),0f),
                new GradientColorKey(new Color32(156,207,250,255),.22f),
                new GradientColorKey(Tint(1),.54f),
                new GradientColorKey(new Color32(111,130,211,255),.84f),
                new GradientColorKey(new Color32(93,104,187,255),1f)
            };
            AccessTools.Field(typeof(Substance),"usesCaustics")?.SetValue(liquid,true);
        }
    }

    [HarmonyPatch(typeof(GroundRenderer),"InitOpaqueMaterial")]
    internal static class NitrogenIceSurface
    {
        static Texture2D ice;
        static void Postfix(Material material,Element element)
        {
            if(element.id!=NitrogenSurface.Ice)return;
            try{
                if(ice==null){
                    ice=ValleyArt.Load("NitrogenIce.png");
                    ice.wrapMode=TextureWrapMode.Mirror;
                }
                // GroundRenderer derives the edge and backwall passes from this copy.
                material.mainTexture=ice;
                material.SetColor("_Color",Color.white);
                material.SetColor("_ColourTint",Color.white);
            }
            catch(Exception e){Debug.LogWarning("[PuddingSlimes] Nitrogen ice: "+e.Message);}
        }
    }

    [HarmonyPatch(typeof(PropertyTextures),"UpdateTextureThreaded")]
    internal static class NitrogenCloud
    {
        // Smooth, periodic fields in world coordinates. No per-cell allocations or random flicker.
        static readonly Color32[] mist=MakeMist();
        static readonly Color32[] ammoniaMist=AmmoniaMatter.MakeMist();
        static Color32[] MakeMist()
        {
            var map=new Color32[64*64];
            var basis=NitrogenSurface.Tint(2);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                double u=x*Math.PI/32, v=y*Math.PI/32;
                double curl=Math.Sin(3*u+2*v)+.55*Math.Cos(5*v-u);
                double w=.49*Math.Sin(4*u+5*v+curl)+.32*Math.Cos(7*v-2*u+curl)+.19*Math.Sin(9*u-8*v+2*curl);
                map[y*64+x]=new Color32((byte)(basis.r+14*w),(byte)(basis.g+22*w),(byte)(basis.b+13*w),255);
            }
            return map;
        }

        // Called after the native workers finish, before the region is unlocked.
        static void Postfix(PropertyTextures __instance,TextureRegion texture_region,int x0,int y0,int x1,int y1)
        {
            if(texture_region.bytesPerPixel!=4 || texture_region.buffer==null ||
                texture_region.buffer!=__instance.textureBuffers[(int)PropertyTextures.Property.GasColour])return;
            var gas=VentMatter.Nitrogen;
            for(int y=y0;y<=y1;y++){
                int row=(y&63)<<6;
                for(int x=x0;x<=x1;x++){
                    int cell=Grid.XYToCell(x,y);
                    if(!Grid.IsActiveWorld(cell))continue;
                    var id=Grid.Element[cell].id;
                    if(id!=gas && id!=AmmoniaMatter.Vapor)continue;
                    Color32 c=(id==gas ? mist : ammoniaMist)[row+(x&63)];
                    texture_region.SetBytes(x,y,c.r,c.g,c.b,255);
                }
            }
        }
    }
}
