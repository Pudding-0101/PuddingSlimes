using System;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Keep both one-cell transitions. ONI still checks the path, contacts and
    // destination at the midpoint. Only the two straight segments share a clip.
    internal sealed class SlimeHop : TransitionDriver.OverrideLayer
    {
        private enum Step { None, Short, First, Second }
        private Step step;
        private int lastFrame = -1, nextCell, tick, duration, rest;
        private float targetX, span;
        private const string Walk = "walk_loop";

        private SlimeHop(Navigator nav) : base(nav) {}
        internal static void Attach(GameObject instance)
        {
            var nav = instance.GetComponent<Navigator>();
            nav.transitionDriver.overrideLayers.Add(new SlimeHop(nav));
        }

        private static bool Flat(NavGrid.Transition t) =>
            t.isLooping && t.start == NavType.Floor && t.end == NavType.Floor && t.y == 0 && Math.Abs(t.x) == 1;

        public override void BeginTransition(Navigator nav, Navigator.ActiveTransition t)
        {
            bool consecutive = lastFrame == Time.frameCount;
            lastFrame = -1;
            var nodes = nav.path.nodes;
            if (!Flat(t.navGridTransition) || nodes == null || nodes.Count < 2 ||
                nodes[1].cell != Grid.PosToCell(nav) + t.x)
            {
                step = Step.None;
                return;
            }

            if(SlimeSurface.Afloat(Grid.PosToCell(nav)) || SlimeSurface.Afloat(nodes[1].cell))
            {
                step=Step.None;
                t.preAnim="";
                t.anim="swim_loop";
                t.animSpeed=1f;
                return;
            }
            bool second = consecutive && step == Step.First && nextCell == nodes[1].cell;
            step = Step.Short;
            if (second) step = Step.Second;
            else if (nodes.Count >= 3)
            {
                var next = nav.NavGrid.transitions[nodes[2].transitionId];
                if (Flat(next) && next.x == t.x && nodes[2].cell - nodes[1].cell == t.x &&
                    !SlimeSurface.Afloat(nodes[2].cell))
                {
                    nextCell = nodes[2].cell;
                    step = Step.First;
                }
            }

            // Match TransitionDriver's offset for two-wide actors as well.
            int cell = nodes[1].cell;
            targetX = !t.navGridTransition.useXOffset ? Grid.CellToPosCBC(cell,nav.sceneLayer).x :
                t.x < 0 ? Grid.CellToPosRBC(cell,nav.sceneLayer).x : Grid.CellToPosLBC(cell,nav.sceneLayer).x;
            span = Math.Abs(targetX - nav.transform.position.x);
            tick = second ? HopTiming.Midpoint : 0;
            duration = step == Step.Short ? HopTiming.ShortTicks : HopTiming.LongTicks;
            rest = !consecutive || second || nav.HasTag(GameTags.Creatures.Flee) ? 0 :
                nav.HasTag(GameTags.Idle) ? HopTiming.RestTicks : HopTiming.BusyRestTicks;
            t.preAnim = "";
            t.anim = rest > 0 ? "idle_loop" : Walk;
            t.animSpeed = rest > 0 ? 1f : (float)HopTiming.Hz / duration;
            t.speed = 0f;
        }

        public override void UpdateTransition(Navigator nav, Navigator.ActiveTransition t)
        {
            if (step == Step.None) return;
            if (rest > 0)
            {
                if (--rest == 0)
                {
                    t.anim = Walk;
                    t.animSpeed = (float)HopTiming.Hz / duration;
                    nav.animController.PlaySpeedMultiplier = t.animSpeed;
                    nav.animController.Play(t.anim,KAnim.PlayMode.Loop);
                }
                return;
            }
            ++tick;
            float progress = HopTiming.Progress(tick,duration);
            if (step == Step.First) progress *= 2f;
            if (step == Step.Second) progress = 2f * progress - 1f;
            float left = (targetX - nav.transform.position.x) * t.x;
            t.speed = HopTiming.Speed(left,span,progress,tick >= EndTick);
        }

        private int EndTick => step == Step.First ? HopTiming.Midpoint : duration;

        public override void EndTransition(Navigator nav, Navigator.ActiveTransition t)
        {
            // A completed step calls AdvancePath synchronously. Aborted paths
            // must not carry over the airborne phase into a different chore.
            lastFrame = step != Step.None && tick >= EndTick ? Time.frameCount : -1;
        }
    }

    // Give idle adults a nearby destination, then let the normal idle state
    // handle its 3–9 second wait. Never shorten food, flight or rescue routes.
    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(IdleStates), "MoveToNewCell")]
    internal static class SlimeWander
    {
        // RunQuery is synchronous. Remove the spare while in use so a nested
        // idle callback cannot overwrite the current search.
        [ThreadStatic] private static Nearby spare;
        private sealed class Nearby : IdleStates.MoveCellQuery
        {
            private int origin, range, chosen, probes;
            internal Nearby() : base(NavType.Floor) {}
            internal void Prepare(int start, int distance)
            {
                origin=start;
                range=distance;
                chosen=Grid.InvalidCell;
                probes=0;
            }
            public override int GetResultCell() => chosen;
            public override bool IsMatch(int cell, int parent_cell, int cost)
            {
                if (cell == origin) return false;
                if (++probes > 12) return true;
                int distance = Grid.GetCellRange(origin,cell);
                if (distance > range) return chosen != Grid.InvalidCell;
                base.IsMatch(cell,parent_cell,cost);
                if (base.GetResultCell() != cell) return false;
                // Equal-cost paths can always visit the right side first.
                // Give the other side an equal chance when both are clear.
                bool otherSide = chosen != Grid.InvalidCell && Grid.GetCellRange(origin,chosen) == range;
                if (!otherSide || distance == range) chosen = cell;
                return otherSide || (distance == range && UnityEngine.Random.value < .5f);
            }
        }
        private static bool Prefix(IdleStates.Instance smi)
        {
            var nav = smi.navigator;
            if (!smi.kpid.HasTag(SlimeFactory.Marker) || smi.kpid.HasTag(GameTags.StationaryIdling) ||
                nav.CurrentNavType != NavType.Floor || nav.GetDef<BabyMonitor.Def>() != null) return true;
            int origin = Grid.PosToCell(nav);
            // The old field initializer drew the range before the native constructor
            // randomized its iteration budget. Keep both draws in the same order.
            int range = UnityEngine.Random.Range(1,3) * 2;
            var query = spare;
            spare = null;
            int cell;
            try
            {
                if (query == null) query = new Nearby();
                else query.Reset(NavType.Floor);
                query.Prepare(origin,range);
                query.allowLiquid = smi.kpid.HasTag(GameTags.Amphibious);
                query.submerged = smi.kpid.HasTag(GameTags.Creatures.Submerged);
                nav.RunQuery(query);
                cell = query.GetResultCell();
            }
            finally { spare = query; }
            if (!Grid.IsValidCell(cell) || !nav.CanReach(cell)) return true;
            nav.GoTo(cell);
            return false;
        }
    }
}
