using System;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.Chemistry.EssenceFraction;
using static Pudding.Slimes.Chemistry.FractionStatus;

static partial class TowerChecks
{
    static void TestTowerHeat()
    {
        var hot=new TowerMaterial(1,2,473.15);
        var resident=new TowerMaterial(3,2,373.15);
        var cold=new TowerMaterial(10,4,293.15);
        var circuit=new TowerCooling(cold,2,resident);
        Check(circuit.Balance(hot,out var result)==Ready && Near(result.Kelvin,345.65) &&
            result.Kg==2 && result.SpecificHeat==4,"accepted coolant + feed + inventory at 72.5 C");
        Check(new TowerCooling(cold,10).Balance(default,out var bypass)==Ready &&
            bypass.Kelvin==cold.Kelvin && bypass.Kg==10,"empty exchanger returns inlet unchanged");
        Check(new TowerCooling(cold,0).Balance(hot,out _)==Standby &&
            new TowerCooling(default,1).Balance(hot,out _)==Standby,"no coolant or no return space");
        foreach(var bad in new[]{new TowerMaterial(1,0,400),new TowerMaterial(-1,2,400),
            new TowerMaterial(1,double.NaN,400),new TowerMaterial(1,2,10001),new TowerMaterial(1,2,-1)})
            Check(new TowerCooling(cold,1,bad).Balance(hot,out _)==Invalid,"invalid resident");
        for(int j=1;j<=100;j++)
        {
            var a=new TowerMaterial(j/7d,1.25,270+j);
            var b=new TowerMaterial(.5,3.25,570-j);
            var c=new TowerMaterial(10,4.179,320+j*2);
            double kg=j/10d;
            Check(new TowerCooling(c,kg,b).Balance(a,out var ret)==Ready && ret.Kg==kg &&
                Near(a.Kg*a.SpecificHeat*(a.Kelvin-ret.Kelvin)+b.Kg*b.SpecificHeat*(b.Kelvin-ret.Kelvin),
                    kg*c.SpecificHeat*(ret.Kelvin-c.Kelvin)),"sensible heat conservation in both directions");
        }
        var tank=new EssenceReserve();
        var id=EssenceRecipe.SlurryHash(1);
        var active=new FractionBand(Active,300,500);
        var first=new CooledStage(circuit,.5,active);
        var next=new CooledStage(new TowerCooling(new TowerMaterial(1,1,325.65),1),.5,active);
        bool Never(StageOutput[] plan,int used)=>throw new Exception("partial tower exchange");
        Check(tank.ProcessCooled(id,hot,new[]{first,new CooledStage(new TowerCooling(cold,0),.25,active)},
            Never,out int waiting)==Standby && waiting==2 && tank.Stored(1)==0,"upper blockage cancels whole plan");
        Check(tank.ProcessCooled(id,hot,new[]{first,next},(plan,n)=>false,out _)==Standby &&
            tank.Stored(1)==0,"rejected outlet leaves no new carry");
        Check(tank.ProcessCooled(id,hot,new[]{first,next},(plan,n)=>n==2 && Near(plan[0].Returned.Kelvin,345.65) &&
            Near(plan[1].Returned.Kelvin,335.65) && Near(plan[1].RecipeKelvin,335.65) &&
            plan[0].Flow.Active==.5 && plan[1].Flow.Active==.25,out waiting)==Ready && waiting==0 &&
            tank.Stored(1)==.25,"retry propagates only actual carry once");
        var warm=new CooledStage(new TowerCooling(new TowerMaterial(1,1,405.65),1),0,active);
        Check(tank.ProcessCooled(id,hot,new[]{first,warm,default},(plan,n)=>n==2 &&
            Near(plan[1].Returned.Kelvin,375.65) && Near(plan[1].RecipeKelvin,345.65),out _)==Ready &&
            tank.Stored(1)==.25,"recipe cap cannot destroy heat and unused layer needs no cooling");
        Check(tank.ProcessCooled(id,hot,new[]{new CooledStage(circuit,.25,new FractionBand(Active,370,400))},
            Never,out waiting)==Standby && waiting==1,"cooled temperature selects bands");
    }

