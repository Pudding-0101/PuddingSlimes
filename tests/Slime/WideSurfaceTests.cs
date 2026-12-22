using System;
using System.Reflection;
using UnityEngine;
using Pudding.Slimes;
class WideSurfaceTests
{
    const int c=40;
    static int n;
    static void Test(string name,bool condition)
    {
        Console.WriteLine((condition?"PASS ":"FAIL ")+name);
        if(!condition) throw new Exception(name);
        n++;
    }
    static void Reset()
    {
        Array.Clear(Grid.Solid,0,144); Array.Clear(Grid.Mass,0,144);
        Array.Clear(Grid.FakeFloor,0,144);
    }
    static void Pool(int cell,float kg=798.3f)
    {
        Grid.Mass[cell]=kg; Grid.Element[cell].defaultValues.mass=800;
    }
    static GameObject Sim(bool large=true)
    {
        var g=new GameObject();g.AddTag(SlimeFactory.Marker);
        g.transform.pos=Grid.CellToPosCBC(c);
        g.Add(new Navigator{NavGridName=large?SlimeSurfaceGrids.Large:SlimeSurfaceGrids.Small});
        g.Add(new KBatchedAnimController());
        var surface=g.Add(new SlimeSurface());surface.Spawn();
        for(int i=0;i<60;i++)surface.Sim33ms(1f/30);
        return g;
    }
    static bool ShouldFall(GameObject g)
    {
        var args=new object[]{g.Add(new CreatureFallMonitor.Instance()),true};
        typeof(SlimeWaterFall).GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
        return (bool)args[1];
    }
    static bool Walk(int cell)
    {
        var val=new SlimeSurfaceGrids.SurfaceValidator(false);
        var table=new NavTable();
        val.UpdateCell(cell,table,new[]{new CellOffset(0,0),new CellOffset(0,1)});
        val.Clear();
        return table.v[cell,0];
    }
    public static void Run()
    {
        Reset();Pool(c+1); Grid.Solid[c-12]=true;
        var g=Sim();
        Test("right immersion over left shore rises",Grid.PosToCell(g)==c+12);
        Test("waterline and supported flooded anchor",Walk(c+12)&&Walk(c));
        Grid.Solid[c+13]=true;
        Test("right headroom required for flooded ground",!Walk(c));
        Grid.Solid[c+13]=false;
        Test("right support cancels fall",!ShouldFall(g));
        Test("right water controls animation offset",Math.Abs(g.GetComponent<KBatchedAnimController>().Offset.y+.2617)<.001);
        Test("single tile stays ashore",Grid.PosToCell(Sim(false))==c);
        Reset();Pool(c); Pool(c+1);Pool(c+13);
        Test("uneven surface uses higher level",Grid.PosToCell(Sim())==c+24);
        Reset();Pool(c+13);
        Test("right head immersion detected",SlimeSurface.WetBody(c,true));
        foreach(int dx in new[]{0,1})
        {
            Reset();Pool(c+1);Grid.Solid[c+24+dx]=true;
            g=Sim();
            Test("roof "+dx+" preserves submerged footprint",Grid.PosToCell(g)==c&&SlimeSurface.WetBody(c,true)&&!Walk(c+12));
        }
        Reset();Pool(c);Grid.Solid[c+1]=true;
        Test("no crossing occupied right wall",Grid.PosToCell(Sim())==c);
        Reset();Pool(c-12);Grid.Solid[c+13]=true;
        Test("right wall above surface blocks navigation",!Walk(c));
        Reset();Pool(c-12,400);Grid.Solid[c-11]=true;
        Test("right ledge prevents lowering sprite",Walk(c)&&Sim().GetComponent<KBatchedAnimController>().Offset.y==0);
        Reset();Pool(c-11);Grid.Solid[c-12]=true;
        Test("left shore keeps vanilla footing",Walk(c)&&Sim().GetComponent<KBatchedAnimController>().Offset.y==0);
        Reset();Grid.Solid[c-12]=Grid.Solid[c+1]=true;
        Test("dry native land bounds retained",Walk(c));
        Reset();Pool(c-11);Grid.FakeFloor[c-11]=true;
        Test("no stand on right fake floor alone",!Walk(c));
        Reset();Pool(c-11);g=Sim();Reset();
        Test("drain restores fall",ShouldFall(g)&&!Walk(c));
        Reset();Pool(c);Grid.Solid[c+13]=true;
        Test("single tile still rises beside wall",Grid.PosToCell(Sim(false))==c+12);
        Console.WriteLine("PASS "+n+" wide-body checks (mock terrain)");
    }
}
