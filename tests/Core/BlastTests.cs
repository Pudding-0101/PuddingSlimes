using System;
using System.Collections.Generic;
using Pudding.Slimes;
static class BlastTests
{
    static int n;
    static void Need(bool ok,string msg){if(!ok)throw new Exception(msg);n++;}
    static void Near(double actual,double value,string name){Need(Math.Abs(actual-value)<1e-6,name+" "+actual+" expected "+value);}
    static void FlightLookup()
    {
        var live=new HashSet<int>();
        var cells=new int[65];
        for(int i=0;i<64;i++){live.Add(i);cells[i]=i%16;}
        int reads=0,legacy=0,version=0;
        int Position(int i){reads++;return cells[i];}
        var index=new FlightCells<int>();
        for(int cell=0;cell<197;cell++){
            var result=index.At(cell,version,live,Position);
            int n=0;
            foreach(int i in live){
                legacy++;
                if(cells[i]==cell)Need(result!=null && result[n++]==i,"same-cell order");
            }
            Need((result?.Count??0)==n,"flight count");
        }
        Need(reads==64 && legacy==12608,"index active shots once per chain");
        Console.WriteLine("Flight position reads for 197 cells and 64 active shots: "+legacy+" -> "+reads+" before final checks");
        int previousReads=0,finalChecks=0;
        reads=0;
        for(int i=0;i<64;i++)cells[i]=i<32?i*6:200+i;
        version++;
        for(int c=0;c<197;c++){
            previousReads+=live.Count;
            var here=index.At(c,version,live,Position);
            if(here!=null)foreach(var i in here){
                finalChecks++;
                Need(cells[i]==c && live.Remove(i),"consume each shot exactly once");
            }
        }
        Need(live.Count==32 && reads+finalChecks==96,"outside flights untouched");
        Console.WriteLine("32 inside, 32 outside, including live checks: "+previousReads+" -> "+(reads+finalChecks));
        live.Clear();
        for(int i=0;i<64;i++){live.Add(i);cells[i]=i%16;}
        live.Remove(3);cells[19]=33;version++;
        Need(index.At(3,version,live,Position).Count==2,"removal and movement");
        Need(index.At(33,version,live,Position)[0]==19,"new position");
        live.Add(64);cells[64]=33;version++;
        Need(index.At(33,version,live,Position).Count==2,"launch during chain");
        var random=new Random(713);
        for(int run=0;run<100;run++){
            live.Clear();
            for(int i=0;i<64;i++){
                cells[i]=random.Next(80);
                if(random.Next(4)>0)live.Add(i);
            }
            version++;
            var visited=new HashSet<int>();
            for(int step=0;step<160;step++){
                int cell=random.Next(80);
                if(!visited.Add(cell))continue;
                float expected=0,actual=0;
                foreach(int i in live)if(cells[i]==cell)expected+=(i+1)*.125f;
                var result=index.At(cell,version,live,Position);
                if(result!=null)foreach(int i in result)
                    if(cells[i]==cell && live.Remove(i))actual+=(i+1)*.125f;
                Near(actual,expected,"same combined mass for each new cell");
            }
        }
    }
    static void TntCollection()
    {
        var ordinary=new BlastSpec(false);
        var screenshot=new BlastPulse(1,3,3,0,BlastOrigin.Tnt,BlastMath.BatchKg(20));
        foreach(int x in new[]{1,3,5}){
            long last=0;double saved=0;
            double expected=x==3?1200:960;
            Near(ordinary.Accept(screenshot,3,x,0,ref last,ref saved,out var lost),expected,"20 TNT, three adjacent flywheels at x="+x);
            Near(saved,expected,"independent storage");Near(lost,0,"no overflow");
            Near(ordinary.Accept(screenshot,3,x,0,ref last,ref saved,out lost),0,"one offer per receiver");
        }
        foreach(bool royal in new[]{false,true}){
            var model=new BlastSpec(royal);
            int basic=royal?2:1;
            foreach(float kg in new[]{.5f,10f,19.99f,20f,39.99f,40f,79.99f,80f,159.99f,160f,200f,5000f}){
                int reach=basic+(kg<20?0:kg<40?1:kg<80?2:kg<160?3:4);
                var p=new BlastPulse(2,3,0,0,BlastOrigin.Tnt,kg);
                double full=kg*6d*(royal?2:1);
                for(int x=-7;x<=7;x++)for(int y=-7;y<=7;y++){
                    double offer=model.Offer(p,3,x,y);
                    bool inRange=Math.Max(Math.Abs(x),Math.Abs(y))<=reach;
                    Need(inRange?offer>0 && offer<=full:offer==0,"TNT square, positive corners and bounded energy");
                    Near(model.Offer(p,2,x,y),0,"no cross-world TNT");
                    if(inRange && (x!=0 || y!=0))
                        Need(offer<=model.Offer(p,3,x-Math.Sign(x),y-Math.Sign(y)),"falloff never increases");
                }
            }
            foreach(var kind in new[]{BlastOrigin.Pop,BlastOrigin.ChargedPop}){
                var p=new BlastPulse(3,3,0,0,kind,200);
                Need(model.Offer(p,3,basic,basic)>0 && model.Offer(p,3,basic+1,0)==0,"critter reach independent of TNT mass");
            }
        }
    }
    static void Main()
    {
        TntCollection();
        FlightLookup();
        for(int remaining=1;remaining<=2;remaining++){
            Need(!BlastMath.CanChainFlight(remaining,true),"flying over a ledge is not landing");
            Need(!BlastMath.CanChainFlight(remaining,false),"horizontal flight is protected");
        }
        Need(!BlastMath.CanChainFlight(0,false),"falling after horizontal travel or a blocked shot");
        Need(BlastMath.CanChainFlight(0,true),"a supported shot can chain immediately");
        Need(!BlastMath.CanChainFlight(0,false),"removing the floor restores protection while falling");
        Need(BlastMath.ShotCount(0)==1 && BlastMath.ShotCount(21)==20,"old saves and batch limit");
        for(int count=1;count<=20;count++){
            float kg=count*10;
            Near(BlastMath.BatchKg(count),kg,"TNT batch mass");
            for(int held=0;held<=200;held++){
                bool request=held<BlastMath.RefillBelow(count);
                Need(request==(held<100 || held<kg),"half stock or insufficient for selected burst");
            }
            Need(BlastMath.RequestCount(false,true,count,kg)==count,"exact stock");
            Need(BlastMath.RequestCount(false,true,count,kg-.01f)==0,"no partial batch");
            Need(BlastMath.RequestCount(true,true,count,200)==0 && BlastMath.RequestCount(true,false,count,200)==0,"no repeat");
        }
        var tnt=new BlastPulse(1,3,4,7,BlastOrigin.Tnt,10);
        var batch=new BlastPulse(2,3,4,7,BlastOrigin.Tnt,90);
        foreach(bool royal in new[]{false,true})
        {
            var spec=new BlastSpec(royal);
            Need(BlastSpec.Width==2 && BlastSpec.Height==1 && BlastSpec.DriveX==0 &&
                BlastSpec.BatteryX==1,"left power and input, right indicator output");
            Need(spec.MeterFrame(0)==0 && spec.MeterFrame(.01)==1 && spec.MeterFrame(double.NaN)==0,"empty or trace");
            for(int i=0;i<BlastSpec.MeterFrames;i++)
                Need(spec.MeterFrame(i*spec.Capacity/100.0)==i,"battery gauge "+i);
            Need(spec.MeterFrame(spec.Capacity-.01)==99 && spec.MeterFrame(spec.Capacity+.01)==100,"full indication");
            Need(spec.MeterFrame(.49999*spec.Capacity)==49 && !spec.Green(.49999*spec.Capacity,50),"gauge below threshold");
            Need(!spec.Green(.001*spec.Capacity,1) && spec.Green(.01*spec.Capacity,1),"threshold always uses stored energy");
            int m=royal?2:1,count=0;
            for(int x=0;x<=8;x++)
            for(int y=2;y<=12;y++)
            {
                double incoming=spec.Offer(tnt,3,x,y);
                if(incoming>0)count++;
                Near(spec.Offer(tnt,4,x,y),0,"world");
                if(Math.Abs(x-4)>spec.Reach || Math.Abs(y-7)>spec.Reach)Near(incoming,0,"bounds");
                else Near(incoming,60*m*(1-.2*Math.Max(0,Math.Sqrt((x-4)*(x-4)+(y-7)*(y-7))-1)),"distance");
            }
            Need(count==(royal?25:9),"square");
            Near(spec.Offer(batch,3,4,8),540*m,"batch kg");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.Tnt,1.5),3,4,7),9*m,"fractional kg");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.Tnt,float.NaN),3,4,7),0,"NaN");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.Tnt,-1),3,4,7),0,"negative");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.Pop,0),3,4,7),100*m,"pop");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.ChargedPop,0),3,4,7),300*m,"charged");
            long last=0;double saved=0,lost;
            Near(spec.Accept(tnt,3,4,7,ref last,ref saved,out lost),60*m,"accept");
            Near(spec.Accept(tnt,3,4,7,ref last,ref saved,out lost),0,"duplicate");
            saved=spec.Capacity-1.25;
            Near(spec.Accept(batch,3,4,7,ref last,ref saved,out lost),1.25,"clip");
            Near(lost,540*m-1.25,"overflow");
            Near(spec.Generate(ref saved,.2,false),0,"disabled");
            double sum=0;
            for(int i=0;i<3000;i++)sum+=spec.Generate(ref saved,.2,true);
            Near(saved,0,"600s empty");
            Near(sum,spec.Capacity*1000,"600s output");
            saved=.018;
            Near(spec.Generate(ref saved,.2,true),18,"last partial");
            Need(!spec.Green(spec.Capacity/2-.001,50) && spec.Green(spec.Capacity/2,50),"50% boundary");
            Need(spec.Green(0,0) && spec.Green(spec.Capacity,100),"threshold extremes");
        }
        int angry=0;
        for(int i=0;i<150;i++)angry=BlastMath.AdvanceAnger(-10f,angry);
        Need(angry==150,"Happiness -10 counts toward 30 s");
        Need(BlastMath.AdvanceAnger(-9.01f,angry)==151,"strictly below -9 for more than 30 s");
        Need(BlastMath.AdvanceAnger(-9f,angry)==0 && BlastMath.AdvanceAnger(-8.99f,angry)==0,"-9 or higher resets anger");
        Need(BlastMath.AdvanceAnger(-10f,BlastMath.AdvanceAnger(-9f,angry))==1,"a new dip starts a fresh timer");
        foreach(int h in new[]{1,3,5,8,10,12,20,50}){
            int seconds=60+720/Math.Min(h,12);
            Near(BlastMath.Period(h),seconds,"period at "+h);
            double progress=0;
            for(int i=1;i<=seconds*5;i++){
                progress=BlastMath.AdvanceBurst(progress,h,.2f);
                Need((progress==1)==(i==seconds*5),"burst on exact tick "+h+"/"+i);
            }
            Near(BlastMath.AdvanceBurst(progress,h,1f),1,"hold at destination deadline");
        }
        Need(double.IsPositiveInfinity(BlastMath.Period(0)) && double.IsPositiveInfinity(BlastMath.Period(-11)),"nonpositive pause");
        Near(BlastMath.AdvanceBurst(.5,-1,.2f),.5,"paused progress");
        Near(BlastMath.Remaining(.5,10),66,"halfway to burst");
        Near(BlastMath.Remaining(.5,20),60,"mood change retains fraction");
        Near(BlastMath.Remaining(BlastMath.AdvanceBurst(0,10,124),10),BlastMath.TravelLead,"departure");
        var stands=new Dictionary<int,BurstStand>();
        var choice=new BurstStand();
        Need(!choice.Consider(stands,10,-1,1200,4800) && !choice.Found,"unreachable collector");
        Need(choice.Consider(stands,15,10,100,1200),"ordinary reachable");
        Need(!choice.Consider(stands,13,8,200,25),"insufficient space loses");
        Need(choice.Consider(stands,12,30,200,4800),"larger capture wins");
        Need(choice.Consider(stands,14,12,200,800) && choice.Cell==14,"shorter route for equal energy");
        Need(!choice.Consider(stands,15,1,0,800),"outside collector range");
        Need(choice.Consider(stands,11,12,200,800) && choice.Cell==11,"stable tie break");
        Need(choice.Consider(stands,13,8,50,50) && choice.Count==2 && choice.Energy==75,"two receivers beat one royal");
        Need(choice.Consider(stands,15,10,50,50) && choice.Energy==150,"sum actual capture at equal count");
        Need(choice.Consider(stands,13,8,100,0) && choice.Count==3 && choice.Energy==75,"full intact receiver adds coverage only");
        foreach(int kg in new[]{1,10,19,20,39,40,79,80,159,160,2020})
        {
            int r=BlastMath.Radius(kg);
            int expected=kg<20?4:kg<40?5:kg<80?6:kg<160?7:8;
            Need(r==expected,"radius");
        }
        foreach(var id in new[]{"Minion","Hatch","PuddingBlueSlime","PuddingBlazingSteelSlimeBaby",
            "PuddingPopSlime","PuddingPopSlimeBaby","PuddingChargedPopSlime","PuddingChargedPopSlimeBaby","PuddingLightningSlime","PuddingLightningSlimeBaby"})
        {
            bool immune=id.StartsWith("PuddingChargedPop") || id.StartsWith("PuddingPop") || id.StartsWith("PuddingLightning");
            int amount(int n)=>immune?0:n;
            Need(BlastMath.DamageTo(BlastOrigin.Tnt,false,id,BlastMath.ShotKg)==amount(5),"TNT "+id);
            Need(BlastMath.DamageTo(BlastOrigin.Pop,false,id,0)==amount(10),"anger "+id);
            Need(BlastMath.DamageTo(BlastOrigin.ChargedPop,false,id,0)==amount(50),"charged anger "+id);
            Need(BlastMath.DamageTo(BlastOrigin.Pop,true,id,0)==amount(5),"joy "+id);
            Need(BlastMath.DamageTo(BlastOrigin.ChargedPop,true,id,0)==amount(10),"charged joy "+id);
            Need(BlastMath.DamageTo(BlastOrigin.None,false,id,0)==0,"no event");
            float Damage(float kg)=>BlastMath.DamageTo(BlastOrigin.Tnt,false,id,kg);
            Need(BlastMath.ShotKg==10 && Damage(50)==amount(25) && 5*Damage(10)==Damage(50),"five simultaneous charges "+id);
            Need(Damage(40)==amount(20) && Damage(200)==amount(100),"four and twenty shots "+id);
            Near(Damage(1.5f),immune?0:.75f,"partial kg "+id);
            foreach(float kg in new[]{0f,-10f,float.NaN,float.PositiveInfinity})Need(Damage(kg)==0,"invalid mass");
            for(int kg=0;kg<=200;kg++)
                Near(Damage(kg)+Damage(200-kg),amount(100),"split mass "+id);
        }
        for(int i=0;i<50;i++)
        {
            Need(PopTrial.Chance(i)==2*(i+1),"conversion");
            Need(PopTrial.Success(i,2*i+1),"success");
            if(i!=49)Need(!PopTrial.Success(i,2*i+2),"failure");
        }
        Need(PopTrial.AttemptKg==10 && PopTrial.Seconds==4 && PopTrial.Ticks==20,"one four-second attempt");
        int tick=0,history=0;
        for(int i=0;i<9;i++)Need(!PopTrial.Advance(ref tick,true,true,true,10),"first partial cycle");
        for(int i=0;i<50;i++){
            Need(!PopTrial.Advance(ref tick,true,true,false,10) && tick==9,"pause without power");
            Need(!PopTrial.Advance(ref tick,true,true,true,9.99f) && tick==9,"wait for full delivery");
        }
        Need(!PopTrial.Advance(ref tick,false,true,true,10) && tick==0,"cancel before consumption");
        for(int i=0;i<50;i++){
            for(int j=1;j<=20;j++)
                Need(PopTrial.Advance(ref tick,true,true,true,10)==(j==20),"only the twentieth tick can debit stock");
            Need(tick==0 && history==i,"clean new attempt and same crystal");
            bool done=PopTrial.Settle(ref history,10,99);
            Need(done==(i==49),"automatic retries through the guaranteed roll");
            Need(!PopTrial.Advance(ref tick,!done,!done,false,0) && tick==0,"no more work without an order or fuel");
        }
        foreach(float kg in new[]{0f,9f,11f,float.NaN}){
            bool rejected=false;
            try{PopTrial.Settle(ref history,kg,0);}catch(ArgumentOutOfRangeException){rejected=true;}
            Need(rejected && history==49,"bad debit cannot cause a roll");
        }
        history=0;
        Need(PopTrial.Settle(ref history,10,1) && history==0,"first roll can succeed");
        Console.WriteLine("PASS "+n+" blast rule assertions");
    }
}
