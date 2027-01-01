using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    internal static class MoreFoodDrinks
    {
        const string FileName="PuddingDrinks.yaml";
        static string config;
        static Func<GameObject,float,float,bool> settle;

        // Called once after both mods have loaded, before the Db.Initialize postfix
        // that resets their drink registry, loads YAML and builds effects in order.
        internal static void Install(Harmony harmony,string directory)
        {
            try {
                foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()){
                    if(assembly.IsDynamic)continue;
                    var loader=assembly.GetType("MoreFood_KFC.DrinkYamlLoader");
                    if(loader==null)continue;
                    const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
                    var collect=loader.GetMethod("CollectFiles",flags,null,new[]{typeof(string)},null);
                    config=Path.Combine(directory,FileName);
                    if(collect==null || collect.ReturnType!=typeof(List<string>) || !File.Exists(config)){
                        Debug.LogWarning("[PuddingSlimes] MoreFood drink loader or YAML unavailable");
                        return;
                    }
                    harmony.Patch(collect,postfix:new HarmonyMethod(typeof(MoreFoodDrinks),nameof(Append)));
                    var apply=assembly.GetType("MoreFood_KFC.HydrationSettlement")?.GetMethod("Apply",flags,null,
                        new[]{typeof(GameObject),typeof(float),typeof(float)},null);
                    if(apply!=null && apply.ReturnType==typeof(bool))
                        settle=(Func<GameObject,float,float,bool>)Delegate.CreateDelegate(typeof(Func<GameObject,float,float,bool>),apply);
                    return;
                }
            } catch(Exception e){Debug.LogWarning("[PuddingSlimes] MoreFood drinks: "+e.Message);}
        }

        static void Append(List<string> __result)
        {
            if(__result==null)return;
            foreach(var path in __result)
                if(string.Equals(Path.GetFileName(path),FileName,StringComparison.OrdinalIgnoreCase))return;
            __result.Add(config);
        }

        // Never expose cellar stock as loose drinks. The tavern owns serving and buffs.
        internal static void Served(GameObject worker,float kg)
        {
            if(settle==null)return;
            try {settle(worker,30f,kg);}
            catch(Exception e){
                settle=null;
                Debug.LogWarning("[PuddingSlimes] MoreFood tavern hydration disabled: "+e.Message);
            }
        }
    }
}
