using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class BionicCargo
    {
        // An explicit player sweep remains independent of automatic collection.
        // The same check runs on dispatch, while walking and at contact.
        internal bool CanTake(Pickupable p,int here)=>SweepMass(p,here)>0;
        internal float SweepMass(Pickupable p,int here)
        {
            if(p==null || p.wasAbsorbed || p.storage!=null || !p.gameObject.activeInHierarchy)return 0;
            var item=p.gameObject;
            bool marked=item.HasTag(GameTags.Garbage) && !item.HasTag(GameTags.Egg);
            var post=leash.Home;
            if(!marked && (post==null || !post.Collects(item.PrefabID())))return 0;
            if(leash.TakenByOther(p) || (p.targetWorkable!=null && !ReferenceEquals(p.targetWorkable,p)) ||
                item.HasTag(GameTags.Stored) || item.HasTag(GameTags.StoredPrivate) || item.HasTag(GameTags.Equipped) ||
                item.HasTag(GameTags.Creature) || item.HasTag(GameTags.Creatures.ReservedByCreature) ||
                item.HasTag(GameTags.MarkedForMove) || p.GetComponent<BionicSlots>()!=null)return 0;
            int there=Grid.PosToCell(item);
            if(!Grid.IsValidCell(there) || !Grid.AreCellsInSameWorld(here,there) ||
                Grid.Solid[there] || !leash.InReach(there))return 0;
            int w=Grid.WidthInCells,x=here%w,y=here/w,u=there%w,v=there/w;
            if(Mathf.Abs(x-u)+Mathf.Abs(y-v)>2 || !Grid.FastTestLineOfSightSolid(x,y,u,v))return 0;
            float mass=p.PrimaryElement.Mass,free=FreeCapacity();
            if(!marked)free=Mathf.Min(free,post.FreeCargo-Carried);
            if(!(mass>0 && free>0))return 0;
            if(mass<=free)return mass;
            if(marked || p.OnTake==null)return 0;
            float unit=p.PrimaryElement.MassPerUnit;
            return unit==1f ? free : unit>0 ? (int)(free/unit)*unit : 0;
        }

        internal Pickupable SweepPortion(Pickupable p,float kg)
        {
            if(!(kg>0))return null;
            if(kg>=p.PrimaryElement.Mass)return p;
            var part=p.OnTake==null?null:p.Take(kg);
            return part!=null && !part.wasAbsorbed && part.storage==null &&
                part.PrimaryElement.Mass>0 && part.PrimaryElement.Mass<=kg+.0001f ? part : null;
        }
    }
}
