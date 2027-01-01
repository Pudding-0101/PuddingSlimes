using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // A dry cell immediately above substantial liquid is the navigation anchor.
    // Only slimes see these grids. Vanilla walkers still need solid ground.
    [HarmonyPatch(typeof(GameNavGrids),"CreateFloaterNavigation")]
    internal static class SlimeSurfaceGrids
    {
        internal const string Small="PuddingSurfaceWalker", Large="PuddingSurfaceLarge", Young="PuddingSurfaceBaby";
        private static void Postfix(GameNavGrids __instance,Pathfinding __0)
        {
            Register(__0,__instance.WalkerGrid1x1,Small,false,false);
            Register(__0,__instance.WalkerGrid2x2,Large,true,false);
            Register(__0,__instance.WalkerBabyGrid1x1,Young,false,true);
        }

        private static void Register(Pathfinding paths,NavGrid source,string id,bool wide,bool baby)
        {
            var moves=new List<NavGrid.Transition>(source.transitions);
            var types=new List<NavGrid.NavTypeData>(source.navTypeData);
            if(baby)
            {
                // Land -> water and surface -> surface, but no surface -> shore.
                types.Add(new NavGrid.NavTypeData{navType=NavType.Hover,idleAnim="float_loop"});
                foreach(var step in source.transitions)
                {
                    var swim=step;
                    swim.end=NavType.Hover;
                    swim.preAnim="";
                    swim.anim="swim_loop";
                    moves.Add(swim);
                    swim.start=NavType.Hover;
                    moves.Add(swim);
                }
            }
            var bounds=wide ? new[]{new CellOffset(0,0),new CellOffset(0,1)} : new[]{new CellOffset(0,0)};
            paths.AddNavGrid(new NavGrid(id,moves.ToArray(),types.ToArray(),bounds,
                new NavTableValidator[]{new SurfaceValidator(baby)},2,3,baby?4:moves.Count));
        }

        internal sealed class SurfaceValidator : NavTableValidator
        {
            private readonly bool young;
            internal SurfaceValidator(bool baby)
            {
                young=baby;
                World.Instance.OnSolidChanged+=Dirty;
                World.Instance.OnLiquidChanged+=Dirty;
            }
            private void Dirty(int cell) => onDirty?.Invoke(cell);
            public override void Clear()
            {
                World.Instance.OnSolidChanged-=Dirty;
                World.Instance.OnLiquidChanged-=Dirty;
            }
            public override void UpdateCell(int cell,NavTable table,CellOffset[] bounds)
            {
                // Retain the native WalkerGrid2x2 land bounds. At the waterline
                // DrowningMonitor tests the full 2x2 OccupyArea instead.
                bool large=bounds.Length==2;
                bool clear=Grid.IsWorldValidCell(cell) && IsClear(cell,bounds,false);
                bool wet=clear && SlimeSurface.WetBody(cell,large);
                // Give the native DrowningStates escape query real floor links under water.
                // A wet cell with no footing is never a horizontal swimming link.
                bool land=clear && SlimeSurface.Footing(cell,large,wet);
                bool water=clear && !wet && !land && SlimeSurface.SurfaceColumn(cell,large)>=0 &&
                    (!large || IsClear(Grid.CellRight(cell),bounds,false));
                table.SetValid(cell,NavType.Floor,land || (!young && water));
                if(young) table.SetValid(cell,NavType.Hover,water);
            }
            internal static bool Passable(int cell) => Grid.IsWorldValidCell(cell) && IsCellPassable(cell,false);
            internal static bool ClearBody(int cell)
            {
                if(!Passable(cell)) return false;
                int right=Grid.CellRight(cell);
                return Passable(right) && Passable(Grid.CellAbove(cell)) && Passable(Grid.CellAbove(right));
            }
        }
    }

    // Navigation updates can lag a liquid change. Do not start a new fall mid-rise.
    [HarmonyPatch(typeof(CreatureFallMonitor.Instance),"ShouldFall")]
    internal static class SlimeWaterFall
    {
        private static void Postfix(CreatureFallMonitor.Instance __instance,ref bool __result)
        {
            if(!__result || !__instance.gameObject.HasTag(SlimeFactory.Marker)) return;
            int c=Grid.PosToCell(__instance.gameObject);
            var nav=__instance.gameObject.GetComponent<Navigator>();
            bool large=nav && nav.NavGridName==SlimeSurfaceGrids.Large;
            if(SlimeSurface.WetBody(c,large) || SlimeSurface.SurfaceColumn(c,large)>=0) __result=false;
        }
    }

    // Keep Klei's drowning chore, animation, MoveTo and timeout. Only its route
    // choice changes, and only for submerged slimes with a surface component.
    [HarmonyPatch(typeof(DrowningStates),nameof(DrowningStates.UpdateSafeCell))]
    internal static class SlimeEscape
    {
        private static bool Prefix(DrowningStates.Instance __0,ref bool __result)
        {
            var surface=__0.GetComponent<SlimeSurface>();
            if(!surface || !surface.TryEscape(__0,out int goal)) return true;
            __0.safeCell=goal;
            __result=goal!=Grid.InvalidCell;
            return false;
        }
    }

    public sealed class SlimeSurface : KMonoBehaviour, ISim33ms
    {
        private Navigator nav;
        private BubbleFlight flight;
        private KBatchedAnimController anim;
        private bool wide,baby,rising;
        private float offset,filmTime,dryTime;
        private const float SettleSeconds=.2f;
        // DrowningMonitor also counts a thin lower layer covered by another liquid.
        internal static bool Wet(int c) => Grid.IsWorldValidCell(c) && !Grid.Solid[c] && Grid.IsNavigatableLiquid(c);
        internal static bool WetBody(int c,bool large)
        {
            if(Wet(c)) return true;
            if(!large || !Grid.IsWorldValidCell(c)) return false;
            int right=Grid.CellRight(c);
            return Wet(Grid.CellAbove(c)) || (Grid.IsWorldValidCell(right) && (Wet(right) || Wet(Grid.CellAbove(right))));
        }
        internal static bool Footing(int cell,bool large,bool wet) =>
            GameNavGrids.FloorValidator.IsWalkableCell(cell,Grid.CellBelow(cell),false) &&
            (!wet || !large || SlimeSurfaceGrids.SurfaceValidator.ClearBody(cell));

        // A low submerged ceiling may be several cells above the floor. Don't float
        // up into a sealed pocket and lose the only walkable route to air.
        private bool CanSurface(int cell)
        {
            do {
                cell=Grid.CellAbove(cell);
                if(wide ? !SlimeSurfaceGrids.SurfaceValidator.ClearBody(cell)
                        : !SlimeSurfaceGrids.SurfaceValidator.Passable(cell))return false;
            } while(WetBody(cell,wide));
            return true;
        }
        // RunQuery visits reachable nodes in cost order. Remember the first
        // shaft, but only a genuinely safe cell may terminate the search.
        private sealed class EscapeQuery : DrowningStates.EscapeCellQuery
        {
            private readonly SlimeSurface owner;
            internal int shaft=Grid.InvalidCell;
            internal EscapeQuery(SlimeSurface owner,DrowningMonitor monitor) : base(monitor)
            {
                this.owner=owner;
            }
            public override bool IsMatch(int cell,int parent,int cost)
            {
                if(base.IsMatch(cell,parent,cost)) return true;
                if(shaft==Grid.InvalidCell && parent!=Grid.InvalidCell &&
                   Footing(cell,owner.wide,true) && owner.CanSurface(cell))
                    shaft=cell;
                return false;
            }
        }

        private int shaftGoal=Grid.InvalidCell,arrived=-1,failed=-1;
        private bool Held => gameObject.HasTag(GameTags.Stored) || gameObject.HasTag(GameTags.Creatures.Bagged) ||
                             gameObject.HasTag(GameTags.Trapped);

        internal bool TryEscape(DrowningStates.Instance smi,out int goal)
        {
            goal=Grid.InvalidCell;
            if(!nav) return false;
            if(Held) { ClearShaft(); return true; }
            int cell=Grid.PosToCell(gameObject);
            if(!WetBody(cell,wide)) return false;
            // Do not send a rising critter back to the bottom. A new call in
            // the drown state also supersedes any interrupted pre-move clip.
            if(rising || nav.IsMoving()) return true;
            ClearShaft();
            if(CanSurface(cell)) return true;
            if(!Footing(cell,wide,true)) return false;
            if(baby && nav.CurrentNavType==NavType.Hover) nav.SetCurrentNavType(NavType.Floor);
            var query=new EscapeQuery(this,smi.GetComponent<DrowningMonitor>());
            nav.RunQuery(query);
            goal=query.GetResultCell();
            if(goal==Grid.InvalidCell && query.shaft!=Grid.InvalidCell)
            {
                goal=shaftGoal=query.shaft;
                arrived=Subscribe((int)GameHashes.DestinationReached,OnArrival);
                failed=Subscribe((int)GameHashes.NavigationFailed,OnFailure);
            }
            return true;
        }

        // Entering the destination tile mid-stride is not an arrival. Wait for
        // Navigator.Stop(true), then recheck the entire shaft against live tiles.
        private void OnArrival(object data)
        {
            int goal=shaftGoal;
            ClearShaft();
            if(!Held && Grid.PosToCell(gameObject)==goal && WetBody(goal,wide) &&
               Footing(goal,wide,true) && CanSurface(goal)) rising=true;
        }
        private void OnFailure(object data) => ClearShaft();
        private void ClearShaft()
        {
            if(shaftGoal==Grid.InvalidCell) return;
            shaftGoal=Grid.InvalidCell;
            Unsubscribe(ref arrived);
            Unsubscribe(ref failed);
        }

        // Called only for a dry body. GenerateOffsets(2,2) extends to the right.
        internal static int SurfaceColumn(int c,bool large)
        {
            if(!large) return Afloat(c) ? c : -1;
            if(!Grid.IsWorldValidCell(c)) return -1;
            int right=Grid.CellRight(c);
            int column=Afloat(c) ? c : Afloat(right) ? right : -1;
            if(column<0 || !SlimeSurfaceGrids.SurfaceValidator.ClearBody(c) ||
                GameNavGrids.FloorValidator.IsWalkableCell(c,Grid.CellBelow(c),false)) return -1;
            return column;
        }
        internal static bool Afloat(int c)
        {
            if(!Grid.IsWorldValidCell(c) || Grid.Solid[c] || Grid.IsNavigatableLiquid(c)) return false;
            int below=Grid.CellBelow(c);
            return Wet(below) && !Grid.FakeFloor[below];
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            nav=GetComponent<Navigator>();
            flight=GetComponent<BubbleFlight>();
            anim=GetComponent<KBatchedAnimController>();
            baby=nav.NavGridName==SlimeSurfaceGrids.Young;
            wide=nav.NavGridName==SlimeSurfaceGrids.Large;
        }

        // Shift just the art by the unfilled part of the supporting cell.
        private void SetWaterline(float value)
        {
            if(!anim || Mathf.Abs(value-offset)<.0001f) return;
            var v=anim.Offset;
            v.y+=value-offset;
            anim.Offset=v;
            offset=value;
        }
        // A vent can leave a thin packet in the air over a partly filled tile.
        // Preserve native drowning, escape and navigation checks, including layered liquids.
        private static bool FallingPacket(int upper)
        {
            if(!Grid.IsWorldValidCell(upper) || !Grid.IsLiquid(upper) || Grid.IsSubstantialLiquid(upper))return false;
            int lower=Grid.CellBelow(upper);
            return Grid.IsWorldValidCell(lower) && Grid.IsLiquid(lower) &&
                Grid.Element[lower].id==Grid.Element[upper].id &&
                Grid.Mass[lower]<Math.Min(1000f,Grid.Element[lower].defaultValues.mass)*.95f;
        }
        private float SurfaceOffset(int cell,int column)
        {
            int below=Grid.CellBelow(column);
            bool film=FallingPacket(column);
            bool skim=Grid.IsLiquid(column) && !film;
            float fill=Mathf.Clamp01(Grid.Mass[skim?column:below]/1000f);
            float delta=film && !Grid.IsSubstantialLiquid(below) ? -1f : fill-(skim?0f:1f)-.06f;
            if(wide && delta<0){
                int right=Grid.CellRight(cell);
                if(GameNavGrids.FloorValidator.IsWalkableCell(right,Grid.CellBelow(right),false))return 0;
            }
            return delta;
        }
        private void Rest(bool water)
        {
            if(!anim || nav.IsMoving() || anim.CurrentAnim==null) return;
            string current=anim.CurrentAnim.name;
            if(water && current=="idle_loop") anim.Play("float_loop",KAnim.PlayMode.Loop);
            else if(!water && current=="float_loop") anim.Play("idle_loop",KAnim.PlayMode.Loop);
        }
        public void Sim33ms(float dt)
        {
            // While lifting off, waterline settling would pin the body to the pool.
            if(!nav || Held || (flight!=null && flight.Flying))
            { ClearShaft(); SetWaterline(0); rising=false; filmTime=dryTime=0; return; }
            var pos=transform.GetPosition();
            int cell=Grid.PosToCell(pos);
            if(!Grid.IsWorldValidCell(cell) || Grid.Solid[cell]) { ClearShaft(); SetWaterline(0); rising=false; filmTime=dryTime=0; return; }
            bool wet=WetBody(cell,wide);
            if(!wet) ClearShaft();
            // A single simulation packet must not lift a grounded walker. If it
            // persists, let the native submerged-body safety path take priority.
            if(wet && !rising && !nav.IsMoving() && Footing(cell,wide,true) &&
               !Grid.IsSubstantialLiquid(cell) && FallingPacket(Grid.CellAbove(cell)) &&
               (!wide || (!Wet(Grid.CellRight(cell)) && !Wet(Grid.CellAbove(Grid.CellRight(cell)))))){
                filmTime+=dt;
                if(filmTime<SettleSeconds && !GameComps.Gravities.Has(gameObject)){SetWaterline(0);Rest(false);return;}
            }else filmTime=0;
            int column=wet ? -1 : SurfaceColumn(cell,wide);
            if(wet || column>=0)dryTime=0;
            if(!wet && column<0)
            {
                if(baby && nav.CurrentNavType==NavType.Hover && !nav.IsMoving()) nav.SetCurrentNavType(NavType.Floor);
                if((rising || offset!=0) && !nav.IsMoving()){
                    if(Footing(cell,wide,false)){
                        // A refill can vanish halfway through a step, while the
                        // navigator is still in its original grounded cell.
                        float floor=Grid.CellToPosCBC(cell,Grid.SceneLayer.Creatures).y;
                        float visible=Math.Max(floor,pos.y+offset);
                        if(rising && !GameComps.Gravities.Has(gameObject)){
                            pos.y=Mathf.MoveTowards(pos.y,floor,3f*dt);
                            transform.SetPosition(pos);
                            rising=pos.y>floor+.001f;
                        }else{
                            rising=false;
                            floor=pos.y;
                            visible=Math.Max(floor,visible);
                        }
                        SetWaterline(Mathf.MoveTowards(visible,floor,4f*dt)-pos.y);
                        Rest(false);return;
                    }
                    // Do not pull the sprite upward when gravity takes over.
                    if((dryTime+=dt)<SettleSeconds){rising=false;return;}
                }
                rising=false;SetWaterline(Mathf.MoveTowards(offset,0,4f*dt));Rest(false);return;
            }

            // Let FallStates turn off its own gravity. Never remove the original
            // drowning monitor: a submerged critter with a blocked head can drown.
            bool landed=GameComps.Gravities.Has(gameObject) && !rising;
            if(landed)
            {
                gameObject.BoxingTrigger((int)GameHashes.Landed,Vector2.zero);
                pos=transform.GetPosition();
                cell=Grid.PosToCell(pos);
                if(!Grid.IsWorldValidCell(cell)) return;
                wet=WetBody(cell,wide);
                column=wet ? -1 : SurfaceColumn(cell,wide);
            }
            if(wet)
            {
                // Keep native steps (including their in-between frames) intact.
                if(shaftGoal!=Grid.InvalidCell && nav.IsMoving() && nav.GetReservedCell()==shaftGoal) {SetWaterline(0);return;}
                // Keep an active ground escape intact. When stationary and able to
                // reach the waterline, retain the normal passive rise.
                // Terrain can change between DestinationReached and this tick.
                if(Footing(cell,wide,true) &&
                   ((!rising && !landed && nav.IsMoving() && nav.CurrentNavType==NavType.Floor) || !CanSurface(cell)))
                {
                    rising=false;SetWaterline(0);
                    if(baby && nav.CurrentNavType==NavType.Hover)nav.SetCurrentNavType(NavType.Floor);
                    Rest(false);
                    return;
                }
                if(nav.IsMoving()) nav.Stop(false,false);
                int next=Grid.CellAbove(cell);
                if(wide ? !SlimeSurfaceGrids.SurfaceValidator.ClearBody(cell) ||
                          !SlimeSurfaceGrids.SurfaceValidator.ClearBody(next)
                        : !SlimeSurfaceGrids.SurfaceValidator.Passable(next))
                { rising=false; return; }
                // Rise at a bounded speed, one clear cell at a time, in game seconds.
                float target=Grid.CellToPosCBC(next,Grid.SceneLayer.Creatures).y;
                float previous=pos.y+offset;
                pos.y=Mathf.MoveTowards(pos.y,target,3f*dt);
                // Keep the safe navigation anchor, but stop the visible feet at
                // the waterline even before the last upward step is complete.
                int top=WetBody(next,wide)?-1:SurfaceColumn(next,wide);
                float visible=top<0?pos.y:Math.Min(pos.y,target+SurfaceOffset(next,top));
                SetWaterline(Mathf.MoveTowards(previous,visible,4f*dt)-pos.y);
                rising=true;
                transform.SetPosition(pos);
                Rest(true);
                return;
            }
            if(column<0) return;
            if(!nav.IsMoving())
            {
                var type=baby?NavType.Hover:NavType.Floor;
                if(rising || nav.CurrentNavType!=type) nav.SetCurrentNavType(type);
                float y=Grid.CellToPosCBC(cell,Grid.SceneLayer.Creatures).y;
                if(Mathf.Abs(y-pos.y)>.001f)
                {
                    pos.y=Mathf.MoveTowards(pos.y,y,3f*dt);
                    transform.SetPosition(pos);
                }
            }
            rising=false;
            float targetOffset=SurfaceOffset(cell,column);
            SetWaterline(Mathf.MoveTowards(offset,targetOffset,4f*dt));
            Rest(true);
        }
        protected override void OnCleanUp()
        {
            SetWaterline(0);
            ClearShaft();
            base.OnCleanUp();
        }
    }
}
