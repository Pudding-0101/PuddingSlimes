using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class ValeAtlas
    {
        private delegate Span<byte> Pixels();
        // Moono provides a native array instead of Unity's optional mip-limit API.
        static readonly System.Reflection.PropertyInfo arrayLimit=typeof(Texture2DArray).GetProperty("activeMipmapLimit");
        internal static int ActiveLimit(Texture2DArray array)=>arrayLimit==null?-1:(int)arrayLimit.GetValue(array,null);

        // Moono exposes a managed span for the complete array, with all mips stored per slice.
        internal static byte[] Swap(object data,int depth,int slot,byte[] packed)
        {
            var type=data.GetType();
            long stride=(long)AccessTools.Method(type,"get_SliceSize").Invoke(data,null);
            if(slot<0 || slot>=depth || stride!=packed.Length)throw new InvalidDataException("Vale slice size");
            var changed=AccessTools.Method(type,"ContentChanged",Type.EmptyTypes);
            if(changed==null)throw new MissingMethodException("ContentChanged");
            var memory=AccessTools.Method(type,"get_Memory").Invoke(data,null);
            var pixels=(Pixels)Delegate.CreateDelegate(typeof(Pixels),memory,AccessTools.Method(memory.GetType(),"get_Span"));
            var all=pixels();
            if(all.Length!=stride*depth)throw new InvalidDataException("Vale array size");
            var slice=all.Slice(checked(slot*packed.Length),packed.Length);
            var backup=slice.ToArray();
            new Span<byte>(packed).CopyTo(slice);
            try{changed.Invoke(data,null);}
            catch{new Span<byte>(backup).CopyTo(slice);throw;}
            finally{GC.KeepAlive(memory);}
            return backup;
        }

        // Moono can reload a persistent texture in place. Never retain the old
        // native span or PixelMemory across frames. get_Texels is read-only,
        // whereas get_Memory marks the texture dirty even for a read.
        static Func<bool> Monitor(Texture2DArray array,object data,int slot,byte[] packed)
        {
            var type=data.GetType();
            var unloaded=AccessTools.Method(type,"get_Unloaded");
            var read=AccessTools.Method(type,"get_Texels") ?? AccessTools.Method(type,"get_Memory");
            var span=AccessTools.Method(read.ReturnType,"get_Span");
            int start=checked(slot*packed.Length),length=checked(array.depth*packed.Length);
            return ()=>{
                if(array==null || (unloaded!=null && (bool)unloaded.Invoke(data,null)))return false;
                var memory=read.Invoke(data,null);
                if(memory==null)return false;
                try{
                    var bytes=((Pixels)Delegate.CreateDelegate(typeof(Pixels),memory,span))();
                    return bytes.Length==length && bytes.Slice(start,packed.Length).SequenceEqual(packed);
                }finally{GC.KeepAlive(memory);}
            };
        }

        internal static System.Action Install(Texture2DArray array,int slot,string path,out Func<bool> current)
        {
            current=null;
            var bytes=File.ReadAllBytes(path);
            if(bytes.Length!=699064 || array.width!=1024 || array.height!=1024 || array.mipmapCount!=11 ||
               array.format!=TextureFormat.DXT1 || slot<0 || slot>=array.depth)
                throw new InvalidDataException("Vale DXT1 layout");
            var getter=AccessTools.Method(typeof(Texture2DArray),"get_Data");
            if(getter!=null && getter.ReturnType.FullName=="OniMoono.Engine.Rendering.Texture2DArrayNative")
            {
                var data=getter.Invoke(array,null);
                int depth=array.depth;
                var intact=Monitor(array,data,slot,bytes);
                var old=Swap(data,depth,slot,bytes);
                if(!intact())throw new InvalidDataException("Vale layer readback");
                current=intact;
                // Don't restore an old snapshot over a newly loaded array.
                return ()=>{if(intact())Swap(data,depth,slot,old);};
            }
            return InstallUnity(array,slot,bytes);
        }

        static System.Action InstallUnity(Texture2DArray array,int slot,byte[] bytes)
        {
            // A script-created Texture2D normally ignores quality limits. Mirror the imported
            // bank's policy and group for BOTH directions, without changing the shared bank.
            int limit=ActiveLimit(array);
            var tex=typeof(Texture2D);
            var descriptor=tex.Assembly.GetType("UnityEngine.MipmapLimitDescriptor");
            var textureLimit=tex.GetProperty("activeMipmapLimit");
            var copy=typeof(Graphics).GetMethod("CopyTexture",new[]{typeof(Texture),typeof(int),typeof(Texture),typeof(int)});
            if(limit<0 || descriptor==null || textureLimit==null || copy==null)return null;
            var ctor=tex.GetConstructor(new[]{typeof(int),typeof(int),typeof(TextureFormat),
                typeof(int),typeof(bool),typeof(bool),descriptor});
            if(ctor==null)return null;
            string group=typeof(Texture2DArray).GetProperty("mipmapLimitGroup")?.GetValue(array,null) as string;
            var policy=Activator.CreateInstance(descriptor,new object[]{limit>0,limit>0?group:null});
            bool linear=typeof(Texture).GetProperty("isDataSRGB")?.GetValue(array,null) is bool srgb && !srgb;
            Texture2D Create()=> (Texture2D)ctor.Invoke(new object[]{array.width,array.height,array.format,
                array.mipmapCount,linear,false,policy});
            bool Matches(Texture2D t)=>array!=null && t!=null && ActiveLimit(array)==limit &&
                (int)textureLimit.GetValue(t,null)==limit && t.mipmapCount==array.mipmapCount && t.format==array.format;
            Texture2D previous=null,input=null;
            bool installed=false;
            try
            {
                previous=Create();
                input=Create();
                // Keep the GPU snapshot fixed even if the user changes quality before cleanup.
                previous.Apply(false,true);
                input.LoadRawTextureData(bytes);
                input.Apply(false,true);
                // Unity can log invalid copies without throwing. Never submit a mismatched pair.
                if(!Matches(previous) || !Matches(input))return null;
                copy.Invoke(null,new object[]{array,slot,previous,0});
                if(!Matches(input))return null;
                copy.Invoke(null,new object[]{input,0,array,slot});
                installed=true;
                return ()=>{
                    try{if(Matches(previous))copy.Invoke(null,new object[]{previous,0,array,slot});}
                    finally{if(previous!=null)UnityEngine.Object.Destroy(previous);previous=null;}
                };
            }
            finally
            {
                if(input!=null)UnityEngine.Object.Destroy(input);
                if(!installed && previous!=null)UnityEngine.Object.Destroy(previous);
            }
        }
    }
}
