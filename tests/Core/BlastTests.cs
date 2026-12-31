using System;
using Pudding.Slimes;
static class BlastTests
{
    static int n;
    static void Need(bool ok,string msg){if(!ok)throw new Exception(msg);n++;}
    static void Near(double actual,double value,string name){Need(Math.Abs(actual-value)<1e-6,name+" "+actual+" expected "+value);}
    static void Main()
    {
        Need(BlastMath.ShotCount(0)==1 && BlastMath.ShotCount(21)==20,"old saves and batch limit");
        for(int count=1;count<=20;count++){
            float kg=count*10;
            Near(BlastMath.BatchKg(count),kg,"TNT batch mass");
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
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.Pop,0),3,4,7),300*m,"pop");
            Near(spec.Offer(new BlastPulse(3,3,4,7,BlastOrigin.ChargedPop,0),3,4,7),600*m,"charged");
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
        for(int i=0;i<150;i++)angry=BlastMath.AdvanceAnger(-10.01f,angry);
        Need(angry==150 && BlastMath.AdvanceAnger(-10,angry)==0 && BlastMath.AdvanceAnger(-11,angry)>150,"angry >30 s and reset");
        int ticks=0;
        for(int i=1;i<=55;i++)
            Need(BlastMath.CanRoll(i<=50,10,ref ticks)==(i==55),"cooldown and one-second rolls");
        for(int i=1;i<=5;i++)Need(BlastMath.CanRoll(false,10,ref ticks)==(i==5),"uninterrupted positives");
        ticks=4;
        Need(!BlastMath.CanRoll(false,-1,ref ticks) && ticks==0,"negative happiness resets roll");
        Near(BlastMath.HappyChance(-11),0,"angry");
        Near(BlastMath.HappyChance(0),0,"neutral");
        Near(BlastMath.HappyChance(1),.002,"per positive point");
        Near(BlastMath.HappyChance(5),.01,"five points");
        Near(BlastMath.HappyChance(10),.02,"normal ranch maximum");
        Near(BlastMath.HappyChance(20),.04,"cap at twenty");
        Near(BlastMath.HappyChance(50),.04,"no chance above four percent");
        Near(10+1/BlastMath.HappyChance(10),60,"mean interval at ten points");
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
