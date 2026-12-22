using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class SunnyBeach : MonoBehaviour
    {
        public HotelCast cast;
        public Shader beachShader;
        public GameObject palm, bartender;
        public GameObject beachBoss;
        public GameObject[] beachGuests;
        public Camera lens;
        public const string SaveKey="Holiday.SunnyBeach.1";
        [Serializable] class Price { public string id; public int rank,cash; }
        [Serializable] class Economy { public int vipDelay; public Price[] prices; public int[] rent,tips,stars,goals,money,tokens,gems; }
        [Serializable] class Need { public string id; public int level; }
        [Serializable] class Rule { public string id; public int rank; public bool anyOf; public Need[] needs; }
        [Serializable] class Graph { public Rule[] rules; }
        [Serializable] class Save {
            public VipVisit vip=new();
            public int cash=50,gems,stars,served,completed,tokens,desk,wc,rolls,next;
            // Slot numbers 0..5 are the original Sunny Beach save format. Never re-number them.
            public int[] rank={1,0,0,0,0,0,0,0,0,0,0,0},paid=new int[12];
            public int[] dirt=new int[6],tips=new int[6],stock=new int[6],styles=new int[6];
            public bool award,muted,hasSoundPreference;
            public bool[] lastRight=new bool[6];
            public bool usesBlenderTask;
            public int[] bookings=new int[6], bathing=new int[6];
            public float[] bathTime=new float[6];
            public int pendingDesign, pendingLevel,claimed,palmCash;
            public void Upgrade(){
                vip??=new VipVisit();
                Array.Resize(ref vip.tips,VipSpots.Length);
                if(!hasSoundPreference){muted=true;hasSoundPreference=true;}
                Array.Resize(ref rank,ids.Length);Array.Resize(ref paid,ids.Length);
                Array.Resize(ref dirt,6);Array.Resize(ref tips,6);Array.Resize(ref styles,6);
                Array.Resize(ref stock,6);Array.Resize(ref bathing,6);Array.Resize(ref bathTime,6);
                Array.Resize(ref bookings,6);
                Array.Resize(ref lastRight,6);
                // Old bits were left stool, right stool, glass. Keep only outstanding
                // work on an existing visit. New bookings also require the blender.
                if(!usesBlenderTask){
                    for(int i=0;i<dirt.Length;i++){
                        if(!Bar(i))continue;
                        int stools=dirt[i]&3;
                        if(stools==1||stools==2)lastRight[i]=stools==2;
                        dirt[i]=(dirt[i]&4)|(stools==0?0:1);
                    }
                    usesBlenderTask=true;
                }
                rank[0]=Math.Max(rank[0],1);
                if(award)claimed=Math.Max(claimed,1);
            }
        }
        const int Gate=6, PalmStart=7, PalmStaff=10, PalmWC=11;
        const float Span=16;
        const float PlayerWalkSpeed=4f, GuestWalkSpeed=3.5f, QueueWalkSpeed=3.25f;
        static readonly string[] ids={"zone_1.room_01","zone_1.room_02","zone_1.room_04","zone_1.cleaner","zone_1.toilet","lobby.reception",
            "zone_2","zone_2.room_01","zone_2.room_02","zone_2.room_03","zone_2.cleaner","zone_2.toilet"};
        static readonly string[] names={"Şezlong","Gölgelik","Meyve barı","Görevli","WC","Gişeci","Palm Beach","Palmiye locası","Sahil barı","İskele sediri","Görevli","WC"};
        static readonly string[,] chores={{"Havlu","Şemsiye","Sehpa"},{"Minder","Tente","Sepet"},{"Tabure","Blender","Bardak"},
            {"Örtü","Tül","Tepsi"},{"Tabure","Blender","Bardak"},{"Şilte","Tente","Sehpa"}};
        static readonly Vector2[] sites={new(-3.65f,2.6f),new(3.65f,2.6f),new(0,7.4f),new(Span-3.65f,2.6f),new(Span,7.4f),new(Span+3.65f,2.6f)};
        static readonly Vector2[] pads={new(-4.6f,-.35f),new(4.6f,-.35f),new(3.35f,6.6f),new(-4.65f,-3.6f),WcPad(0),new(-2.45f,CounterZ-1.70f),
            new(5.62f,-1.8f),new(Span-4.6f,-.35f),new(Span+3.35f,6.6f),new(Span+4.6f,-.35f),new(Span-4.65f,-3.6f),WcPad(1)};
        static readonly Vector2 desk=new(0,CounterZ+1.05f),bank=new(-2.225f,CounterZ+.85f),depot=new(-4.7f,-6.75f);
        static int Slot(int plot)=>plot<3?plot:plot+4;
        static int Plot(int i)=>i>=0&&i<3?i:i>=PalmStart&&i<PalmStaff?i-4:-1;
        static bool Bar(int i)=>i==2||i==4;
        static int WC(int z)=>z==0?4:PalmWC;
        static Vector2 Offset(int z)=>new(z*Span,0);
        // Both beaches share a layout, but only Sunny Beach has the extended entrance.
        static float WcZ(int zone)=>zone==0?-7.82f:-5.32f;
        static Vector2 WcPad(int zone)=>Offset(zone)+new Vector2(4.4f,WcZ(zone)+1.77f);
        static Vector2 WcPay(int zone)=>Offset(zone)+new Vector2(2.1f,WcZ(zone)-.48f);
        static Vector2 Cabin(int i)=>Offset(i/3)+new Vector2(2.8f+i%3*1.45f,WcZ(i/3));
        // Put the three jobs on exposed sand, clear of the largest deck and stools.
        Vector2 Job(int j){
            int i=j/3,part=j%3;
            if(Bar(i)){
                // Keep the used stool on its own side, with the blender left of the glass.
                bool right=s.lastRight[i];
                int column=part==0?(right?1:-1):part==1?(right?-1:0):(right?0:1);
                return sites[i]+new Vector2(column*1.31f,column==0?-2.97f:-2.81f);
            }
            float inward=sites[i].x<Offset(i/3).x?1:-1;
            if(Tier(i)==1)return sites[i]+(part==1?new Vector2(.72f*inward,-2.2f):
                new Vector2((part-1)*1.99f,-1.03f));
            return sites[i]+(part==1?new Vector2(.72f*inward,-2.72f):
                new Vector2((part-1)*2.37f,-1.5f));
        }
        static Vector2 Tip(int i)=>sites[i]+new Vector2(i==0||i==3?2:-2,1.05f);
        static Vector3 V(Vector2 p,float h=0)=>new(p.x,h,p.y);
        static bool Near(Vector2 a,Vector2 b,float r=1.05f)=>(a-b).sqrMagnitude<=r*r;
        bool Expanded=>s.rank[Gate]>0;
        int Count=>Expanded?6:3;
        int Tier(int i)=>s.rank[Slot(i)];
        static int Band(int rank,int style)=>rank>1&&style==2?rank+1:rank-1;
        class Trip {
            public int plot,stage,stall=-1,wcWaypoint;
            public float doorTime;
            public float time;
            public HotelActor guest;
        }
        Save s;
        Economy e;
        Graph rules;
        readonly Price[,] offers=new Price[ids.Length,3];
        readonly Rule[,] locks=new Rule[ids.Length,3];
        AudioSource audioFx;
        HotelActor player,helper,clerk,palmHelper;
        readonly List<HotelActor> queue=new();
        readonly List<Trip> trips=new();
        readonly bool[] occupied=new bool[6],inUse=new bool[6];
        int leftPad=-1;
        int job=-1,staffJob=-1,invest=-1,serial;
        float elapsed,staffTime,service,spend,refill;
        string notice;
        bool pause,testing,readOnly;
        Vector2 camCenter=new(0,.25f);
        int Goal=>e.goals[Mathf.Min(s.claimed,e.goals.Length-1)];
        void Start(){
            #if UNITY_EDITOR
            testing=UnityEditor.SessionState.GetBool("SunnyBeach.check",false);
            readOnly=UnityEditor.SessionState.GetBool("SunnyBeach.readOnly",false);
            UnityEditor.SessionState.EraseBool("SunnyBeach.readOnly");
            #endif
            e=JsonUtility.FromJson<Economy>(Resources.Load<TextAsset>("AndroidHotel").text);
            rules=JsonUtility.FromJson<Graph>(Resources.Load<TextAsset>("HotelProgress").text);
            for(int i=0;i<ids.Length;i++)for(int n=0;n<3;n++){
                offers[i,n]=Array.Find(e.prices,r=>r.rank==n&&r.id==ids[i]);
                locks[i,n]=Array.Find(rules.rules,r=>r.rank==n&&r.id.ToLowerInvariant()==ids[i]);
            }
            s=testing||!PlayerPrefs.HasKey(SaveKey)?new Save():JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey,"{}"));
            s.Upgrade();
            audioFx=gameObject.AddComponent<AudioSource>();
            audioFx.mute=s.muted;
            player=Actor(beachBoss?beachBoss:cast.manager,s.served==0?WelcomeStart:new(0,-1.2f),HotelActor.Role.Player);
            MakeBeach();
            BindDesk(player);
            if(Expanded)OpenPalm();
            for(int i=0;i<(Expanded?ids.Length:Gate);i++)if(i!=Gate) Refresh(i);
            StartFerry();
            RestoreVip();
            for(int i=0;i<Count;i++) if(s.bookings[i]>0) {
                occupied[i]=true;
                trips.Add(new Trip{guest=Guest(new(0,-1)),plot=i,stage=1});
            }
            for(int i=0;i<Count;i++)if(s.bathing[i]!=0)RestoreCabin(i);
            if(s.pendingDesign>0){leftPad=Slot(s.pendingDesign-1);BeginDesign(s.pendingDesign-1);}
            else if(s.pendingLevel>0)revealAge=0;
            else if(s.award&&!Expanded)Tour(Shot.Gate,pads[Gate],1.85f);
            Frame(1);
            #if UNITY_EDITOR
            if(testing) StartCoroutine(PlayCheck());
            else if(UnityEditor.SessionState.GetBool("SunnyBeach.preview",false)){UnityEditor.SessionState.EraseBool("SunnyBeach.preview");StartCoroutine(Preview());}
            #endif
        }
        void Store(){
            if(s==null||testing||readOnly)return;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(s));
        }
        void Flush(){if(!testing&&!readOnly){Store();PlayerPrefs.Save();}}
        void OnApplicationPause(bool value){if(value)Flush();}
        void OnDestroy(){
            if(coastArt){coastArt.Release();Destroy(coastArt);}
            if(shadeRamp)Destroy(shadeRamp);
            ReleaseVip();ReleaseCards();Flush();
            if(lagoonMesh)Destroy(lagoonMesh);
            foreach(var mat in palette.Values)Destroy(mat);
        }
        void Ping(AudioClip clip){if(clip)audioFx.PlayOneShot(clip,.48f);}
        const float PlayerScale=.84f*1.5f;
        float standingHeight;

        // Measure the rest skeleton once at spawn. Hair, hats and animated poses
        // must not change the character's scale or the player's reach.
        void MatchPlayerHeight(Transform model,bool isPlayer=false){
            Transform crown=null,left=null,right=null;
            foreach(var bone in model.GetComponentsInChildren<Transform>(true)){
                switch(bone.name){
                    case "HeadTop_End":crown=bone;break;
                    case "LeftFoot":left=bone;break;
                    case "RightFoot":right=bone;break;
                }
            }
            if(!crown||!left||!right){
                Debug.LogWarning("Missing height markers on "+model.name,model);
                return;
            }
            float height=crown.position.y-(left.position.y+right.position.y)*.5f;
            if(isPlayer)standingHeight=height;
            else if(height>.001f&&standingHeight>0)model.localScale*=standingHeight/height;
        }


        HotelActor Actor(GameObject prefab,Vector2 pos,HotelActor.Role role){
            var a=new GameObject(prefab.name).AddComponent<HotelActor>();
            a.Setup(cast,prefab,role==HotelActor.Role.Player,pos,role,matchStride:true);
            a.transform.localScale=Vector3.one*PlayerScale;
            MatchPlayerHeight(a.transform.GetChild(0),role==HotelActor.Role.Player);
            a.contact=Shadow(a.transform,Vector3.zero,1.15f,.82f).GetComponent<Renderer>();
            return a;
        }
        HotelActor Guest(Vector2 pos){
            var models=beachGuests!=null&&beachGuests.Length>0?beachGuests:cast.visitors;
            var model=models[serial++%models.Length];
            return Actor(model?model:cast.visitors[0],pos,HotelActor.Role.Guest);
        }
        // Keep the guest animation running while the closed stall hides the seated pose.
        static void InsideStall(HotelActor guest,bool inside){
            foreach(var renderer in guest.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff=inside;
        }
        static void ShowGear(HotelActor actor,bool visible){
            var gear=actor.GetComponentInChildren<BeachGear>(true);
            if(gear)gear.Show(visible);
        }
        static Vector2 Line(int i)=>new(.287f,CounterZ-1.08f-i*1.36f);
        int PriceOf(int i){
            if(i>Gate&&!Expanded||i==Gate&&(!s.award||Expanded))return 0;
            if((i==3||i==PalmStaff)&&s.rank[i]>=2||i==5&&s.rank[i]>=1||s.rank[i]>=3)return 0;
            if(i==1&&s.completed==0)return 0;
            int n=s.rank[i];
            var rule=locks[i,n];
            if(rule==null)return 0;
            bool passed=rule.anyOf?Array.Exists(rule.needs,Meets):Array.TrueForAll(rule.needs,Meets);
            return passed?offers[i,n].cash:0;
        }
        bool Meets(Need req){
            if(req.id.Equals("Hotel",StringComparison.OrdinalIgnoreCase))return s.claimed>=req.level;
            int i=Array.IndexOf(ids,req.id.ToLowerInvariant());
            return i>=0&&s.rank[i]>=req.level;
        }
        static float Reach(int i,bool upgrade)=>i==Gate||i==4||i==PalmWC?1.1f:Plot(i)<0?1.02f:upgrade?.95f:1.18f;
        void Invest(int i,float dt){
            if(leftPad>=0&&!Near(player.Position,pads[leftPad],1.25f))leftPad=-1;
            if(leftPad==i&&i>=0)i=-1;
            if(i!=invest){invest=i;spend=0;}
            if(i<0)return;
            spend+=dt;
            if(spend<.42f)return;
            spend-=.078f;
            int price=PriceOf(i);
            if(price<=0||s.cash==0)return;
            int take=Mathf.Min(s.cash,Mathf.Min(price-s.paid[i],(price+8)/9));
            s.cash-=take;s.paid[i]+=take;
            if(s.paid[i]<price){Store();return;}
            s.paid[i]=0;invest=-1;leftPad=i;spend=0;
            int plot=Plot(i);
            if(plot>=0&&s.rank[i]>0){
                BeginDesign(plot);
                Flush();
                return;
            }
            int rank=++s.rank[i];
            if(i==Gate){
                OpenPalm();
                for(int p=PalmStart;p<ids.Length;p++)Refresh(p);
                Tour(Shot.Staff,pads[PalmStart],1.55f);
                if(Application.isEditor){rocket=offerLive=insideOffer=true;offerDelay=1.5f;offerLife=1200;}
            }else{
                Refresh(i);
                if(i==4||i==PalmWC)Tour(Shot.Bath,pads[i],4.3f);
                if(i==3)Tour(Shot.Staff,pads[rank==1?3:5],1.4f);
                if(Bar(plot))Tour(Shot.Bar,sites[plot],2.55f);
                if(i==PalmStaff)Tour(Shot.Staff,pads[i],1.4f);
            }
            int value=0;
            if(plot>=0||i==Gate||i==4||i==PalmWC){
                var kind=plot>=0?UpgradeEventType.Room:i==Gate?UpgradeEventType.Zone:UpgradeEventType.Toilet;
                value=cast.economy.upgradeEventsRewardInfo.Find(x=>x.upgradeType==kind&&x.level==1)?.starsReward??0;
            }
            Grant(i,value);
        }
        int Available(){
            for(int k=0;k<Count;k++){
                int i=(s.served+k)%Count;
                if(Tier(i)>0&&!occupied[i]&&s.dirt[i]==0)return i;
            }
            return -1;
        }
        void Admit(int i){
            var guest=queue[0];queue.RemoveAt(0);
            s.next=(i+1)%Count;
            occupied[i]=true;s.served++;s.bookings[i]=Band(Tier(i),s.styles[i])+1;
            if(s.served==1&&s.completed==0)firstGuest=guest;
            trips.Add(new Trip{guest=guest,plot=i});
            s.desk+=e.rent[s.bookings[i]-1];Ping(cast.coin);Store();
        }
        void Collect(ref int pile,int index,Vector2 position){
            if(pile==0)return;
            var display=piles[index];
            int collected=pile;
            s.cash+=collected;
            pile=0;
            display.Hide();
            Store();
            if(cast.coin)audioFx.PlayOneShot(cast.coin,.55f);
            ScatterMoney(display,collected,position);
        }
        static bool Walk(HotelActor a,Vector2 point,float speed,float dt){
            Vector2 d=point-a.Position;
            a.Move(Vector2.MoveTowards(a.Position,point,speed*dt),d);
            return Near(a.Position,point,.03f);
        }
        int FindCabin(int zone){
            int chosen=-1;
            for(int i=zone*3;i<zone*3+3;i++)
                if(!inUse[i]&&(chosen<0||s.stock[i]>s.stock[chosen]))chosen=i;
            return chosen;
        }
        void TickGuests(float dt){
            TickPier(dt);
            for(int k=trips.Count-1;k>=0;k--){
                var t=trips[k];int i=t.plot,z=i/3;var a=t.guest;
                var at=sites[i];
                float speed=firstGuest==a?3.11f:GuestWalkSpeed;
                Vector2 hub=Offset(z)+new Vector2(0,-1.8f);
                switch(t.stage){
                    case 0: if(Walk(a,new(1.80f,CounterZ-.90f),speed,dt))t.stage++;break;
                    case 1: if(Walk(a,new(1.80f,-1.8f),speed,dt))t.stage++;break;
                    case 2: if(Walk(a,hub,speed,dt))t.stage=11;break;
                    case 11: if(Walk(a,new(hub.x+ApproachOffset(i),at.y-1.6f),speed,dt))t.stage=3;break;
                    case 3:
                        if(Walk(a,at+new Vector2(ApproachOffset(i),-1.32f),speed,dt)){
                            if(!Bar(i)){ShowGear(a,false);LayDown(i,a);}
                            else SitAtBar(t);
                            t.stage++;
                            if(a==firstGuest){firstGuest=null;Tour(Shot.Guest,at,cast.economy.roomBusyTime);}
                        }break;
                    case 4:
                        t.time+=dt;
                        if(Bar(i))serviceAt[i].Advance();
                        if(t.time+.00001f<cast.economy.roomBusyTime)break;
                        if(Bar(i)){
                            serviceAt[i].End();
                            serviceAt[i]=null;
                        }else pillows[i].localPosition=pillowHomes[i];
                        a.Wake(Bar(i)?a.Position:at+Vector2.down*1.3f);ShowGear(a,true);
                        occupied[i]=false;
                        s.dirt[i]=7;
                        s.tips[i]+=e.tips[s.bookings[i]-1];s.bookings[i]=0;
                        if(s.completed==0)Tour(Shot.Guest,at,1.15f);
                        DirtVisual(i);t.stage++;t.time=0;
                        if(s.rank[WC(z)]>0&&UnityEngine.Random.value<cast.economy.customerWantToiletPossibility){
                            t.stall=FindCabin(z);
                            if(t.stall>=0){inUse[t.stall]=true;s.bathing[t.stall]=1;}
                        }
                        Store();break;
                    case 5:
                        if(Walk(a,new(hub.x,at.y-1.45f),speed,dt)) t.stage++;break;
                    case 6:
                        if(Walk(a,hub,speed,dt)){
                            t.stage=t.stall<0?9:7;
                            if(t.stall>=0)ShowGear(a,false);
                        }
                        break;
                    case 7:case 12:case 8:case 13:case 14:
                        VisitCabin(t,hub,speed,dt);
                        break;
                    case 9: if(Walk(a,new(-1.9f,-1.8f),speed,dt))t.stage++;break;
                    case 10:
                        if(Walk(a,new(-1.9f,CounterZ-1.09f),speed,dt))t.stage=15;
                        break;
                    case 15:
                        if(Walk(a,new(-.814f,CounterZ-1.34f),speed,dt))t.stage=16;
                        break;
                    case 16:
                        if(Walk(a,new(-.814f,ReturnZ+.06f),speed,dt)){
                            trips.RemoveAt(k);
                            returning.Add(a);
                        }
                        break;
                }
            }
        }
        bool Needs(int j)=>j>=0&&(s.dirt[j/3]&(1<<(j%3)))!=0;
        int NextJob(Vector2 p,float distance,int skip=-1,int zone=-1){
            int result=-1;
            for(int j=0;j<Count*3;j++){
                if(!Needs(j)||j==skip||zone>=0&&j/9!=zone)continue;
                float d=(p-Job(j)).magnitude;
                if(d<distance){result=j;distance=d;}
            }
            return result;
        }
        void Clean(int j){
            if(!Needs(j))return;
            int i=j/3;s.dirt[i]&=~(1<<(j%3));
            if(s.dirt[i]==0){s.completed++;Ping(cast.finish);}
            DirtVisual(i);Store();
        }
        int palmJob=-1;
        float palmTime;
        void Staff(float dt,HotelActor actor,int z,ref int target,ref float clock){
            if(!actor)return;
            if(!Needs(target)||target==job){
                target=NextJob(actor.Position,100,job,z);clock=0;
            }
            Vector2 goal=target<0?Offset(z)+new Vector2(-3,-2):Job(target);
            if(z==0&&target<0&&valentina)goal=new(-1.71f,.1f);
            bool trained=s.rank[z==0?3:PalmStaff]>1;
            if(!Near(actor.Position,goal,.03f)){
                Walk(actor,goal,trained?2.3f:1.8f,dt);return;
            }
            if(target<0){actor.Move(goal,Vector2.zero);return;}
            actor.Move(goal,Vector2.zero);
            TurnToWork(actor,target,dt);
            clock+=dt;
            if(clock>=(trained?.85f:1.15f)){Clean(target);target=-1;clock=0;}
        }
        Vector2 drag;bool held;
        Vector2 InputVector(){
            if(Input.GetMouseButtonDown(0)){drag=Input.mousePosition;held=!HudHit(drag);}
            if(!Input.GetMouseButton(0))held=false;
            if(held)return Vector2.ClampMagnitude(((Vector2)Input.mousePosition-drag)/Mathf.Max(34,Screen.height*.065f),1);
            return Vector2.ClampMagnitude(new(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),1);
        }
        void Step(Vector2 movement,float dt){
            if(AdvancePresentation(dt))return;
            if(TickVip(dt))return;
            TickGuests(dt);
            Staff(dt,helper,0,ref staffJob,ref staffTime);
            Staff(dt,palmHelper,1,ref palmJob,ref palmTime);
            if(Guided){
                player.Move(player.Position,Vector2.zero);
                Invest(-1,dt);return;
            }
            Vector2 p=player.Position+movement*(PlayerWalkSpeed*dt);
            p.y=Mathf.Min(p.y,8.8f);
            if(Expanded&&player.Position.x>6.04f&&player.Position.x<Span-6.04f)p.y=Mathf.Clamp(p.y,-2.55f,-1.05f);
            if(Expanded&&p.y>=-2.55f&&p.y<=-1.05f)p.x=Mathf.Clamp(p.x,-6.04f,Span+6.04f);
            else {
                float baseX=Expanded&&player.Position.x>Span/2?Span:0;
                p.x=Mathf.Clamp(p.x,baseX-6.04f,baseX+6.04f);
            }
            p=PierLimits(player.Position,p);
            // Leave the original pickup radius accessible on all four sides.
            if(s.rank[4]>0)p=Avoid(p,depot,new(1.27f,.8f));
            p=Avoid(p,new(0,CounterZ),new(1.41f,.63f));
            // Round the ends of the counter while keeping the clerk's bay open.
            if(p.y>=CounterZ+.629f){
                Vector2 wing=new(Mathf.Sign(p.x)*.98f,CounterZ+.51f);
                Vector2 delta=p-wing;
                if(delta.sqrMagnitude<.58f*.58f)p=wing+delta.normalized*.58f;
            }
            for(int z=0;z<Count/3;z++){
                if(s.rank[WC(z)]>0)p=Avoid(p,Cabin(z*3+1),new(2.22f,1.03f));
            }
            for(int i=0;i<Count;i++){
                if(Tier(i)>0)p=Avoid(p,sites[i],Bar(i)?new(1.36f,.62f):new(Tier(i)>1?1.07f:.72f,1.11f));
                if(Near(p,Tip(i),1.82f))Collect(ref s.tips[i],TipPile(i),p);
            }
            bool here=Near(p,desk,1.07f);
            // Serving guests must never collect the till, even at the edge of the counter.
            if(!here&&Near(p,bank,1.04f))Collect(ref s.desk,DeskPile,p);
            if(Near(p,WcPay(0),1.5f))Collect(ref s.wc,WestWcPile,p);
            if(Expanded&&Near(p,WcPay(1),1.5f))Collect(ref s.palmCash,EastWcPile,p);
            PickUpVipTips(p);
            int j=CleaningZone(p);
            if(job!=j){job=j;elapsed=0;}
            if(j>=0&&(elapsed+=dt)>=1){Clean(j);elapsed=0;job=-1;}
            // Face actual travel after collisions. A frame's distance can fall below
            // the actor's look dead zone at high frame rates or partial stick input.
            Vector2 facing=(p-player.Position).normalized;
            bool working=job>=0&&(facing==Vector2.zero||elapsed>.12f);
            if(working)facing=Vector2.zero;
            else if(facing==Vector2.zero)facing=here?Vector2.down:movement;
            // Maya owns the counter after hiring. Until then the player takes the
            // standing pose only when stopped, and releases it on the first input.
            bool serving=here&&!clerk&&movement.sqrMagnitude<.01f;
            if(playerAtDesk&&!serving)ResetDesk();
            playerAtDesk=serving;
            if(serving){
                p=Vector2.MoveTowards(p,CounterPosition,7f*dt);
                facing=Vector2.down;
            }
            player.Move(p,facing);
            if(working)TurnToWork(player,job,dt);
            int free=Available();
            if((here||clerk)&&free>=0&&queue.Count>0&&Near(queue[0].Position,Line(0),.12f)){
                if((service+=dt)>=1){Admit(free);service=0;}
            }else service=0;
            int target=-1;
            if(movement.sqrMagnitude<.01f&&j<0&&!here){
                float nearest=float.MaxValue;
                for(int i=0;i<ids.Length;i++){
                    float d=Vector2.Distance(p,pads[i]);
                    if(d<nearest&&d<=Reach(i,s.rank[i]>0)&&PriceOf(i)>0){target=i;nearest=d;}
                }
            }
            if(!Modal)CheckVipZone(p,target<0?movement:Vector2.one,dt);
            if(vipPanel)return;
            Invest(target,dt);
            if(offerLive)OfferAtGate(p,movement,dt);
            if(s.rank[4]>0){
                refill-=dt;
                if(refill<=0&&Near(p,depot,1.55f)&&s.rolls<3){
                    shelfTimers[s.rolls]=.49f;
                    s.rolls++;refill=.2f;Store();
                }
                for(int i=0;i<Count;i++) if(s.rank[WC(i/3)]>0&&s.rolls>0&&s.stock[i]==0&&AtPaperDrop(p,i)){
                    s.rolls--;s.stock[i]=cast.economy.customersPerToiletPaperPack;Ping(cast.finish);Store();
                }
                player.Carry(s.rolls>0&&!playerAtDesk);
                for(int i=0;i<3;i++) rolls[i].SetActive(i<s.rolls&&!playerAtDesk);
            }
        }
        static Vector2 Avoid(Vector2 p,Vector2 center,Vector2 half){
            Vector2 d=p-center;float x=half.x-Mathf.Abs(d.x),z=half.y-Mathf.Abs(d.y);
            if(x>0&&z>0){if(x<z)p.x+=Mathf.Sign(d.x)*x;else p.y+=Mathf.Sign(d.y)*z;}
            return p;
        }
        void Update(){
            if(testing)return;
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(gemShop)ClosePacks();
                else if(reward!=RewardKind.None&&!externalVideo)CloseReward();
                else if(vipPanel&&!externalVideo)CloseVipPanel();
                else if(rocket)rocket=false;
                else if(!Modal)OpenHud(pause?HudPage.None:HudPage.Menu);
                held=false;
            }
            if(pause)return;
            float dt=Time.deltaTime;
            if(Modal||Guided||VipInFocus||vipIntro>0)held=false;
            Step(Modal||Guided||VipInFocus||vipIntro>0?Vector2.zero:InputVector(),dt);
            Frame(dt);
        }
    }
}
