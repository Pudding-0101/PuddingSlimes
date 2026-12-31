using System;
using System.Collections.Generic;
using System.IO;
using ElementData;
using HarmonyLib;

using UnityEngine;

namespace Pudding.Slimes
{
    internal static class Gelstone
    {
        const string Key="STRINGS.ELEMENTS.PUDDINGGELSTONE.";
        internal static readonly SimHashes Id=(SimHashes)Hash.SDBMLower(Dewdrop.Rock);
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags)
        {
            var title=SlimeText.Pick("凝胶岩","Gelstone");
            Strings.Add(Key+"NAME",title);
            Strings.Add(Key+"DESC",SlimeText.Pick("史莱姆凝胶与细砂沉积形成的蓝绿色矿岩，薄层能透过光线。常见于凝露星的池床和泥土夹层。",
                "A translucent mineral formed from layers of Slime Gel and fine sand. It lines the freshwater pools of Dewdrop."));
            tags[Id]=TagManager.Create(Dewdrop.Rock,title);
            if(table.GetSubstance(Id)!=null)return;
            var stone=table.GetSubstance(SimHashes.IgneousRock);
            var tint=new Color32(62,203,186,187);
            var solid=new Color32(62,203,186,255);
            var mat=stone.material;
            table.GetList().Add(ModUtil.CreateSubstance(Dewdrop.Rock,Element.State.Solid,stone.anim,mat,tint,solid,solid));
        }
        internal static ElementEntry Entry()=>new ElementEntry {
            elementId=Dewdrop.Rock,localizationID=Key+"NAME",description=Key+"DESC",dlcId="",
            state=Element.State.Solid,materialCategory="BuildableRaw",tags=new[]{"BuildableAny","Plumbable"},
            specificHeatCapacity=.91f,thermalConductivity=1.1f,
            solidSurfaceAreaMultiplier=1,liquidSurfaceAreaMultiplier=1,gasSurfaceAreaMultiplier=1,
            highTemp=1483f,highTempTransitionTarget="Magma",
            defaultTemperature=296.15f,defaultMass=600,maxMass=1840,
            strength=1f,hardness=25,molarMass=50,lightAbsorptionFactor=.35f,radiationAbsorptionFactor=.6f,buildMenuSort=6
        };
    }

    // Texture and colour are independently sampled by the original backwall and gas shaders.
    [HarmonyPatch(typeof(TerrainBG),"OnSpawn")]
    internal static class ValleyArt
    {
        internal static TerrainBG renderer;
        static Texture2DArray bank;
        static System.Action restore;
        static Func<bool> current;
        static int slot=-1,bankLimit=-1;
        internal static Texture2D Load(string file)
        {
            var bytes=File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(PrincessCinema.DirectoryPath),file));
            var tex=new Texture2D(2,2,TextureFormat.RGB24,true);
            if(!ImageConversion.LoadImage(tex,bytes,true))
            {
                UnityEngine.Object.Destroy(tex);
                throw new InvalidDataException(file);
            }
            tex.wrapMode=TextureWrapMode.Repeat;
            tex.name=file;
            return tex;
        }

        static void Postfix(TerrainBG __instance)
        {
            renderer=__instance;
            ValleyWatch.Reset();
            var zones=World.Instance?.zoneRenderData;
            if(zones!=null && zones.worldZoneTypes!=null && Dewdrop.IsHome(ClusterManager.Instance?.activeWorld?.worldName))
                zones.OnActiveWorldChanged();
        }

        internal static bool Intact(Texture2DArray array)
        {
            return array!=null && array==bank && bankLimit==ValeAtlas.ActiveLimit(array) &&
                (current==null || current());
        }

        internal static int Layer(int[] mapping)
        {
            if(renderer==null || mapping==null)return -1;
            var array=renderer.backgroundMaterial.GetTexture("images") as Texture2DArray;
            if(restore!=null){
                if(Array.IndexOf(mapping,slot)<0 && Intact(array))return slot;
                ReleaseLayer();
            }
            if(array==null || array.format!=TextureFormat.DXT1 || array.width!=array.height)return -1;
            int free=-1;
            for(int i=19;i<Math.Min(255,array.depth);i++)
                if(Array.IndexOf(mapping,i)<0){free=i;break;}
            if(free<0)return -1;
            restore=ValeAtlas.Install(array,free,Path.Combine(Path.GetDirectoryName(PrincessCinema.DirectoryPath),"SlimeVale.bc1"),out current);
            if(restore==null)return -1; // Keep the native background and apply only the zone tint.
            bank=array;
            bankLimit=ValeAtlas.ActiveLimit(array);
            slot=free;
            Debug.Log("[PuddingSlimes] Slime Vale background layer "+slot);
            return slot;
        }

        static void ReleaseLayer()
        {
            try{restore?.Invoke();}
            catch(Exception e){Debug.LogWarning("[PuddingSlimes] Vale restore: "+e.Message);}
            finally{restore=null;current=null;bank=null;slot=bankLimit=-1;}
        }
        internal static void Release()
        {
            ReleaseLayer();
            renderer=null;
        }
    }
    [HarmonyPatch(typeof(TerrainBG),"OnCleanUp")]
    internal static class ValleyCleanup
    {
        static void Prefix(){ValleyWatch.Reset();ValleyArt.Release();}
    }

    // Asset eviction does not send an active-world event. Check the bound
    // layer occasionally; rebuild the zone map only on a lost binding.
    [HarmonyPatch(typeof(TerrainBG),"LateUpdate")]
    internal static class ValleyWatch
    {
        static WorldContainer bound;
        static Texture2D index,colour;
        static bool custom;
        static int countdown,retries;
        internal static void Reset()
        {
            bound=null;index=colour=null;
            custom=false;countdown=retries=0;
        }
        internal static void Bound(WorldContainer world,Texture2D map,Texture2D tint,bool installed)
        {
            if(bound!=world || installed)retries=0;
            bound=world;index=map;colour=tint;custom=installed;
        }
        static void Prefix(TerrainBG __instance)
        {
            if(__instance!=ValleyArt.renderer || --countdown>0)return;
            countdown=60;
            try{
                var world=ClusterManager.Instance?.activeWorld;
                if(world==null || !Dewdrop.IsHome(world.worldName)){bound=null;return;}
                var zones=World.Instance?.zoneRenderData;
                if(zones?.worldZoneTypes==null || __instance.backgroundMaterial==null)return;
                if(bound==world && index!=null && colour!=null){
                    if(Shader.GetGlobalTexture("_WorldZoneIndexTex")==null)Shader.SetGlobalTexture("_WorldZoneIndexTex",index);
                    if(Shader.GetGlobalTexture("_WorldZoneTex")==null)Shader.SetGlobalTexture("_WorldZoneTex",colour);
                    if(custom && ValleyArt.Intact(__instance.backgroundMaterial.GetTexture("images") as Texture2DArray))return;
                }else if(bound!=world){
                    bound=world;retries=0;custom=false;
                }
                if(retries>=3)return;
                retries++;
                // Regenerate native indices first, so even a failed re-upload
                // cannot leave the biome pointing at a blank array slice.
                zones.OnActiveWorldChanged();
            }catch(Exception e){
                if(retries<3)Debug.LogWarning("[PuddingSlimes] Vale refresh: "+e.Message);
                retries=3;
            }
        }
    }

    [HarmonyPatch(typeof(SubworldZoneRenderData),"OnActiveWorldChanged")]
    internal static class ValleyTint
    {
        static void Postfix(Texture2D ___indexTex,Texture2D ___colourTex,int[] ___zoneTextureArrayIndices)
        {
            var world=ClusterManager.Instance?.activeWorld;
            if(world==null || !Dewdrop.IsHome(world.worldName) || ___indexTex==null || ___colourTex==null)return;
            try
            {
                int layer=-1;
                try{layer=ValleyArt.Layer(___zoneTextureArrayIndices);}
                catch(Exception ex){Debug.LogWarning("[PuddingSlimes] Vale layer: "+ex.Message);}
                var index=___indexTex.GetRawTextureData();
                var rgb=___colourTex.GetRawTextureData();
                var o=world.WorldOffset;
                if(!Dewdrop.Tint(index,rgb,Grid.WidthInCells,o.x,o.y,world.Width,world.Height,layer))return;
                if(layer>=0){___indexTex.LoadRawTextureData(index);___indexTex.Apply();}
                ___colourTex.LoadRawTextureData(rgb);
                ___colourTex.Apply();
                ValleyWatch.Bound(world,___indexTex,___colourTex,layer>=0);
            }
            catch(Exception e){Debug.LogWarning("[PuddingSlimes] Slime Vale backdrop: "+e.Message);}
        }
    }

    [HarmonyPatch(typeof(GroundRenderer),"InitOpaqueMaterial")]
    internal static class RockSurface
    {
        static Texture2D rock,fluorite,gelSoil;
        static void Postfix(Material material, Element element)
        {
            if(element.id==Chemistry.ValeSoil.SoilHash && material!=null && material!=element.substance.material){
                if(gelSoil==null)gelSoil=ValleyArt.Load("PuddingGelSoil.png");
                material.mainTexture=gelSoil;
                material.SetColor("_Color",Color.white);
                material.SetColor("_ColourTint",Color.white);
                return;
            }
            if(element.id==(SimHashes)Hash.SDBMLower(SlimeField.Fluorite)){
                if(fluorite==null)fluorite=ValleyArt.Load("Fluorite.png");
                material.mainTexture=fluorite;
                material.SetColor("_Color",Color.white);
                material.SetColor("_ColourTint",Color.white);
                return;
            }
            if(element.id==DewMaterials.Crust){
                try{DewMaterials.Texture(material,element.id);}
                catch(Exception ex){Debug.LogWarning("[PuddingSlimes] Frosting Stone texture: "+ex.Message);}
                return;
            }
            if(element.id!=Gelstone.Id)return;
            try
            {
                if(rock==null)rock=ValleyArt.Load("Gelstone.png");
                material.mainTexture=rock;
                material.SetColor("_Color",new Color(.92f,1f,1f,.81f));
                material.SetColor("_ColourTint",new Color(.95f,1f,.99f,.89f));
                material.SetColor("_CrackedColor",new Color(.2f,.55f,.52f,1f));
                material.SetInt("_SrcAlpha",5);
                material.SetInt("_DstAlpha",10);
                material.renderQueue=RenderQueues.WorldTransparent;
            }
            catch(Exception e){Debug.LogWarning("[PuddingSlimes] Gelstone texture: "+e.Message);}
        }
    }
}
