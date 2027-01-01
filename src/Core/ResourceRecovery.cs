using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Steam can move a mod after its DLL has loaded. Never redirect writes,
    // other mods, local installs or the game's global content path.
    internal static class ResourceRecovery
    {
        const string WorkshopId="3860300081";
        static string primary,version,alternate;
        static bool steam,queried;
        internal static void Initialize(KMod.Mod mod)
        {
            primary=mod.ContentPath;
            version=mod.packagedModInfo?.version;
            steam=mod.label.distribution_platform==KMod.Label.DistributionPlatform.Steam &&
                mod.label.id==WorkshopId && mod.staticID=="Pudding.Slimes";
            alternate=null;queried=false;
        }

        internal static bool Compatible(string dir,string expected)
        {
            if(string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(expected))return false;
            bool Field(string file,string key,string value){
                string path=Path.Combine(dir,file);
                if(!File.Exists(path))return false;
                foreach(string line in File.ReadLines(path))
                    if(line.StartsWith(key+":",StringComparison.Ordinal))
                        return line.Substring(key.Length+1).Trim().Trim('"','\'')==value;
                return false;
            }
            return Field("mod.yaml","staticID","Pudding.Slimes") && Field("mod_info.yaml","version",expected);
        }

        static string Alternate()
        {
            if(!steam || queried)return alternate;
            queried=true;
            try{
                var folders=new List<string>();
                try{
                    var ugc=AccessTools.TypeByName("Steamworks.SteamUGC");
                    var info=ugc?.GetMethod("GetItemInstallInfo");
                    if(info!=null){
                        var id=Activator.CreateInstance(info.GetParameters()[0].ParameterType,ulong.Parse(WorkshopId));
                        object[] args={id,0UL,null,4096u,0u};
                        if((bool)info.Invoke(null,args))folders.Add((string)args[2]);
                    }
                }catch(Exception){ /* The game library may still be available. */ }
                var apps=System.IO.Directory.GetParent(Application.dataPath)?.Parent?.Parent;
                if(apps!=null)folders.Add(Path.Combine(apps.FullName,"workshop","content","457140",WorkshopId));
                foreach(var dir in folders){
                    if(!Compatible(dir,version))continue;
                    alternate=dir;
                    Debug.Log("[PuddingSlimes] Using matching Steam Workshop resources: "+dir);
                    break;
                }
            }catch(Exception ex){Debug.LogWarning("[PuddingSlimes] Workshop lookup: "+ex.Message);}
            return alternate;
        }

        internal static string Image(string folder,string file)
        {
            string path=Path.Combine(primary,folder,file);
            if(File.Exists(path))return path;
            var dir=Alternate();
            return dir==null?path:Path.Combine(dir,folder,file);
        }

        // Substitute only the path consumed by the game's own animation loader.
        internal static string AnimationRoot(string path)
        {
            if(!steam || path!=primary || System.IO.Directory.Exists(Path.Combine(path,"anim","assets")))return path;
            var dir=Alternate();
            return dir!=null && System.IO.Directory.Exists(Path.Combine(dir,"anim","assets"))?dir:path;
        }

        internal static bool BankName(string name)
        {
            if(name==null || !name.StartsWith("pudding_",StringComparison.Ordinal) ||
                !name.EndsWith("_kanim",StringComparison.Ordinal))return false;
            foreach(char c in name)if(c!='_' && !char.IsLetterOrDigit(c))return false;
            return true;
        }

        internal static string Atlas(string root,string bank,byte[] build)
        {
            if(root==null || build==null || build.Length==0 || !BankName(bank))return null;
            string id=bank.Substring(0,bank.Length-6);
            string prefix=Path.Combine(root,"anim","assets",id,id);
            string image=prefix+"_0.png",table=prefix+"_build.bytes";
            if(!File.Exists(image) || !File.Exists(table) ||
                !File.ReadAllBytes(table).SequenceEqual(build))return null;
            return image;
        }
        internal static bool Restore(KAnimFile file)
        {
            var data=file.mod;
            if(data==null || data.textures==null || data.textures.Count>1 ||
                (data.textures.Count==1 && data.textures[0]!=null) || !BankName(file.name))return false;
            Texture2D texture=null;
            try{
                string path=Atlas(primary,file.name,data.build) ?? Atlas(Alternate(),file.name,data.build);
                if(path==null)throw new FileNotFoundException("No matching atlas and BILD");
                var bytes=File.ReadAllBytes(path);
                texture=new Texture2D(2,2);
                if(!ImageConversion.LoadImage(texture,bytes,false))throw new InvalidDataException("Invalid atlas");
                if(data.textures.Count==0)data.textures.Add(texture);
                else data.textures[0]=texture;
                return true;
            }catch(Exception ex){
                if(texture!=null)UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("[PuddingSlimes] Cannot restore "+file.name+": "+ex.Message);
                return false;
            }
        }
    }

    [HarmonyPatch(typeof(KMod.Mod),"LoadAnimation")]
    internal static class WorkshopAnimationPath
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter=AccessTools.PropertyGetter(typeof(KMod.Mod),"ContentPath");
            var resolve=AccessTools.Method(typeof(ResourceRecovery),"AnimationRoot");
            foreach(var op in instructions){
                yield return op;
                if(op.Calls(getter))yield return new CodeInstruction(OpCodes.Call,resolve);
            }
        }
    }

    [HarmonyPatch(typeof(KAnimGroupFile),"Load")]
    internal static class MissingSlimeAtlases
    {
        [HarmonyPriority(Priority.First)]
        static void Prefix(KAnimGroupFile __instance)
        {
            int restored=0;
            foreach(var group in __instance.GetData())
                foreach(var file in group.animFiles)
                    if(file!=null && ResourceRecovery.Restore(file))restored++;
            if(restored>0)Debug.Log("[PuddingSlimes] Restored "+restored+" animation atlases before build parsing");
        }
    }
}
