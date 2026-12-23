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
        private KBatchedAnimController anim;
        private bool wide,baby,rising;
        private float offset;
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
        private void Rest(bool water)
        {
            if(!anim || nav.IsMoving() || anim.CurrentAnim==null) return;
            string current=anim.CurrentAnim.name;
            if(water && current=="idle_loop") anim.Play("float_loop",KAnim.PlayMode.Loop);
            else if(!water && current=="float_loop") anim.Play("idle_loop",KAnim.PlayMode.Loop);
        }
        public void Sim33ms(float dt)
        {
            if(!nav || Held)
            { ClearShaft(); SetWaterline(0); rising=false; return; }
            var pos=transform.GetPosition();
            int cell=Grid.PosToCell(pos);
            if(!Grid.IsWorldValidCell(cell) || Grid.Solid[cell]) { ClearShaft(); SetWaterline(0); rising=false; return; }
            bool wet=WetBody(cell,wide);
            if(!wet) ClearShaft();
            int column=wet ? -1 : SurfaceColumn(cell,wide);
            if(!wet && column<0)
            {
                if(baby && nav.CurrentNavType==NavType.Hover && !nav.IsMoving()) nav.SetCurrentNavType(NavType.Floor);
                rising=false; SetWaterline(0); Rest(false); return;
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
                SetWaterline(0);
                // Keep native steps (including their in-between frames) intact.
                if(shaftGoal!=Grid.InvalidCell && nav.IsMoving() && nav.GetReservedCell()==shaftGoal) return;
                // Keep an active ground escape intact. When stationary and able to
                // reach the waterline, retain the normal passive rise.
                // Terrain can change between DestinationReached and this tick.
                if(Footing(cell,wide,true) &&
                   ((!rising && !landed && nav.IsMoving() && nav.CurrentNavType==NavType.Floor) || !CanSurface(cell)))
                {
                    rising=false;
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
                pos.y=Mathf.MoveTowards(pos.y,target,3f*dt);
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
            bool skim=Grid.IsLiquid(column);
            int support=skim ? column : Grid.CellBelow(column);
            // Match Grid.IsVisiblyInLiquid. Default mass controls navigation only.
            float fill=Mathf.Clamp01(Grid.Mass[support]/1000f);
            float targetOffset=fill-(skim?0f:1f)-.06f;
            if(wide && targetOffset<0)
            {
                int right=Grid.CellRight(cell);
                if(GameNavGrids.FloorValidator.IsWalkableCell(right,Grid.CellBelow(right),false))
                    targetOffset=0;
            }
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
