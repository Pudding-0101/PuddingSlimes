using System.Collections.Generic;

namespace Pudding.Slimes
{
    public sealed partial class BionicCharger
    {
        internal const int MaxUnits=3;
        private readonly List<BionicLeash> members=new List<BionicLeash>(MaxUnits);
        private readonly List<BionicLeash> line=new List<BionicLeash>(MaxUnits);
        internal bool HasSpace=>members.Count<MaxUnits;
        internal bool Admit(BionicLeash unit){
            if(members.Contains(unit))return true;
            if(!HasSpace)return false;
            members.Add(unit);
            return true;
        }
        internal void Forget(BionicLeash unit){
            LeaveLine(unit);
            members.Remove(unit);
        }
        internal void LeaveLine(BionicLeash unit){
            line.Remove(unit);
            unit.waitingCell=-1;
        }
        internal bool HasTurn(BionicLeash unit)=>line.Count==0 || line[0]==unit;
        internal bool RequestTurn(BionicLeash unit){
            if(!members.Contains(unit))return false;
            if(!line.Contains(unit))line.Add(unit);
            return HasTurn(unit);
        }
        internal bool Vacant(BionicLeash unit,int cell){
            foreach(var other in members)
                if(other!=unit && other.waitingCell==cell)return false;
            return true;
        }
    }

    public sealed partial class BionicLeash
    {
        internal int waitingCell=-1;
        void WaitInLine(int c,float dt){
            battery.Travel(dt,idle:true);
            // An empty unit off the dock cannot advance. Leave its binding intact for rescue.
            if(!battery.HasEnergy && c!=anchor){
                Home.LeaveLine(this);
                battery.InDockQueue=false;
                Strand();
            }
        }
        int SideCell(int c,BionicCharger post){
            int near=c<anchor?anchor-1:anchor+1;
            int far=2*anchor-near;
            bool left=Edge(anchor,near) && !Grid.HasDoor[near] && Edge(near,anchor),right=Edge(anchor,far) && !Grid.HasDoor[far] && Edge(far,anchor);
            if(left && post.Vacant(this,near))return near;
            if(right && post.Vacant(this,far))return far;
            // Prefer one on each side. A second position is two normal steps,
            // never a jump over an occupied floor cell.
            if(left!=right){
                int first=left?near:far, rear=first+(first-anchor);
                if(Edge(first,rear) && !Grid.HasDoor[rear] && Edge(rear,first) && post.Vacant(this,rear))return rear;
            }
            return c;
        }
        bool RearSlot(int cell){
            int d=cell-anchor;
            return (d==2 || d==-2) && Edge(cell,anchor+d/2) && Edge(anchor+d/2,anchor);
        }
        bool ApproachingRear(int c)=>waitingCell>=0 && c!=anchor && waitingCell-anchor==2*(c-anchor)
            && RearSlot(waitingCell);
        void QueueStep(int c){
            if(!battery.ReadyToMove)return;
            int next=c==anchor && RearSlot(waitingCell)?anchor+(waitingCell-anchor)/2:waitingCell;
            if(!Edge(c,next))return;
            pause=0;ResetPath();start=c;path.Push(next);
            motion.BeginStep(c,next,cargo.Loaded);
        }
        // A unit with no charging request must never hold the plug for a full bin.
        bool ParkWithCargo(int c,BionicCharger post){
            post.LeaveLine(this);
            returning=false;idleAtPost=false;pause=0;
            if(c!=anchor && System.Math.Abs(c-anchor)!=1 && !RearSlot(c))return false;
            waitingCell=c==anchor || !post.Vacant(this,c)?SideCell(c,post):c;
            if(waitingCell!=c){
                if(c!=anchor && !Edge(c,waitingCell))return false;
                QueueStep(c);
            }else{
                ResetPath();
                battery.WaitingForRoom=true;
            }
            return true;
        }
        // Ask for the dock only on the final step. Work elsewhere never reserves it.
        bool QueueAtPost(int c,BionicCharger post,float dt){
            bool service=battery.TopUp || returning && battery.NeedsCharge;
            if(!service && cargo.Loaded && BionicRules.WaitForSpace(cargo.Carried,post.FreeCargo))
                return ParkWithCargo(c,post);
            if(!service)post.LeaveLine(this);
            if(service?post.RequestTurn(this):post.HasTurn(this)){
                waitingCell=-1;
                return false;
            }
            waitingCell=SideCell(c,post);
            if(c==waitingCell){
                ResetPath();
                battery.InDockQueue=true;
                WaitInLine(c,dt);
                pause=0;
                return true;
            }
            if(c!=anchor && !Edge(c,waitingCell))return false; // cross the base first
            QueueStep(c);
            return true;
        }
    }
}
