using System;
using System.Linq;
using static Pudding.Slimes.RocketSpecs;

internal static class RocketTests
{
    static int n;
    static void Check(bool valid,string message)
    {
        if(!valid) throw new Exception("Rocket: "+message);
        n++;
    }
    static int Range(float dust,float oxygen) =>
        (int)Math.Floor((Math.Min(Fuel(dust),oxygen/OxygenRatio)/FuelPerDistance+.001f)/600f);

    static void Main()
    {
        Check(Ids.Distinct().Count()==10 && Parts.Length==10 && Parts.Select(p=>p.File).Distinct().Count()==10,"ten module types with selectable insulation");
        Check(Parts.Select(p=>p.Height).SequenceEqual(new[]{5,5,5,2,4,5,4,2,2,2}),"height");
        Check(Parts.Select(p=>p.Width).SequenceEqual(new[]{5,5,5,3,5,7,5,5,3,5}),"width");
        Check(Parts.Select(p=>p.Burden).SequenceEqual(new[]{6,5,4,4,2,3,6,3,2,2}),"burden");
        Check(Parts.Select(p=>p.Capacity).SequenceEqual(new[]{54000f,54000,22000,12000,1350,10,0,250,300000,0}),"storage");
        Check(Parts.Select(p=>p.AlloyKg).SequenceEqual(new[]{1000f,1000,1000,400,400,3000,1500,500,400,400}),"alloy");
        Check(Nosecone.Original=="NoseconeBasic" && Nosecone.File=="pudding_rocket_nosecone","basic nosecone template");
        Check(Nosecone.Materials.SequenceEqual(new[]{Alloy,"Insulator"}) && Nosecone.Mass.SequenceEqual(new[]{400f,200f}),"nosecone materials");
        Check(Accumulator.Original=="BatteryModule" && Accumulator.File=="pudding_rocket_battery","battery wiring");
        Check(Accumulator.Capacity==100000f*3 && BatteryLoss==(2f/3f)/10,"battery scaling");
        foreach(float start in new[]{300000f,262150f,150000f,1000f,10f})
        {
            float energy=start;
            double carry=0;
            for(int j=0;j<3000;j++)
            {
                float rate=LeakStep(ref carry,BatteryLoss,.2f)/.2f;
                energy=Math.Max(0f,energy-rate*.2f);
            }
            Check(energy==Math.Max(0f,start-40f) && carry>=0 && carry<.03125,"battery loss "+start);
        }
        Check(SolidOxygen.Materials.SequenceEqual(new[]{Alloy,"SuperInsulator&PuddingCeramicMaterial"}) && SolidOxygen.Mass.SequenceEqual(new[]{500f,200f}),"selectable 200 kg insulation");
        Check(CeramicOxygen.Materials.SequenceEqual(new[]{Alloy,"PuddingCeramicMaterial"}) && CeramicOxygen.Mass.SequenceEqual(new[]{500f,200f}),"legacy glaze recipe");
        Check(!Parts.Contains(CeramicOxygen) && FrozenTank(CeramicOxygen.Id),"legacy ceramic tank hidden but still recognized");
        Check(Parts.All(p=>p.Frozen==FrozenTank(p.Id) && !p.Materials.Contains("Ceramic")) && Parts.Count(p=>p.Frozen)==1,"dedicated oxygen module with two insulation choices");
        Check(!FrozenTank("CargoBayCluster") && !FrozenTank("OxidizerTankLiquidCluster"),"no cargo or liquid as ice");
        for(int split=0;split<=1000;split++)
        {
            float first=split*.25f,second=250-first,fuel=10;
            for(int i=50;i>0;i--)
            {
                Check(Range(fuel,first+second)==i,"two ice tanks range");
                Check(Debit(600,fuel,first+second,out float cost,out float need),"two ice tanks debit");
                float taken=OxygenTake(first,need);
                first-=taken; second-=OxygenTake(second,need-taken); fuel-=cost;
                Check(first>=0 && second>=0 && first+second==5*(i-1),"no ice overdraft");
            }
            Check(fuel==0 && first==0 && second==0,"empty after 50 cells");
        }
        Check(Habitat.Materials.SequenceEqual(new[]{Alloy,"Glass"}) && Habitat.Mass.SequenceEqual(new[]{1500f,200f}),"habitat bill of materials");
        Check(Habitat.Original=="HabitatModuleMedium" && Habitat.File=="pudding_rocket_habitat","habitat menu and art");
        Check(Parts.All(p=>p.Materials.Length==p.Mass.Length && p.Materials[0]==Alloy),"material slots");
        Check(Engine.Mass.SequenceEqual(new[]{3000f,10,20}) && Engine.Materials.SequenceEqual(new[]{Alloy,DustMaterial,CoreMaterial}),"two rainbow cores");
        Check(Drill.Mass[1]==4 && Drill.Materials[1]=="BuildingGasket","gaskets");
        Check(Orbital.Capacity/PodMass==60 && PodMass==200,"orbital pods");
        Check(MaxHeight==40 && EnginePower==150 && Watts==2400,"engine performance");

        for(int d=0;d<=50;d++)
        for(int o=0;o<=51;o++)
        {
            float dust=d*.2f,oxygen=o*5;
            Check(Range(dust,oxygen)==Math.Min(d,o),"stock range "+d+"/"+o);
            bool ok=Debit(600,dust,oxygen,out float a,out float b);
            Check(ok==(d>0 && o>0) && (ok ? a==.2f && b==5f : a==0 && b==0),"fuel conservation");
        }
        Check(Range(10,249.999f)==49 && Range(.199f,500)==0 && Range(10,0)==0,"partial loads");
        float tank=10,oxy=250;
        for(int i=50;i>0;i--)
        {
            Check(Range(tank,oxy)==i,"float debit at "+i);
            Check(Debit(600,tank,oxy,out float a,out float b),"continuous flight");
            tank-=a;oxy-=b;
            if(i==26) Check(Math.Abs(tank-5)<.00001 && oxy==125,"turn around");
            if(i==2) Check(Math.Abs(tank-.2)<.00001 && oxy==5,"one last step");
        }
        Check(tank==0 && oxy==0 && !Debit(600,tank,oxy,out _,out _),"empty tank");
        Check(Mine(3600,1350,1e6f)==54000 && Mine(4,1350,1e6f)==60,"drill rate");
        Check(Mine(4,.25f,700)==10 && Mine(4,20,3)==3 && Mine(4,0,3)==0,"drill limits");
        float diamond=1350, mass=0;
        for(int i=0;i<900;i++)
        {
            float made=Mine(4,diamond,100000-mass);
            diamond-=made*DiamondPerKg;
            mass+=made;
        }
        Check(diamond==0 && mass==Solid.Capacity,"one full solid bay");
        int cells=0;
        for(int x=-3;x<=3;x++)
        for(int y=-1;y<=11;y++)
        {
            float heat=HeatAt(x,y);
            if(heat>0) cells++;
            Check(heat==(Math.Abs(x)<2 && y>=1 && y<=9 ? 3000f/(y+Math.Abs(x)) : 0f),"exhaust footprint");
        }
        Check(cells==27 && MaxTemperature==3200,"exhaust cap");
        Console.WriteLine("PASS: "+n+" rocket checks");
    }
}
