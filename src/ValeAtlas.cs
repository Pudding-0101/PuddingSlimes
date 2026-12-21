using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static class ValeAtlas
    {
        private delegate Span<byte> Pixels();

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

        internal static System.Action Install(Texture2DArray array,int slot,string path)
        {
            var bytes=File.ReadAllBytes(path);
            if(bytes.Length!=699064 || array.width!=1024 || array.height!=1024 || array.mipmapCount!=11)
                throw new InvalidDataException("Vale DXT1 layout");
            var getter=AccessTools.Method(typeof(Texture2DArray),"get_Data");
            if(getter!=null && getter.ReturnType.FullName=="OniMoono.Engine.Rendering.Texture2DArrayNative")
            {
                var data=getter.Invoke(array,null);
                int depth=array.depth;
                var old=Swap(data,depth,slot,bytes);
                return ()=>{if(array!=null)Swap(data,depth,slot,old);};
            }
            var copy=typeof(Graphics).GetMethod("CopyTexture",new[]{typeof(Texture),typeof(int),typeof(Texture),typeof(int)});
            if(copy==null)throw new MissingMethodException("CopyTexture");
            var previous=new Texture2D(1024,1024,TextureFormat.DXT1,true);
            var input=new Texture2D(1024,1024,TextureFormat.DXT1,true);
            try
            {
                input.LoadRawTextureData(bytes);
                input.Apply(false,true);
                copy.Invoke(null,new object[]{array,slot,previous,0});
                copy.Invoke(null,new object[]{input,0,array,slot});
                return ()=>{
                    try{if(array!=null)copy.Invoke(null,new object[]{previous,0,array,slot});}
                    finally{UnityEngine.Object.Destroy(previous);}
                };
            }
            catch{UnityEngine.Object.Destroy(previous);throw;}
            finally{UnityEngine.Object.Destroy(input);}
        }
    }
}
