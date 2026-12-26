using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Pudding.Slimes;
using Patch=Pudding.Slimes.DewdropDistribution.Patch;
class DewdropTerrainChecks
{
    static void Main(string[] args){
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
            var path=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        foreach(int w in new[]{160,240})Run(w);
    }
    static void Check(bool ok,string note){if(!ok)throw new Exception(note);}
    static void VerifyPockets(bool[] core,int w,int h,int[] slots){
        Check(slots.SequenceEqual(DewdropMelt.Chambers(core,w,h)),"non-deterministic raster");
        var ids=new int[slots.Length];
        var heat=DewdropMelt.Temperatures(slots,w);
        var low=new float[]{1808,1357,1337,2022.15f,2834,2875,3023};
        var high=new float[]{3023,2834,3129,3695,3695,3695,3695};
        for(int i=0;i<slots.Length;i++)if(!core[i])Check(heat[i]==0 && slots[i]==0,"outside core");
        int id=0;
        for(int i=0;i<slots.Length;i++){
            int k=slots[i];
            if(k==0 || ids[i]!=0)continue;
            var cells=new List<int>{i};ids[i]=++id;
            for(int j=0;j<cells.Count;j++){
                int c=cells[j];
                Check(c%w>=3 && c%w<w-3 && c/w>=3 && c/w<h-3,"world border");
                foreach(int n in new[]{c-1,c+1,c-w,c+w})
                    if(ids[n]==0 && slots[n]>0){ids[n]=id;cells.Add(n);}
            }
            float t=heat[i];
            foreach(int c in cells){
                int idx=slots[c]-1;
                Check(heat[c]==t && DewdropMelt.Kelvin[idx]==t,"unequal contact temperature");
                Check(DewdropMelt.Stable(t,low[idx],high[idx]) && t<3595,"phase margin");
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                    Check(heat[c+y*w+x]==t,"cold contact surface");
            }
            Check(cells.Select(c=>slots[c]).Distinct().Count()>=2,"unmixed chamber");
            Check(cells.Max(c=>c%w)-cells.Min(c=>c%w)<23,"long horizontal channel");
            Check(cells.Max(c=>c/w)-cells.Min(c=>c/w)<19,"long vertical channel");
            foreach(int c in cells)for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++){
                int n=c+y*w+x;
                Check(core[n] && (slots[n]==0 || ids[n]==id),"rock shell breach");
            }
        }
    }
    static void Stress(int w){
        const int h=42;
        for(int k=0;k<7;k++){
            var disabled=Enumerable.Range(0,8).ToArray();
            DewdropMelt.SealFamily(disabled,k);
            for(int i=0;i<8;i++)Check(disabled[i]==((i<=4)==(k<4)?0:i),"unsafe family fallback");
        }
        Check(!DewdropMelt.Stable(2200,3023,3695) && !DewdropMelt.Stable(3200,1357,2834),"reject incompatible elements");
        Check(DewdropMelt.Chambers(new bool[w*h],w,h).All(k=>k==0),"empty");
        for(int k=0;k<3;k++){
            float cap=new float[]{7870,3870,9970}[k],mass=DewdropMelt.Mass(k,cap);
            Check(mass>=cap*.5f && mass<=cap,"unsafe liquid fill");
        }
        for(int seed=1;seed<=32;seed++){
            var random=new Random(seed);var core=new bool[w*h];
            for(int x=0;x<w;x++){
                int ceiling=seed==1?6:random.Next(19,31);
                for(int y=0;y<ceiling;y++)core[y*w+x]=(x%41!=20 && !(y==9 && x%27==8));
            }
            var slots=DewdropMelt.Chambers(core,w,h);
            VerifyPockets(core,w,h,slots);
            if(seed==1)Check(slots.All(k=>k==0),"too shallow to seal");
            else Check(slots.Distinct().Count()==8,"broken terrain missing type");
        }
        Console.WriteLine($"PASS {w} empty, too shallow, fragmented cores, excluded cells, outer bounds and deterministic seals");
    }

    static void Run(int w){
        Stress(w);
        var widths=new List<double>();
        var shares=new List<double>();
        int[] counts=new int[8];
        int n=w==160?64:110;
        var names=w==160?new[]{Dewdrop.SmallSea,"expansion1::subworlds/barren/CoalyGranite",Dewdrop.Sources[1],Dewdrop.Sources[2],Dewdrop.Sources[3]}:
            new[]{Dewdrop.ClassicSea,"subworlds/rust/Rust","subworlds/ocean/Ocean","subworlds/frozen/Frozen","expansion1::subworlds/swamp/Swamp"};
        for(int seed=1;seed<=128;seed++){
            var random=new Random(seed);
            int height=54;
            bool[] core=new bool[w*height];
            int top=random.Next(13,28);
            for(int x=2;x<w-2;x++){
                top=Math.Max(10,Math.Min(48,top+random.Next(-2,3)));
                for(int y=2;y<top;y++)core[y*w+x]=true;
            }
            int[] slots=DewdropMelt.Chambers(core,w,height);
            VerifyPockets(core,w,height,slots);
            var occupied=new int[8];
            for(int i=0;i<slots.Length;i++){
                int k=slots[i];
                if(k<=0)continue;
                occupied[k]++;
                for(int x=-3;x<=3;x++)
                    for(int y=-3;y<=3;y++){
                        int j=i+y*w+x;
                        Check(core[j] && (slots[j]<=0 || DewdropMelt.Kelvin[slots[j]-1]==DewdropMelt.Kelvin[k-1]),"seal leakage");
                    }
            }
            Check(occupied.Skip(1).All(x=>x>0),"missing chamber");
            for(int i=1;i<8;i++)counts[i]+=occupied[i];
            widths.Add(occupied.Skip(1).Take(3).Sum()*100d/occupied.Sum());
            var cells=new List<Patch>();
            for(int i=0;i<n;i++){
                string name=i==0?Dewdrop.Valley+"Start":i<4?Dewdrop.Valley+"Mini":
                  i<9?Dewdrop.Replacements[i%4]:(w==240 && i<19)?"subworlds/oil/OilPockets":names[i%5];
                cells.Add(new Patch{id=name,area=i==0?1200:random.Next(170,630),available=true});
            }
            cells.Add(new Patch{id=Dewdrop.Melt,area=5000,available=true});
            cells.Add(new Patch{id="subworlds/space/Space",area=7000,available=true});
            DewdropDistribution.Balance(cells,w==240);
            Check(cells[0].id==Dewdrop.Valley+"Start" && cells[n].id==Dewdrop.Melt && cells[n+1].kind==-2,"protected zones");
            Check(names.All(name=>cells.Any(c=>c.id==name)),"native source erased");
            Check(cells.Count(c=>c.id==names[0])>=5 && !cells.Any(c=>c.id.Contains("/jungle/")),"sea surface preserved");
            var ratio=cells.Where(c=>c.kind>0).Sum(c=>c.area)*100d/cells.Where(c=>c.kind>=0).Sum(c=>c.area);
            Check(ratio>56 && ratio<64,"habitat ratio "+ratio);
            shares.Add(ratio);
            // The inverse path must also converge on layouts already dominated by custom cells.
            foreach(var c in cells.Where(c=>c.kind==0 && c.id!="subworlds/oil/OilPockets"))c.id=Dewdrop.Grotto;
            DewdropDistribution.Balance(cells,w==240);
            ratio=cells.Where(c=>c.kind>0).Sum(c=>c.area)*100d/cells.Where(c=>c.kind>=0).Sum(c=>c.area);
            Check(ratio>56 && ratio<64,"reverse habitat ratio "+ratio);
            Check(!cells.Any(c=>c.id.Contains("/jungle/")),"no jungle reintroduced by balance");
            Check(cells[0].id==Dewdrop.Valley+"Start" && cells[n].id==Dewdrop.Melt && cells[n+1].kind==-2,"reverse protected");
        }
        for(int i=1;i<=7;i++)Check(Math.Abs(counts[i]*100d/counts.Sum()-DewdropMelt.Shares[i-1])<.25,"share drift");
        Console.WriteLine($"PASS {w} 128 synthetic terrain layouts, interior coverage min/mean/max {shares.Min():F2}/{shares.Average():F2}/{shares.Max():F2}%, liquid mean {widths.Average():F2}%, 7 fluids, mixed, >100 K phase clearance, isothermal contact walls, 3-cell seals");
        Console.WriteLine(string.Join(" ",counts.Skip(1).Select(q=>(100d*q/counts.Sum()).ToString("F2"))));
    }
}
