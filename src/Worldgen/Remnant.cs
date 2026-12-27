using System;
using static System.Math;
using Rock=Pudding.Slimes.TitaniumTerrain.Rock;

namespace Pudding.Slimes
{
    // Geometry in local tiles, with (0,0) at the lower left. Keep the gameplay
    // anchors stable; noise is restricted to rock faces, veins and gas margins.
    internal static partial class Remnant
    {
        internal const int PadY=158;
        const float MineC=75f;
        internal const float DirtFactor=2f;
        internal const int LabX=96,LabY=112,DroneX=99,DroneY=113;
        internal const int StoreX=30,StoreY=49,MineX=97,MineY=51;
        internal const int TinX=29,TinY=18,VentX=97,VentY=19;
        internal static readonly SimHashes Tin=(SimHashes)Hash.SDBMLower(SlimeField.TinOre);
        static Rock Fill(SimHashes id,float kg,float c)=>new Rock(id,kg,c+273.15f);
        static Rock Seal(float c)=>Fill(SimHashes.Katairite,500,c);
        static Rock Gas(float kg,float c)=>Fill(TitaniumTerrain.Gas,kg,c);
        static Rock Bed(float c)=>Fill(SimHashes.IgneousRock,1840,c);
        static Rock Space=>new Rock(SimHashes.Vacuum,0,0);
        static double Sq(double n)=>n*n;
        internal static bool Vale(int x,int y)=>Sq((x-X)/19.0)+Sq((y-Y)/13.0)<=1;

        // The split follows a crooked fault. Each side has its own spine and
        // secondary lobes. The anchors are fixed but no rectangular clipping is used.
        static double Oval(double x,double y,double cx,double cy,double rx,double ry,double slope=0)
            =>Sq((x-cx-slope*(y-cy))/rx)+Sq((y-cy)/ry);

        static double Noise(double x,double y,double f)=>
            .11*Sin(.32*x+.16*y+f)+.07*Cos(.44*y-.23*x-f)+.044*Sin(.85*x+.61*y+f)+.028*Cos(1.9*x-1.13*y);

        static Rock Natural(int x,int y,double phase,int grade)
        {
            double fx=63+5.5*Sin(y*.082+phase)+2.5*Cos(.175*y+.4*phase);
            double fy=78+.115*(x-64)+4.7*Sin(.12*x+phase)+1.8*Cos(.27*x-phase);
            bool left=x<fx,upper=y>fy;
            if(x<3 || x>W-4 || y<4 || Abs(x-fx)<4.5 || Abs(y-fy)<4.2)return Space;
            if(left && y>=PadY && x>=15 && x<=45)return Space;
            double r=Noise(x,y,phase);
            double u=x+1.8*Sin(y*.21+phase),v=y+1.6*Cos(x*.22-phase);
            double shell,cavity;
            float pressure;
            if(upper && left){
                shell=Min(Oval(u,v,30,117,26,36,.19),Min(Oval(u,v,27,141,21,23,-.43),Oval(u,v,16,100,14,19,-.32)));
                cavity=Min(Oval(u,v,44,139,7,10,-.24),
                    Min(Oval(u,v,25,94,14,5,.62),Oval(u,v,34,98,9,4)));
                pressure=2.2f;
            }else if(upper){
                shell=Min(Oval(u,v,95,125,24,38,.35),Min(Oval(u,v,103,107,21,17,-.5),
                    Min(Oval(u,v,110,151,14,23,-.24),Oval(u,v,81,129,13,19,-.38))));
                cavity=Min(Min(Oval(u,v,104,147,10,15,.24),Oval(u,v,89,139,12,7,-.5)),
                    Min(Oval(u,v,102,101,12,5,.73),Oval(u,v,87,104,6,4)));
                pressure=3.2f;
            }else if(left){
                shell=Min(Oval(u,v,28,37,23,31,.38),Min(Oval(u,v,20,48,16,20,-.35),
                    Min(Oval(u,v,42,54,10,16,-.45),Oval(u,v,33,18,15,13,-.75))));
                cavity=Min(Oval(u,v,19,36,9,6,-.78),Oval(u,v,34,33,12,4,.4));
                pressure=4;
            }else{
                shell=Min(Oval(u,v,96,41,22,38,-.14),Min(Oval(u,v,112,61,12,23,-.24),
                    Min(Oval(u,v,84,37,13,17,-.48),Oval(u,v,107,23,14,17,.52))));
                cavity=Min(Oval(u,v,86,32,6,11,-.4),Oval(u,v,107,37,12,5,.85));
                pressure=4;
            }
            double edge=shell+r;
            if(edge>1)return Space;
            float temp=(float)(upper?22-.65*(y-Y):40-.48*(y-35));
            if(cavity<1+1.8*r && edge<.81)return Gas(pressure,temp);
            if(edge>.81)return Fill(SimHashes.MaficRock,1600,temp);
            if(Abs(cavity-1.25)<.22 || Abs(Sin(.21*x+.12*y+phase+.42*Cos(.3*y)))<.16+.035*grade)
                return Fill(TitaniumTerrain.Ore,(14+(x*3+y*7)%6)*2.5f*(1f+grade*.25f),temp);
            return (Sin(.27*x+.12*y+phase)>.3 && (!left || !upper))
                ?Fill(SimHashes.Granite,1840,temp):Bed(temp);
        }

