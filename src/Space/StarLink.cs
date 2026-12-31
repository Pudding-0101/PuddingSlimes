using System.Collections.Generic;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class StarLink:KMonoBehaviour,ISim200ms,ISaveLoadable,IMultiSliderControl,ISliderControl
    {
        internal const string Key="STRINGS.UI.UISIDESCREENS.PUDDINGSTARLINK.";
        // A scene reload may skip cleanup of the old endpoints. Never pair across games.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Game,List<StarLink>> sessions=
            new System.Runtime.CompilerServices.ConditionalWeakTable<Game,List<StarLink>>();
        List<StarLink> links;
        Game session;
        static StatusItem status;
        [Serialize] int channel;
        [Serialize] float charge;
        [Serialize] double readyAt;
        internal const double CooldownSeconds=60;
        internal static double WaitSeconds(double now,double local,double remote)=>
            System.Math.Max(0,System.Math.Max(local,remote)-now);
        double Cooldown=>cargo!=null?0:WaitSeconds(GameClock.Instance.GetTimeAsDouble(),readyAt,Peer?.readyAt??0);
        // Saves made before distance pricing used 12 kW per end.
        [Serialize] float chargeWatts=12000f;
        int distance;
        EnergyConsumer consumer;
        float window;
        StarFreight cargo;
        Operational power;
        KBatchedAnimController art;
        string clip;
        bool running,conflict;
        float flash;
        internal StarLink Peer{get;private set;}
        internal int Cell=>Grid.PosToCell(this);
        internal bool Powered=>power!=null && power.IsOperational;
        internal bool Online=>distance>0 && Powered && Peer!=null && Peer.distance==distance && Peer.Powered;
        internal static int Watts(bool freight,int hexes)=>(freight?500:1000)*(4+System.Math.Max(1,hexes));
        internal static float Reprice(float seconds,float previous,float next)=>
            previous==next?seconds:System.Math.Min(5f,seconds*previous/next);
        void Price(){
            var a=gameObject.GetMyWorld()?.GetComponent<AsteroidGridEntity>();
            var b=Peer.gameObject.GetMyWorld()?.GetComponent<AsteroidGridEntity>();
            if(a==null || b==null || consumer==null)return;
            distance=PrincessFlight.HexDistance(a.Location,b.Location);
            if(distance<=0)return;
            int watts=Watts(cargo!=null,distance);
            if(cargo==null){
                charge=Reprice(charge,chargeWatts,watts);
                chargeWatts=watts;
            }
            consumer.BaseWattageRating=watts;
        }
        internal bool Ready=>Online && charge>=5 && Peer.charge>=5 && Cooldown<=0;
        ISliderControl[] controls;
        public ISliderControl[] sliderControls=>controls??(controls=new ISliderControl[]{this});
        public bool SidescreenEnabled()=>true;
        public string SidescreenTitleKey=>Key+"PANEL";
        public string SliderTitleKey=>Key+"TITLE";
        public string SliderUnits=>"";
        public int SliderDecimalPlaces(int i)=>0;
        public float GetSliderMin(int i)=>0;
        public float GetSliderMax(int i)=>99;
        public float GetSliderValue(int i)=>channel;
        public string GetSliderTooltipKey(int i)=>Key+"TIP";
        public string GetSliderTooltip(int i)=>Strings.Get(Key+"TIP")+"\n"+Label();
        public void SetSliderValue(float value,int i){
            int next=Mathf.Clamp(Mathf.RoundToInt(value),0,99);
            if(next==channel)return;
            channel=next;Rematch();
        }
        // 0 ignores unrelated endpoints, 1 pairs, -1 locks the entire channel.
        internal static int Match(int channel,int candidate,bool sameType,bool alreadyPaired,
            int world,int otherWorld,bool interior){
            if(channel<=0 || channel!=candidate || !sameType)return 0;
            return alreadyPaired || world<0 || otherWorld<0 || world==otherWorld || interior?-1:1;
        }
        void Rematch(){
            if(links==null || !ReferenceEquals(session,Game.Instance))return;
            links.RemoveAll(link=>!link || !link.gameObject);
            foreach(var a in links){
                StarLink other=null;
                a.conflict=false;
                if(a.channel>0)foreach(var b in links){
                    if(a==b || a.channel!=b.channel)continue;
                    int match=Match(a.channel,b.channel,(a.cargo==null)==(b.cargo==null),other!=null,
                        a.GetMyWorldId(),b.GetMyWorldId(),a.gameObject.GetMyWorld()?.IsModuleInterior!=false ||
                        b.gameObject.GetMyWorld()?.IsModuleInterior!=false);
                    if(match<0){other=null;a.conflict=true;break;}
                    if(match>0)other=b;
                }
                if(!ReferenceEquals(a.Peer,other)){
                    var gate=a.GetComponent<StarPassenger>();
                    if(a.Peer!=null)gate?.ClearSelection();
                    a.Peer=other;a.Run(false);
                    a.distance=0;a.window=0;a.flash=0;
                    if(a.consumer!=null)a.consumer.BaseWattageRating=Watts(a.cargo!=null,1);
                    gate?.Invalidate();
                }
            }
        }
        protected override void OnSpawn(){
            base.OnSpawn();
            cargo=GetComponent<StarFreight>();
            power=GetComponent<Operational>();
            consumer=GetComponent<EnergyConsumer>();
            art=GetComponent<KBatchedAnimController>();
            charge=Mathf.Clamp(charge,0,5);
            session=Game.Instance;
            links=sessions.GetOrCreateValue(session);
            links.Add(this);Rematch();
            if(status==null){
                status=new StatusItem("PuddingStarLink",Pick("星际配对","Interstellar Link"),"","",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                status.resolveStringCallback=(_,o)=>((StarLink)o).Label();
                status.resolveTooltipCallback=(_,o)=>((StarLink)o).GetSliderTooltip(0);
            }
            GetComponent<KSelectable>().AddStatusItem(status,this);
        }
        protected override void OnCleanUp(){
            Peer=null;
            if(links!=null && links.Remove(this))Rematch();
            links=null;session=null;
            base.OnCleanUp();
        }
        internal string Label(){
            if(channel==0)return Pick("未选择频道","Select a channel");
            string prefix=Fmt("频道 {0} · ","Channel {0} · ",channel);
            if(conflict)return prefix+Pick("频道冲突，需两颗星球各一台","Conflict: use one device on each of two asteroids");
            if(Peer==null)return prefix+Pick("等待配对","Waiting for partner");
            var world=Peer.gameObject.GetMyWorld();
            if(!world)return prefix+Pick("等待星图定位","Waiting for asteroid coordinates");
            prefix+=world.GetProperName()+" · ";
            if(distance<=0)return prefix+Pick("等待星图定位","Waiting for asteroid coordinates");
            prefix+=Fmt("{0} 格 · {1} 千瓦 · ","{0} hexes · {1} kW · ",distance,(Watts(cargo!=null,distance)/1000f).ToString("0.#"));
            double wait=Cooldown;
            if(wait>0)return prefix+Fmt("冷却剩余 {0} 秒","Cooldown: {0} s",System.Math.Ceiling(wait));
            if(!Online)return prefix+Pick("等待两端供电","Waiting for power at both ends");
            if(flash>0)return prefix+Pick("传送中","Transferring");
            if(cargo!=null)return prefix+Pick("已连接","Connected");
            if(!Ready)return prefix+Fmt("充能 {0}%","Charging {0}%",Mathf.FloorToInt(Mathf.Min(charge,Peer.charge)*20));
            return prefix+Pick("已就绪","Ready");
        }
        void Run(bool active){
            if(running==active)return;
            running=active;power.SetActive(active);
        }
        internal void Transit(){
            if(cargo==null){
                charge=Peer.charge=0;
                // Absolute simulation time survives saving, lost power and channel changes.
                readyAt=Peer.readyAt=GameClock.Instance.GetTimeAsDouble()+CooldownSeconds;
            }
            flash=Peer.flash=.8f;
        }
        // 25 single-precision 200 ms steps sum to 4.9999995 s. Avoid charging a 26th tick.
        internal static float ChargeStep(float current,float dt){
            float next=current+dt;
            return next>=5f-.00001f?5f:next;
        }
        internal static float Remaining(float time,float dt)=>time-dt>.00001f?time-dt:0;
        public void Sim200ms(float dt){
            flash=Mathf.Max(0,flash-dt);
            if(Peer!=null && distance==0)Price();
            bool demand=false;
            if(Online){
                if(cargo==null){
                    if(running)charge=ChargeStep(charge,dt);
                    demand=charge<5;
                }else{
                    // Native rails and pipes advance once a second. Share a powered
                    // interval across all three lanes, including staggered arrivals.
                    window=Remaining(window,dt);
                    bool send=running && window>0;
                    bool traffic=cargo.Pump(Peer.cargo,send);
                    if(traffic)window=send?ConduitFlow.TickRate-dt:ConduitFlow.TickRate;
                    demand=window>0;
                }
            }else window=0;
            Run(demand);
            string next=!Online?"idle":flash>0?"transit":running?"charging":"open";
            if(next!=clip){clip=next;art.Play(next,KAnim.PlayMode.Loop);}
        }
    }
}
