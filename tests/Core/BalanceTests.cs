using System;
using Pudding.Slimes;

// Numerical checks for the design. They do not register the later technologies.
static class BalanceTests
{
    static int count;
    static void Near(double actual, double expected, string label, double eps=.00001)
    {
        count++;
        if(double.IsNaN(actual) || Math.Abs(actual-expected)>eps)
            throw new Exception(label+" actual="+actual+" expected="+expected);
    }
    static double LaunchChance(int count)
    {
        // k=4 is absorbing. This cross-check uses a recurrence, independent of the
        // binomial expression that supplies the design document's table.
        var state=new double[]{1,0,0,0,0};
        for(int n=0;n<count;n++)
        {
            state[4]+=state[3]*.05;
            for(int k=3;k>=1;k--) state[k]=.95*state[k]+.05*state[k-1];
            state[0]*=.95;
        }
        return state[4];
    }
    public static void Run()
    {
        // One tame breeder, +4 happiness, raw meat only. Keep one replacement.
        // Charge juvenile growth for every recovered adult, ignore cores and spare gel.
        var cat=Species.Lookup("PuddingCatSlime");
        double span=cat.Life-Rules.BabyAge-1;
        int lays=(int)Math.Floor(span*(1+2.25*4)/(cat.Life*.6f));
        int split=Rules.Count(false,span*Rules.Cycle,cat.Life);
        Near(lays,15,"cat lays at +4");
        Near(split,4,"cat final split at +4");
        var parent=Rules.Drops(false,false,true,Rules.Phase.Splitting,split);
        var offspring=Rules.Drops(false,false,false,Rules.Phase.Growing,0);
        Near(offspring.Core,10,"starved cat core");
        Near(offspring.Gel,90,"starved cat gel");
        Near(offspring.Eggs,0,"starved cat crystals");
        int recovered=lays+parent.Eggs-1;
        double growth=Rules.BabyAge*cat.DailyKcal(true);
        double feed=growth+span*cat.DailyKcal(false)+lays*cat.EggCost+recovered*growth;
        int gel=parent.Gel+recovered*offspring.Gel;
        int cans=gel/Rules.TenderGelKg;
        Near(feed,69250,"ranch feed");
        Near(gel,1670,"ranch gel");
        Near(cans,41,"whole cans");
        Near(cans*Rules.TenderKcal,123000,"total canned kcal");
        double surplus=cans*Rules.TenderKcal-feed;
        Near(surplus,53750,"net kcal");
        Near(surplus/cat.Life,716.666667,"net per breeder cycle");
        // Budget 24 cycles per recovered offspring, including growth and starvation.
        Near(surplus/(cat.Life+24d*recovered),106.015779,"net per head cycle");
        Near(Rules.TenderDays,30,"shelf life");
        Near(Rules.TenderQuality,3,"can quality");
        for(int eggs=13;eggs<=15;eggs++){
            int young=eggs+split-1;
            int meals=(parent.Gel+young*offspring.Gel)/Rules.TenderGelKg;
            double cost=(young+1)*growth+span*cat.DailyKcal(false)+eggs*cat.EggCost;
            if(meals*Rules.TenderKcal<=Math.Ceiling(cost/1600)*1600)
                throw new Exception("negative cat ranch balance");
        }
        double[] happiness={0,8,10,13};
        double[] target={11.33,35.33,41.33,50.33};
        for(int i=0;i<happiness.Length;i++)
        {
            double rate=(1+2.25*happiness[i])/30;
            double kcal=Rules.DailyIntake+rate*Rules.EggCost;
            Near(Rules.GelKg((float)kcal),target[i],"gel",.0051);
        }
        Near(Rules.RawEggKg,2,"raw egg per crystal");
        Near(Rules.EggGelKg,8,"gel per crystal");
        Near(Rules.RawEggKg*1600-Rules.EggCost,1200,"raw egg net");
        foreach(float mass in new[]{0f,2.5f,10f,30f,1000f})
        {
            Rules.SplitEgg(mass,out float rawEgg,out float eggGel);
            Near(rawEgg,mass*.2,"inactive raw egg");
            Near(eggGel,mass*.8,"inactive gel");
            Near(rawEgg+eggGel,mass,"inactive mass");
        }
        Near(600*.875*.9,472.5,"light");
        Near(Math.Log(3,2)*.01,.01585,"induction");
        Near(100*.1/1.1,9.09,"first morph share",.005);
        Near(100*.9-4*.375,88.5,"steel yield");
        Near(100*.9+4,88.5+4*1.375,"steel mass");
        Near((1000+Species.Lookup("PuddingPuddingSlime").EggCost*(1+2.25*13)/60)*.005,10.04,"pudding",.005);
        Near(6000*.005/5,6,"caramel servings");
        Near(525*2-1000,50,"day surplus");
        Near(1000/75.0*75,1000,"night budget");
        Near(30*4000*.01,1200,"resin");
        Near(300*5,1500,"royal gel demand");
        Near(300*60*480/1e6,8.64,"royal MJ");
        Near(30*(4000+1000)/8000.0,18.75,"rainbow jelly");
        Near(30*(50+5)-1500,150,"surplus gel");
        Near(4*(200*.25+100*.2+100*.15+25*.25+10*.10+5*.05),370,"comets");
        Near(50*.2,10,"stardust capacity");
        Near(50*5,250,"oxygen");
        int[] trials={40,56,80,120,160};
        double[] chance={13.81,30.69,57.16,85.56,96.12};
        for(int i=0;i<trials.Length;i++) Near(100*LaunchChance(trials[i]),chance[i],"launch",.005);
        Console.WriteLine("PASS: "+count+" design balance checks");
    }
}