        // Only keep land connected to one of the four main fragments. Detached
        // single pixels produced by the contour must not block a rocket or bridge a gap.
        static void Trim(Rock[] a)
        {
            var seen=new bool[a.Length];
            var cells=new System.Collections.Generic.Queue<int>();
            void Visit(int i){
                if(i<=0 || i>=a.Length || seen[i] || a[i].element==SimHashes.Vacuum)return;
                seen[i]=true;cells.Enqueue(i);
            }
            Visit(X+157*W);Visit((LabX-3)+(LabY+16)*W);Visit(StoreX+(StoreY+3)*W);Visit(MineX+(MineY+3)*W);
            while(cells.Count>0){
                int i=cells.Dequeue();
                Visit(i-1);Visit(i+1);Visit(i-W);Visit(i+W);
            }
            for(int i=0;i<a.Length;i++)if(!seen[i])a[i]=Space;
        }

        internal static Rock[] Paint(int seed,string[] traits)
        {
            var a=new Rock[W*H];
            double phase=(uint)seed*2.39996322972865%(2*PI);
            int grade=TitaniumOreBudget.Trait(traits);
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)a[x+y*W]=Natural(x,y,phase,grade);
            void Set(int x,int y,Rock rock){a[x+y*W]=rock;}
            // Only the footings are level. Broken shoulders taper into basalt.
            for(int x=13;x<=46;x++)for(int y=145;y<PadY;y++){
                if(Abs(x-X) > 12+(PadY-y)*.43+Sin(y*.7+phase))continue;
                if(y>=154 || a[x+y*W].element==SimHashes.Vacuum)Set(x,y,Fill(SimHashes.MaficRock,1600,-12));
            }
            for(int y=Y-17;y<=Y+17;y++)for(int x=X-24;x<=X+24;x++)
                if(Oval(x,y,X,Y,23,16.5)<=1+.42*Noise(x,y,phase))Set(x,y,Bed(22));
            // Grow an irregular 60-tile CO2 pocket. The mass stays 150 kg.
            var fuel=new System.Collections.Generic.List<(double score,int i)>();
            for(int y=130;y<=150;y++)for(int x=9;x<=30;x++){
                double z=Oval(x,y,20,139,7,3,-.65)+Noise(x,y,phase)*1.45;
                if(z<3.25)Set(x,y,Bed(5));
                fuel.Add((z,x+y*W));
            }
            fuel.Sort((a1,b1)=>a1.score!=b1.score?a1.score.CompareTo(b1.score):a1.i.CompareTo(b1.i));
            for(int j=0;j<60;j++)a[fuel[j].i]=Fill(SimHashes.CarbonDioxide,2.5f,5);
            for(int y=129;y<=153;y++)for(int x=29;x<=31;x++)Set(x,y,Bed(18));
            for(int k=0;k<10;k++)Set(35+k/2,131+k%2+k/5,Fill(SimHashes.Cuprite,500,18));