    // Temperatures and pressure parameters below are fixtures only.
    static void TestFractionation()
    {
        int before=count,oldSaves=saves;
        TestTowerHeat();
        var a=new FractionBand(Active,300,500);
        var p=new FractionBand(Polymer,400,600);
        var e=new FractionBand(Exotic,500,700);
        Check(a.Weight(300)==0 && a.Weight(400)==1 && a.Weight(500)==0 &&
            a.Weight(350)==.5 && a.Weight(450)==.5,"triangle boundaries");
        var ids=new System.Collections.Generic.HashSet<SimHashes>();
        for(int tier=1;tier<=3;tier++)
        {
            Check(ids.Add(EssenceRecipe.SlurryHash(tier)),"unique slurry");
            foreach(double up in new[]{0,.25,.5})
            for(int t=290;t<=710;t++)
            {
                var state=EssenceFractionation.Split(tier,1.25,new FractionLayer(t,up,a,p,e),out var f);
                double wa=Math.Max(0,1-Math.Abs(t-400)/100d);
                double wp=tier>=2?Math.Max(0,1-Math.Abs(t-500)/100d):0;
                double we=tier>=3?Math.Max(0,1-Math.Abs(t-600)/100d):0;
                double sum=wa+wp+we;
                if(sum==0)
                {
                    Check(state==Standby && f.Active+f.Polymer+f.Exotic+f.Carry==0,"zero sum retains input");
                    continue;
                }
                double remaining=1.25*(1-up);
                Check(state==Ready && Near(f.Active,remaining*wa/sum) && Near(f.Polymer,remaining*wp/sum) &&
                    Near(f.Exotic,remaining*we/sum) && Near(f.Carry,1.25*up),"split carry before products");
                Check(Near(f.Active+f.Polymer+f.Exotic+f.Carry,1.25),"layer conservation");
            }
        }
        Check(EssenceFractionation.Split(3,12,new FractionLayer(450,.5,
            new FractionBand(Active,300,500,2),new FractionBand(Polymer,400,600,3,false)),out var weighted)==Ready &&
            weighted.Active==6 && weighted.Polymer==0 && weighted.Carry==6,"filters and coefficients");
        Check(EssenceFractionation.Split(1,1,new FractionLayer(500,.5,p),out var only)==Standby &&
            only.Carry==0,"no eligible output cannot bypass carry limit");
        for(int percent=0;percent<=50;percent++)
        {
            var layer=new FractionLayer(450,percent/100d,a,new FractionBand(Polymer,400,600,3));
            Check(EssenceFractionation.Split(2,100,layer,out var shares)==Ready &&
                Near(shares.Carry,percent) && Near(shares.Active,(100-percent)*.25) &&
                Near(shares.Polymer,(100-percent)*.75),"fixed carry share with unequal product weights");
        }
        foreach(var invalid in new[]{new FractionLayer(double.NaN,.5,a),new FractionLayer(-1,.5,a),
            new FractionLayer(400,.5001,a),new FractionLayer(400,double.NaN,a),
            new FractionLayer(10001,.5,a),new FractionLayer(400,-1,a),new FractionLayer(400,.5,new FractionBand(Active,400,400)),
            new FractionLayer(400,.5,new FractionBand(Active,300,500,-1))})
            Check(EssenceFractionation.Split(1,1,invalid,out _)==Invalid,"unsafe conditions");

        var reserve=new EssenceReserve();
        var high=EssenceRecipe.SlurryHash(3);
        var layers=new[]{new FractionLayer(600,.5,a,p,e),new FractionLayer(500,.5,a,p,e),new FractionLayer(400,.5,a,p,e)};
        bool Forbidden(double kg,double x,double y,double z)=>throw new Exception("unexpected feed debit");
        Check(reserve.Process(high,8,new[]{layers[0],new FractionLayer(300,.25,a)},Forbidden,out int stopped)==Standby &&
            stopped==2 && reserve.Stored(3)==0,"second stage zero, no partial debit");
        Check(reserve.Process(high,8,layers,(kg,x,y,z)=>false,out _)==Standby && reserve.Stored(3)==0,"blocked");
        Check(reserve.Process(high,8,layers,(kg,x,y,z)=>kg==8 && x==1 && y==2 && z==4,out _)==Ready &&
            reserve.Stored(3)==1,"residual alone advances");
        Check(reserve.Process(EssenceRecipe.SlurryHash(1),8,new[]{new FractionLayer(350,.25,a)},
            (kg,x,y,z)=>x==6 && y+z==0,out _)==Ready &&
            reserve.Stored(1)==2 && reserve.Stored(3)==1 && reserve.Stored(2)==0,"terminal inventory by tier");
        Check(reserve.Process(high,2,new[]{new FractionLayer(400,0,a),new FractionLayer(500,0,a)},
            (kg,x,y,z)=>x==kg && y+z==0,out _)==Ready && reserve.Stored(3)==1,"no flow to idle upper layer");
        var pressure=reserve.Pressure;
        foreach(int mask in new[]{1,2,3})
        {
            Check(pressure.Update((mask&1)!=0,(mask&2)!=0,false,50,0,10,.1)==TowerEvent.None &&
                pressure.Halted && pressure.Progress==0 && reserve.Process(high,8,layers,Forbidden,out _)==Standby,
                "liquid or solid stops production without explosion");
        }
        Check(pressure.Update(true,true,true,5,0,10,.1)==TowerEvent.GasWarning &&
            pressure.Halted && Near(pressure.Progress,.5),"gas warning wins");
        reserve=Load(new Save{plan=new TowerConstruction(),retained=reserve}).retained;
        pressure=reserve.Pressure;
        Check(reserve.Stored(3)==1 && reserve.Stored(1)==2 && pressure.GasFull &&
            pressure.Update(false,false,true,1,0,10,.1)==TowerEvent.None && Near(pressure.Progress,.6),
            "preserve tier carry, gas hazard and warning state");
        Check(pressure.Update(true,false,false,20,0,10,.1)==TowerEvent.None && Near(pressure.Progress,.6),
            "no passive relief");
        Check(pressure.Update(true,false,false,1,2,10,.1)==TowerEvent.None && Near(pressure.Progress,.4) &&
            pressure.Halted,"vent even if solids still block production");
        Check(pressure.Update(false,false,false,1,1,10,.1)==TowerEvent.None && Near(pressure.Progress,.3) &&
            !pressure.Halted,"gradual relief");
        Check(pressure.Update(false,false,true,1,0,10,.1)==TowerEvent.GasWarning && Near(pressure.Progress,.4),
            "new blockage retains risk");
        Check(pressure.Update(true,true,true,6,0,10,.1)==TowerEvent.Explosion && pressure.Wreck,"explosion at full");
        reserve=Load(new Save{plan=new TowerConstruction(),retained=reserve}).retained;
        Check(reserve.Pressure.Wreck && reserve.Pressure.Update(false,false,false,50,500,10,.1)==TowerEvent.None &&
            reserve.Process(high,8,layers,Forbidden,out _)==Standby && reserve.Stored(3)==1,"inert wreck, no repeat");
        Console.WriteLine("PASS "+(count-before)+" slurry fractionation, carry and pressure assertions, "+
            (saves-oldSaves)+" KSerialization round trips (included in total)");
    }
}
