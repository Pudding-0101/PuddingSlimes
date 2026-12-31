using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pudding.Slimes
{
    // One queue per game event. Retire each item's inventory before any receiver sees it.
    internal sealed class BlastWorld
    {
        readonly HashSet<int> scanned=new HashSet<int>(),dug=new HashSet<int>();
        readonly HashSet<int> debited=new HashSet<int>(),seen=new HashSet<int>();
        FlightCells<BlastFlight> flights;
        // Reuse scratch space within this chain only. A nested event owns its own buffers.
        readonly HashSet<int> area=new HashSet<int>();
        readonly List<GameObject> buildings=new List<GameObject>();
        readonly List<int> terrain=new List<int>();
        readonly List<Health> actors=new List<Health>();
        readonly List<GameObject> inventory=new List<GameObject>();
        readonly HashSet<int> scannedStores=new HashSet<int>();
        readonly Queue<KeyValuePair<int,float>> todo=new Queue<KeyValuePair<int,float>>();
        readonly int hard=ElementLoader.FindElementByHash(SimHashes.Obsidian).hardness;
        internal static void StartTnt(int cell,float kg)
        {
            if(!(kg>0) || !Grid.IsWorldValidCell(cell))return;
            var world=new BlastWorld();
            world.Scan(cell,kg);
            world.Drain();
        }
        internal static void StartPop(int cell,bool charged,bool happy,GameObject owner)
        {
            if(!Grid.IsWorldValidCell(cell))return;
            BlastEvents.PublishPop(cell,charged);
            var origin=charged?BlastOrigin.ChargedPop:BlastOrigin.Pop;
            if(happy)
            {
                foreach(var health in Targets(cell,charged?2:1,owner))
                    Hit(health,origin,true,0);
                return;
            }
            var world=new BlastWorld();
            world.Resolve(cell,charged?5:3,origin,0);
            world.Drain();
        }
        static void Hit(Health health,BlastOrigin source,bool happy,float kg)
        {
            if(!health || health.hitPoints<=0)return;
            float points=BlastMath.DamageTo(source,happy,health.gameObject.PrefabID().ToString(),kg);
            if(points>0)health.Damage(points);
        }
        internal static List<Health> Targets(int cell,int radius,GameObject owner)
        {
            var result=new List<Health>();
            if(!Grid.IsWorldValidCell(cell))return result;
            var p=Grid.CellToXY(cell);
            int w=Grid.WorldIdx[cell];
            foreach(var hp in Components.Health.Items)
            {
                if(!hp || hp.hitPoints<=0 || hp.gameObject==owner || !hp.gameObject.activeInHierarchy ||
                    hp.gameObject.HasTag(GameTags.Stored) || hp.gameObject.HasTag(GameTags.Dead))continue;
                int c=Grid.PosToCell(hp.gameObject);
                if(!Grid.IsWorldValidCell(c) || Grid.WorldIdx[c]!=w)continue;
                var q=Grid.CellToXY(c);
                int dx=p.x-q.x,dy=p.y-q.y;
                if(dx*dx+dy*dy<=radius*radius && Grid.IsPhysicallyAccessible(p.x,p.y,q.x,q.y,false))result.Add(hp);
            }
            return result;
        }
        void Drain()
        {
            while(todo.Count>0)
            {
                var work=todo.Dequeue();
                if(BlastEvents.PublishTnt(work.Key,work.Value)<=0)continue;
                int radius=BlastMath.Radius(work.Value);
                Resolve(work.Key,radius,BlastOrigin.Tnt,work.Value);
                // One effect per resolved cell, including secondary detonations.
                // Sealed orders and slime events never enter this queue as TNT.
                ShowTnt(work.Key,radius);
            }
        }
        const string TntArt="pudding_tnt_blast_kanim";
        static void ShowTnt(int cell,int radius)
        {
            if(!Assets.TryGetAnim(TntArt,out var bank) || bank==null || bank.GetData()?.GetAnim("burst")==null)return;
            var pos=Grid.CellToPosCCC(cell,Grid.SceneLayer.FXFront2);
            var fx=FXHelpers.CreateEffect(TntArt,pos,layer:Grid.SceneLayer.FXFront2,set_inactive:true);
            if(fx==null)return;
            // Artwork is 4.91 tiles wide at native scale. Keep the central burst
            // smaller than the damage area so the nearby machinery stays visible.
            fx.animScale=.005f*(radius/4f);
            fx.initialAnim="burst";
            fx.initialMode=KAnim.PlayMode.Once;
            fx.forceUseGameTime=true;
            fx.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            fx.destroyOnAnimComplete=true;
            fx.gameObject.SetActive(true);
        }
        float Debit(GameObject item,Storage bin)
        {
            if(!item || item.PrefabID()!=PopTrial.Token || !item.TryGetComponent<PrimaryElement>(out var pe) ||
                !item.TryGetComponent<Pickupable>(out var pick) || pick.wasAbsorbed || !(pe.Mass>0) ||
                !debited.Add(item.GetInstanceID()))return 0;
            float kg=pe.Mass;
            if(bin)
            {
                if(!bin.items.Contains(item))return 0;
                bin.ConsumeIgnoringDisease(item);
                if(bin.items.Contains(item) && item && pe && pe.Mass>0)return 0;
            }
            else {pe.Mass=0;Util.KDestroyGameObject(item);}
            return kg;
        }
        // A pulse order owns everything inside its sealed chamber. Loose items,
        // conveyors crossing the room and other buildings still follow normal rules.
        internal static bool CanChainFromStorage(Tag building)=>building!=(Tag)Chemistry.PulseReactorConfig.ID;

        // True only for a freshly scanned cell with no completed building on any
        // layer. Previously visited cells must still see changes from earlier hits.
        bool Scan(int cell,float first=0)
        {
            if(!scanned.Add(cell))return false;
            float kg=first+BlastFlight.Collect(cell,ref flights);
            var head=Grid.Objects[cell,(int)ObjectLayer.Pickupables];
            var cursor=head?head.GetComponent<Pickupable>()?.objectLayerListItem:null;
            while(cursor!=null)
            {
                var p=cursor.pickupable;
                cursor=cursor.nextItem;
                if(p && !p.storage && !p.gameObject.HasTag(GameTags.Stored))
                    kg+=Debit(p.gameObject,null);
            }
            var flow=Game.Instance.solidConduitFlow;
            if(flow!=null && Grid.Objects[cell,(int)ObjectLayer.SolidConduit])
            {
                var h=flow.GetContents(cell).pickupableHandle;
                var cargo=h.IsValid()?flow.GetPickupable(h):null;
                if(cargo && cargo.gameObject.PrefabID()==PopTrial.Token)
                {
                    var removed=flow.RemovePickupable(cell);
                    if(removed)kg+=Debit(removed.gameObject,null);
                }
            }
            // Some loaders and storage buildings occupy another layer. Each
            // building contributes its inventory at most once, regardless of size.
            bool empty=true;
            for(int layer=0;layer<(int)ObjectLayer.NumLayers;layer++)
            {
                var building=Grid.Objects[cell,layer];
                if(!building || !building.GetComponent<BuildingComplete>())continue;
                empty=false;
                if(!scannedStores.Add(building.GetInstanceID()) || !CanChainFromStorage(building.PrefabID()))continue;
                foreach(var bin in building.GetComponents<Storage>()){
                    if(bin.items.Count==0)continue;
                    // Debit mutates the bin. Keep its original order in a private buffer.
                    inventory.AddRange(bin.items);
                    foreach(var obj in inventory)kg+=Debit(obj,bin);
                    inventory.Clear();
                }
            }
            if(kg>0)todo.Enqueue(new KeyValuePair<int,float>(cell,kg));
            return empty;
        }
        static readonly Tag alloyTag=new Tag(Construction.HighStrengthAlloy);
        static readonly Tag nitrideTag=new Tag(NitrideMaterial.Id);
        // Use the same rule for shielding and destruction, including solid terrain.
        internal static bool ResistsBlast(Element material,int threshold)=>
            material.hardness>=threshold || material.tag==nitrideTag || material.HasTag(alloyTag);

        bool Barrier(int cell)
        {
            if(cell==Grid.InvalidCell)return true;
            if(!Grid.Solid[cell])return false;
            var tile=Grid.Objects[cell,(int)ObjectLayer.FoundationTile];
            if(!tile)return ResistsBlast(Grid.Element[cell],hard);
            var d=tile.GetComponent<Deconstructable>();
            var pe=tile.GetComponent<PrimaryElement>();
            return !d || !d.allowDeconstruction || !pe || ResistsBlast(pe.Element,hard);
        }
        bool Visible(int world,int x,int y,int dx,int dy)
        {
            int w=Math.Abs(dx),h=Math.Abs(dy),sx=Math.Sign(dx),sy=Math.Sign(dy);
            int a=0,b=0;
            while(a<w || b<h)
            {
                int cmp=(2*a+1)*h-(2*b+1)*w;
                if(cmp==0 && Barrier(BlastEvents.At(world,x+sx,y)) && Barrier(BlastEvents.At(world,x,y+sy)))return false;
                if(cmp<=0){x+=sx;a++;}
                if(cmp>=0){y+=sy;b++;}
                if((a<w || b<h) && Barrier(BlastEvents.At(world,x,y)))return false;
            }
            return true;
        }
        void Resolve(int centre,int radius,BlastOrigin source,float kg)
        {
            int world=Grid.WorldIdx[centre];
            var p=Grid.CellToXY(centre);
            area.Clear();buildings.Clear();terrain.Clear();actors.Clear();
            for(int dy=-radius;dy<=radius;dy++)
            for(int dx=-radius;dx<=radius;dx++)
            {
                if(dx*dx+dy*dy>radius*radius)continue;
                int cell=BlastEvents.At(world,p.x+dx,p.y+dy);
                if(cell==Grid.InvalidCell || !Visible(world,p.x,p.y,dx,dy))continue;
                area.Add(cell);
                bool noBuilding=Scan(cell);
                bool placed=Grid.Foundation[cell] || Grid.Objects[cell,(int)ObjectLayer.FoundationTile]!=null;
                if(!placed && Grid.Solid[cell] && Grid.Element[cell].IsSolid &&
                    !ResistsBlast(Grid.Element[cell],hard) && dug.Add(cell))terrain.Add(cell);
                if(noBuilding)continue;
                for(int layer=0;layer<(int)ObjectLayer.NumLayers;layer++)
                {
                    var o=Grid.Objects[cell,layer];
                    if(!o || !o.GetComponent<BuildingComplete>() || !seen.Add(o.GetInstanceID()))continue;
                    var d=o.GetComponent<Deconstructable>();
                    var mat=o.GetComponent<PrimaryElement>();
                    if(d && d.allowDeconstruction && !d.HasBeenDestroyed && mat && !ResistsBlast(mat.Element,hard))buildings.Add(o);
                }
            }
            // Damage is per detonation. A chained blast is a separate hit.
            // Take a snapshot first because a death can change the component list.
            foreach(var brain in Components.Brains.Items){
                if(!brain)continue;
                var actor=brain.gameObject;
                if(!area.Contains(Grid.PosToCell(actor)) || !actor.activeInHierarchy ||
                    actor.HasTag(GameTags.Stored) || actor.HasTag(GameTags.Dead))continue;
                if(brain.TryGetComponent<Health>(out var h))actors.Add(h);
            }
            foreach(var h in actors)Hit(h,source,false,kg);
            foreach(int cell in terrain)WorldDamage.Instance.DestroyCell(cell);
            foreach(var building in buildings)
            {
                if(!building)continue;
                var d=building.GetComponent<Deconstructable>();
                if(!d || d.HasBeenDestroyed)continue;
                foreach(var bin in building.GetComponents<Storage>())bin.DropAll();
                d.ForceDestroyAndGetMaterials();
            }
        }
    }
}
