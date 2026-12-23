using System.Collections.Generic;

namespace Pudding.Slimes
{
    public sealed partial class BionicCharger
    {
        internal const int MaxUnits=3;
        private readonly List<BionicLeash> members=new List<BionicLeash>(MaxUnits);
        private readonly List<BionicLeash> line=new List<BionicLeash>(MaxUnits);
        // Only idle, eligible units poll this queue. Pending requests expire after
        // two missed simulation ticks, so an unavailable unit cannot block its peers.
        private readonly List<BionicLeash> searches=new List<BionicLeash>(MaxUnits);
        private double nextSearch;
        internal bool TryIdleSearch(BionicLeash unit,double now){
            if(members.Count<=1){searches.Clear();return true;}
            for(int i=searches.Count-1;i>=0;i--){
                var pending=searches[i];
                if(pending==null || now-pending.LastIdleRequest>.45)searches.RemoveAt(i);
            }
            unit.LastIdleRequest=now;
            if(!searches.Contains(unit))searches.Add(unit);
            if(now+.0001<nextSearch || searches[0]!=unit)return false;
            searches.RemoveAt(0);
            nextSearch=now+BionicLeash.IdleSearchInterval;
            return true;
        }
        internal bool HasSpace=>members.Count<MaxUnits;
        internal bool Admit(BionicLeash unit){
            if(members.Contains(unit))return true;
            if(!HasSpace)return false;
            members.Add(unit);
            return true;
        }
        internal void Forget(BionicLeash unit){
            LeaveLine(unit);
            searches.Remove(unit);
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
        internal bool ParkedAtBase(BionicLeash unit,int cell){
            foreach(var other in members){
                if(other==null || Grid.PosToCell(other.gameObject)!=cell || other.gameObject.HasTag(GameTags.Stored))continue;
                return other!=unit;
            }
            return false;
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
        // A parking spot needs a way both in and out. Use the same step,
        // clearance and door checks as the pilot, including one-tile ledges.
        bool ParkingEdge(int from,int to)=>Grid.IsValidCell(to) && !Grid.HasDoor[to] &&
            Edge(from,to) && Edge(to,from);
        int Beside(int from,int dir){
            int cell=from+dir;
            if(ParkingEdge(from,cell))return cell;
            if(ParkingEdge(from,cell-width))return cell-width;
            if(ParkingEdge(from,cell+width))return cell+width;
            return -1;
        }
        bool FrontSlot(int cell)=>System.Math.Abs(cell%width-anchor%width)==1 && ParkingEdge(anchor,cell);
        int SideCell(int c,BionicCharger post){
            int dir=c%width<anchor%width?-1:1;
            int near=Beside(anchor,dir),far=Beside(anchor,-dir);
            // Keep the right-hand locker visible. Use its tile as a fallback
            // when the station is against a wall or only one side is reachable.
            if(post.HasLockerBay){
                int right=dir>0?near:far,left=dir>0?far:near;
                int outside=right>=0?Beside(right,1):-1;
                if(dir<0 && left>=0 && post.Vacant(this,left))return left;
                if(outside>=0 && post.Vacant(this,outside))return outside;
                if(left>=0 && post.Vacant(this,left))return left;
            }
            if(near>=0 && post.Vacant(this,near))return near;
            if(far>=0 && post.Vacant(this,far))return far;
            // Only one walkable side: take two normal steps, never skip the front.
            if((near>=0)!=(far>=0)){
                int rear=Beside(near>=0?near:far,near>=0?dir:-dir);
                if(rear>=0 && post.Vacant(this,rear))return rear;
            }
            return c;
        }
        int RearVia(int cell){
            if(!Grid.IsValidCell(cell))return -1;
            int dx=cell%width-anchor%width;
            if(dx!=2 && dx!=-2)return -1;
            int front=Beside(anchor,dx/2);
            return front>=0 && ParkingEdge(front,cell)?front:-1;
        }
        bool RearSlot(int cell)=>RearVia(cell)>=0;
        bool ApproachingRear(int c)=>waitingCell>=0 && c!=anchor && RearVia(waitingCell)==c;
        void QueueStep(int c){
            if(!battery.ReadyToMove)return;
            int via=c==anchor?RearVia(waitingCell):-1;
            int next=via>=0?via:waitingCell;
            if(!Edge(c,next))return;
            pause=0;ResetPath();start=c;path.Push(next);
            motion.BeginStep(c,next,cargo.Loaded);
        }
        // A unit with no charging request must never hold the plug for a full bin.
        bool ParkWithCargo(int c,BionicCharger post){
            post.LeaveLine(this);
            returning=false;idleAtPost=false;pause=0;
            if(c!=anchor && !FrontSlot(c) && !RearSlot(c))return false;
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
            bool park=!service && !cargo.Loaded && (!post.HasTurn(this) || post.ParkedAtBase(this,anchor));
            // Idle bodies beside an occupied base can still search for jobs.
            // They don't enter the charging queue until they actually need power.
            if(park && c!=anchor && (FrontSlot(c) || RearSlot(c)) && post.Vacant(this,c) &&
                !(post.HasLockerBay && c==anchor+1 && SideCell(c,post)!=c)){
                waitingCell=c;
                if(path.Count==0)return false;
                ResetPath();idleAtPost=true;pause=1.4f;
                battery.Travel(dt,idle:true);return true;
            }
            if(!park && (service?post.RequestTurn(this):post.HasTurn(this))){
                waitingCell=-1;
                return false;
            }
            waitingCell=SideCell(c,post);
            if(c==waitingCell){
                if(park && c==anchor)return false;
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
