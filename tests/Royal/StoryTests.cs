using System;
using System.Collections.Generic;
using System.Reflection;
using Pudding.Slimes;
namespace HarmonyLib {public class HarmonyPatch: Attribute { public HarmonyPatch(Type target,string method){} }}
namespace KSerialization {public class SerializationConfig: Attribute {public SerializationConfig(MemberSerialization x){} } public enum MemberSerialization {OptIn} public class Serialize: Attribute {}}
namespace UnityEngine {public class Debug {public static void Log(string text){Console.WriteLine(text);}}}
public class SaveGame: KMonoBehaviour {}
public class KMonoBehaviour {
    public KMonoBehaviour gameObject =>this;
    public T AddOrGet<T>() where T:new()=>new T();
    public T GetComponent<T>() where T:class => Test.tracker as T;
    protected virtual void OnSpawn(){}
    public void Spawn()=>OnSpawn();
}
public interface ISim33ms {}
public static class DlcManager {public static bool IsExpansion1Active()=>true;}
public class ColonyAchievementTracker: KMonoBehaviour {public Dictionary<string,Status> achievements=new Dictionary<string,Status>();}
public class Status {public bool success,failed;}
public class GameClock {public static GameClock Instance=new GameClock();public double now;public double GetTimeAsDouble()=>now;}
public class Game: KMonoBehaviour {public static Game Instance=new Game();}
public class NotificationManager {public static NotificationManager Instance=new NotificationManager();}
public class SpeedControlScreen {public static SpeedControlScreen Instance=new SpeedControlScreen();public bool IsPaused;}
public enum NotificationType {MessageImportant}
public class Notifier {public static int count;public void Add(Notification n){count++;}}
public class Notification {public Notification(string title,NotificationType type,Func<List<Notification>,object,string> desc,bool clear_on_click,bool show_dismiss_button){Test.Assert(title=="时空异常" && desc(null,null).Contains("微弱的生命信号"));}}
public static class PrincessCinema {public static int count;public static Action cb; public static bool allow;public static bool TryShow(Action finish){count++;cb=finish;return allow;}}
public static class PrincessFlight {public static int count;public static void Launch(){count++;}}
public static class Test {
    public static ColonyAchievementTracker tracker=new ColonyAchievementTracker();
    static int tests;
    public static void Assert(bool ok){if(!ok)throw new Exception("failed "+tests);tests++;}
    static PrincessTrigger Reload(PrincessTrigger before) {
        var obj=new PrincessTrigger();
        foreach(var f in typeof(PrincessTrigger).GetFields(BindingFlags.NonPublic|BindingFlags.Instance))
            if(f.IsDefined(typeof(KSerialization.Serialize)))f.SetValue(obj,f.GetValue(before));
        obj.Spawn();
        return obj;
    }
    public static void Main(){
        var now=GameClock.Instance;
        var p=new PrincessTrigger();
        p.Spawn();
        var status=new Status{success=true,failed=true};
        tracker.achievements.Add("ReachedDistantPlanet",status);
        now.now=1299.5;
        p.Sim33ms(.033f);
        now.now=2399.875;
        status.failed=false;
        p.Observe(tracker);
        now.now=2400;p.Sim33ms(.033f);Assert(PrincessCinema.count==0);
        now.now=2660;p=Reload(p);p.Observe(tracker);
        now.now=2999.87499;p.Sim33ms(.033f);Assert(PrincessCinema.count==0);
        now.now=2999.875;SpeedControlScreen.Instance.IsPaused=true;p.Sim33ms(.033f);
        Assert(PrincessCinema.count==0);
        SpeedControlScreen.Instance.IsPaused=false;p.Sim33ms(.033f);
        Assert(PrincessCinema.count==1 && PrincessFlight.count==0 && Notifier.count==0);
        p=Reload(p);PrincessCinema.allow=true;p.Sim33ms(.033f);
        Assert(PrincessCinema.count==2 && PrincessFlight.count==1 && Notifier.count==1);
        p=Reload(p);p.Sim33ms(.033f);PrincessCinema.cb();p.Sim33ms(.033f);
        Assert(PrincessCinema.count==2 && PrincessFlight.count==1 && Notifier.count==1);
        now.now=78765432.321;
        p=new PrincessTrigger();p.Spawn();now.now=78766032.320;p.Sim33ms(.033f);
        Assert(PrincessFlight.count==1);now.now=78766032.321;p.Sim33ms(.033f);
        Assert(PrincessFlight.count==2 && Notifier.count==2);
        Console.WriteLine("PASS "+tests);
    }
}
