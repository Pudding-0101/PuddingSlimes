namespace Pudding.Slimes
{
    internal static class VoltRules
    {
        internal const float Watts=480,JPerKcal=10,Output=400,Period=2,Contact=.8f;
        internal const float KcalPerSecond=Watts/JPerKcal;
        // The native circuit charges in 0.2 s steps. The energy meter stores cal.
        private const float CalPerWattTick=0.2f*1000f/JPerKcal;
        internal static float Demand(float now,float max)=>System.Math.Min(Watts,System.Math.Max(0,max-now)/CalPerWattTick);
        internal static float Calories(float watts)=>watts*CalPerWattTick;
    }
    internal static class StaticCharge
    {
        internal const int Capacity=100, Radius=4;
        internal const float Windup=2f;
        internal static int Clamp(int presses)=>System.Math.Max(0,System.Math.Min(Capacity,presses));
        internal static int Contact(int presses)=>System.Math.Min(Capacity,Clamp(presses)+1);
        internal static bool InReach(int dx,int dy)=>dx*dx+dy*dy<=Radius*Radius;
        // The preview and the discharge both originate in the tile the slime stands on.
        // The game's fast solid ray skips diagonal corner pairs. Reject sealed corners too.
        internal static bool Reaches(int center,int cell)
        {
            if(!Grid.IsWorldValidCell(center) || !Grid.IsWorldValidCell(cell) ||
                Grid.WorldIdx[center]!=Grid.WorldIdx[cell] || Grid.IsSolidCell(cell))return false;
            if(center==cell)return true;
            var a=Grid.CellToXY(center);
            var b=Grid.CellToXY(cell);
            int dx=b.x-a.x,dy=b.y-a.y;
            if(!InReach(dx,dy) || !Grid.FastTestLineOfSightSolid(a.x,a.y,b.x,b.y))return false;
            if(dx==0 || dy==0)return true;
            int w=System.Math.Abs(dx),h=System.Math.Abs(dy),sx=System.Math.Sign(dx),sy=System.Math.Sign(dy);
            for(int i=0,j=0;i<w && j<h;){
                int d=(2*i+1)*h-(2*j+1)*w;
                if(d==0 && Grid.IsSolidCell(Grid.XYToCell(a.x+(i+1)*sx,a.y+j*sy)) &&
                           Grid.IsSolidCell(Grid.XYToCell(a.x+i*sx,a.y+(j+1)*sy)))return false;
                if(d<=0)i++;
                if(d>=0)j++;
            }
            return true;
        }
    }
}
