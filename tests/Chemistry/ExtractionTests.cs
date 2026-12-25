using System;
using Pudding.Slimes.Chemistry;
using E = Pudding.Slimes.Chemistry.Extraction;

static class ExtractionTests
{
    static int count;
    static void Check(bool pass){count++; if(!pass)throw new Exception("Failed extraction assertion "+count);}
    static void Equal(double a,double b){ Check(Math.Abs(a-b)<1e-10); }
    static void Main()
    {
        int mask=0;
        Check(!E.FullCharge(99.999,50) && !E.FullCharge(100,49.999) && E.FullCharge(100,50));
        Check(!E.TrySplit(100,10,2,Solvents.Royal,null,out _) && !E.TrySplit(10,1,50,Solvents.Royal,null,out _));
        foreach(bool royal in new[]{false,true})
        for(int i=1;i<=4;i++)
        {
            int bit=E.Bit(royal,i);
            Check((mask&bit)==0);
            mask|=bit;
            string item=E.Crystal(royal,i);
            Check(E.Identify(item,out bool type,out int q) && type==royal && i==q);
            Check(E.BonusHundredths(royal,i)==250*(royal?4+i:i));
            Check(!E.Identify(item+"x",out _,out _));
            Check(!E.TrySplit(10,.5,2,"unknown",item,out _));
            foreach(string medium in new[]{Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal})
            for(int a=1;a<=100;a++)
            {
                double assay=a/100d;
                Check(!E.TrySplit(10,assay,2,medium,item,out _));
                Check(E.TrySplit(100,10*assay,50,medium,item,out var large));
                double expected=(medium==Solvents.Ethanol?.30:medium==Solvents.PlantOil?.55:.80)+.025*(royal?4+i:i);
                Equal(large.Rate,expected);
                Check((large.Rate==1)==(medium==Solvents.Royal && royal && i==4));
                Equal(large.ExtractMass+large.RaffinateMass,150);
                Equal(large.ExtractMass,100*assay*expected);
                Equal(large.RaffinateMass,150-100*assay*expected);
                Check(!E.TrySplit(large.RaffinateMass,large.InRaffinate,50,medium,null,out _));
            }
        }
        Check(mask==255);
        for(int m=0;m<256;m++)
        foreach(bool royal in new[]{false,true})
        {
            int min=0,max=0;
            for(int i=1;i<=4;i++)if((E.Bit(royal,i)&m)!=0){if(min==0)min=i;max=i;}
            Check(E.ChooseGrade(royal,m,mask,false)==min);
            Check(E.ChooseGrade(royal,mask,m,true)==max);
            Check(E.ChooseGrade(royal,m,mask^m,true)==0);
        }
        Check(!E.TrySplit(1,2,2,Solvents.Royal,null,out _));
        Check(!E.TrySplit(1,1,2,null,null,out _));
        Check(!E.TrySplit(1,1,double.NaN,Solvents.Royal,null,out _));
        Check(!E.TrySplit(1,1,2,Solvents.Royal,"PuddingBlueSlimeCrystal",out _));
        for(int i=0;i<=3;i++)
        {
            int powder=CoreProcessing.Dust(i);
            Check(powder==new[]{0,2,5,10}[i]);
            Check(CoreProcessing.Sand(i)+powder==CoreProcessing.CoreKg);
            Check((CoreProcessing.Powder(i)==null)==(i==0));
            Check((CoreProcessing.Solution(i)==null)==(i==0));
            Check(CoreProcessing.WaterKg==9 && CoreProcessing.PowderKg==1);
            Check(CoreProcessing.SolutionKg*powder==new[]{0,20,50,100}[i]);
        }
        Console.WriteLine("PASS "+count+" extraction, quality masks, core outputs, waste-only raffinate checks");
    }
}
