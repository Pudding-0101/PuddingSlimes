namespace Pudding.Slimes
{
    internal static class BionicRange
    {
        // The post's bottom cell is (0,0). Its upper cell is already row +1.
        internal static int Horizontal(int tier)=>tier==1?15:tier==4?40:20;
        internal static int Vertical(int tier)=>tier==1?2:tier==2?5:tier==4?20:10;
        internal static string Describe(int tier){
            int x=Horizontal(tier),y=Vertical(tier);
            return SlimeText.Fmt("以充电站基座为中心，左右各 {0} 格，上下各 {1} 格。基座所在行为第 0 行。",
                       "From the charging station’s base tile (row 0), the work area extends {0} tiles left and right and {1} tiles up and down.",x,y);
        }
        internal static bool Inside(int tier,int dx,int dy)
        {
            if(tier<1 || tier>4)return false;
            int x=Horizontal(tier),y=Vertical(tier);
            return dx>=-x && dx<=x && dy>=-y && dy<=y;
        }
        // Supplemental filter only. Native collision, support and ladder checks still apply.
        internal static bool Step(int tier,int x,int y,int nx,int ny,bool ladder)
        {
            if(!Inside(tier,x,y) || !Inside(tier,nx,ny)) return false;
            long dx=(long)nx-x,dy=(long)ny-y;
            if(ladder) return tier>=3 && dx==0 && (dy==1 || dy==-1);
            if((dx==2 || dx==-2) && dy==0)return true;
            return dx>=-1 && dx<=1 && dy>=-1 && dy<=1 && (dx!=0 || dy!=0);
        }
    }
}
