using KSerialization;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // Legacy saves and discharges pending the next safe simulation tick.
        [Serialize] private bool popCharged;
        internal bool PopCharged => species==Species.ChargedPop || (popCharged && species?.Key=="Pop");

        // The native brain registry clears its callbacks on scene unload.
        // Brain.OnSpawn may precede SlimeLife.OnSpawn, so identify both ages by prefab.
        sealed class PopTargets
        {
            static readonly ConditionalWeakTable<Game,PopTargets> games=new ConditionalWeakTable<Game,PopTargets>();
            internal static List<SlimeLife> Current=>games.GetOrCreateValue(Game.Instance).targets;
            readonly List<SlimeLife> targets=new List<SlimeLife>();
            public PopTargets(){
                Components.Brains.OnAdd+=Add;
                Components.Brains.OnRemove+=Remove;
                foreach(var brain in Components.Brains.Items)Add(brain);
            }
            static bool Ordinary(KMonoBehaviour brain){
                if(!brain)return false;
                string id=brain.gameObject.PrefabID().Name;
                return id=="PuddingPopSlime" || id=="PuddingPopSlimeBaby";
            }
            void Add(KMonoBehaviour brain){
                if(Ordinary(brain) && brain.TryGetComponent<SlimeLife>(out var life))targets.Add(life);
            }
            void Remove(KMonoBehaviour brain){
                if(Ordinary(brain) && brain.TryGetComponent<SlimeLife>(out var life))targets.Remove(life);
            }
        }

        internal static int ChargeNearbyPops(int center)
        {
            int converted=0;
            // Positions, walls and eligibility remain live until the rising edge.
            foreach(var target in PopTargets.Current){
                if(!target || !target.gameObject.activeInHierarchy || target.species?.Key!="Pop" ||
                    target.popCharged || target.Held || target.deathStarted || target.paid ||
                    target.gameObject.HasTag(GameTags.Dead) || target.gameObject.HasTag(GameTags.Dying))continue;
                int c=Grid.PosToCell(target.gameObject);
                if(!StaticCharge.Reaches(center,c))continue;
                target.popCharged=true;
                converted++;
                LightningEffects.Connect(center,target.gameObject,target.baby);
            }
            return converted;
        }

    }
}
