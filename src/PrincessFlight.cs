using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    // Keep the legacy prefab IDs: old saves store the passenger separately.
    internal static class PodLayout
    {
        internal static int Size(bool queen) => queen ? PrincessSatelliteConfig.Size : 3;
        internal static string Meteor(bool queen) => queen ? PrincessSatelliteCometConfig.ID : PrincessMeteorConfig.ID;
        internal static string Wreck(bool queen) => queen ? PrincessSatelliteConfig.ID : PrincessWreckConfig.ID;
        internal static int ExitHeight(string id) => id==PrincessSatelliteConfig.ID ? 1 : 0;
        internal static int Outlet(GameObject wreck) =>
            Grid.OffsetCell(Grid.PosToCell(wreck),0,ExitHeight(wreck.PrefabID().ToString()));
    }

    [HarmonyPatch(typeof(SaveGame),"OnPrefabInit")]
    internal static class PrincessFlightRegistration
    {
        static void Postfix(SaveGame __instance)
        {
            if(DlcManager.IsExpansion1Active()) __instance.gameObject.AddOrGet<PrincessFlight>();
        }
    }

    // A single cluster-wide record guards every hand-off between saved entities.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PrincessFlight : KMonoBehaviour,ISim1000ms
    {
        internal enum Phase { Dormant,Queued,Travel,Descent,Placement,Landed,Lost,Rescued }
        [Serialize] private Phase phase;
        [Serialize] private int target=-1;
        [Serialize] private int impactX,impactY;
        // The queen cannot be called until the princess has left her wreck.
        // Preserve the original save fields and use one irreversible passenger switch.
        [Serialize] private bool queen;
        internal bool CanRescue => !queen && phase==Phase.Landed;
        internal bool PrincessRescued => queen || phase==Phase.Rescued;
        internal bool QueenCalled => queen;
        internal bool QueenRescued => queen && phase==Phase.Rescued;
        internal bool IsLanded(bool royal,int worldId) => phase==Phase.Landed && queen==royal && target==worldId;
        internal static bool MayCall(bool alreadyCalled,Phase current) => !alreadyCalled && current==Phase.Rescued;
        internal bool RequestQueen(int worldId)
        {
            if(!MayCall(queen,phase) || worldId<0 || ClusterManager.Instance==null) return false;
            var world=ClusterManager.Instance.GetWorld(worldId);
            if(!world || world.IsModuleInterior || !world.GetComponent<AsteroidGridEntity>()) return false;
            // Commit the request and destination before creating any Unity objects.
            queen=true;
            target=worldId;
            phase=Phase.Queued;
            StartJourney();
            return true;
        }
        internal static PrincessFlight Current => SaveGame.Instance?.GetComponent<PrincessFlight>();
        internal static void Launch()
        {
            var f=Current;
            if(f==null || f.phase!=Phase.Dormant) return;
            f.phase=Phase.Queued;
            f.StartJourney();
        }
        internal static int HexDistance(AxialI a,AxialI b)
        {
            var u=a.ToCube(); var v=b.ToCube();
            return Math.Max(Math.Abs(u.x-v.x),Math.Max(Math.Abs(u.y-v.y),Math.Abs(u.z-v.z)));
        }
        private void StartJourney()
        {
            var cluster=ClusterManager.Instance;
            if(cluster==null || ClusterGrid.Instance==null) return;
            var tear=cluster.GetComponent<ClusterPOIManager>()?.GetTemporalTear();
            if(!tear) return;
            int best=int.MaxValue;
            WorldContainer closest=null;
            foreach(var w in cluster.WorldContainers)
            {
                if(!w || w.IsModuleInterior || w.id<0 || (!queen && w.worldName==Dewdrop.Moon)) continue;
                if(queen && w.id!=target) continue;
                var rock=w.GetComponent<AsteroidGridEntity>();
                if(rock==null) continue;
                int distance=HexDistance(tear.Location,rock.Location);
                if(distance<best || (distance==best && w.id<closest.id))
                {
                    closest=w;
                    best=distance;
                }
            }
            var prefab=Assets.TryGetPrefab(PrincessRouteConfig.ID);
            if(!closest || !prefab) return;
            target=closest.id;
            var obj=Util.KInstantiate(prefab,new Vector3(-1,0,0));
            obj.GetComponent<PrincessRoute>().StartAt(tear.Location,queen);
            obj.GetComponent<ClusterDestinationSelector>().SetDestination(closest.GetComponent<AsteroidGridEntity>().Location);
            phase=Phase.Travel;
            obj.SetActive(true);
            Debug.Log("[PuddingSlimes] "+(queen?"Queen":"Princess")+" route world="+target+" hexes="+best);
        }

        public void Sim1000ms(float dt)
        {
            if(phase==Phase.Queued) StartJourney();
            else if(phase==Phase.Placement) Place();
        }

        internal void Intercept(Phase expected,bool royal)
        {
            if(phase!=expected || royal!=queen) return;
            phase=Phase.Lost;
            string message=queen?SlimeText.Pick("皇后的逃生舱已被击落。公主无法再次联系到母亲。","The Queen's escape pod was shot down. The Princess can no longer reach her mother."):SlimeText.Pick("从时空裂缝飞来的逃生舱已被击落。","The escape pod from the Temporal Tear was shot down.");
            Game.Instance.gameObject.AddOrGet<Notifier>().Add(new Notification(SlimeText.Pick("生命信号消失","Life Sign Lost"),NotificationType.MessageImportant,
                (_,data)=>message,clear_on_click:true,show_dismiss_button:true));
        }

        // Scan each column once. Ignore the neutronium rim and require a clear approach.
        private static int FindLanding(WorldContainer w,bool royal,int preferredX)
        {
            int origin=w.WorldOffset.x,bottom=w.WorldOffset.y,top=bottom+w.Height-1;
            int[] heights=new int[w.Width];
            bool[] wet=new bool[w.Width];
            for(int col=0;col<w.Width;col++)
            {
                heights[col]=-1;
                for(int y=top;y>bottom;y--)
                {
                    int cell=Grid.XYToCell(origin+col,y);
                    if(!Grid.IsValidCellInWorld(cell,w.id)) break;
                    if(Grid.Solid[cell])
                    {
                        if(Grid.Element[cell].id!=SimHashes.Unobtanium) heights[col]=y+1;
                        break;
                    }
                    if(Grid.Objects[cell,(int)ObjectLayer.Building]!=null) break;
                    if(Grid.IsLiquid(cell)) wet[col]=true;
                }
            }
            int choice=LandingSite.Choose(heights,wet,PodLayout.Size(royal),preferredX-origin,
                (col,y)=>Fits(w,origin+col,y,royal));
            return choice<0 ? -1 : Grid.XYToCell(origin+choice,heights[choice]);
        }
        private static readonly CellOffset[] LargeFootprint=EntityTemplates.GenerateOffsets(PrincessSatelliteConfig.Size,PrincessSatelliteConfig.Size);
        private static readonly CellOffset[] SmallFootprint=EntityTemplates.GenerateOffsets(3,3);
        private static bool Fits(WorldContainer w,int x,int y,bool royal)
        {
            if(y<=w.WorldOffset.y) return false;
            foreach(var offset in royal ? LargeFootprint : SmallFootprint)
            {
                int cx=x+offset.x,cy=y+offset.y;
                if(cx<w.WorldOffset.x || cx>=w.WorldOffset.x+w.Width ||
                   cy<w.WorldOffset.y || cy>=w.WorldOffset.y+w.Height) return false;
                int cell=Grid.XYToCell(cx,cy);
                if(!Grid.IsValidCellInWorld(cell,w.id) || Grid.Solid[cell] ||
                   Grid.Objects[cell,(int)ObjectLayer.Building]!=null) return false;
            }
            return Grid.Solid[Grid.XYToCell(x,y-1)];
        }
        internal bool EnterAtmosphere(bool royal)
        {
            if(phase!=Phase.Travel || royal!=queen) return true;
            var w=ClusterManager.Instance.GetWorld(target);
            var prefab=Assets.TryGetPrefab(PodLayout.Meteor(royal));
            if(!w || !prefab) return false;
            int top=w.WorldOffset.y+w.Height-1;
            int landing=FindLanding(w,royal,w.WorldOffset.x+w.Width/2);
            if(landing<0) return false;
            Grid.CellToXY(landing,out int x,out int y);
            Debug.Log("[PuddingSlimes] Descent world="+target+" x="+x+" y="+y+" queen="+queen);
            var obj=Util.KInstantiate(prefab,new Vector3(x+.5f,top+.5f,Grid.GetLayerZ(Grid.SceneLayer.FXFront)));
            var comet=obj.GetComponent<Comet>();
            obj.GetComponent<PrincessImpact>().Queen=queen;
            comet.spawnWithOffset=true;
            comet.Velocity=new Vector2(0,-12);
            phase=Phase.Descent;
            obj.SetActive(true);
            return true;
        }
        internal void Impact(int cell,bool royal)
        {
            if(phase!=Phase.Descent || royal!=queen || !Grid.IsValidCellInWorld(cell,target)) return;
            Grid.CellToXY(cell,out impactX,out impactY);
            impactY++;
            phase=Phase.Placement;
            Place();
        }
        private void Place()
        {
            var w=ClusterManager.Instance.GetWorld(target);
            var prefab=Assets.TryGetPrefab(PodLayout.Wreck(queen));
            if(!w || !prefab) return;
            // Terrain may have changed during descent. Retry when a clear footprint is available.
            int cell=FindLanding(w,queen,impactX);
            if(cell<0) return;
            var wreck=Util.KInstantiate(prefab,Grid.CellToPosCBC(cell,Grid.SceneLayer.Building));
            wreck.GetComponent<PrincessWreck>().Queen=queen;
            phase=Phase.Landed;
            wreck.SetActive(true);
            Grid.CellToXY(cell,out int x,out int y);
            Debug.Log("[PuddingSlimes] Landed world="+target+" x="+x+" y="+y+" queen="+queen);
            Game.Instance.gameObject.AddOrGet<Notifier>().Add(new Notification(queen?SlimeText.Pick("皇后的逃生舱着陆","The Queen's Escape Pod Has Landed"):SlimeText.Pick("坠毁卫星着陆","Crashed Satellite Landed"),NotificationType.MessageImportant,
                (_,data)=>SlimeText.Pick("检查卫星，救出舱内的幸存者。维生系统可以无限期运行。","Inspect the satellite to rescue the survivor inside. Life support will run indefinitely."),click_focus:wreck.transform,clear_on_click:true,show_dismiss_button:true));
        }
        internal void Rescued(bool royal)
        {
            if(phase==Phase.Landed && royal==queen) phase=Phase.Rescued;
        }
    }

    public sealed class PrincessRouteConfig : IEntityConfig
    {
        internal const string ID="PuddingPrincessRoute";
        public GameObject CreatePrefab()
        {
            var go=EntityTemplates.CreateEntity(ID,SlimeText.Pick("不明飞行物","Unidentified Flying Object"));
            go.AddTag(GameTags.HideFromSpawnTool);
            go.AddOrGet<SaveLoadRoot>();
            go.AddOrGet<PrincessRoute>();
            var dest=go.AddOrGet<ClusterDestinationSelector>();
            dest.assignable=false;
            dest.canNavigateFogOfWar=true;
            // Target is already validated. The vanilla visibility check can reject a hidden asteroid during load.
            dest.requireAsteroidDestination=false;
            dest.requireLaunchPadOnAsteroidDestination=false;
            var traveler=go.AddOrGet<ClusterTraveler>();
            traveler.quickTravelToAsteroidIfInOrbit=false;
            traveler.revealsFogOfWarAsItTravels=false;
            return go;
        }
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
    }

    // Vanilla saves the axial position, destination and the fractional m_movePotential.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PrincessRoute : ClusterGridEntity,ISim1000ms
    {
        private bool finished;
        [Serialize] private bool queen;
        public override string Name=>queen?SlimeText.Pick("皇后的逃生舱","Queen's Escape Pod"):SlimeText.Pick("不明飞行物","Unidentified Flying Object");
        public override EntityLayer Layer=>EntityLayer.Meteor;
        public override bool IsVisible=>true;
        public override ClusterRevealLevel IsVisibleInFOW=>ClusterRevealLevel.Peeked;
        public override bool SpaceOutInSameHex()=>true;
        public override List<AnimConfig> AnimConfigs=>new List<AnimConfig>{new AnimConfig{
            animFile=Assets.GetAnim("shower_cluster_iron_kanim"),initialAnim="idle_loop",playMode=KAnim.PlayMode.Loop}};
        internal void StartAt(AxialI location,bool royal){ m_location=location; queen=royal; }
        protected override void OnSpawn()
        {
            var traveler=GetComponent<ClusterTraveler>();
            traveler.getSpeedCB=()=>2f;
            traveler.onTravelCB=CheckArrival;
            base.OnSpawn();
            Components.LongRangeMissileTargetables.Add(this);
            Subscribe((int)GameHashes.MissileDamageEncountered,OnMissile);
        }
        private void OnMissile(object data)
        {
            if(finished) return;
            finished=true;
            PrincessFlight.Current?.Intercept(PrincessFlight.Phase.Travel,queen);
            Util.KDestroyGameObject(gameObject);
        }
        private void CheckArrival()
        {
            if(finished || Location!=GetComponent<ClusterDestinationSelector>().GetDestination()) return;
            if(PrincessFlight.Current?.EnterAtmosphere(queen)!=true) return;
            finished=true;
            Util.KDestroyGameObject(gameObject);
        }
        public void Sim1000ms(float dt){CheckArrival();}
        protected override void OnCleanUp()
        {
            Components.LongRangeMissileTargetables.Remove(this);
            base.OnCleanUp();
        }
    }

    public sealed class PrincessMeteorConfig : IEntityConfig
    {
        internal const string ID="PuddingPrincessMeteor";
        public GameObject CreatePrefab() => Make(ID,SlimeText.Pick("逃生舱","Escape Pod"));
        internal static GameObject Make(string id,string name)
        {
            var go=EntityTemplates.CreateEntity(id,name);
            go.AddTag(GameTags.HideFromSpawnTool);
            go.AddOrGet<SaveLoadRoot>();
            go.AddOrGet<LoopingSounds>();
            var comet=go.AddOrGet<Comet>();
            comet.spawnAngle=new Vector2(-90,-90);
            comet.spawnVelocity=new Vector2(12,12);
            comet.massRange=new Vector2(100,100);
            comet.temperatureRange=new Vector2(294.15f,294.15f);
            comet.EXHAUST_ELEMENT=SimHashes.Void;
            comet.affectedByDifficulty=false;
            comet.entityDamage=0;
            comet.totalTileDamage=0;
            comet.splashRadius=0;
            comet.explosionSpeedRange=Vector2.zero;
            comet.explosionEffectHash=SpawnFXHashes.MeteorImpactDust;
            comet.flyingSoundID=1;
            var pe=go.AddOrGet<PrimaryElement>();
            pe.SetElement(SimHashes.Aluminum);
            pe.Temperature=294.15f;
            var anim=go.AddOrGet<KBatchedAnimController>();
            anim.AnimFiles=new[]{Assets.GetAnim("meteor_rock_kanim")};
            anim.initialAnim="fall_loop";
            anim.initialMode=KAnim.PlayMode.Loop;
            anim.isMovable=true;
            anim.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            go.AddOrGet<KCircleCollider2D>().radius=.5f;
            go.AddTag(GameTags.Comet);
            go.AddOrGet<PrincessImpact>();
            return go;
        }
        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PrincessImpact : KMonoBehaviour
    {
        [Serialize] internal bool Queen;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponent<Comet>().OnImpact+=Land;
        }
        private void Land()=>PrincessFlight.Current?.Impact(Grid.PosToCell(gameObject),Queen);
    }

    [HarmonyPatch(typeof(MissileProjectile.StatesInstance),"SpawnMeteorResources")]
    internal static class PrincessInterception
    {
        static void Prefix(Comet __0)
        {
            var impact=__0!=null?__0.GetComponent<PrincessImpact>():null;
            if(impact!=null) PrincessFlight.Current?.Intercept(PrincessFlight.Phase.Descent,impact.Queen);
        }
    }

    // Small satellite for new Princess flights and previously landed 3x3 wrecks.
    public sealed class PrincessWreckConfig : IEntityConfig
    {
        internal const string ID="PuddingPrincessWreck";
        public GameObject CreatePrefab() => Make(ID,"satellite1_kanim",3);
        internal static GameObject Make(string id,string anim,int size)
        {
            var go=EntityTemplates.CreatePlacedEntity(id,size==PrincessSatelliteConfig.Size?SlimeText.Pick("失效卫星","Derelict Satellite"):SlimeText.Pick("坠毁卫星","Crashed Satellite"),SlimeText.Pick("舱内传来微弱的生命信号。派复制人前来检查。","A faint life sign is coming from inside the pod. Send a Duplicant to investigate."),100f,
                Assets.GetAnim(anim),"off",Grid.SceneLayer.Building,size,size,new EffectorValues(0,0),element:SimHashes.Unobtanium);
            var work=go.AddOrGet<Workable>();
            work.synchronizeAnims=false;
            work.resetProgressOnStop=true;
            var locker=go.AddOrGet<SetLocker>();
            locker.overrideAnim="anim_interacts_clothingfactory_kanim";
            locker.possible_contents_ids=new[]{new string[0]};
            locker.numDataBanks=new int[0];
            go.AddOrGet<PrincessWreck>();
            go.AddTag(GameTags.HideFromSpawnTool);
            return go;
        }
        public void OnPrefabInit(GameObject go) => Configure(go);
        internal static void Configure(GameObject go)
        {
            go.GetComponent<OccupyArea>().objectLayers=new[]{ObjectLayer.Building};
            var locker=go.GetComponent<SetLocker>();
            locker.possible_contents_ids=new[]{new string[0]};
            locker.numDataBanks=new int[0];
        }
        public void OnSpawn(GameObject go){}
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PrincessWreck : KMonoBehaviour,ISim1000ms
    {
        internal static Func<GameObject,bool> TryRescue { get; set; }
        [Serialize] private bool inspected,rescued;
        [Serialize] internal bool Queen;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(rescued) ShowEmpty();
            else Subscribe((int)GameHashes.LockerDroppedContents,Inspect);
        }
        private void ShowEmpty()
        {
            var info=GetComponent<InfoDescription>();
            if(info!=null) info.description=SlimeText.Pick("乘员已获救，卫星里只剩下一座空舱。","The passenger has been rescued. The satellite now holds an empty pod.");
        }
        private void Inspect(object data)
        {
            inspected=true;
            Rescue();
        }
        public void Sim1000ms(float dt)
        {
            if(inspected && !rescued) Rescue();
        }
        private void Rescue()
        {
            var record=PrincessFlight.Current;
            if(rescued || record==null || !record.IsLanded(Queen,gameObject.GetMyWorldId())) return;
            rescued=true;
            bool success=Queen ? QueenFlight.TryRescue(this) : TryRescue?.Invoke(gameObject)==true;
            if(!success){rescued=false;return;}
            // QueenFlight commits its own rescue before activating the Queen.
            if(!Queen) record.Rescued(false);
            ShowEmpty();
            PlayExitVapor();
        }

        private void PlayExitVapor()
        {
            const string vapor="pudding_pod_vapor_kanim";
            if(!Assets.TryGetAnim(vapor,out var art) || art==null) return;
            int cell=PodLayout.Outlet(gameObject);
            var pos=Grid.CellToPosCBC(cell,Grid.SceneLayer.FXFront2);
            pos.y+=.16f;
            var fx=FXHelpers.CreateEffect(vapor,pos,layer:Grid.SceneLayer.FXFront2);
            if(fx==null) return;
            fx.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            fx.forceUseGameTime=true;
            fx.Play("release",KAnim.PlayMode.Once);
            fx.gameObject.Subscribe((int)GameHashes.AnimQueueComplete,_=>{if(fx) Util.KDestroyGameObject(fx.gameObject);});
        }
    }
}