            // The laboratory opens into a collapsed access stair, not a straight shaft.
            for(int y=LabY-4;y<=LabY+16;y++)for(int x=LabX-20;x<=LabX+17;x++){
                int i=x-LabX,j=y-LabY;
                double z=Min(Oval(i,j,0,4,14,9,.3),Oval(i,j,-10,2,8,4,.6))+Noise(x,y,phase);
                if(z<1.4)Set(x,y,Bed(22));
                if(z<.82 || (i>=-10 && i<=10 && j>=0 && j<=6) ||
                    (i>=-7 && i<=9 && j>=6 && j<=10))Set(x,y,Space);
                if(i>=-17 && i<=-10 && j>=0 && j<=2+(i+18)/4)Set(x,y,Space);
            }

            void Hall(int cx,int cy,float c,float p,bool mine){
                for(int j=-10;j<=16;j++)for(int i=-21;i<=21;i++){
                    int x=cx+i,y=cy+j;
                    double z=Min(Oval(i,j,0,3,17,8.5,mine ? .38 : -.35),
                        mine?Oval(i,j,7,7,8,9,.24):Oval(i,j,-8,-1,8,6,-.2))+.7*Noise(x,y,phase);
                    if(z<1.26)Set(x,y,Seal(c));
                    if(z<.88)Set(x,y,Bed(c));
                    if(z<.58 || (i>=-11 && i<=10 && j>=0 && j<=5) ||
                       (mine && i>=2 && i<=7 && j>=5 && j<=9) ||
                       (!mine && i>=-10 && i<=-4 && j>=-3 && j<=0))Set(x,y,Gas(p,c));
                }
            }
            Hall(StoreX,StoreY,-20,2.5f,false);
            Hall(MineX,MineY,MineC,7.5f,true);
            for(int j=0;j<3;j++)for(int i=0;i<3-j;i++)
                Set(StoreX+8+i+j,StoreY+1+j,Fill(SimHashes.Ice,1500,-20));
            for(int j=0;j<4;j++)for(int i=0;i<(j<2?4:2);i++)
                Set(MineX+7+i+(j<2?0:2),MineY+1+j,Fill(SimHashes.OxyRock,150,MineC));
            Set(MineX+6,MineY+1,Fill(Tin,100,MineC));Set(MineX+7,MineY+2,Fill(Tin,100,MineC));
            void Vent(int cx,int cy,int sign){
                for(int j=-9;j<=13;j++)for(int i=-15;i<=15;i++){
                    int x=cx+i,y=cy+j;
                    double z=Oval(i,j,0,2.4,10,7,sign*.43)+.64*Noise(x,y,phase);
                    if(z<1.32)Set(x,y,Seal(55));
                    if(z<.73)Set(x,y,Fill(SimHashes.Obsidian,1000,60));
                    // Pack the old cavity up to the obsidian lining, not just the vent footprint.
                    if(z<.46 && j>=0)Set(x,y,Fill(SimHashes.IgneousRock,1600,60));
                }
                for(int dx=-1;dx<=2;dx++){
                    Set(cx+dx,cy-1,Fill(SimHashes.Unobtanium,20000,60));
                    for(int j=0;j<=3;j++)Set(cx+dx,cy+j,Fill(SimHashes.IgneousRock,1600,60));
                }
            }
            Vent(TinX,TinY,-1);Vent(VentX,VentY,1);
            // A breach may expose the lab, but never a pressurized mine, a gas
            // lens or the fuel. Only close accidental paths to exterior vacuum.
            for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++){
                int i=x+y*W;
                if(a[i].element!=TitaniumTerrain.Gas && a[i].element!=SimHashes.CarbonDioxide)continue;
                void Close(int j){if(a[j].element==SimHashes.Vacuum)a[j]=Bed(a[i].temp-273.15f);}
                Close(i-1);Close(i+1);Close(i-W);Close(i+W);
            }
            Trim(a);
            return a;
        }
    }
}
