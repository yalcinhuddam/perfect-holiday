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
        [Serializable] class Price { public string id; public int rank,cash,count; public string material; }
        [Serializable] class AdPoint { public string place,status; }
        [Serializable] class AdSpacing { public int skip_after_first_app_start,skip_after_start,skip_after_rewarded,skip_after_interstitial; }
        [Serializable] class Economy { public AdPoint[] ads; public AdSpacing smart; public int vipDelay,bagDelay,bagStay,bagCooldown; public PrizeRow[] pass,calendar; public SkillStep[] steps; public Price[] prices; public int[] rent,tips,stars,goals,money,tokens,gems,wish; }
        [Serializable] class Need { public string id; public int level; }
        [Serializable] class Rule { public string id; public int rank; public bool anyOf; public Need[] needs; }
        [Serializable] class Graph { public Rule[] rules; }
        [Serializable] class Save {
            public VipVisit vip=new();
            public int cash=50,gems,candy,stars,served,completed,tokens,desk,wc,rolls,next;
            // Slot numbers 0..5 are the original Sunny Beach save format. Never re-number them.
            public long rocketAt,activeAt,loaderEnd,loaderNext;
            public int coralCash,gatePaper,campaign,offlineCash,offlineSeconds;
            public double passive;
            public bool loaderSeen;
            public RecyclingState recycling=new();
            public Journey trip=new();
            public int[] outerCash=new int[4];
            public int[] rank={1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0},paid=new int[ids.Length];
            public int[] dirt=new int[PlotCount],tips=new int[PlotCount],stock=new int[PlotCount],styles=new int[PlotCount];
            public bool award,muted,hasSoundPreference;
            public RewardBook rewards=new();
            public int skill;
            public bool sawSkills;
            public int towelBooking;
            public bool holdingTowel,towelServed;
            public float towelDelay;
            public bool[] lastRight=new bool[PlotCount];
            public bool usesBlenderTask;
            public int[] bookings=new int[PlotCount], bathing=new int[PlotCount],bookingLane=new int[PlotCount];
            public float[] bathTime=new float[PlotCount];
            public int pendingDesign, pendingLevel,claimed,palmCash;
            public void Upgrade(){
                vip??=new VipVisit();
                recycling??=new RecyclingState();
                trip??=new Journey();
                Array.Resize(ref outerCash,4);
                Array.Resize(ref recycling.plot,7);Array.Resize(ref recycling.count,7);
                Array.Resize(ref recycling.cleanups,7);Array.Resize(ref recycling.ready,7);
                rewards??=new RewardBook();
                Array.Resize(ref rewards.claimed,3);
                Array.Resize(ref vip.tips,VipSpots.Length);
                if(!hasSoundPreference){muted=true;hasSoundPreference=true;}
                Array.Resize(ref rank,ids.Length);Array.Resize(ref paid,ids.Length);
                Array.Resize(ref dirt,PlotCount);Array.Resize(ref tips,PlotCount);Array.Resize(ref styles,PlotCount);
                Array.Resize(ref stock,PlotCount);Array.Resize(ref bathing,PlotCount);Array.Resize(ref bathTime,PlotCount);
                Array.Resize(ref bookings,PlotCount);Array.Resize(ref bookingLane,PlotCount);
                Array.Resize(ref lastRight,PlotCount);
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
        const int CoralGate=13, CoralStart=14, CoralStaff=17, CoralWC=18, PlotCount=21;
        // Hotel 1's camera faces -Z. Rotate the ground plan 180 degrees about the
        // central aisle, keeping world units, slot order and save indices intact.
        const float Span=15f, ZoneStart=7.6f, Seam=ZoneStart+Span;
        static Vector2 Hotel(float x,float z)=>new(-7.35f-x,-z);
        static Vector2 Inward(int i)=>i>=6&&i<9?Vector2.up:doorsXZ[i].x<0?Vector2.left:Vector2.right;
        const float PlayerWalkSpeed=4f, GuestWalkSpeed=3.5f, QueueWalkSpeed=3.25f;
        static readonly string[] ids={"zone_1.room_01","zone_1.room_02","zone_1.room_04","zone_1.cleaner","zone_1.toilet","lobby.reception",
            "zone_2","zone_2.room_01","zone_2.room_02","zone_2.room_03","zone_2.cleaner","zone_2.toilet","supplier",
            "zone_3","zone_3.room_03","zone_3.room_02","zone_3.room_04","zone_3.cleaner","zone_3.toilet",
            "zone_4","zone_4.room_01","zone_4.room_02","zone_4.room_03","zone_4.cleaner","zone_4.toilet",
            "zone_5","zone_5.room_01","zone_5.room_02","zone_5.room_03","zone_5.cleaner","zone_5.toilet",
            "zone_6","zone_6.room_01","zone_6.room_03","zone_6.room_04","zone_6.cleaner","zone_6.toilet",
            "zone_7","zone_7.room_01","zone_7.room_03","zone_7.room_04","zone_7.cleaner","zone_7.toilet","elevator"};
        static readonly string[] names={"Şezlong","Gölgelik","Meyve barı","Görevli","WC","Gişeci","Palm Beach","Palmiye locası","Sahil barı","İskele sediri","Görevli","WC","Tedarikçi",
            "Mercan Koyu","Mercan locası","Lagün barı","Günbatımı sediri","Görevli","WC",
            "İnci Koyu","Şezlong","Bar","Loca","Görevli","WC","Mavi Koy","Şezlong","Bar","Loca","Görevli","WC",
            "Yelken Koyu","Şezlong","Bar","Loca","Görevli","WC","Güneş Koyu","Şezlong","Bar","Loca","Görevli","WC","Seyahat bileti"};
        static readonly string[,] chores={{"Havlu","Şemsiye","Sehpa"},{"Minder","Tente","Sepet"},{"Tabure","Blender","Bardak"},
            {"Örtü","Tül","Tepsi"},{"Tabure","Blender","Bardak"},{"Şilte","Tente","Sehpa"},
            {"Örtü","Tül","Tepsi"},{"Tabure","Blender","Bardak"},{"Şilte","Tente","Sehpa"}};
        // The northern wing faces the cross-aisle, unlike the first two wings.
        static readonly Vector2[] doorsXZ={Hotel(-3.442f,-11.28f),Hotel(-11.232f,-11.28f),
            Hotel(-11.232f,-18.78f),Hotel(-3.442f,-26.28f),Hotel(-11.232f,-26.36f),Hotel(-3.442f,-33.78f),
            Hotel(-14.75f,-45.35f),Hotel(7.76f,-45.37f),Hotel(-22.24f,-45.36f),
            new(-26.5f,41.26f),new(-26.5f,33.76f),new(-26.5f,26.26f),new(26.5f,41.2f),new(26.5f,33.7f),new(26.5f,26.2f),
            new(-26.5f,18.76f),new(-26.5f,3.76f),new(-26.5f,-3.74f),new(26.5f,18.7f),new(26.5f,3.7f),new(26.5f,-3.8f)};
        static Vector2 Site(int i)=>doorsXZ[i]+Inward(i)*3.5f;
        static readonly Vector2[] sites={Site(0),Site(1),Site(2),Site(3),Site(4),Site(5),Site(6),Site(7),Site(8),Site(9),Site(10),Site(11),Site(12),Site(13),Site(14),Site(15),Site(16),Site(17),Site(18),Site(19),Site(20)};
        static readonly Vector2[] upgrades={Hotel(-5,-9.01f),Hotel(-9.65f,-8.96f),Hotel(-9.65f,-16.46f),
            Hotel(-5,-24.01f),Hotel(-9.65f,-23.96f),Hotel(-5,-31.51f),
            Hotel(-12.5f,-43.7f),Hotel(5.51f,-43.72f),Hotel(-19.99f,-43.71f),
            new(-24.85f,39),new(-24.85f,31.5f),new(-24.85f,24),new(24.85f,39),new(24.85f,31.5f),new(24.85f,24),
            new(-24.85f,16.5f),new(-24.85f,1.5f),new(-24.85f,-5.94f),new(24.85f,16.5f),new(24.85f,1.5f),new(24.85f,-5.94f)};
        static readonly Vector2[] staffWait={Hotel(-6.12f,-14),Hotel(-9,-29.22f),Hotel(-5,-42.6f),new(-23,32),new(23,32),new(-23,9),new(23,9)};
        Vector2 Pad(int slot){
            int i=Plot(slot);
            if(i>=0)return Tier(i)>0?upgrades[i]:doorsXZ[i]-Inward(i)*1.65f;
            if(slot>=Outer)return OuterPad(slot);
            return slot switch {
                3=>Hotel(-7.46f,-15.32f),4=>Hotel(-5,-19.10f),5=>Hotel(-11.6f,-1.38f),
                Gate=>Hotel(-7.43f,-20.76f),PalmStaff=>Hotel(-7.42f,-30.57f),PalmWC=>Hotel(-9.75f,-33.7f),
                Supplier=>Hotel(-15.45f,1.73f),
                CoralGate=>Hotel(-7.39f,-35.87f),CoralStaff=>Hotel(-3.7f,-41.23f),CoralWC=>Hotel(.34f,-43.77f),
                _=>throw new ArgumentOutOfRangeException(nameof(slot))
            };
        }
        static readonly Vector2 desk=Hotel(-7.37f,-2.74f),bank=Hotel(-4.04f,.25f),
            shelfPoint=Hotel(-20.9f,1.11f),depot=Hotel(-20.9f,2.33f);
        static int Slot(int plot)=>plot<3?plot:plot<6?plot+4:plot<9?plot+8:WingGate(plot/3)+1+plot%3;
        static int Plot(int i)=>i>=0&&i<3?i:i>=PalmStart&&i<PalmStaff?i-4:i>=CoralStart&&i<CoralStaff?i-8:i>=Outer&&i<Ticket&&(i-Outer)%6 is >=1 and <=3?Wing(i)*3+(i-Outer)%6-1:-1;
        static bool Bar(int i)=>i==2||i==4||i==7||i>=9&&i%3==1;
        static int WC(int z)=>z==0?4:z==1?PalmWC:z==2?CoralWC:WingGate(z)+5;
        static Vector2 Offset(int z)=>new(0,z*Span);
        static Vector2 WcPay(int z)=>z==0?Hotel(-5.08f,-20.17f):z==1?Hotel(-10.23f,-35.17f):z==2?new(-2.84f,49.4f):Cabin(z*3+1)+new Vector2(-Side(z)*4.1f,-1.75f);
        // Index left to right on the beach. Door targets follow the original 2.33 m spacing.
        const float CabinPitch=2.33f;
        static Vector2 Cabin(int i)=>i>=9?new Vector2((i<15?Aisle(i/3):Side(i/3)*30)+(i%3-1)*CabinPitch,i<15?50.9f:13.32f):new(-7.4977f+(i/3%2)*15f+(i%3-1)*CabinPitch,20.9023f+(i/3)*Span);
        // Put the three jobs on exposed sand, clear of the largest deck and stools.
        Vector2 Job(int j){
            int i=j/3,part=j%3;
            if(Bar(i)){
                // Keep the used stool on its own side, with the blender left of the glass.
                bool right=s.lastRight[i];
                int column=part==0?(right?1:-1):part==1?(right?-1:0):(right?0:1);
                return sites[i]+new Vector2(column*1.31f,column==0?-2.97f:-2.81f);
            }
            float inward=sites[i].x<0?1:-1;
            if(Tier(i)==1)return sites[i]+(part==1?new Vector2(.72f*inward,-2.2f):
                new Vector2((part-1)*1.99f,-1.03f));
            return sites[i]+(part==1?new Vector2(.72f*inward,-2.72f):
                new Vector2((part-1)*2.37f,-1.5f));
        }
        static Vector2 Tip(int i)=>sites[i]+Vector2.down*1.05f;
        static Vector2 DisplayTip(int i)=>i>=6&&i<9&&!Bar(i)?sites[i]+new Vector2(-2.84f,-.72f):Tip(i)-(Bar(i)?Inward(i)*2.36f:Inward(i)*1.22f+Vector2.up*1.17f);
        static Vector3 V(Vector2 p,float h=0)=>new(p.x,h,p.y);
        static bool Near(Vector2 a,Vector2 b,float r=1.05f)=>(a-b).sqrMagnitude<=r*r;
        bool Expanded=>s.rank[Gate]>0;
        bool CoralOpen=>Expanded&&s.rank[CoralGate]>0;
        int Count=>OpenZones*3;
        int Region=>RegionAt(player.Position);
        static int RegionOf(int slot)=>slot==Ticket?2:slot>=Outer?Wing(slot):slot>=CoralStart?2:slot==CoralGate||slot>=PalmStart&&slot<=PalmWC?1:0;
        int Tier(int i)=>s.rank[Slot(i)];
        static int Band(int rank,int style)=>rank>1&&style==2?rank+1:rank-1;
        class Trip {
            public int plot,stage,stall=-1,wcWaypoint,lane;
            public float doorTime;
            public float time;
            public HotelActor guest;
        }
        Save s;
        Economy e;
        Graph rules;
        const int CleanerRanks=4;
        static bool IsCleaner(int slot)=>slot==3||slot==PalmStaff||slot==CoralStaff||slot>=Outer&&slot<Ticket&&(slot-Outer)%6==4;
        readonly Price[,] offers=new Price[ids.Length,SupplierRanks];
        readonly Rule[,] locks=new Rule[ids.Length,SupplierRanks];
        AudioSource audioFx;
        HotelActor player,helper,palmHelper,coralHelper;
        readonly List<Trip> trips=new();
        readonly bool[] occupied=new bool[PlotCount],inUse=new bool[PlotCount];
        int leftPad=-1;
        int job=-1,staffJob=-1,invest=-1,serial;
        float elapsed,staffTime,spend,refill;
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
            for(int i=0;i<ids.Length;i++)for(int n=0;n<offers.GetLength(1);n++){
                offers[i,n]=Array.Find(e.prices,r=>r.rank==n&&r.id==ids[i]);
                locks[i,n]=Array.Find(rules.rules,r=>r.rank==n&&r.id.ToLowerInvariant()==ids[i]);
            }
            bool fresh=testing||!PlayerPrefs.HasKey(SaveKey);
            nextBreak=Time.realtimeSinceStartup+(fresh?e.smart.skip_after_first_app_start:e.smart.skip_after_start);
            s=fresh?new Save():JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey,"{}"));
            s.Upgrade();
            InitSkills();
            RefreshBook();
            audioFx=gameObject.AddComponent<AudioSource>();
            audioFx.mute=s.muted;
            player=Actor(beachBoss?beachBoss:cast.manager,WelcomeStart,HotelActor.Role.Player);
            MakeBeach();
            rider=new Rider(player);
            ParkRide();
            treasureDelay=e.bagDelay;
            if(s.rank[5]==0)counters[0].Bind(player);
            if(Expanded)OpenPalm();
            if(CoralOpen)OpenCoral(false);
            for(int i=0;i<(CoralOpen?Outer:Expanded?CoralGate:Gate);i++)
                if(i!=Gate&&i!=CoralGate)Refresh(i);
            for(int z=3;z<OpenZones;z++)OpenWing(z);
            if(CoralOpen)SyncLoader();
            ResumeIncome();
            StartFerry();
            RestoreVip();
            for(int i=0;i<Count;i++) if(s.bookings[i]>0) {
                occupied[i]=true;
                int lane=Mathf.Clamp(s.bookingLane[i],0,Lanes-1);
                trips.Add(new Trip{guest=Guest(Line(0,lane)),plot=i,lane=lane});
            }
            for(int i=0;i<Count;i++)if(s.bathing[i]!=0)RestoreCabin(i);
            RestoreTowels();
            if(s.trip.away||s.trip.inTransit)EnterIsland();
            if(s.pendingDesign>0){leftPad=Slot(s.pendingDesign-1);BeginDesign(s.pendingDesign-1);}
            else if(s.pendingLevel>0)revealAge=0;
            else if(s.award&&!Expanded)Tour(Shot.Gate,Pad(Gate),1.85f);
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
        bool suspended;
        void OnApplicationPause(bool value){
            if(s==null||testing||value==suspended)return;
            suspended=value;
            if(value){AccrueIncome();Flush();}else ResumeIncome();
        }
        void OnDestroy(){
            if(coastArt){coastArt.Release();Destroy(coastArt);}
            if(shadeRamp)Destroy(shadeRamp);
            if(bagSweeps)Destroy(bagSweeps);
            ReleaseVip();ReleaseCards();if(!suspended&&s!=null&&!testing)AccrueIncome();Flush();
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
        static Vector2 Line(int i,int lane=0)=>Hotel(-7.33f+lane*QueuePitch,.60f+2*i);
        int PriceOf(int i){
            if(i>Gate&&!Expanded||i==Gate&&(!s.award||Expanded))return 0;
            if(i>CoralGate&&!CoralOpen||i==CoralGate&&CoralOpen||i==Supplier&&LoaderActive)return 0;
            if(i>=Outer){
                if(i==Ticket){if(OpenZones!=7||s.rank[i]>0)return 0;}
                else if(IsWingGate(i)?Wing(i)!=OpenZones:Wing(i)>=OpenZones)return 0;
            }
            int limit=i==Supplier?SupplierRanks:IsCleaner(i)?CleanerRanks:i==5?2:3;
            if(s.rank[i]>=limit)return 0;
            if(i==1&&s.completed==0)return 0;
            int n=s.rank[i];
            var rule=locks[i,n];
            if(rule==null||offers[i,n]==null)return 0;
            bool passed=rule.anyOf?Array.Exists(rule.needs,Meets):Array.TrueForAll(rule.needs,Meets);
            return passed?offers[i,n].cash:0;
        }
        bool Meets(Need req){
            if(req.id.Equals("Hotel",StringComparison.OrdinalIgnoreCase))return s.claimed>=req.level;
            int i=Array.IndexOf(ids,req.id.ToLowerInvariant());
            return i>=0&&s.rank[i]>=req.level;
        }
        int CandyDue(int slot){
            if((!IsCleaner(slot)&&slot!=Supplier)||s.rank[slot]>=offers.GetLength(1))return 0;
            var price=offers[slot,s.rank[slot]];
            return price?.material=="candy"?price.count:0;
        }
        static float Reach(int i,bool upgrade)=>i==Ticket?1.08f:i==Gate||PaperGate(i)||IsWC(i)?1.1f:Plot(i)<0?1.02f:upgrade?.95f:1.18f;
        void Invest(int i,float dt){
            if(leftPad>=0&&!Near(player.Position,Pad(leftPad),1.25f))leftPad=-1;
            if(leftPad==i&&i>=0)i=-1;
            if(i!=invest){invest=i;spend=0;}
            if(i<0)return;
            spend+=dt;
            if(spend<.42f)return;
            spend-=.078f;
            int price=PriceOf(i);
            if(price<=0)return;
            bool paper=PaperGate(i)&&RollsDue>0&&s.rolls>0;
            if(paper){s.rolls--;s.gatePaper++;Ping(cast.finish);}
            if(!paper&&s.cash==0&&s.paid[i]<price)return;
            int take=Mathf.Min(s.cash,Mathf.Min(price-s.paid[i],(price+8)/9));
            s.cash-=take;s.paid[i]+=take;
            int candy=CandyDue(i);
            if(s.paid[i]<price||s.candy<candy||PaperGate(i)&&RollsDue>0){
                if(paper||take>0)Store();
                if(PaperGate(i)&&s.paid[i]>=price&&s.rolls==0&&!skipMaterials)ShowPrompt(BeachPrompt.Materials);
                return;
            }
            AccrueIncome();
            s.candy-=candy;
            s.paid[i]=0;invest=-1;leftPad=i;spend=0;
            int plot=Plot(i);
            if(plot>=0&&s.rank[i]>0){
                BeginDesign(plot);
                Flush();
                return;
            }
            int rank=++s.rank[i];
            if(IsCleaner(i)&&rank>1)Book.upgrades++;
            if(i==Gate){
                OpenPalm();
                for(int p=PalmStart;p<CoralGate;p++)Refresh(p);
                Tour(Shot.Staff,Pad(PalmStart),1.55f);
                StartBeachOffer(Gate);
            }else if(i==CoralGate){
                s.gatePaper=0;
                OpenCoral(true);
                for(int p=CoralStart;p<Outer;p++)Refresh(p);
                Tour(Shot.Staff,sites[6],2.6f);
            }else if(IsWingGate(i)){
                s.gatePaper=0;OpenWing(Wing(i));Tour(Shot.Gate,Pad(i),1.55f);
            }else if(i==Ticket){
                Tour(Shot.Gate,Pad(i),1.25f);
            }else{
                Refresh(i);
                if(IsWC(i))Tour(Shot.Bath,Cabin(RegionOf(i)*3+1),4.3f);
                if(i==CoralStaff)Tour(Shot.Staff,staffWait[2],1.4f);
                if(plot>=0&&BuiltPlots()==7&&!s.loaderSeen){s.loaderSeen=true;loaderIntro=true;}
                if(i==Supplier)Tour(Shot.Staff,ege.Position,1.4f);
                if(i==3)Tour(Shot.Staff,Pad(rank==2&&!clerk?5:3),1.4f);
                if(Bar(plot))Tour(Shot.Bar,sites[plot],2.55f);
                if(i==Slot(4))OpenTowels();
                if(i==PalmStaff)Tour(Shot.Staff,Pad(rank==2&&s.rank[5]==1?5:i),1.4f);
                if(i==5&&rank==2)Tour(Shot.Staff,desk+Vector2.left*(BoothPitch/2),1.4f);
            }
            int value=0;
            if(plot>=0||i==Gate||PaperGate(i)||IsWC(i)){
                var kind=plot>=0?UpgradeEventType.Room:i==Gate||PaperGate(i)?UpgradeEventType.Zone:UpgradeEventType.Toilet;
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
        void Admit(int i,int lane=0){
            var waiting=counters[lane].waiting;
            var guest=waiting[0];waiting.RemoveAt(0);
            s.next=(i+1)%Count;s.bookingLane[i]=lane;
            occupied[i]=true;s.served++;s.bookings[i]=Band(Tier(i),s.styles[i])+1;
            if(s.served==1&&s.completed==0)firstGuest=guest;
            trips.Add(new Trip{guest=guest,plot=i,lane=lane});
            s.desk+=Mathf.RoundToInt(e.rent[s.bookings[i]-1]*(1+CurrentSkills.income*.01f));Ping(cast.coin);Store();
        }
        void Collect(ref int pile,int index,Vector2 position){
            if(pile==0)return;
            var display=piles[index];
            if(index==WestWcPile||index==EastWcPile||index==CoralWcPile||index>RecyclePile&&(index-RecyclePile)%4==0)Book.wc++;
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
        void BeginStay(Trip t){
            if(!Bar(t.plot)){ShowGear(t.guest,false);LayDown(t.plot,t.guest);}
            else SitAtBar(t);
            t.stage=4;t.time=0;
            if(t.guest==firstGuest){firstGuest=null;Tour(Shot.Guest,sites[t.plot],cast.economy.roomBusyTime);}
        }
        void TickGuests(float dt){
            if(s.towelDelay>0)s.towelDelay=Mathf.Max(0,s.towelDelay-dt);
            if(towelThanks>0)towelThanks-=dt;
            TickPier(dt);
            for(int k=trips.Count-1;k>=0;k--){
                var t=trips[k];int i=t.plot,z=i/3;var a=t.guest;
                var at=sites[i];
                float speed=firstGuest==a?3.11f:GuestWalkSpeed;
                // Approach every station from the central aisle, then along its front.
                Vector2 hub=new(Aisle(z),z==2?45.22f:at.y-(Bar(i)?2.4f:1.6f));
                switch(t.stage){
                    case 0: if(Walk(a,new(t.lane==0?1.90f:-2.92f,Line(0).y),speed,dt))t.stage++;break;
                    case 1: if(Walk(a,new(t.lane==0?1.90f:-2.92f,4.4f),speed,dt))t.stage=z<3?2:21;break;
                    case 21: if(Walk(a,Junction(0),speed,dt))t.stage=22;break;
                    case 22: if(Walk(a,Junction(Aisle(z)),speed,dt))t.stage=2;break;
                    case 23: if(Walk(a,Junction(Aisle(z)),speed,dt))t.stage=24;break;
                    case 24: if(Walk(a,Junction(0),speed,dt))t.stage=9;break;
                    case 2: if(Walk(a,hub,speed,dt))t.stage=11;break;
                    case 11:
                        var approach=TowelsOpen&&s.stars>=TowelStars&&!Bar(i)?TowelDrop(i):new Vector2(at.x+ApproachOffset(i),hub.y);
                        if(Walk(a,approach,speed,dt)&&!RequestTowel(t))t.stage=3;
                        break;
                    case WaitForTowel: a.Move(TowelDrop(i),Vector2.down);break;
                    case 3:
                        if(Walk(a,at+new Vector2(ApproachOffset(i),-1.32f),speed,dt)){
                            BeginStay(t);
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
                        s.tips[i]+=Mathf.RoundToInt(e.tips[s.bookings[i]-1]*(1+CurrentSkills.TipsPercent*.01f)*TipFactor(i/3));s.bookings[i]=s.bookingLane[i]=0;
                        if(s.completed==0)Tour(Shot.Guest,at,1.15f);
                        DirtVisual(i);t.stage++;t.time=0;
                        if(s.rank[WC(z)]>0&&UnityEngine.Random.value<cast.economy.customerWantToiletPossibility){
                            t.stall=FindCabin(z);
                            if(t.stall>=0){inUse[t.stall]=true;s.bathing[t.stall]=1;}
                        }
                        Store();break;
                    case 5:
                        if(Walk(a,new(at.x+ApproachOffset(i),hub.y),speed,dt)) t.stage++;break;
                    case 6:
                        if(Walk(a,hub,speed,dt)){
                            t.stage=t.stall<0?(z>=3?23:9):7;
                            if(t.stall>=0)ShowGear(a,false);
                        }
                        break;
                    case 7:case 12:case 8:case 13:case 14:
                        VisitCabin(t,speed,dt);
                        break;
                    case 9: if(Walk(a,new(Lanes==2?-4.19f:-1.9f,4.4f),speed,dt))t.stage++;break;
                    case 10:
                        if(Lanes==2){
                            // Keep the return path outside both desks, the till and the two queues.
                            if(a.Position.x> -4.15f&&a.Position.y>Line(0).y)Walk(a,new(-4.19f,a.Position.y),speed,dt);
                            else if(Walk(a,new(-4.19f,-5.76f),speed,dt))t.stage=15;
                        }else if(Walk(a,new(-1.9f,Line(0).y),speed,dt))t.stage=15;
                        break;
                    case 15:
                        if(Walk(a,new(-.814f,Lanes==2?-6.29f:Line(0).y-.25f),speed,dt))t.stage=16;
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
        void Clean(int j,bool manual=false){
            if(!Needs(j))return;
            int i=j/3;s.dirt[i]&=~(1<<(j%3));
            if(s.dirt[i]==0){
                s.completed++;
                if(CoralOpen)TidyBeach(i);
                if(manual){Book.clean++;Book.totalClean++;}
                Ping(cast.finish);
            }
            DirtVisual(i);Store();
        }
        int palmJob=-1,coralJob=-1;
        float palmTime,coralTime;
        // Keep the two existing beach tempos. Higher tiers use Hotel 1's relative
        // movement and service-time changes, so the walk stays in stride.
        (float speed,float seconds) CleanerStats(int rank){
            if(rank<=1)return (1.8f,1.15f);
            if(rank==2)return (2.3f,.85f);
            var levels=cast.economy.cleanerUpgradeSpeedData;
            var baseline=levels[1];
            var next=levels[rank-1];
            float Duration(float saved)=>Mathf.Max(.1f,1.65f-saved);
            return (2.3f*next.speedMovement/baseline.speedMovement,
                .85f*Duration(next.serveTime)/Duration(baseline.serveTime));
        }
        void Staff(float dt,HotelActor actor,int z,ref int target,ref float clock){
            if(!actor)return;
            if(!Needs(target)||target==job){
                target=NextJob(actor.Position,100,job,z);clock=0;
            }
            Vector2 goal=target<0?staffWait[z]:Job(target);
            // Move around the front of each deck when changing rows.
            var here=actor.Position;
            if(z>=3){
                float x=Aisle(z);
                if(Mathf.Abs(here.y-goal.y)>3.9f&&Mathf.Abs(here.x-x)>2.9f)goal=new(x,here.y);
                else if(Mathf.Abs(here.y-goal.y)>1.1f&&Mathf.Abs(goal.x-x)>2.9f)goal=new(x,goal.y);
            }else if(z==2){
                if(Mathf.Abs(goal.x-here.x)>3.8f){
                    if(here.y>45.86f)goal=new(here.x,45.8f);
                    else if(goal.y>45.86f)goal=new(goal.x,45.8f);
                }
            }else if(Mathf.Abs(here.x)>4 && Mathf.Abs(here.y-goal.y)>3.9f)
                goal=new Vector2(Mathf.Sign(here.x)*3.8f,here.y);
            else if(Mathf.Abs(goal.x)>4 && Mathf.Abs(here.y-goal.y)>1.1f)
                goal=new Vector2(Mathf.Sign(goal.x)*3.8f,goal.y);
            var stats=CleanerStats(s.rank[z==0?3:z==1?PalmStaff:z==2?CoralStaff:WC(z)-1]);
            if(!Near(actor.Position,goal,.03f)){
                Walk(actor,goal,stats.speed,dt);return;
            }
            if(target<0){actor.Move(goal,Vector2.zero);return;}
            actor.Move(goal,Vector2.zero);
            TurnToWork(actor,target,dt);
            clock+=dt;
            if(clock>=stats.seconds){Clean(target);target=-1;clock=0;}
        }
        Vector2 drag;bool held;
        Vector2 InputVector(){
            if(Input.GetMouseButtonDown(0)){drag=Input.mousePosition;held=!HudHit(drag);}
            if(!Input.GetMouseButton(0))held=false;
            if(held)return Vector2.ClampMagnitude(((Vector2)Input.mousePosition-drag)/Mathf.Max(34,Screen.height*.065f),1);
            return Vector2.ClampMagnitude(new(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),1);
        }
        void Step(Vector2 movement,float dt){
            if(pause)return;
            if(TripFrame(movement,dt))return;
            AdvancePaper(dt);
            if(AdvancePresentation(dt)||LearnSkills()||TickRewards(dt))return;
            if(TickVip(dt))return;
            TickTreasure(dt);
            TickGuests(dt);
            if(CoralOpen)SyncLoader();
            TickSupplier(dt);
            Staff(dt,helper,0,ref staffJob,ref staffTime);
            Staff(dt,palmHelper,1,ref palmJob,ref palmTime);
            Staff(dt,coralHelper,2,ref coralJob,ref coralTime);
            for(int i=0;i<OpenZones-3;i++)Staff(dt,wingHelp[i],i+3,ref wingJob[i],ref wingTime[i]);
            if(Guided){
                player.Move(player.Position,Vector2.zero);
                Invest(-1,dt);return;
            }
            Vector2 p=player.Position+movement*(PlayerWalkSpeed*(1+CurrentSkills.speed*.01f)*(Riding?1.5f:1)*dt);
            p=BinLimits(BeachLimits(player.Position,p));
            if(towelRack)p=Avoid(p,TowelRack,new(1.52f,.96f));
            if(DepotOpen)p=Avoid(p,shelfPoint,new(1.27f,.8f));
            p=AvoidCounters(p);
            if(CoralOpen)p=Avoid(p,RecycleMachine,new(1.38f,.98f));
            if(!Near(p,Pad(NextGate),1.22f))skipMaterials=false;
            for(int z=0;z<Count/3;z++){
                if(s.rank[WC(z)]>0)p=Avoid(p,Cabin(z*3+1),new(3.55f,1.03f));
            }
            for(int i=0;i<Count;i++){
                if(Tier(i)>0)p=Avoid(p,sites[i],Bar(i)?new(1.36f,.62f):new(Tier(i)>1?1.07f:.72f,1.11f));
                if(s.tips[i]>0&&(NearMoney(p,Tip(i),1.82f)||NearMoney(p,DisplayTip(i),1.05f)))Collect(ref s.tips[i],TipPile(i),p);
            }
            bool here=Near(p,desk,1.07f);
            // Serving guests must never collect the till, even at the edge of the counter.
            if(!here&&(Lanes==1||!Near(p,desk+Vector2.left*BoothPitch,1.07f))&&NearMoney(p,bank,1.04f))Collect(ref s.desk,DeskPile,p);
            if(NearMoney(p,WcPay(0),1.5f))Collect(ref s.wc,WestWcPile,p);
            if(Expanded&&NearMoney(p,WcPay(1),1.5f))Collect(ref s.palmCash,EastWcPile,p);
            if(CoralOpen&&NearMoney(p,WcPay(2),1.5f))Collect(ref s.coralCash,CoralWcPile,p);
            for(int z=3;z<OpenZones;z++)if(NearMoney(p,WcPay(z),1.5f))Collect(ref s.outerCash[z-3],WingCash(z),p);
            PickUpVipTips(p);
            int j=CleaningZone(p);
            if(job!=j){job=j;elapsed=0;}
            if(j>=0&&(elapsed+=dt*(1+CurrentSkills.CleanPercent*.01f))>=1){Clean(j,true);elapsed=0;job=-1;}
            // Face actual travel after collisions. A frame's distance can fall below
            // the actor's look dead zone at high frame rates or partial stick input.
            Vector2 facing=(p-player.Position).normalized;
            bool working=job>=0&&(facing==Vector2.zero||elapsed>.12f);
            if(working)facing=Vector2.zero;
            else if(facing==Vector2.zero)facing=here?Vector2.down:movement;
            // Maya owns the counter after hiring. Until then the player takes the
            // standing pose only when stopped, and releases it on the first input.
            bool serving=here&&!clerk&&movement.sqrMagnitude<.01f;
            if(playerAtDesk&&!serving)counters[0].ResetDesk();
            playerAtDesk=serving;
            if(serving){
                p=Vector2.MoveTowards(p,CounterPosition,7f*dt);
                facing=Vector2.down;
            }
            bool discarding=CanDiscard&&movement.sqrMagnitude<.01f&&Near(p,BinDrop,BinRadius);
            if(discarding)facing=BinPlace-p;
            RollRide(p-player.Position,dt);
            player.Move(p,facing);
            if(working)TurnToWork(player,job,dt);
            ServeCounters(here,dt);
            int target=-1;
            if(movement.sqrMagnitude<.01f&&j<0&&!here){
                float nearest=float.MaxValue;
                for(int i=0;i<ids.Length;i++){
                    float d=Vector2.Distance(p,Pad(i));
                    if(d<nearest&&d<=Reach(i,s.rank[i]>0)&&PriceOf(i)>0){target=i;nearest=d;}
                }
            }
            if(!Modal)CheckVipZone(p,target<0?movement:Vector2.one,dt);
            if(vipPanel)return;
            if(!Modal)CollectShells(p,dt);
            if(pause)return;
            if(CoralOpen&&TravelContact(p))return;
            if(CoralOpen)RecycleStep(p,movement.sqrMagnitude<.01f,dt);
            if(Modal)return;
            if(!s.trip.carry&&s.recycling.held==0)ServeTowel(p);
            Invest(target,dt);
            if(Modal)return;
            if(offerLive)OfferAtGate(p,movement,dt);
            CheckCrown(p,movement.sqrMagnitude<.01f,dt);
            if(crownPlot>=0)return;
            CheckRide(p,movement.sqrMagnitude<.01f&&target<0,dt);
            if(ridePanel)return;
            CheckTreasure(p,movement.sqrMagnitude<.01f&&target<0,dt);
            if(treasurePanel)return;
            if(DepotOpen){
                if(!s.trip.carry&&s.recycling.held==0&&!returningRolls&&!s.holdingTowel&&atDepot&&s.rolls<CarryLimit){
                    if((refill-=dt)<=0){TakePaper();refill=.2f;}
                }else refill=0;
                for(int i=0;i<Count;i++) if(s.rank[WC(i/3)]>0&&s.rolls>0&&s.stock[i]==0&&AtPaperDrop(p,i)){
                    DeliverPaper(i);
                }
                DiscardAtBin(discarding,dt);
                UpdateBinMarker();
                if(towelRack)ShowTowel();
                else player.Carry(s.rolls>0&&!playerAtDesk);
                if(s.recycling.held>0||s.trip.carry)player.Carry(!playerAtDesk);
                for(int i=0;i<rolls.Length;i++) rolls[i].SetActive(i<s.rolls&&!playerAtDesk);
            }
        }
        static Vector2 Avoid(Vector2 p,Vector2 center,Vector2 half){
            Vector2 d=p-center;float x=half.x-Mathf.Abs(d.x),z=half.y-Mathf.Abs(d.y);
            if(x>0&&z>0){if(x<z)p.x+=Mathf.Sign(d.x)*x;else p.y+=Mathf.Sign(d.y)*z;}
            return p;
        }
        void Update(){
            if(testing||suspended)return;
            IncomeTick();
            if(Input.GetKeyDown(KeyCode.Escape)&&!departing&&!s.trip.away){
                if(gemShop)ClosePacks();
                else if(reward!=RewardKind.None&&!externalVideo&&(reward!=RewardKind.Transfer||adLeft<=0))CloseReward();
                else if(vipPanel&&!externalVideo)CloseVipPanel();
                else if(ridePanel)CloseRide();
                else if(treasurePanel)CloseTreasure();
                else if(crownPlot>=0)CloseCrown();
                else if(prompt!=BeachPrompt.None&&!externalVideo)DismissPrompt();
                else if(rocket)rocket=false;
                else if(!Modal)OpenHud(pause?HudPage.None:HudPage.Menu);
                held=false;
            }
            if(pause){
                if(reward!=RewardKind.None)AdvancePresentation(Time.deltaTime);
                return;
            }
            float dt=Time.deltaTime;
            if(departing||Modal||Guided||VipInFocus||vipIntro>0)held=false;
            Step(departing||Modal||Guided||VipInFocus||vipIntro>0?Vector2.zero:InputVector(),dt);
            Frame(dt);
        }
    }
}
