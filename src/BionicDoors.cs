using System.Collections.Generic;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed partial class BionicLeash
    {
        // Planning never opens a door. Only the current physical step fills this list.
        private readonly List<Door> stepDoors=new List<Door>(2);
        private readonly List<Door> heldDoors=new List<Door>(2);
        private static Door DoorAt(int c){
            if(!Grid.IsValidCell(c) || !Grid.HasDoor[c])return null;
            var obj=Grid.Objects[c,(int)ObjectLayer.Building];
            return obj==null?null:obj.GetComponent<Door>();
        }
        static bool HorizontalDoor(int cell){
            var door=DoorAt(cell);
            // Door uses this flag for a placement rotated away from vertical.
            return door!=null && ((INavDoor)door).isSpawned && door.ShouldBlockFallingSand;
        }
        int Neighbor(int at,int dx,int dy){
            int next=at+dx+dy*width;
            // A ladder stops below a horizontal door. Traverse the opening in one
            // motion, without treating a door cell as a ladder, floor or work site.
            if(dx==0 && dy!=0 && tier==3 && HorizontalDoor(next))return next+dy*width;
            return next;
        }
        bool ThroughHatch(int from,int to,List<Door> touched){
            int middle=(from+to)/2;
            int bottom=from<to?from:to;
            return tier==3 && Grid.HasLadder[bottom] && HorizontalDoor(middle) &&
                (!Inside(from) || Inside(to)) && Pass(middle,from,touched);
        }
        bool Pass(int c,int from=-1,List<Door> touched=null){
            if(!Grid.IsValidCell(c) || Grid.WorldIdx[c]!=world)return false;
            if(!Grid.HasDoor[c])return !Grid.Solid[c] && !Grid.CritterImpassable[c];
            var door=DoorAt(c);
            if(door==null || !((INavDoor)door).isSpawned || door.isSealed ||
                door.CurrentState==Door.ControlState.Locked)return false;
            if(from>=0){
                int model=BionicDoorModels.Id(tier);
                if(model==0 || !Grid.HasPermission(c,model,BionicDoorModels.RobotId,from,NavType.Floor))return false;
            }
            if(touched!=null && !touched.Contains(door))touched.Add(door);
            return true;
        }
        // A door can span multiple tested cells. Balance Open/Close once per
        // door per chassis, including when a step is abandoned or a unit is moved.
        internal void ReleaseDoors(int occupied=-1){
            if(heldDoors.Count==0)return;
            var keep=DoorAt(occupied);
            for(int i=heldDoors.Count-1;i>=0;i--){
                var door=heldDoors[i];
                if(door!=null && door==keep)continue;
                heldDoors.RemoveAt(i);
                if(door!=null && ((INavDoor)door).isSpawned)door.Close();
            }
        }
        internal bool CheckStep(int from,int next,out bool ready){
            ready=false;
            stepDoors.Clear();
            if(!CanLand(from,next,stepDoors))return false;
            ready=true;
            foreach(var door in stepDoors){
                if(!heldDoors.Contains(door)){door.Open();heldDoors.Add(door);}
                if(!door.IsOpen())ready=false;
            }
            return true;
        }
    }
}
