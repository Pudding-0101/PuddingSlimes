using System;
using Pudding.Design.Biochip;
using Lot=Pudding.Design.Biochip.Rules.GasLot;
using Route=Pudding.Design.Biochip.Rules.Supply;
class ChipSpecTests
{
    const string N="PuddingNitrogen";
    static int checks;
    static void Expect(bool ok, string name) { if(!ok) throw new Exception(name); ++checks; }
    static Lot G(long grams, Route route=Route.Bottle, string id=N)
    { return new Lot {Grams=grams,Route=route,Element=id}; }
    static bool Weld(params Lot[] lots){return Rules.CanWeld(true,750,250,500,lots,N);}
    static void CheckTypedTotals(){
        var example=new[]{new int[8],new int[8],new int[8]};
        Expect(Rules.SetTotal(example,0,"5") && Rules.SetTotal(example,4,"25"),"type 5/25");
        Expect(Rules.SetTotal(example,4,"15") && example[0][0]==5 && example[0][4]==5 &&
            example[1][4]==10 && example[2][4]==0,"release ten points from last chip");
        Expect(Rules.SetTotal(example,1,"99") && example[2][1]==10 && example[0][0]==5,"cap without moving other points");
        Expect(!Rules.SetTotal(example,0,"") && !Rules.SetTotal(example,0,"x") &&
            !Rules.SetTotal(example,0,"1.5") && example[0][0]==5,"invalid input leaves assignments untouched");
        Expect(Rules.SetTotal(example,4,"0") && example[0][4]+example[1][4]+example[2][4]==0,
            "zero refunds all points of only this stat");
        Expect(!Rules.SetTotal(new int[0][],0,"9"),"no chip");
        var broken=new[]{new int[8],new int[]{0,0,12,0,0,0,0,0}};
        Expect(!Rules.SetTotal(broken,0,"5") && broken[0][0]==0,"validate before changing a chip");
        for(int count=1;count<=5;count++)for(int stat=0;stat<8;stat++){
            var slots=new int[count][];
            for(int k=0;k<count;k++)slots[k]=new int[8];
            int other=(stat+1)%8;
            slots[0][other]=3;
            foreach(int value in new[]{30,1,7,29,0,17,12,5,-1,99999}){
                Expect(Rules.SetTotal(slots,stat,value.ToString()),"set numeric target");
                int used=0,left=0;
                foreach(var a in slots){
                    Expect(Rules.TryRemaining(a,out int remaining),"valid physical allocation");
                    used+=a[stat];left+=remaining;
                }
                Expect(used==Math.Max(0,Math.Min(count*10-3,value)) && slots[0][other]==3 &&
                    left+used+3==10*count,"cap and conservation");
            }
        }
        Console.WriteLine("PASS chip input: all tiers, 8 stats, clamp, invalid, 5/25 to 5/15, refund and per-chip conservation");
    }
    public static void Main(){
        CheckTypedTotals();
        int[] old={1,0,2,0,4};
        Expect(Rules.Restore(ref old) && old.Length==8 && old[0]==1 && old[2]==2 && old[4]==4 && old[5]==0,"five-stat save migration");
        Expect(Rules.TryChange(old,"Cooking",3) && Rules.Restore(ref old) && old[5]==3,"cooking survives ejection and reload");
        int[] six={0,0,0,0,1,2};
        Expect(Rules.Restore(ref six) && six.Length==8 && six[5]==2 && Rules.TryChange(six,"Research",3) && Rules.TryChange(six,"Piloting",4) && !Rules.TryChange(six,"Cooking",1),"six-stat migration and royal point sharing");
        var chips=new[]{new int[8],new int[8],new int[8]};
        for(int n=1;n<=3;n++){
            var active=new int[n][];
            Array.Copy(chips,active,n);
            for(int k=0;k<10;k++)Expect(Rules.AdjustPool(active,0,1),"pool fill");
            Expect(!Rules.AdjustPool(active,1,1) && chips[n-1][0]==10,"installed limit");
        }
        for(int k=0;k<13;k++)Expect(Rules.AdjustPool(chips,0,-1),"refund across chips");
        for(int k=0;k<13;k++)Expect(Rules.AdjustPool(chips,4,1),"reassign across chips");
        Expect(chips[0][0]==10 && chips[1][0]==7 && chips[1][4]==3 && chips[2][4]==10,"manual 17/13 allocation");
        Expect(!Rules.AdjustPool(new int[0][],1,1) && !Rules.AdjustPool(chips,2,-1),"empty and underflow");
        Console.WriteLine("PASS shared chip points: 0/10/20/30, refund, reassign, retained allocations");
        int valid=0,free;
        int[] a=new int[8];
        for(int k=0;k<1771561;k++){
            int n=k,total=0;
            for(int i=0;i<6;i++) { a[i]=n%11; total+=a[i]; n/=11; }
            bool ok=Rules.TryRemaining(a,out free);
            Expect(ok==(total<=10) && (!ok || free==10-total),"budget");
            if(ok)++valid;
        }
        Expect(valid==8008,"distribution count");
        Console.WriteLine("PASS 1771561 combinations, 8008 valid including partially spent.");
        a=new int[8];
        var b=new int[8];
        foreach(string key in Rules.Stats){
            Expect(Rules.TryChange(a,key,10),"max");
            Expect(!Rules.TryChange(a,key,1),"overflow");
            Expect(Rules.TryChange(a,key,-10),"release");
            Expect(!Rules.TryChange(a,key,-1),"negative");
        }
        Expect(!Rules.TryChange(a,"Athletics",1)&&!Rules.TryChange(a,"Speed",1),"fixed speed");
        Expect(!Rules.TryRemaining(new int[7],out free),"no seventh stat");
        Expect(!Rules.TryRemaining(new int[]{-1,1,0,0,0,0},out free),"negative allocation");
        Expect(!Rules.TryChange(a,"Botany",int.MaxValue),"integer guard");
        Expect(Rules.TryChange(a,"Digging",6)&&Rules.TryChange(a,"Strength",4),"mixed");
        Expect(Rules.TryChange(b,"Machinery",10)&&a[1]==6&&a[0]==4,"independent chips");
        Console.WriteLine("PASS eight attributes, independent budgets, refund, invalid data, speed excluded.");
        Lot[] enough={G(1000)};
        Expect(!Weld(),"no bottle");
        Expect(!Weld(G(100000,Route.Pipe)),"pipe");
        Expect(!Weld(G(100000,Route.Ambient)),"ambient");
        Expect(!Weld(G(100000,Route.Unknown)),"unknown");
        Expect(!Weld(G(100000,Route.Bottle,"Oxygen")),"wrong bottle");
        Expect(!Weld(G(100000,Route.Bottle,"LiquidNitrogen")),"not nitrogen gas");
        Expect(!Weld(G(999),G(10,Route.Pipe),G(10,Route.Ambient),G(10,Route.Bottle,"Oxygen")),"partial");
        Expect(Weld(G(250),G(750))&&Weld(G(3000))&&Weld(G(1000)),"split, larger and exact");
        Expect(!Rules.CanWeld(false,750,250,500,enough,N),"power");
        Expect(!Rules.CanWeld(true,749,250,500,enough,N),"titanium");
        Expect(!Rules.CanWeld(true,750,249,500,enough,N),"alloy");
        Expect(!Rules.CanWeld(true,750,250,499,enough,N),"flux");
        Expect(!Rules.CanWeld(true,750,250,500,enough,null),"unregistered gas");
        Console.WriteLine("PASS bottled nitrogen only, correct element, quantity, supply, power and flux.");
        Console.WriteLine("PASS "+checks+" assertions (independent specification only).");
    }
}