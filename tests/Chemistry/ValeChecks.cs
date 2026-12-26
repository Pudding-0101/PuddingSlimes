using System;
using V=Pudding.Slimes.ValeRules;
class ValeChecks
{
    static int count;
    static void Check(bool ok){if(!ok)throw new Exception("failed "+(count+1));count++;}
    static void Main()
    {
        Check(!V.BerryReady && !V.BellReady && !V.StatueReady && !V.TuberReady);
        Check(V.NormalKg==20 && V.LowK==283.15f && V.HighK==298.15f);
        Check(V.Lighting(0,null)==V.Light.Dark && V.GrowthFactor(V.Light.Dark)==1);
        Check(V.Lighting(1,null)==V.Light.Shade && V.Lighting(499,null)==V.Light.Shade);
        Check(V.GrowthFactor(V.Light.Shade)==.5f);
        Check(V.Lighting(500,null)==V.Light.Undecided);
        Check(V.Lighting(500,true)==V.Light.Wilt && V.Lighting(500,false)==V.Light.Shade);
        Check(V.Lighting(501,null)==V.Light.Wilt && V.GrowthFactor(V.Light.Wilt)==0);
        Check(V.Carving(1)=="blue" && V.Carving(2)=="firefly" && V.Carving(3)=="cat");
        Check(V.Carving(4)==null && !V.Finished("Default") && !V.Finished(V.Statue+"_queen"));
        for(int i=1;i<=3;i++)Check(V.Finished(V.Statue+"_"+V.Carving(i)));
        float t=0;
        Check(V.Bloom(true,false,1,2,ref t) && t==2);
        Check(V.Bloom(true,false,1,2,ref t) && t==2);
        Check(V.Bloom(false,false,1,2,ref t) && t==1);
        Check(!V.Bloom(false,false,1,2,ref t) && t==0);
        Check(!V.Bloom(true,true,1,2,ref t) && t==0);
        Check(V.Replacement("PrickleFlower",true,false,false)==V.Berry);
        Check(V.Replacement("PrickleGrass",false,true,false)==V.Bell);
        Check(V.Replacement("BasicForagePlantPlanted",false,false,true)==V.Root);
        Check(V.Replacement("BasicForagePlant",false,false,true)==V.Tuber);
        Check(V.Replacement("PrickleFlowerSeed",true,false,false)==V.Berry+"Seed");
        Check(V.Replacement("PrickleGrassSeed",false,true,false)==V.Bell+"Seed");
        Check(V.Replacement("PrickleFlowerSeed",false,true,true)==null);
        Check(V.Replacement("PrickleGrassSeed",true,false,true)==null);
        foreach(string id in new[]{"PrickleFlower","PrickleGrass","PrickleFlowerSeed","PrickleGrassSeed","BasicForagePlant","BasicForagePlantPlanted"})
            Check(V.Replacement(id,false,false,false)==null);
        foreach(string id in new[]{"BasicSingleHarvestPlant","PuddingLemonTree","LemonTree","LightBug","PrickleFruit"})
            Check(V.Replacement(id,true,true,true)==null);
        Console.WriteLine("PASS "+count+" checks");
    }
}
