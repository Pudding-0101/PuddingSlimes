using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // ONI enumerates only released DLC at the top and physical directories beneath
    // those roots. Keep its buttons and file browser intact outside our own branch.
    [HarmonyPatch(typeof(PasteBaseTemplateScreen),nameof(PasteBaseTemplateScreen.RefreshStampButtons))]
    internal static class SlimeDebugMenu
    {
        internal static bool Owns(string path)=>path==SlimeDebugTemplates.Root ||
            (path!=null && path.StartsWith(SlimeDebugTemplates.Root+"/",StringComparison.Ordinal));

        static bool Prefix(PasteBaseTemplateScreen __instance,string ___m_CurrentDirectory,
            List<GameObject> ___m_template_buttons)
        {
            string path=___m_CurrentDirectory;
            if(!Owns(path))return true;
            var screen=__instance;
            foreach(var old in ___m_template_buttons)UnityEngine.Object.Destroy(old);
            ___m_template_buttons.Clear();
            screen.button_directory_up.isInteractable=true;
            if(path==SlimeDebugTemplates.Root){
                screen.directory_path_text.text="Slime";
                foreach(string folder in SlimeDebugTemplates.Folders)
                    Button(screen,___m_template_buttons,true,SlimeDebugTemplates.Caption(folder),
                        ()=>Open(screen,path+"/"+folder));
            }else{
                string folder=path.Substring(SlimeDebugTemplates.Root.Length+1);
                screen.directory_path_text.text="Slime / "+SlimeDebugTemplates.Caption(folder);
                foreach(var entry in SlimeDebugTemplates.List(folder,TemplateCache.GetTemplate))
                    Button(screen,___m_template_buttons,false,entry.Label,()=>Paste(entry));
            }
            return false;
        }

        static void Postfix(PasteBaseTemplateScreen __instance,string ___m_CurrentDirectory,
            string ___NO_DIRECTORY,List<GameObject> ___m_template_buttons)
        {
            if(___m_CurrentDirectory==___NO_DIRECTORY)
                Button(__instance,___m_template_buttons,true,"Slime",()=>Open(__instance,SlimeDebugTemplates.Root));
        }

        static void Button(PasteBaseTemplateScreen screen,List<GameObject> buttons,bool directory,string text,System.Action click)
        {
            var prefab=directory?screen.prefab_directory_button:screen.prefab_paste_button;
            var button=Util.KInstantiateUI(prefab,screen.button_list_container,force_active:true);
            button.GetComponent<KButton>().onClick+=()=>click();
            button.GetComponentInChildren<LocText>().text=text;
            buttons.Add(button);
        }

        static void Open(PasteBaseTemplateScreen screen,string path)
        {
            AccessTools.Field(typeof(PasteBaseTemplateScreen),"m_CurrentDirectory").SetValue(screen,path);
            screen.RefreshStampButtons();
        }

        static void Paste(SlimeDebugTemplates.Entry entry)
        {
            var stamp=entry.Create();
            if(stamp?.cells==null || stamp.cells.Count==0){
                Debug.LogWarning("[PuddingSlimes] Missing debug template "+entry.Key);
                return;
            }
            DebugTool.Instance.DeactivateTool();
            var selection=DebugBaseTemplateButton.Instance;
            selection.ClearSelection();
            // Use an independent save name. A debug edit must not overwrite a source template.
            selection.nameField.text="pudding_debug_"+entry.Key.Replace('/','_');
            StampTool.Instance.Activate(stamp,SelectAffected:true);
        }
    }

    [HarmonyPatch(typeof(PasteBaseTemplateScreen),"UpDirectory")]
    internal static class SlimeDebugBack
    {
        static bool Prefix(PasteBaseTemplateScreen __instance,ref string ___m_CurrentDirectory,string ___NO_DIRECTORY)
        {
            if(!SlimeDebugMenu.Owns(___m_CurrentDirectory))return true;
            ___m_CurrentDirectory=___m_CurrentDirectory==SlimeDebugTemplates.Root?___NO_DIRECTORY:SlimeDebugTemplates.Root;
            __instance.RefreshStampButtons();
            return false;
        }
    }
}
