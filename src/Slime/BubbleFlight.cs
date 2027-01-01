using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    // Ground pathing, water, food, ranch chores and all juvenile navigation
    // stay on the standard Slime grids. Only a free adult can start this chore.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class BubbleFlight : KMonoBehaviour, ISim33ms, ISaveLoadable
    {
        [Serialize] float foam=100,delay=12;
        internal float Foam=>foam;
        internal void Bathe()=>foam=100;
        internal bool Flying=>phase==Stage.Air || phase==Stage.Lift;
        internal bool Done=>phase==Stage.Idle;
        enum Stage {Idle,Play,Lift,Air,Land}
        Stage phase;
        Navigator nav;
        KBatchedAnimController anim;
        SlimeLife life;
        float time,restElapsed;
        int index,world;
        readonly List<int> path=new List<int>();
        static readonly int[] dx={0,-1,1,0},dy={1,0,0,-1};
        internal static readonly Tag Work=TagManager.Create("PuddingBubbleTrip");
        bool Free=>life && !life.Splitting && !life.Waiting && !gameObject.HasTag(GameTags.Stored) &&
            !gameObject.HasTag(GameTags.Creatures.Bagged) && !gameObject.HasTag(GameTags.Trapped) &&
            !gameObject.HasTag(GameTags.Dying) && !gameObject.HasTag(GameTags.Dead) &&
            !gameObject.HasTag(RoyalActor.Hold) && !GameComps.Gravities.Has(gameObject);
        protected override void OnSpawn(){
            base.OnSpawn();
            nav=GetComponent<Navigator>();anim=GetComponent<KBatchedAnimController>();life=GetComponent<SlimeLife>();
            InstallFlightControls();
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(Work,o=>((BubbleFlight)o).Ready,this);
        }
        bool Ready=>orderedCell==Grid.InvalidCell && delay<=0 && Done && foam>=Rules.TakeoffFoam && Free && Landing(Grid.PosToCell(gameObject));
        internal void Feed(float kg){if(kg>0)foam=Math.Min(100,foam+5*kg);}
        static bool Landing(int c)=>Grid.IsWorldValidCell(c) && !Grid.Solid[c] && !SlimeSurface.Wet(c) &&
            (SlimeSurface.Footing(c,false,false) || SlimeSurface.Afloat(c));
        bool Open(int c)=>Grid.IsWorldValidCell(c) && Grid.WorldIdx[c]==world && !Grid.Solid[c] &&
            SlimeSurfaceGrids.SurfaceValidator.Passable(c) && Medium(Grid.Element[c].IsGas,Grid.Element[c].id==SimHashes.Vacuum);
        internal static bool Medium(bool gas,bool vacuum)=>gas || vacuum;
        internal const int MaxRise=5, MaxHorizontal=24;
        internal static bool Within(int x,int y)=>Math.Abs(x)<=MaxHorizontal && Math.Abs(y)<=MaxRise;
        internal static bool Enough(float amount,float duration)=>duration>0 && amount>=25+duration;
        // Four-connected breadth-first search. A flight always has a checked
        // landing before launch, with the entire flight paid for in reserve.
        // Route is synchronous. Borrow scratch space only during search, never across frames.
        [ThreadStatic] static Search spare;
        sealed class Search {
            internal readonly Dictionary<int,int> seen=new Dictionary<int,int>(256);
            internal readonly Queue<int> queue=new Queue<int>(128);
        }
        bool Route(int origin,int destination){
            path.Clear();
            world=Grid.WorldIdx[origin];
            if(foam<Rules.TakeoffFoam || !Open(origin))return false;
            Grid.CellToXY(origin,out int ox,out int oy);
            if(destination!=Grid.InvalidCell){
                if(destination==origin || !Open(destination) || !Landing(destination))return false;
                Grid.CellToXY(destination,out int tx,out int ty);
                if(!Within(tx-ox,ty-oy))return false;
            }
            var scratch=spare??new Search();
            spare=null;
            try { return SearchRoute(origin,ox,oy,scratch,destination); }
            finally { spare=scratch; }
        }
        bool SearchRoute(int origin,int ox,int oy,Search scratch,int destination){
            var seen=scratch.seen;
            var queue=scratch.queue;
            seen.Clear();
            queue.Clear();
            seen.Add(origin,origin);
            queue.Enqueue(origin);
            int goal=origin,choices=0;
            while(queue.Count>0 && goal!=destination){
                int c=queue.Dequeue();
                Grid.CellToXY(c,out int x,out int y);
                for(int i=0;i<4;i++){
                    int nx=x+dx[i],ny=y+dy[i];
                    if(nx<0 || ny<0 || nx>=Grid.WidthInCells || ny>=Grid.HeightInCells || !Within(nx-ox,ny-oy))continue;
                    int n=Grid.XYToCell(nx,ny);
                    if(seen.ContainsKey(n))continue;
                    // Rejected cells cannot become passable during this search.
                    if(!Open(n)){seen[n]=-1;continue;}
                    // A commanded route may fly past intermediate platforms. No random draws during preview.
                    if(destination!=Grid.InvalidCell){
                        seen[n]=c;
                        if(n==destination){goal=n;break;}
                        queue.Enqueue(n);
                        continue;
                    }
                    // Do not turn a normal walk on the starting platform into flight.
                    bool land=Landing(n);
                    if(c==origin && land)continue;
                    seen[n]=c;
                    if(!land)queue.Enqueue(n);
                    else if((ny!=oy || Math.Abs(nx-ox)>=3) && UnityEngine.Random.Range(0,++choices)==0)goal=n;
                }
            }
            if(goal==origin)return false;
            float seconds=1;
            int horizontal=0,up=0;
            for(int c=goal;c!=origin;c=seen[c]){
                path.Add(c);
                bool flat=Math.Abs(c-seen[c])==1;
                if(flat)horizontal++;else if(c>seen[c])up++;
                seconds+=(flat?.70f:1.04f)*(Grid.Mass[c]>5?1.34f:1f);
            }
            path.Reverse();
            return horizontal<=MaxHorizontal && up<=MaxRise && Enough(foam,seconds);
        }
        void Play(Stage next,string clip,float duration){
            phase=next;time=duration;
            anim.Play(clip,next==Stage.Air?KAnim.PlayMode.Loop:KAnim.PlayMode.Once);
        }
        internal void Begin(bool ordered){
            int destination=ordered?orderedCell:Grid.InvalidCell;
            if(ordered){
                orderedCell=Grid.InvalidCell;
                if(destination==Grid.InvalidCell || !CanOrder)return;
            }
            delay=UnityEngine.Random.Range(24f,46f);
            if(!Free || foam<Rules.TakeoffFoam)return;
            restElapsed=0;
            int origin=Grid.PosToCell(gameObject);
            if(!Landing(origin))return;
            if(nav.IsMoving())nav.Stop(false,false);
            if((!ordered && UnityEngine.Random.value<.25f) || !Route(origin,destination)){
                if(!ordered && !life.NeedsMeal)Play(Stage.Play,"bubble_play",4);
                return;
            }
            foam-=5;index=0;
            Play(Stage.Lift,"bubble_lift",.6f);
        }
        internal void End(){
            if(!Done && anim && anim.CurrentAnim!=null && anim.CurrentAnim.name.StartsWith("bubble_",StringComparison.Ordinal))
                anim.Play("idle_loop",KAnim.PlayMode.Loop);
            phase=Stage.Idle;path.Clear();
        }
        public void Sim33ms(float dt){
            if(Done){
                if(orderedCell!=Grid.InvalidCell && (!Free || (orderTime-=dt)<=0))orderedCell=Grid.InvalidCell;
                if(delay>0 && (delay-=dt)<=0 && Free)Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
                // Keep flight at 33 ms. Batch expensive idle checks at about 5 Hz.
                if(foam>=100 || !nav || nav.IsMoving()){restElapsed=0;return;}
                restElapsed+=dt;
                if(restElapsed<.19f)return;
                if(Free && Landing(Grid.PosToCell(gameObject)))
                    foam=Math.Min(100,foam+.2f*restElapsed);
                restElapsed=0;
                return;
            }
            if(!Free){End();return;}
            time-=dt;
            if(phase==Stage.Play || phase==Stage.Land){if(time<=0)End();return;}
            if(phase==Stage.Lift){
                if(time<=0)Play(Stage.Air,"bubble_fly",0);
                return;
            }
            int next=path[index];
            var from=transform.GetPosition();
            if(!Open(next) || !Open(Grid.PosToCell(gameObject)) || !Landing(path[path.Count-1]) || foam<=20){End();return;}
            var target=Grid.CellToPosCBC(next,Grid.SceneLayer.Creatures);
            target.z=from.z;
            if(Math.Abs(target.x-from.x)>.01f)nav.facing.SetFacing(target.x<from.x);
            float speed=Math.Abs(target.y-from.y)>.01f?1f:1.5f;
            if(Grid.Mass[next]>5)speed*=.75f;
            foam=Math.Max(0,foam-dt);
            var pos=Vector3.MoveTowards(from,target,speed*dt);
            transform.SetPosition(pos);
            if(pos==target && ++index==path.Count)Play(Stage.Land,"bubble_land",.5f);
        }
    }

    [HarmonyPatch(typeof(CreatureFallMonitor.Instance),"ShouldFall")]
    static class BubbleSuspension
    {
        static void Postfix(CreatureFallMonitor.Instance __instance,ref bool __result){
            if(__result && __instance.gameObject.GetComponent<BubbleFlight>()?.Flying==true)__result=false;
        }
    }

    public sealed class BubbleTrip : GameStateMachine<BubbleTrip,BubbleTrip.Instance,IStateMachineTarget,BubbleTrip.Def>
    {
        public sealed class Def:BaseDef {
            internal readonly bool ordered;
            internal Tag Tag=>ordered?BubbleFlight.Order:BubbleFlight.Work;
            public Def():this(false){}
            public Def(bool ordered){this.ordered=ordered;}
            public override string ToString()=>Tag.ToString();
        }
        public new sealed class Instance:GameInstance
        {
            internal BubbleFlight Trip=>GetComponent<BubbleFlight>();
            public Instance(Chore<Instance> chore,Def def):base(chore,def){
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,def.Tag);
            }
        }
        public State startTrip,done;
        public override void InitializeStates(out BaseState start){
            start=startTrip;
            root.Exit(s=>s.Trip.End());
            startTrip.Enter(s=>s.Trip.Begin(s.def.ordered)).Transition(done,s=>s.Trip.Done,UpdateRate.SIM_200ms);
            done.BehaviourComplete(s=>s.def.Tag);
        }
    }
}

