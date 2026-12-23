#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    IEnumerator Preview(){
        yield return new WaitForSeconds(1);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.temporaryCachePath,"holiday-play.png"));
    }
    void Snapshot(string file,Vector2? center=null,float fov=43,float yaw=0,float advance=1,int width=630,int height=1120){
        var tex=new RenderTexture(width,height,24);
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        var rotation=lens.transform.rotation;
        lens.targetTexture=tex;Frame(advance);
        if(center.HasValue){
            lens.transform.position+=V(center.Value-camCenter);
            lens.fieldOfView=fov;
            if(yaw!=0)lens.transform.RotateAround(V(center.Value,1.1f),Vector3.up,yaw);
        }
        lens.Render();RenderTexture.active=tex;
        if(treasurePanel&&treasureQuote==500){
            // Batch Play Mode has no Game View repaint. Verify the actual imported
            // texture and its transparent edges over the camera using the same units.
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,510,510f*tex.height/tex.width,0);
            Graphics.DrawTexture(new Rect(0,0,510,910),Texture2D.whiteTexture,new Rect(0,0,1,1),0,0,0,0,new Color(.015f,.02f,.06f,.33f));
            Graphics.DrawTexture(TreasureBox(new Vector2(255,255f*tex.height/tex.width)),Resources.Load<Texture2D>("TreasurePanel"));
            GL.PopMatrix();
        }
        lens.transform.rotation=rotation;
        if(center.HasValue)Frame(0);
        image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,file+".png"),image.EncodeToPNG());
        Debug.Log("HOLIDAY snapshot "+Application.temporaryCachePath+"/"+file+".png");
        lens.targetTexture=null;RenderTexture.active=old;tex.Release();Destroy(tex);Destroy(image);
    }
    void Stand(Vector2 p,float seconds){
        player.Move(p,Vector2.zero);
        for(int n=0;n<Mathf.CeilToInt(seconds*30);n++)Step(Vector2.zero,1f/30);
    }
    void CheckWallet(){
        var original=s;
        var safe=coast;
        float before=flightLeft;
        int tokens=flightTokens,cash=flightCash;
        void Expect(bool ok,string step){if(!ok)throw new System.Exception("Wallet: "+step);}
        try{
            s=new Save{stars=49,claimed=1,tokens=5,cash=1200};s.Upgrade();
            flightLeft=0;
            foreach(Currency id in System.Enum.GetValues(typeof(Currency)))Expect(WalletIcon(id),"icon "+id);
            Expect(WalletCount==2&&!ShowTokens&&!ShowCandy,"hidden before level 3");
            s.stars=50;
            Expect(ShowTokens&&WalletCount==3,"star threshold before claim");
            s.candy=3;
            Expect(WalletCount==4&&WalletBalance(Currency.Candy)==3,"early candy");
            s.candy=0;s.vip.introduced=true;
            Expect(WalletCount==3,"ordinary VIP does not open special guest");
            s.rank[Slot(9)]=1;
            s=JsonUtility.FromJson<Save>(JsonUtility.ToJson(s));s.Upgrade();
            Expect(WalletCount==4&&ShowCandy,"persistent zero after plot ten");
            flightTokens=10;flightCash=600;
            s.tokens+=flightTokens;s.cash+=flightCash;
            flightLeft=Flight;
            Expect(ShownTokens==5&&ShownCash==1200,$"start {ShownTokens} / {ShownCash}");
            flightLeft=.285f;
            Expect(ShownTokens==10&&ShownCash==1500,"payout");
            flightLeft=0;
            Expect(ShownTokens==15&&ShownCash==1800&&s.tokens==15&&s.cash==1800,"no second grant");
            s.tokens-=4;
            Expect(ShownTokens==11,"spending");
            s.trip.away=true;
            Expect(WalletBalance(Currency.Cash)==200&&WalletBalance(Currency.Token)==11,"island");
            s.trip.away=false;
            s.stars=179;Book.festivalEnd=RewardNow+100;
            Expect(WalletCount==4,"before festival strip");
            s.stars=180;
            Expect(WalletCount==6,"festival strip");
            Expect(WalletText(999,false)=="999"&&WalletText(1260,false)=="1.3K"&&
                WalletText(9999,true)=="9999"&&WalletText(12000,true)=="12K","format");
            foreach(var size in new[]{new Vector2(360,800),new Vector2(1080,1920),new Vector2(768,1024),new Vector2(1920,1080)}){
                float scale=Mathf.Min(size.x/510,size.y/890);
                coast=new Rect(17,24,size.x/scale,size.y/scale);
                foreach(int n in new[]{3,4,6}){
                    float half=CellWidth(n)*.5f;
                    Expect(WalletPoint(n-1,n).x-half>coast.x+266&&WalletPoint(0,n).x+half<coast.xMax&&
                        half>=18.9f&&coast.y+83<TripBadge.yMin,"safe area "+size);
                }
            }
            Book.festivalEnd=0;
            Expect(WalletCount==4,"expiry");
            Debug.Log("WALLET PASS level 3, candy, plot ten, reload, earnings, spending, island, event, safe area at four sizes");
        }finally{
            s=original;coast=safe;flightLeft=before;flightTokens=tokens;flightCash=cash;
        }
    }
    void CheckRewards(){
        void Expect(bool ok,string name){if(!ok)throw new System.Exception("Rewards: "+name);}
        var original=s;
        void ReloadBook(){s=JsonUtility.FromJson<Save>(JsonUtility.ToJson(s));s.Upgrade();}
        try{
            s=new Save();s.Upgrade();
            testNow=22000*Day+123;
            RefreshBook();
            Expect(!FundAvailable()&&!DayReady&&!ShopReady,"locked");
            s.stars=30;
            ClaimFund(4,0);ClaimFund(4,1);
            Expect(s.tokens==0&&FundReady(2,0)&&FundReady(3,0),"first fund");
            ClaimFund(2,0);ClaimFund(3,0);ReloadBook();ClaimFund(3,0);
            Expect(s.cash==350&&!FundAvailable(),"fund reload");
            s.stars=50;ClaimFund(4,0);ClaimFund(4,0);
            Expect(s.tokens==5&&!FundReady(4,2),"level three free");
            ConfirmTestPack(3);ClaimFund(4,1);ClaimFund(4,2);ClaimFund(4,2);
            Expect(s.tokens==45,"separate fund tiers");
            s.stars=145;ClaimFund(7,0);ClaimFund(7,1);ClaimFund(7,2);
            Expect(s.tokens==92,"level six");
            ConfirmTestPack(4);ConfirmTestPack(4);ConfirmTestPack(5);ConfirmTestPack(5);
            Expect(s.tokens==467&&s.gems==3000,"test packs once");
            s=new Save{stars=108};s.Upgrade();RefreshBook();
            TakeDay(0,false);TakeGift();TakeTask(0,0);
            Expect(!DayReady&&Book.days==0&&s.tokens==0,"journal gate");
            s.stars=109;RefreshBook();
            Expect(TaskValue(1,1)==0,"weekly baseline excludes locked stars");
            TakeDay(0,false);ReloadBook();TakeDay(1,false);
            Expect(s.cash==200&&Book.days==1&&!DayReady,"calendar once");
            testNow+=Day;
            System.Action<bool> done=null;
            ShowRewardedVideo=(id,cb)=>done=cb;
            RequestMovie(RewardKind.Calendar,"ad_rewarded_daily_marathon",()=>TakeDay(1,true));
            done(false);Expect(s.tokens==0&&DayReady,"cancel");
            RequestMovie(RewardKind.Calendar,"ad_rewarded_daily_marathon",()=>TakeDay(1,true));
            done(true);done(true);ShowRewardedVideo=null;
            Expect(Book.days==2&&s.tokens==4&&s.cash==600,"double calendar once");
            for(int i=2;i<30;i++){
                testNow+=Day;
                if(i%7==6){TakeDay(i,true);Expect(DayReady,"seventh day single");}
                int before=s.tokens;
                TakeDay(i,false);
                if(i==7||i==14||i==21||i==29)
                    Expect(s.tokens-before==(i==7?10:i==14?20:i==21?30:37),"calendar bonus "+i);
            }
            Expect((Book.skins&4)!=0,"day thirty");
            RefreshBook();
            int baseTokens=s.tokens;
            TakeTask(0,0);TakeTask(0,0);
            Book.clean=10;Book.rides=1;Book.upgrades=1;Book.wc=15;
            for(int i=1;i<=4;i++)TakeTask(0,i);
            int gems=s.gems;TakeDailySet();TakeDailySet();
            Expect(s.tokens==baseTokens+15&&s.gems==gems+30,"daily tasks");
            Book.minutes=45;s.stars+=100;s.vip.served=Book.startVip+3;Book.errands=5;
            for(int i=0;i<3;i++)s.styles[i]=2;
            for(int i=0;i<5;i++)TakeTask(1,i);
            Expect(WeekPoints()==100,"weekly points");
            for(int i=0;i<5;i++){TakeChest(i);TakeChest(i);}
            Expect(s.tokens==baseTokens+27,"weekly chests once");
            s.skill=4;Book.requests=75;Book.totalClean=100;Book.drive=300;
            for(int i=0;i<6;i++)TakeTask(2,i);
            Expect(s.tokens==baseTokens+77,"achievements");
            testNow+=Day*7;RefreshBook();ReloadBook();
            TakeTask(2,2);Expect(Book.daily==0&&Book.clean==0&&WeekPoints()==0&&Book.chests==0&&s.tokens==baseTokens+77,"new week retains feats");
            s.stars=114;TakeGift();Expect(!ShopReady&&s.tokens==baseTokens+77,"level five lock");
            s.stars=115;TakeGift();ReloadBook();testNow+=Day-1;TakeGift();
            Expect(!ShopReady&&s.tokens==baseTokens+84,"24h lock");
            testNow++;TakeGift();Expect(s.tokens==baseTokens+91,"24h refresh");
            Book.cloudEnd=testNow+5*Day;
            CloudGift(0);CloudGift(0);CloudGift(1);
            Expect(s.tokens==baseTokens+101,"cloud once");
            Book.festivalEnd=testNow+7*Day;
            CollectShells(ShellPoint,2.1f);CollectShells(ExchangePoint,1.6f);
            Expect(Book.energy==8&&Book.eventTickets==5&&Book.loot==0,"event tickets");
            OpenHud(HudPage.None);
            var random=Random.state;
            int prior=s.tokens;Book.spins=29;DrawTickets(1);Random.state=random;
            Expect(Book.eventTickets==0&&Book.spins==30&&s.tokens>=prior+3,"thirtieth draw");
            testNow+=7*Day;
            Expect(!Clouds&&!Festival,"event expiry");
            s=new Save{stars=85,claimed=2,pendingLevel=3,gems=29};s.Upgrade();
            float oldReveal=revealAge,oldFlight=flightLeft;
            revealAge=Reveal;
            Claim(true,true);
            Expect(s.gems==29&&s.tokens==0&&s.pendingLevel==3,"x2 insufficient gems");
            s.gems=30;
            Claim(true,true);Claim(true,true);
            Expect(s.gems==0&&s.tokens==10&&s.cash==5450&&s.pendingLevel==0,"x2 once from level four");
            flightLeft=oldFlight;revealAge=oldReveal;
            int Stars(UpgradeEventType kind)=>cast.economy.upgradeEventsRewardInfo.Find(x=>x.upgradeType==kind&&x.level==1)?.starsReward??0;
            int maxStars=5*Stars(UpgradeEventType.Room)+6*(e.stars[1]+e.stars[2])+2*Stars(UpgradeEventType.Toilet)+Stars(UpgradeEventType.Zone);
            Debug.Log("JETON two-zone star ceiling "+maxStars);
            Debug.Log("JETON PASS fund, calendar x2, callback, 30 days, missions, week, feats, 24h, packs, event");
        }finally{
            testNow=0;spinUntil=0;ShowRewardedVideo=null;s=original;OpenHud(HudPage.None);
        }
    }
    // Optional camera-only capture from the isolated Play Mode fixture.
    IEnumerator RidePreview(int index){
        var target=new RenderTexture(432,768,24){antiAliasing=4};
        var image=new Texture2D(432,768,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        var prevDelta=Time.captureDeltaTime;
        var folder=System.IO.Path.Combine(Application.temporaryCachePath,"RideReview");
        System.IO.Directory.CreateDirectory(folder);
        Time.captureDeltaTime=1f/30;
        lens.targetTexture=target;
        var start=new Vector2(2.34f,8.88f);
        player.Place(start,Vector2.up);
        player.transform.rotation=Rot(0,32);
        Frame(1);
        try{
            for(int n=0;n<59;n++){
                float angle=(2+19*Mathf.Cos(n*.136f))*Mathf.Deg2Rad;
                Step(new Vector2(Mathf.Sin(angle),Mathf.Cos(angle)),1f/30);
                Frame(1f/30);
                yield return null;
                lens.transform.position+=V(player.Position-camCenter);
                lens.fieldOfView=18;
                var forward=lens.transform.rotation;
                lens.transform.RotateAround(V(player.Position,1),Vector3.up,-32);
                lens.Render();RenderTexture.active=target;
                lens.transform.rotation=forward;
                image.ReadPixels(new Rect(0,0,432,768),0,0);image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,(59*index+n).ToString("000")+".jpg"),image.EncodeToJPG(94));
                RenderTexture.active=old;
            }
        }finally{
            lens.targetTexture=null;Time.captureDeltaTime=prevDelta;RenderTexture.active=old;
            target.Release();Destroy(target);Destroy(image);
        }
    }

    IEnumerator PlayCheck(){
        yield return null;yield return null;
        bool passed=false;
        void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);}
        Save Reload(){
            var copy=JsonUtility.FromJson<Save>(JsonUtility.ToJson(s));copy.Upgrade();return copy;
        }
        // Reset both the live actors and the simulated save when changing fixtures.
        void ResetBookings(){
            foreach(var trip in trips)Destroy(trip.guest.gameObject);
            trips.Clear();
            for(int i=0;i<Count;i++){
                serviceAt[i]?.End();serviceAt[i]=null;
                occupied[i]=inUse[i]=false;
                s.bookings[i]=s.bookingLane[i]=s.bathing[i]=s.dirt[i]=0;
                s.bathTime[i]=0;
            }
        }
        void Idle(float time){Stand(new(0,-1.5f),time);Frame(1);}
        int resortBalance=0;
        try{
            CheckWallet();
            var old=new Save{award=true,cash=804,stars=33,tokens=5,rank=new[]{3,3,3,2,1,1},paid=new int[6]};
            old.Upgrade();old.Upgrade();
            Check(old.claimed==1&&old.pendingLevel==0&&old.cash==804&&old.tokens==5&&old.rank[5]==1&&old.rank.Length==ids.Length&&old.rank[Supplier]==0&&old.muted,"migration");
            Check(launch&&sailing==Sailing.Inbound&&aboard.Count==1&&queue.Count==2,"arrival launch");
            var firstRider=aboard[0];
            Check(lagoon.GetVector("_WestReserve")==WestReserve,"reserved shore");
            Check(Vector2.Distance(player.Position,WelcomeStart)<.01f,"spawn near moved counter");
            Check(Landed(ParadeTime+VipArc+.01f)==30&&VipWalk[^1]==VipExit[0],"fixed VIP payout and return");
            foreach(var point in VipExit)Check(Mathf.Abs(point.x)<=-SternX+.53f,"VIP stays on shore or berth");
            Check(lagoon.GetVector("_Rows")==Rows(false)&&lagoon.GetVector("_Lobby")==LobbyShelf,"Hotel 1 ground");
            Check(Vector2.Distance(sites[0],new(-7.408f,11.28f))<.001f&&Vector2.Distance(sites[2],new(7.382f,18.78f))<.001f,"first rows");
            Check(Vector2.Distance(sites[3],sites[0]+Vector2.up*15)<.001f&&Vector2.Distance(sites[4],new(7.382f,26.36f))<.001f,"second rows");
            Check(Vector2.Distance(Pad(0),new(-2.35f,9.01f))<.001f&&Vector2.Distance(Pad(1),new(2.232f,11.28f))<.001f,"upgrade and build positions");
            Check(Mathf.Approximately(counters[0].passes.parent.position.z,CounterZ)&&Mathf.Approximately(launch.position.z,PierZ),"counter and ferry layout");
            Check(PierLimits(new(0,PierZ+1),new(0,PierZ)).y==PierZ&&
                PierLimits(new(0,PierFront+.01f),new(0,PierFront-.4f)).y==PierFront,"pier access and edge");
            Check(Line(LineCapacity-1).y>PierNeck&&ReturnZ<Line(LineCapacity-1).y,"queue clear of landing");
            var starboard=new Vector2(4.21f,PierZ+.35f);
            Check(PierLimits(starboard-Vector2.right*.1f,starboard)==starboard,"open starboard deck");
            // Sweep across the former rope line in both directions, not just the endpoints.
            void OpenRoute(Vector2 a,Vector2 b){
                Vector2 at=a;
                for(int n=1;n<=80;n++){
                    Vector2 next=Vector2.Lerp(a,b,n/80f);
                    Check(PierLimits(at,next)==next,"pier route "+at+" to "+next);
                    at=next;
                }
            }
            Check(Vector2.Distance(PaperDrop(1),new(-7.4977f,19.0823f))<.001f&&
                  Vector2.Distance(PaperDrop(4),new(7.5023f,34.0823f))<.001f,"paper receivers");
            Check(Pad(4)==Hotel(-5,-19.1f)&&WcPay(1)==Hotel(-10.23f,-35.17f),"WC pad and cash");
            OpenRoute(new(0,PierZ),new(0,SandLimit));
            OpenRoute(new(0,SandLimit),new(0,PierZ));
            OpenRoute(new(1.04f,PierZ),new(1.04f,SandLimit));
            Check(PierLimits(new(5,PierZ),new(5.2f,PierZ)).x<5.2f,"outer pier rail");
            Check(PierLimits(new(-3,SandLimit+.01f),new(-3,SandLimit-.11f)).y==SandLimit,"port shore barrier");
            Check(PierLimits(new(-3,LandingLimit-.02f),new(-3,LandingLimit+.09f)).y==LandingLimit,"port deck barrier");
            Snapshot("holiday-start");
            Check(!litterBin,"bin locked before WC");
            Check(s.cash==50&&PriceOf(1)==0&&audioFx.mute,"quiet start");
            Check(HudStage==0&&CurrentTask().point==desk,"HUD quiet start");
            Step(Vector2.right,1f/240);
            float right=player.transform.forward.x;
            Check(right>0,"turn right at 240 fps");
            Step(Vector2.left*.2f,1f/60);
            Check(player.transform.forward.x<right,"reverse with partial stick");
            Stand(desk,1.05f);
            Check(s.served==1&&Guided,"first arrival");
            Check(playerAtDesk&&counters[0].passArm.upper.IsChildOf(player.transform),"player runs the desk");
            Idle(5);
            Check(queue.Contains(firstRider)&&landing.Count==0,"walk from launch to desk line");
            // Check the first landing before the next ferry reaches port.
            for(int n=0;n<210&&firstGuest;n++)Stand(new(0,-1.5f),1f/30);
            Frame(1);
            Check(trips[0].stage==4&&Guided&&!lens.orthographic&&Vector2.Distance(camCenter,sites[0])<.05f,"guest camera");
        }catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);yield break;}
        for(int i=0;i<12;i++)yield return null;
        yield return new WaitForSeconds(3.1f);
        try{
            var head=System.Array.Find(trips[0].guest.GetComponentsInChildren<Transform>(),b=>b.name=="Head");
            Check(head&&head.position.z>=sites[0].y&&head.position.y>=.72f,"recliner pose");
            Snapshot("holiday-guest");
            for(int n=0;n<240&&Guided;n++)Stand(desk,1f/30);
            Frame(1);
            Check(s.cash==50&&s.desk==10&&s.tips[0]==2,"desk and tips wait for collection");
            Check(piles[DeskPile].Origin==V(bank),"desk pickup aligned");
            Stand(bank,.2f);
            Check(!playerAtDesk&&counters[0].passes.localPosition==counters[0].ticketSlot,"release desk on exit");
            Check(s.cash==60&&s.desk==0&&s.tips[0]==2,"collect only the desk pile");
            Stand(Tip(0),.15f);
            Check(s.cash==62&&s.dirt[0]==7,"checkout");
            for(int part=0;part<3;part++)
                Check(CleaningIcon(part)==15+part&&CleaningZone(Job(part))==part,"distinct task icon at each spot");
            Stand(Job(2)+Vector2.right*(CleanRadius+.04f),1.1f);
            Check(job<0&&s.dirt[0]==7,"outside cleaning circle");
            Check(ChoreAt(0)==Chore.Towel&&ChoreAt(1)==Chore.Parasol&&ChoreAt(2)==Chore.Table,"first lounger actions");
            Stand(Job(2),.5f);
            Check(WorkPoint(2,Job(2))==props[2].position&&Vector3.Dot(player.transform.forward,(props[2].position-player.transform.position).normalized)>.75f,"turn to side table");
            Check(job==2&&elapsed>0&&s.dirt[0]==7,"inside cleaning circle");
            Stand(Job(2),.6f);
            Check(CleaningIcon(2)<0&&CleaningIcon(1)==16&&CleaningIcon(0)==15,"hide only finished icon");
            Check(s.dirt[0]==3&&!props[2].gameObject.activeSelf&&props[0].localScale.z<1&&Available()<0,"table first");
            Check(CurrentTask().done==1&&CurrentTask().total==3,"HUD table first");
            Stand(Job(0),1.1f);
            Check(s.dirt[0]==2&&props[0].localScale.z==1&&Available()<0,"towel second");
            Check(CleaningIcon(0)<0&&CleaningIcon(1)==16&&CleaningIcon(2)<0,"only parasol left");
            Stand(Job(1),1.1f);
            Check(CleaningIcon(1)<0&&s.completed==1,"clear last icon");
            Debug.Log("LOUNGER PASS three independent icons, table first, towel second, parasol last");
            Check(s.dirt[0]==0&&Available()==0&&props[1].localRotation==Quaternion.identity,"parasol last");
            Stand(Pad(1)+Vector2.left*(Reach(1,false)+.04f),.5f);
            Check(s.paid[1]==0&&invest<0,"outside upgrade pad");
            Stand(Pad(1),.4f);Check(s.paid[1]==0,"payment threshold");
            Stand(Pad(1),.03f);Idle(.2f);s=Reload();
            Check(s.paid[1]==4&&s.cash==58,"partial save");
            Check(InvestTask(1).done==4&&InvestTask(1).total==30,"HUD partial save");
            Stand(Pad(1),1.1f);
            Check(s.rank[1]==1&&s.cash==32&&s.stars==2,"first plot");
            Check(Pad(1)==Hotel(-9.65f,-8.96f),"upgrade moves to UpgradePriceRoot");
            Check(HudStage==0,"HUD first plot");
            // Wait for the next guest to walk up between admissions.
            int expected=s.served+2;
            for(int n=0;n<90&&s.served<expected;n++)Stand(desk,1f/30);
            Check(s.served==expected,"two desk admissions");
            Stand(desk,.1f);Stand(desk+Vector2.left*1.03f,.1f);
            s=Reload();
            Check(s.desk==20&&s.cash==32,"two payments remain at counter across reload");
            Stand(bank,.1f);
            Check(s.desk==0&&s.cash==52,"two payments collected once");
            for(int n=0;n<480&&(s.dirt[0]==0||s.dirt[1]==0);n++)Stand(new(0,-1.5f),1f/30);
            Frame(1);
            Stand(Tip(0),.2f);Stand(Tip(1),.2f);Stand(Pad(2),1.2f);
            Check(s.rank[2]==1&&s.cash==6&&shot==Shot.Bar,"bar");
            Check(HudStage==1,"HUD bar");
            Idle(3);Stand(desk,1.1f);Idle(3.55f);
            Check(s.bookings[2]!=0,"bar admission");
            for(int n=0;n<480&&s.dirt[2]==0;n++)Stand(new(0,-1.5f),1f/30);
            int beforeBar=s.completed;
            void CheckBarTasks(bool right){
                Check(s.lastRight[2]==right&&s.dirt[2]==7,"three jobs at checkout");
                Check(CleaningIcon(6)==BarStoolIcon&&CleaningIcon(7)==BlenderIcon&&CleaningIcon(8)==BarGlassIcon,"stool, blender, glass");
                Check(ChoreAt(6)==Chore.Stool&&ChoreAt(7)==Chore.Blender&&ChoreAt(8)==Chore.Glass,"bar actions");
                Check(WorkPoint(6,Job(6))==props[right?7:6].position,"used stool target");
                Check((Job(6).x>sites[2].x)==right&&Job(7).x<Job(8).x,"bar task layout");
                for(int j=6;j<=8;j++)Check(CleaningZone(Job(j))==j,"independent bar spot");
                Check(props[right?6:7].localRotation==Quaternion.identity&&props[right?7:6].localRotation!=Quaternion.identity,"only used seat tilted");
                Check(blenders[2].localRotation!=Quaternion.identity,"blender needs reset");
            }
            Check(Resources.Load<Texture2D>("BarTasks")&&Resources.Load<Texture2D>("TableBlenderTasks"),"cleanup art");
            CheckBarTasks(true);
            Stand(Job(8),.45f);
            Check(job==8&&elapsed>.4f&&s.dirt[2]==7&&CurrentTask().total==3&&CurrentTask().done==0,"glass filling");
            Stand(sites[2]+Vector2.down*4.1f,.1f);
            Check(job<0&&elapsed==0&&s.dirt[2]==7,"interrupt bar cleanup");
            Stand(Job(8),1.05f);
            s=Reload();
            Check(!props[8].gameObject.activeSelf&&CleaningIcon(8)<0&&s.dirt[2]==3&&s.lastRight[2]&&CurrentTask().done==1,"glass only, reload right stool and blender");
            Stand(Job(6),1.05f);
            Check(props[7].localRotation==Quaternion.identity&&CleaningIcon(6)<0&&s.dirt[2]==2&&CurrentTask().done==2&&s.completed==beforeBar,"blender remaining");
            s=Reload();
            Check(s.dirt[2]==2&&CleaningIcon(7)==BlenderIcon,"reload blender only");
            Stand(Job(7),1.05f);
            Check(blenders[2].localPosition==blenderHomes[2]&&blenders[2].localRotation==Quaternion.identity&&s.dirt[2]==0&&s.completed==beforeBar+1,"blender, finish once");
            Check(queue.Count>0&&Available()==2,"next bar visit");
            Admit(2);
            for(int n=0;n<480&&s.dirt[2]==0;n++)Stand(new(0,-1.5f),1f/30);
            CheckBarTasks(false);
            Stand(Job(7),1.05f);
            Check(blenders[2].localRotation==Quaternion.identity&&props[6].localRotation!=Quaternion.identity&&s.dirt[2]==5,"blender first");
            Stand(Job(6),1.05f);
            s=Reload();
            Check(s.dirt[2]==4&&CleaningIcon(6)<0&&CleaningIcon(8)==BarGlassIcon,"reload glass only");
            Stand(Job(8),1.05f);
            Check(s.dirt[2]==0&&s.completed==beforeBar+2,"second visit finishes once");
            var legacy=new Save{lastRight=null};
            legacy.dirt[2]=7;legacy.dirt[4]=2;legacy.dirt[0]=7;
            legacy.Upgrade();legacy.Upgrade();
            Check(legacy.dirt[2]==5&&legacy.dirt[4]==1&&legacy.lastRight[4]&&legacy.dirt[0]==7,"old stool saves");
            Debug.Log("BAR PASS alternate visits, unused seat, three jobs, different orders, reload and migration");
            s.cash=5000;
            Stand(Pad(3),1.2f);Idle(2);Stand(Pad(4),1.2f);Idle(2);
            Check(prior==Shot.Paper,"supply camera");Idle(40);
            Check(s.completed>=5&&s.tips[2]==4,"staff");
            // One empty cabin and one waiting guest. Arrival must survive a save.
            int k=System.Array.IndexOf(inUse,true);
            if(k<0){
                k=FindCabin(0);inUse[k]=true;s.bathing[k]=1;
                trips.Add(new Trip{guest=Guest(new(0,9.68f)),plot=0,stage=7,stall=k});
            }
            Idle(6);s=Reload();
            Check(s.bathing[k]==1&&s.wc==0&&s.stock[k]==0,"wait on empty");
            Check(CurrentTask().point==depot,"HUD wait on empty");
            Check(litterBin&&!binPin.gameObject.activeSelf&&!binCorners.gameObject.activeSelf,"empty hands hide bin marker");
            Check(BinLimits(BinDrop)==BinDrop&&BinLimits(BinPlace)!=BinPlace,"bin front and collider");
            Check(BinLimits(TowelPickup)==TowelPickup&&BinLimits(new(0,BinPlace.y))==new Vector2(0,BinPlace.y),"rack and main aisle clear");
            for(int n=0;n<=100;n++){
                var spot=WalkPoint(VipWalk,ParadeTime*n/100);
                Check(BinLimits(spot)==spot&&!Near(spot,BinDrop,BinRadius),"VIP route clear of bin");
            }
            var shelfStart=shelfRolls[0].TransformPoint(Vector3.up*RollCenter);
            Stand(depot,.025f);
            Check(s.rolls==1&&rolls[0].activeSelf&&Vector3.Distance(rolls[0].transform.position,shelfStart)<.001f,"roll starts at shelf");
            Check(shelfRolls[0].localScale.y<.01f&&Reload().rolls==1,"one reserved pickup");
            Step(Vector2.left,RollSeconds*.5f);
            PoseStack(stackCenter);
            var handEnd=player.transform.TransformPoint(StackHome(0));
            var rollMid=(shelfStart+handEnd)*.5f+Vector3.up*.65f;
            Check(Vector3.Distance(rolls[0].transform.position,rollMid)<.002f,"moving hand arc");
            Step(Vector2.left,RollSeconds*.5f);
            Check(Vector3.Distance(rolls[0].transform.localPosition,StackHome(0))<.001f,"roll tracks player");
            Stand(depot,.75f);Check(s.rolls==3,"depot");
            for(int n=0;n<3;n++){
                Check(rolls[n].activeSelf&&toHands[n].left==0&&shelfRolls[n].localScale.y>.99f,"restock and carry "+n);
            }
            Check(binPin.gameObject.activeSelf&&binCorners.gameObject.activeSelf,"paper enables bin");
            Stand(BinDrop,.4f);Stand(BinPlace+Vector2.up,.7f);
            Check(s.rolls==3&&discardClock==0,"leave cancels and rear ignored");
            Stand(BinDrop,.3f);Check(s.rolls==3,"fresh timer");
            Stand(BinDrop,.28f);s=Reload();
            Check(s.rolls==2&&discardedRoll.gameObject.activeSelf,"one discard saved");
            AnimateDiscard(.21f);
            Check(discardedRoll.position.y>1.4f,"roll arcs above rim");
            AnimateDiscard(.2f);
            Check(!discardedRoll.gameObject.activeSelf,"roll landed");
            Stand(BinDrop,1.2f);s=Reload();
            Check(s.rolls==0&&!binPin.gameObject.activeSelf&&!binCorners.gameObject.activeSelf,"last roll hides bin");
            Stand(BinDrop,.7f);Check(s.rolls==0,"no underflow");
            Stand(depot,.7f);Check(s.rolls==3,"restock after discard");
            Debug.Log("BIN PASS gate, marker, collision, VIP, front only, cancellation, saved count, throw, refill");
            var waiting=trips.Find(t=>t.stall==k&&t.stage==7);
            Check(waiting!=null&&Near(waiting.guest.Position,CabinFront(k),.04f),"guest waiting at front");
            Check(CurrentTask().point==PaperDrop(k),"guide to front");
            Stand(Cabin(k)+Vector2.up*1.32f,.2f);
            Check(s.rolls==3&&s.stock[k]==0&&s.bathing[k]==1,"no delivery behind WC");
            player.Place(PaperDrop(k),Vector2.up);
            var takeoff=rolls[2].transform.position;
            Stand(PaperDrop(k),.025f);
            Check(s.rolls==2&&s.stock[k]==3&&!rolls[2].activeSelf,"single front delivery");
            Check(cabinRolls[k].gameObject.activeSelf&&Vector3.Distance(cabinRolls[k].position,takeoff)<.001f,"flight starts at stack top");
            var duringFlight=Reload();
            Check(duringFlight.rolls==2&&duringFlight.stock[k]==3,"no duplicate after reload");
            Stand(PaperDrop(k),.21f);
            Check(toCabins[k].left==0&&cabinRolls[k].localPosition.sqrMagnitude<.00001f,"roll seated on fixed holder");
            Check(s.rolls==2&&s.stock[k]==3,"no double stock");
            Debug.Log("ROLL PASS shelf, moving hand, 0.19 s arc, refill, stack, cabin, save");
            Idle(2.8f);
            Check(s.wc==0&&s.bathing[k]==2,"inside");
            Idle(4);
            Check(s.stock[k]==2&&s.wc==20&&s.bathing[k]==0&&!inUse[k],"single WC payment and exit");
            for(int i=0;i<6;i++){
                Check(AtPaperDrop(PaperDrop(i),i)&&!AtPaperDrop(Cabin(i)+Vector2.up*1.32f,i),"paper on front face");
                Check(CabinFront(i).y<Cabin(i).y&&CabinPath(i,2).y<CabinFront(i).y,"approach from aisle");
                for(int j=0;j<6;j++)if(i!=j)Check(!AtPaperDrop(PaperDrop(i),j),"separate drop zones");
            }
            Debug.Log("WC PASS front queue, rear blocked, delivery, payment, exit");
            for(int n=0;n<2;n++)for(int i=0;i<3;i++){
                int stars=s.stars,cash=s.cash-PriceOf(i);
                Stand(Pad(i),2.15f);s=Reload();
                Check(s.pendingDesign==i+1&&s.cash==cash&&s.stars==stars,"design pending");
                PreviewStyle(2);Watch(RewardKind.Style);CloseReward();
                PreviewStyle(1);ConfirmStyle();ConfirmStyle();Idle(2.1f);
                Check(s.styles[i]==1&&Tier(i)==n+2&&s.cash==cash,"one design");
                if(!Bar(i))Check(ChoreAt(i*3)==Chore.Cushion&&ChoreAt(i*3+1)==(n==0?Chore.Parasol:Chore.Curtain),"upgraded lounger actions");
            }
            Check(s.pendingLevel==1&&!s.award&&s.stars==33&&s.tokens==0&&PriceOf(Gate)==0,"pending reward");
            int balance=s.cash;
            Watch(RewardKind.Double);CloseReward();Claim(false);s=Reload();Claim(false);Idle(4);
            Check(s.cash==balance+600&&s.tokens==5&&PriceOf(Gate)==350&&Goal==50,"single reward");
            Check(pause&&hudPage==HudPage.Rewards&&prizeTab==PrizeTab.Fund&&FundAvailable(),"level two fund tutorial");
            OpenHud(HudPage.None);
            Stand(Pad(Gate),.6f);Idle(.2f);s=Reload();
            Check(s.paid[Gate]>0&&!Expanded,"gate partial");
            Check(HudStage==1,"HUD gate partial");
            Stand(Pad(Gate),1.2f);
            Check(rocket&&Expanded&&s.cash==balance+250&&lagoon.GetVector("_Rows")==Rows(true),"Palm Beach unlock");
            Check(!transform.Find("Boardwalk")&&transform.Find("Palm Beach/Path and shells"),"continuous stone path");
            Check(HudStage==2,"HUD Palm Beach");
            for(int i=0;i<6;i++){
                var drop=PaperDrop(i);
                Check(BeachLimits(drop-Vector2.right*.04f,drop)==drop,"all cabin fronts stay in their own zone");
            }
            Check(BeachLimits(depot, depot)==depot,"storage wing accessible");
            rocket=false;Idle(2);
            Check(!towelRack,"no towels at fourth plot");
            Check(PriceOf(PalmStart)==380&&PriceOf(8)==0,"east locks");
            Stand(Pad(PalmStart),1.2f);Idle(1);
            Check(Tier(3)==1&&PriceOf(8)==420&&s.stars==35,"east opening");
            Check(HudStage==2&&Tier(3)>0,"HUD east opening");
            // After the first three check-ins the fourth guest arrives on the next launch.
            for(int n=0;n<540&&!occupied[3];n++)Stand(desk,1f/30);
            Check(occupied[3],$"Palm admission, waiting={queue.Count} landing={landing.Count} ferry={sailing} next={Available()}");
            for(int n=0;n<660&&s.dirt[3]==0;n++)Stand(new(0,-1.5f),1f/30);
            Frame(1);
            Check(s.dirt[3]==7&&s.tips[3]==2,"east service");
            Stand(Pad(PalmStaff),1.2f);Idle(20);
            Check(s.dirt[3]==0&&palmHelper,"east staff");
            Stand(Pad(3),1.2f);Idle(2);
            Check(s.rank[3]==2&&PriceOf(3)==0,"cleaner III waits for Maya");
            Stand(Pad(5),1.2f);Idle(5);
            Check(clerk&&s.desk>=100,"clerk");
            Check(!playerAtDesk&&counters[0].passArm.upper.IsChildOf(clerk.transform),"Maya owns the desk");
            Debug.Log("ZONES PASS standing desk, handoff, marker placement, entry, exit, upgrade threshold");
            int owed=s.desk,wallet=s.cash;
            Stand(desk,.2f);
            Check(s.desk>=owed&&s.cash==wallet,"no auto-collect with Maya");
            Debug.Log("MONEY PASS desk, edge, separate tips, save, manual pickup, clerk");
            Check(aboard.Count<=Seats&&queue.Count+landing.Count<=LineCapacity,"return ferry");
            Check(vipGuest&&vipChime&&beachGuests.Length==8&&System.Array.IndexOf(beachGuests,vipGuest)<0,"VIP cast");
            TickVip(310);Check(!valentina&&s.vip.elapsed==0,"VIP locked");
            // Reach level 3 through real Palm Beach upgrades with a test cash balance.
            s.cash=20000;
            foreach(int slot in new[]{8,9,7,8,9,7,8,9}){
                Check(PriceOf(slot)>0,"VIP path "+slot);
                Stand(Pad(slot),2.1f);
                if(slot==8)Check(towelRack&&foldedTowel&&towelIcon&&TowelsOpen,"towel rack at fifth plot");
                if(s.pendingDesign>0)ConfirmStyle();
                Idle(3);
                if(s.pendingLevel==2)break;
            }
            Check(!SkillsOpen&&!CanImprove&&CarryLimit==3,"skills locked during level reward");
            Check(s.stars>=50&&s.pendingLevel==2&&s.claimed==1,"VIP unlock level");
            Claim(false);Idle(2);
            Check(shot==Shot.Gate&&focus==Pad(CoralGate)&&Guided,"50 star camera");Idle(1.4f);
            Check(s.claimed==2&&!Modal&&s.vip.elapsed<2,"VIP unlock claim");
            Check(s.tokens==10&&FundReady(4,0),"two level grants, fund still unclaimed");
            Check(pause&&hudPage==HudPage.Learn&&CarryLimit==3,"level 3 training");
            OpenHud(HudPage.None);s=Reload();
            Check(s.sawSkills&&!LearnSkills()&&CanImprove&&CarryLimit==3,"skip training and defer free bronze");
            void Visit(){
                TickVip(299-s.vip.elapsed);Check(!valentina,"VIP early");
                TickVip(1);Check(valentina&&vipBoat&&vipBoat!=launch&&VipInFocus,"VIP launch");
                if(vipIntro>0)TickVip(3);
                TickVip(VipCrossing+EntryTime+.1f);
                Check(VipWaiting&&vipRing.gameObject.activeSelf,"VIP welcome");
            }
            int Money(){int sum=0;foreach(int n in s.vip.tips)sum+=n;return sum;}
            Visit();
            TickVip(179);s=Reload();Check(VipWaiting&&s.vip.elapsed==179,"VIP save");
            TickVip(1);Check(!VipWaiting&&Money()==0&&valentina.Position==VipStand,"VIP expiry");
            TickVip(ReturnTime+.1f);TickVip(ExitTime+VipCrossing+.1f);
            Check(!valentina&&s.vip.phase==VisitPhase.Cooldown,"VIP left");
            Visit();
            CheckVipZone(VipCircle,Vector2.right,1);Check(!vipPanel,"VIP moving");
            Stand(VipCircle,.45f);Check(vipPanel,"VIP popup");
            CloseVipPanel();Stand(VipCircle,.5f);Check(!vipPanel,"VIP dismissed");
            Stand(Vector2.zero,.1f);Stand(VipCircle,.45f);Check(vipPanel,"VIP reopened");
            s.gems=29;AcceptVip(true);Check(s.gems==29&&VipWaiting&&gemShop,"VIP low balance");ClosePacks();
            s.gems=32;AcceptVip(true);AcceptVip(true);
            Check(s.gems==2&&s.vip.served==1&&s.vip.phase==VisitPhase.Tipping,"VIP charged once");
            int priorCash=s.cash;
            TickVip(1.31f);Frame(.05f);s=Reload();Check(Money()==40,"VIP in flight");
            Destroy(valentina.gameObject);Destroy(vipBoat.gameObject);
            Destroy(vipWake.gameObject);Destroy(vipRing.gameObject);
            RestoreVip();Check(valentina&&valentina.Position==WalkPoint(VipWalk,s.vip.elapsed),"VIP restored pose");
            while(s.vip.phase==VisitPhase.Tipping){TickVip(.071f);Frame(.071f);}
            int tips=Money();
            Check(tips==300&&s.cash==priorCash,"VIP tips");
            for(int pass=0;pass<2;pass++)foreach(var spot in VipSpots)PickUpVipTips(spot);
            Check(Money()==0&&s.cash==priorCash+tips,"VIP collect once");
            TickVip(ExitTime+VipCrossing+.1f);
            Visit();CheckVipZone(VipCircle,Vector2.zero,.4f);
            System.Action<bool> complete=null;
            string placement=null;
            ShowRewardedVideo=(id,cb)=>{placement=id;complete=cb;};
            RequestVipVideo();Check(externalVideo&&placement=="ad_rewarded_vip_customer","VIP placement");
            var stale=complete;
            complete(false);Check(VipWaiting&&vipPanel&&!externalVideo,"VIP cancel");
            RequestVipVideo();stale(true);Check(VipWaiting&&externalVideo,"VIP stale callback");
            complete(true);complete(true);ShowRewardedVideo=null;
            Check(s.vip.served==2&&s.gems==2&&!vipPanel&&s.vip.phase==VisitPhase.Tipping,"VIP grant once");
            Debug.Log("VIP PASS gate, timer, expiry, return, approach, dismissal, gems, save, tips="+tips+", pickup, ad cancellation, duplicate callbacks");

            // Exercise the live purchase pad, including a partial payment and reloading the save.
            var sameHelper=helper;
            s.cash=3000;
            int beforeStars=s.stars;
            Check(PriceOf(3)==190&&CleanerBenefit(2)==("Yürüme hızı +%16","Temizlik süresi -%12"),"cleaner III benefits");
            Stand(Pad(3),.55f);s=Reload();
            Check(s.rank[3]==2&&s.paid[3]>0&&s.paid[3]<190,"cleaner III deposit");
            Stand(Pad(3),1.4f);s=Reload();
            Check(s.rank[3]==3&&s.cash==2810&&s.paid[3]==0&&helper==sameHelper,"cleaner III once");
            int savedBar=s.rank[8];
            s.rank[8]=2;Check(PriceOf(3)==0,"cleaner IV locked");
            s.rank[8]=3;
            Check(PriceOf(3)==900&&CleanerBenefit(3)==("Yürüme hızı +%14","Temizlik süresi -%18"),"cleaner IV benefits");
            Stand(Pad(3),1.5f);Check(s.rank[3]==3,"leave pad before buying IV");
            Idle(2);Stand(Pad(3),1.6f);s=Reload();
            Check(s.rank[3]==4&&s.cash==1910&&PriceOf(3)==0&&helper==sameHelper&&s.stars==beforeStars,"cleaner IV max");
            s.rank[8]=savedBar;
            s.rank[PalmStaff]=2;
            Check(PriceOf(PalmStaff)==0,"Palm III needs second clerk");
            s.rank[5]=2;Check(PriceOf(PalmStaff)==610,"Palm III cost");
            s.rank[5]=1;s.rank[PalmStaff]=3;
            Check(PriceOf(PalmStaff)==0&&CandyDue(PalmStaff)==5&&offers[PalmStaff,3].cash==1180,"Palm IV needs zone 3 and candy");
            s.rank[PalmStaff]=1;
            for(int tier=2;tier<=4;tier++){
                var prev=CleanerStats(tier-1);
                var stats=CleanerStats(tier);
                Check(stats.speed>prev.speed&&stats.seconds<prev.seconds,"cleaner stats "+tier);
                s.rank[3]=tier;
                s.dirt[0]=1;staffJob=0;staffTime=0;
                helper.Move(Job(0),Vector2.zero);
                Staff(stats.seconds*.5f,helper,0,ref staffJob,ref staffTime);
                Check(Mathf.Abs(Done(0)-.5f)<.001f&&s.dirt[0]==1,"cleaner progress "+tier);
                Staff(stats.seconds*.5f+.001f,helper,0,ref staffJob,ref staffTime);
                Check(s.dirt[0]==0&&staffJob==-1,"cleaner service "+tier);
            }
            // Exercise the second WC with isolated stock and no live-save writes.
            var beforePaper=s;s=Reload();
            if(!cabinRolls[3]){s.rank[PalmWC]=1;Refresh(PalmWC);}
            s.rolls=3;
            for(int n=3;n<6;n++){
                s.stock[n]=0;
                DeliverPaper(n);
            }
            AdvancePaper(.2f);
            Check(s.rolls==0,"three separate Palm Beach deliveries");
            for(int n=3;n<6;n++)
                Check(s.stock[n]==3&&cabinRolls[n].gameObject.activeSelf&&toCabins[n].left==0,"Palm Beach holder "+n);
            // Isolate later skill levels and large test balances from ordinary progression.
            OpenHud(HudPage.Skills);
            int tokens=s.tokens,skillCash=s.cash;
            s.stars=e.goals[1]-1;
            Check(!Improve()&&CarryLimit==3,"cannot bypass level gate");
            s.stars++;
            Check(Improve()&&hudPage==HudPage.Bronze&&CarryLimit==4&&s.tokens==tokens&&!Improve(),"bronze once");
            OpenHud(HudPage.None);
            tourLeft=0;shot=Shot.Player;
            Stand(depot,1.25f);s=Reload();
            Check(s.rolls==4&&CarryLimit==4&&rolls[3].activeSelf&&toHands[3].left==0,$"fourth roll and reload {s.rolls}/{CarryLimit} at {player.Position}, depot={atDepot}, guided={Guided}, modal={Modal}, pause={pause}, flight={toHands[3].left}");
            OpenHud(HudPage.Skills);
            s.tokens=2;
            Check(!Improve()&&s.tokens==2&&s.skill==1,"insufficient tokens");
            s.tokens=699;
            while(s.skill<26){
                Check(CarryLimit==4&&Improve(),"paid steps through level 27");
                if(s.skill==2)Check(CurrentSkills.income==1&&s.tokens==696,"first income step");
                if(s.skill==3)Check(CurrentSkills.speed==1&&s.tokens==690,"first speed step");
            }
            Check(CarryLimit==5&&s.tokens==0&&s.cash==skillCash&&s.rolls==4,"fifth slot at 27 costs 699 total");
            Check(CurrentSkills.TipsPercent==23&&CurrentSkills.MagnetPercent==78&&
                CurrentSkills.CleanPercent==10&&CurrentSkills.CleanReach==2.5f,"intervening perks");
            OpenHud(HudPage.None);
            Stand(depot,.65f);
            Check(s.rolls==5&&rolls[4].activeSelf&&toHands[4].left==0,"fifth roll");
            OpenHud(HudPage.Skills);s.tokens=5122-699;
            while(s.skill<66)Check(CarryLimit==5&&Improve(),"paid steps through level 67");
            Check(CarryLimit==6&&s.tokens==0&&s.rolls==5,"sixth slot at 67 costs 5122 total");
            OpenHud(HudPage.None);Stand(depot,.8f);s=Reload();
            Check(CarryLimit==6&&s.rolls==6&&rolls.Length==6&&rolls[5].activeSelf&&toHands[5].left==0,"six held");
            for(int n=0;n<3;n++)Check(shelfRolls[n].localScale.y>.99f,"second refill "+n);
            Stand(BinDrop,.6f);
            Check(s.rolls==5&&!rolls[5].activeSelf,"discard from full stack");
            for(int n=0;n<5;n++){
                s.stock[n]=0;DeliverPaper(n);AdvancePaper(.21f);
                Check(s.stock[n]==3&&s.rolls==4-n,"deliver upgraded stack "+n);
            }
            OpenHud(HudPage.Skills);s.tokens=50000;
            while(s.skill<track.Length-1)Check(Improve(),"remaining skill steps");
            tokens=s.tokens;
            Check(s.skill==99&&!Improve()&&s.tokens==tokens&&CarryLimit==6,"max level guard");
            OpenHud(HudPage.None);
            Debug.Log("CAPACITY PASS level gate, free bronze, 27/67/100, jetons, reload, depot, bin and delivery");
            s=beforePaper;ResetBookings();
            Debug.Log("CLEANER PASS tiers 3/4, gates, charge, reload, speed, duration, progress, benefit labels");
            // Check a later-hotel request without changing the player save or the two-zone progression.
            var saved=s;s=Reload();
            var beachTrip=new Trip{guest=Guest(TowelDrop(0)),plot=0,stage=11};
            trips.Insert(0,beachTrip);
            s.stars=TowelStars-1;s.claimed=4;s.bookings[0]=1;
            Check(!RequestTowel(beachTrip),"towels gated until 136 stars");
            s.stars++;
            Check(!RequestTowel(new Trip{plot=2}),"bar is not a towel guest");
            Check(RequestTowel(beachTrip)&&!RequestTowel(new Trip{plot=1}),"one towel request");
            s=Reload();towelGuest=null;RestoreTowels();
            Check(towelGuest==beachTrip&&beachTrip.stage==WaitForTowel,"waiting guest restored");
            s.rolls=2;
            ServeTowel(TowelPickup);Check(!s.holdingTowel&&s.rolls==2,"hands occupied");
            ServeTowel(depot);Check(s.rolls==0&&returningRolls,"return spare rolls");
            ServeTowel(TowelRack+Vector2.up);Check(!s.holdingTowel,"no rear pickup");
            Check(BeachLimits(TowelPickup,TowelPickup)==TowelPickup,"front accessible");
            ServeTowel(TowelPickup);s=Reload();towelGuest=null;RestoreTowels();
            Check(s.holdingTowel&&carriedTowel.gameObject.activeSelf&&!foldedTowel.gameObject.activeSelf,"carried towel restored");
            UpdateBinMarker();DiscardAtBin(true,1);
            Check(!binPin.gameObject.activeSelf&&s.holdingTowel&&s.rolls==0,"towel cannot be discarded");
            int towelCash=s.cash,towelTokens=s.tokens;
            ServeTowel(TowelDrop(1));Check(s.holdingTowel,"other guest ignored");
            ServeTowel(TowelDrop(0));ServeTowel(TowelDrop(0));
            Check(!s.holdingTowel&&towelGuest==null&&beachTrip.stage==4&&foldedTowel.gameObject.activeSelf,"towel delivered");
            Check(s.cash==towelCash+500&&s.tokens==towelTokens+3&&s.stars==137&&s.towelDelay==420,"one towel reward");
            Check(!RequestTowel(beachTrip),"request cooldown");
            trips.Remove(beachTrip);Destroy(beachTrip.guest.gameObject);s=saved;
            towelThanks=0;starLeft=0;
            vipTour=0;shot=Shot.Player;tourLeft=0;
            player.Place(TowelPickup+new Vector2(-1.6f,-.55f),Vector2.right);
            Debug.Log("TOWELS PASS station, gate, guest, free hands, front pickup, restore, single reward, cooldown");
            CheckRewards();
            Debug.Log("HOLIDAY PASS silent, payment, WC, visuals, camera, designs, reward, stone path, east service, staff");
            passed=true;
        }catch(System.Exception ex){Debug.LogException(ex);}
        for(int n=0;n<12;n++){
            if(passed)player.Move(player.Position,Vector2.right);
            yield return null;
        }
        if(passed)Snapshot("holiday-towels");
        Snapshot("holiday-built");
        if(passed){
            s.rolls=2;playerAtDesk=false;job=-1;ShowTowel();UpdateBinMarker();
            for(int i=0;i<rolls.Length;i++)rolls[i].SetActive(i<s.rolls);
            var viewSpot=BinDrop+new Vector2(-1.5f,-1.05f);
            player.Place(viewSpot,BinPlace-viewSpot);
            for(int i=0;i<18;i++){player.Move(viewSpot,BinPlace-viewSpot);yield return null;}
            Snapshot("holiday-bin");
            s.skill=track.Length-1;
            Stand(depot,1.6f);
            var away=depot+new Vector2(-1.65f,-.65f);
            // Batch mode can advance many frames before the normal turning blend finishes.
            player.transform.rotation=Quaternion.LookRotation(Vector3.left);
            for(int i=0;i<18;i++){player.Move(away,Vector2.left);yield return null;}
            Snapshot("holiday-full-stack");
            try{
                s=Reload();s.cash=6000;s.rolls=0;s.skill=0;
                var primary=counters[0];var second=counters[1];
                Check(s.rank[5]==1&&PriceOf(5)==0&&!second.actor,"early lock");
                Stand(Pad(PalmWC),1.6f);Idle(5);
                Check(s.rank[PalmWC]==1&&PriceOf(PalmStaff)==440,"WC unlock");
                Stand(Pad(PalmStaff),1.6f);Idle(3);
                Check(s.rank[PalmStaff]==2&&PriceOf(5)==520&&PriceOf(PalmStaff)==0,"clerk gate");
                int prev=s.cash;
                Stand(Pad(5),.55f);s=Reload();
                Check(s.paid[5]>0&&s.paid[5]<520&&Lanes==1,"partial payment");
                Stand(Pad(5),1.6f);Idle(2);s=Reload();
                Check(s.cash==prev-520&&s.paid[5]==0&&Lanes==2&&PriceOf(5)==0,"second clerk paid once");
                Check(PriceOf(PalmStaff)==610&&Mathf.Approximately(DeskSeconds,1),"third cleaner rank");
                var other=second.actor;
                Refresh(5);
                Check(other&&other==second.actor&&other!=clerk&&second.passArm.upper.IsChildOf(other.transform)
                    &&primary.passes!=second.passes,"two persistent rigs");
                void Fill(){
                    for(int i=0;i<1000;i++){
                        TickGuests(1f/30);
                        Check(queue.Count<=3&&second.waiting.Count<=3&&OpenSeats>=0,"queue overflow");
                    }
                    for(int i=0;i<2;i++){
                        var line=counters[i].waiting;
                        Check(line.Count==3,"three per desk "+i);
                        for(int j=0;j<3;j++)Check(Near(line[j].Position,Line(j,i),.04f),"line spacing "+j);
                    }
                }
                Fill();
                for(int i=0;i<Count;i++){occupied[i]=true;s.dirt[i]=0;}
                ServeCounters(false,.1f);
                Check(primary.timer==0&&second.timer==0,"no vacancies");
                int before=s.served,till=s.desk,cash=s.cash;
                var a=queue[0];var b=second.waiting[0];
                occupied[0]=occupied[1]=false;
                ServeCounters(false,.72f);
                Check(s.served==before&&second.timer>0&&primary.timer>0,"two independent timers");
                ServeCounters(false,.28f);
                Check(s.served==before+2&&occupied[0]&&occupied[1]&&trips[^2].guest==a&&trips[^1].guest==b,"parallel FIFO");
                int income=e.rent[s.bookings[0]-1]+e.rent[s.bookings[1]-1];
                Check(s.desk==till+income&&s.cash==cash&&Reload().desk==s.desk,"one uncollected till");
                var resumed=Reload();
                Check(resumed.bookingLane[trips[^1].plot]==1&&resumed.bookingLane[trips[^2].plot]==0,"lane save");
                for(int tick=0;tick<18;tick++)TickGuests(1f/30);
                Check(a.Position.x>1.77f&&b.Position.x< -2.81f,"guests clear opposite counter ends");
                Fill();
                occupied[2]=false;s.dirt[2]=0;
                ServeCounters(false,.5f);ServeCounters(true,.5f);
                Check(s.served==before+3&&occupied[2]&&second.waiting.Count==2&&queue.Count==3,"player takes first lane only");
                Fill();
                ServeCounters(false,.1f);
                occupied[2]=false;s.dirt[2]=0;
                ServeCounters(false,1);
                Check(s.served==before+4&&queue.Count==2&&second.waiting.Count==3&&second.timer==0,"last vacancy");
                Fill();
                player.Place(new Vector2(2.08f,1.02f),Vector2.left);
                ServeCounters(false,.1f);
                occupied[0]=occupied[1]=false;s.dirt[0]=s.dirt[1]=0;
                ServeCounters(false,.64f);

            }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
            if(passed){
                for(int i=0;i<12;i++){player.Move(player.Position,Vector2.left);yield return null;}
                Snapshot("holiday-dual",new Vector2(-.71f,-1.85f));
                try{
                    int balance=s.cash,due=s.desk;
                    Stand(desk,.06f);Stand(desk+Vector2.left*BoothPitch,.06f);
                    Check(due>0&&s.cash==balance&&s.desk==due,"no automatic pickup at either desk");
                    Stand(bank,.06f);Stand(bank,.06f);
                    Check(s.cash==balance+due&&s.desk==0,"shared till collected once");
                    int funds=s.cash;
                    Stand(Pad(PalmStaff),1.6f);s=Reload();
                    Check(s.rank[PalmStaff]==3&&s.cash==funds-610&&s.rank[5]==2,"buy Palm cleaner III");
                    Debug.Log("DUAL PASS 520, partial save, two Maya rigs, 3+3 ferry, FIFO, parallel check-ins, last vacancy, shared till, cleaner III");
                }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
            }

        }
        if(passed){
            // Match Animator/turning delta to the 30 Hz delivery simulation in batch mode.
            float priorDelta=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/30;
            yield return null;
            void SupplyFrame(){AdvancePaper(1f/30);TickSupplier(1f/30);}
            void WaitSupply(System.Func<bool> done,string step){
                for(int n=0;n<900&&!done();n++)SupplyFrame();
                Check(done(),$"Ege {step} {ege.Position} load={cargo} target={delivery}");
            }
            try{
                Idle(3);
                s.cash=4000;
                s.rank[9]=1;
                Check(!ege&&PriceOf(Supplier)==0,"supplier gate");
                var priorSave=Reload();
                System.Array.Resize(ref priorSave.rank,12);
                System.Array.Resize(ref priorSave.paid,12);
                priorSave.paid[9]=33;priorSave.Upgrade();
                Check(priorSave.paid[9]==33&&priorSave.rank[5]==2&&priorSave.rank[Supplier]==0&&priorSave.paid[Supplier]==0,"pre-Ege migration");
                s.rank[9]=2;
                Check(PriceOf(Supplier)==780,"supplier cost");
                for(int i=0;i<6;i++){s.stock[i]=3;s.bathing[i]=0;cabinRolls[i].gameObject.SetActive(true);}
                int stars=s.stars;
                Stand(Pad(Supplier),.54f);s=Reload();
                Check(s.paid[Supplier]>0&&s.paid[Supplier]<780&&!ege,"partial supplier");
                Stand(Pad(Supplier),1.6f);Idle(2);s=Reload();
                Check(s.cash==3220&&s.stars==stars&&s.rank[Supplier]==1&&ege&&egeLeft.end&&egeRight.end,"hire Ege");
                var original=ege;
                Check(SupplyStats(1).capacity==1&&Mathf.Approximately(SupplyStats(1).speed,4.4f),"supplier I stats");
                s.stock[0]=s.stock[4]=0;s.bathing[4]=1;
                RestoreCabin(4);
                var waitingGuest=trips[^1];int beforeWC=s.palmCash;
                WaitSupply(()=>cargo==1,"first pickup");
                Check(Near(ege.Position,depot,.04f)&&s.rolls==0&&load[0].gameObject.activeSelf,"separate inventory");
                WaitSupply(()=>s.stock[4]>0,"priority");
                Check(s.stock[4]==3&&s.stock[0]==0&&cargo==0&&AtPaperDrop(ege.Position,4),"priority delivery");
                for(int j=0;j<450&&waitingGuest.stage!=14;j++){
                    VisitCabin(waitingGuest,GuestWalkSpeed,1f/30);SupplyFrame();
                }
                Check(s.stock[4]==2&&s.palmCash==beforeWC+cast.economy.toiletUseReward,"guest uses delivery once");
                WaitSupply(()=>s.stock[0]>0,"west");
                Check(AtPaperDrop(ege.Position,0)&&s.stock[0]==3&&cargo==0,"west delivery");
                s.rank[PalmWC]=0;
                Check(PriceOf(Supplier)==0,"needs Palm WC");
                s.rank[PalmWC]=1;
                Check(PriceOf(Supplier)==970&&SupplyTitle().Contains("%19"),"supplier upgrade offer");
                Stand(Pad(Supplier),1.6f);Idle(2);s=Reload();Refresh(Supplier);
                Check(s.cash==2250&&s.stars==stars&&s.rank[Supplier]==2&&ege==original,"upgrade and reload");
                Check(offers[Supplier,2].cash==1150&&offers[Supplier,3].cash==1350&&offers[Supplier,4].cash==3310&&
                    locks[Supplier,2].needs[0].id=="Zone_3.Room_03"&&locks[Supplier,3].needs[0].id=="Zone_4.Toilet"&&
                    locks[Supplier,4].needs[0].id=="Zone_6.Room_01","future supplier gates");
                Check(SupplyStats(2).capacity==2&&Mathf.Approximately(SupplyStats(2).speed,5.225f)&&PriceOf(Supplier)==0&&CandyDue(Supplier)==5,"supplier II stats and zone III lock");
                s.stock[2]=s.stock[5]=0;
                WaitSupply(()=>cargo==2,"double pickup");
                Check(Near(ege.Position,depot,.04f)&&load[1].gameObject.activeSelf,"double cargo");
            }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
            if(passed){
                for(int j=0;j<23;j++){SupplyFrame();yield return null;}
                Snapshot("holiday-ege",ege.Position,15);
                Snapshot("holiday-ege-front",ege.Position,13,35);
                for(int j=0;j<30;j++){SupplyFrame();yield return null;}
                Snapshot("holiday-ege-back",ege.Position,16);
                try{
                    Check(delivery==2&&cargo==2&&s.rolls==0,"first stop");
                    TakePaper();AdvancePaper(.21f);DeliverPaper(2);
                    WaitSupply(()=>delivery<0,"manual refill");
                    Check(s.stock[2]==3&&cargo==2&&s.rolls==0,"racing player");
                    WaitSupply(()=>s.stock[5]>0,"second stop");
                    Check(cargo==1&&s.stock[5]==3&&!load[1].gameObject.activeSelf,"one carried over");
                }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
                if(passed){
                    s.stock[3]=0;
                    for(int j=0;j<21;j++){SupplyFrame();yield return null;}
                    Snapshot("holiday-ege-one",ege.Position,13,55);
                    Snapshot("holiday-ege-cabins",ege.Position,29);
                }
                try{
                    Check(ege.transform.forward.x<-.95f,"face along cabin aisle");
                    WaitSupply(()=>s.stock[3]>0,"same aisle");
                    Check(cargo==0&&!load[0].gameObject.activeSelf&&Reload().stock[3]==3,"delivered spare");
                    var last=ege.Position;
                    for(int i=0;i<60;i++)SupplyFrame();
                    Check(ege.Position==last&&delivery<0,"idle");
                    Debug.Log("EGE PASS hire 780, upgrade 970, locks, reload, speed, 1/2 rolls, priority, both beaches, manual race, idle");
                }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
            }
            Time.captureDeltaTime=priorDelta;
        }
        if(passed){
            ResetBookings();
            // The check uses the isolated Play Mode save. Cover both catalogues in both wings.
            for(int i=0;i<Count&&passed;i++){
                var pad=upgrades[i];
                int slot=Slot(i),style=i%2;
                try{
                    s.rank[slot]=2;s.styles[i]=style;
                    Check(!HasCrown(i),"tier II crown");
                    s.rank[slot]=3;s.styles[i]=2;
                    Check(!HasCrown(i),"premium crown");
                    s.styles[i]=style;
                    occupied[i]=false;s.bookings[i]=0;s.dirt[i]=0;
                    Refresh(slot);
                    Check(HasCrown(i)&&PriceOf(slot)==0&&Pad(slot)==pad,"tier III pad "+i);
                    CheckCrown(pad+Vector2.right*.89f,true,1);
                    CheckCrown(pad,true,.4f);
                    CheckCrown(pad,false,.1f);
                    CheckCrown(pad,true,.53f);
                    Check(crownPlot<0,"crown movement and timer");
                    CheckCrown(pad,true,.02f);
                    Check(crownPlot==i&&Modal&&AdvancePresentation(.1f),"crown popup "+i);
                    CloseCrown();
                    CheckCrown(pad,true,2);
                    Check(crownPlot<0,"crown latch");
                    CheckCrown(Vector2.zero,true,.1f);
                    // Use the normal movement and interaction loop on the first pad.
                    if(i==0)Stand(pad,.6f);
                    else CheckCrown(pad,true,.55f);
                    Check(crownPlot==i,"crown re-entry "+i);
                    player.Place(pad,Vector2.up);Frame(1);
                }catch(System.Exception ex){Debug.LogException(ex);passed=false;break;}
                if(i==0||i==4){
                    yield return null;
                    var fromCard=styleCards[CardIndex(Bar(i),3,style)];
                    var toCard=styleCards[CardIndex(Bar(i),3,2)];
                    if(!fromCard||!toCard||fromCard==toCard){Debug.LogError("CROWN missing preview");passed=false;break;}
                    var capture=new Texture2D(512,256,TextureFormat.RGBA32,false);
                    var prevTarget=RenderTexture.active;
                    RenderTexture.active=fromCard;capture.ReadPixels(new Rect(0,0,256,256),0,0);
                    RenderTexture.active=toCard;capture.ReadPixels(new Rect(0,0,256,256),256,0);
                    RenderTexture.active=prevTarget;capture.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,"holiday-crown-"+i+".png"),capture.EncodeToPNG());
                    Destroy(capture);
                    yield return null;yield return null;
                }
                try{
                    bool active=i==1||i==4;
                    Trip guest=null;
                    if(active){
                        occupied[i]=true;s.bookings[i]=Band(3,style)+1;
                        guest=new Trip{plot=i,guest=Guest(sites[i]+Vector2.down*1.3f)};
                        trips.Add(guest);BeginStay(guest);guest.time=1;
                        serviceAt[i]?.Advance();
                    }else s.dirt[i]=7;
                    int cash=s.cash,gems=s.gems,stars=s.stars,paid=s.paid[slot],till=s.desk,booking=s.bookings[i],bits=s.dirt[i];
                    var old=buildings[slot];var rio=pour[i];var service=serviceAt[i];
                    RequestCrown();FinishPreview();
                    Check(reward==RewardKind.Crown&&s.styles[i]==style,"no early crown reward");
                    CloseReward();
                    Check(crownPlot==i&&buildings[slot]==old,"cancel preview");
                    if(i%2==0){
                        System.Action<bool> callback=null;
                        string placement=null;int requests=0;
                        ShowRewardedVideo=(id,cb)=>{placement=id;callback=cb;requests++;};
                        RequestCrown();RequestCrown();
                        Check(placement=="ad_rewarded_room_upgrade"&&requests==1,"single crown video");
                        var stale=callback;callback(false);
                        Check(crownPlot==i&&s.styles[i]==style&&buildings[slot]==old&&!externalVideo,"cancel crown");
                        RequestCrown();stale(true);
                        Check(s.styles[i]==style&&externalVideo,"stale crown callback");
                        callback(true);var replacement=buildings[slot];callback(true);
                        Check(buildings[slot]==replacement,"duplicate crown callback");
                        ShowRewardedVideo=null;
                    }else{
                        RequestCrown();adLeft=0;FinishPreview();FinishPreview();
                    }
                    Check(!Modal&&!HasCrown(i)&&Tier(i)==3&&s.styles[i]==2&&Reload().styles[i]==2,"crown saved "+i);
                    Check(buildings[slot]!=old&&buildings[slot].Find("Premium3"),"premium mesh "+i);
                    Check(s.cash==cash&&s.gems==gems&&s.stars==stars&&s.desk==till&&s.paid[slot]==paid&&s.dirt[i]==bits,
                        "no crown charge / stars / cleaning");
                    Check(s.bookings[i]==booking&&e.rent[Band(Tier(i),s.styles[i])]==60,"booking band retained");
                    if(active){
                        Check(guest.stage==4&&guest.time==1&&occupied[i],"stay not reset");
                        if(Bar(i)){
                            Check(pour[i]==rio&&serviceAt[i]==service&&drink[i].activeSelf,"active Rio and glass");
                            service.Pose();service.End();serviceAt[i]=null;
                        }else Check(Near(guest.guest.Position,new Vector2(rest[i].position.x,rest[i].position.z),.01f),"pillow rebind");
                        trips.Remove(guest);Destroy(guest.guest.gameObject);
                        occupied[i]=false;s.bookings[i]=0;
                    }
                }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
            }
            if(passed)try{
                // Admit real guests after the conversion. Upgrades affect future sales only.
                s=Reload();
                foreach(int i in new[]{0,4}){
                    int before=s.desk,tip=s.tips[i];
                    s.dirt[i]=0;
                    queue.Insert(0,Guest(Line(0)));
                    Admit(i);
                    Check(s.bookings[i]==5&&s.desk-before==Mathf.RoundToInt(60*(1+CurrentSkills.income*.01f)),"premium desk sale");
                    var visit=trips[^1];
                    BeginStay(visit);visit.time=cast.economy.roomBusyTime;
                    TickGuests(1f/30);
                    Check(!occupied[i]&&s.dirt[i]==7&&s.tips[i]-tip==Mathf.RoundToInt(10*(1+CurrentSkills.TipsPercent*.01f)),"premium checkout");
                }
                Debug.Log("CROWN PASS six plots, tiers, movement, close, re-entry, cancel, stale/duplicate callback, booking, Rio, dirt, save, next sale and tips");
            }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        }
        if(passed){yield return null;yield return null;}
        if(passed)try{
            ResetBookings();
            s.desk=s.wc=s.palmCash=0;
            System.Array.Clear(s.tips,0,s.tips.Length);
            Check(e.bagDelay==40&&e.bagStay==30&&e.bagCooldown==60,"treasure tuning");
            Check(Resources.Load<Texture2D>("TreasurePanel")?.width==476,"treasure panel");
            EndTreasure();treasureIndex=0;treasureDelay=e.bagDelay;
            if(treasureRoot)treasureRoot.gameObject.SetActive(false);
            s.stars=0;s.rank[0]=s.rank[1]=1;s.rank[2]=s.rank[4]=0;
            for(int i=3;i<6;i++)s.rank[Slot(i)]=0;
            TickTreasure(39.95f);Check(!TreasureLive,"early chest");
            TickTreasure(.1f);Check(!TreasureLive,"two plots locked");
            s.rank[2]=1;TickTreasure(.01f);
            Check(TreasureLive&&treasureRoot.gameObject.activeSelf&&!treasureMoney.gameObject.activeSelf,"three plot spawn");
            Check(TreasureAmount==100,"pre-WC");
            s.rank[4]=1;Check(TreasureAmount==150,"base reward");
            s.rank[1]=2;Check(TreasureAmount==250,"second upgrade");
            s.rank[0]=3;Check(TreasureAmount==300,"first max");
            s.stars=30;Check(TreasureAmount==350,"level two");
            s.rank[Slot(3)]=1;Check(TreasureAmount==400,"four plots");
            s.rank[Slot(4)]=1;s.rank[Slot(5)]=1;Check(TreasureAmount==500,"six plots");
            s.stars=50;Check(TreasureAmount==750,"level three");
            s.stars=44;invest=-1;
            var first=TreasurePoint;
            TickTreasure(29.98f);Check(TreasureLive,"treasure lifetime");
            TickTreasure(.02f);
            Check(!TreasureLive&&treasureDelay==60&&TreasurePoint==first&&!treasureRoot.gameObject.activeSelf,"timeout");
            TickTreasure(59.95f);Check(!TreasureLive,"cooldown");
            TickTreasure(.1f);
            CheckTreasure(first,true,.3f);CheckTreasure(first,false,.5f);CheckTreasure(first,true,.32f);
            Check(!treasurePanel,"movement resets hold");
            CheckTreasure(first,true,.01f);Check(treasurePanel&&Modal,"stand to open");
            float left=treasureLeft;Step(Vector2.zero,2);Check(left==treasureLeft,"modal pauses timer");
            CloseTreasure();CheckTreasure(first,true,2);Check(!treasurePanel,"no reopen while standing");
            CheckTreasure(first+Vector2.right,true,.1f);
            for(int i=0;i<3;i++){
                var point=TreasurePoint;
                player.Place(point+new Vector2(1.67f,-3.04f),Vector2.up);
                Frame(1);Snapshot("holiday-treasure"+i,point,30);
                if(i==2)Snapshot("holiday-treasure-play");
                Stand(point,.4f);
                Check(treasurePanel&&treasureQuote==500&&treasureIndex==i,"spot "+i+" at "+player.Position);
                int before=s.cash,stars=s.stars,gems=s.gems,tokens=s.tokens;
                if(i==2)Snapshot("holiday-treasure-panel",point,48);
                RequestTreasure();FinishPreview();
                Check(reward==RewardKind.Treasure&&adLeft==15&&s.cash==before,"preview early");
                if(i==0){
                    CloseReward();
                    System.Action<bool> done=null;
                    string tag=null;int count=0;
                    ShowRewardedVideo=(placement,cb)=>{tag=placement;done=cb;count++;};
                    RequestTreasure();RequestTreasure();
                    Check(count==1&&tag=="ad_rewarded_instant_reward","rewarded placement");
                    var stale=done;done(false);
                    Check(s.cash==before&&treasurePanel,"cancelled ad");
                    RequestTreasure();stale(true);
                    Check(s.cash==before&&externalVideo,"stale callback");
                    done(true);done(true);ShowRewardedVideo=null;
                }else{adLeft=0;FinishPreview();FinishPreview();}
                Check(!Modal&&s.cash==before+500&&Reload().cash==s.cash&&s.stars==stars&&s.gems==gems&&s.tokens==tokens,"one payout");
                AnimateTreasure(.45f);
                Check(treasureMoney.gameObject.activeSelf&&treasureLid.localEulerAngles.x>47,"open lid");
                if(i==2)Snapshot("holiday-treasure-open",point+Vector2.up*1.35f,28,advance:0);
                AnimateTreasure(1.1f);
                Check(!treasureRoot.gameObject.activeSelf&&!TreasureLive&&treasureDelay==60,"hide on collection");
                TickTreasure(59.95f);Check(!TreasureLive,"claim cooldown");
                TickTreasure(.1f);
            }
            Check(TreasurePoint==first,"treasure position wraps");
            Debug.Log("TREASURE PASS 40/30/60, all prices, three spots, interaction, timeout, cancel, duplicate, stale, preview, payout and lid");
        }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        if(passed)try{
            EndTreasure();treasureRoot.gameObject.SetActive(false);
            s.rank[1]=1;TickRide(.1f);
            Check(!RideReady&&!ridePad.gameObject.activeSelf,"ride tier I locked");
            s.rank[1]=2;Book.premium=false;s.skill=0;
            s.stars=15;Book.fundSeen=true;s.sawSkills=true;
            s.rank[Gate]=0;TickRide(.01f);
            Check(RideReady&&RidePoint==Hotel(-4.7f,-5.65f),"first ride location");
            CheckRide(RidePoint+Vector2.right*.86f,true,1);Check(!ridePanel,"radius");
            CheckRide(RidePoint,true,.31f);CheckRide(RidePoint,false,1);CheckRide(RidePoint,true,.32f);
            Check(!ridePanel,"ride hold resets on movement");
            CheckRide(RidePoint,true,.01f);Check(ridePanel&&Modal,"ride modal");
            CloseRide();CheckRide(RidePoint,true,1);Check(!ridePanel,"once per entry");
            CheckRide(Vector2.zero,true,.1f);
            s.rank[Gate]=1;TickRide(.02f);
            Check(RidePoint==Hotel(-6.05f,-30.6f)&&ridePad.position==V(RidePoint),"Palm ride location");
        }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ridePreview")>=0;
        for(int k=0;k<4&&passed;k++){
            yield return null;yield return null;
            var spot=new Vector2(.58f,12.16f);
            try{
                s.stars=new[]{18,32,50,85}[k];
                s.claimed=k;
                TickRide(.1f);
                Check((int)rideType==k&&rideModel&&rideCard&&ridePad.gameObject.activeSelf,"parked vehicle "+k);
                if(k==1){
                    player.Place(RidePoint+new Vector2(2,-3.6f),Vector2.up);
                    Frame(1);Snapshot("holiday-ride-park",RidePoint,32);
                }
                Stand(RidePoint,.41f);
                Check(ridePanel&&Modal,"walking into ride "+k+" at "+player.Position);
                int visits=Book.rides,balance=s.cash;
                WatchRide();FinishPreview();
                Check(ridePanel&&reward==RewardKind.Ride&&rideLeft==0&&Book.rides==visits,"no early reward");
                if(k==0){
                    CloseReward();Check(ridePanel,"return to ride panel");
                    System.Action<bool> done=null;
                    string placement=null;int count=0;
                    ShowRewardedVideo=(id,cb)=>{placement=id;done=cb;count++;};
                    WatchRide();WatchRide();
                    Check(count==1&&placement=="ad_rewarded_transport_offer","single ride request");
                    var stale=done;done(false);Check(!Riding&&ridePanel,"cancel");
                    WatchRide();stale(true);Check(!Riding&&externalVideo,"stale reward");
                    done(true);done(true);ShowRewardedVideo=null;
                }else{adLeft=0;FinishPreview();FinishPreview();}
                Check(rideLeft==180&&!ridePanel&&Book.rides==visits+1&&s.cash==balance&&!ridePad.gameObject.activeSelf,"ride earned once");
                player.Place(spot,Vector2.up);player.transform.rotation=Rot(0,37);
                pause=true;Step(Vector2.up,.5f);pause=false;
                Check(rideLeft==180,"ride pause");
                Step(Vector2.up,.05f);
                Check(Mathf.Abs(player.Position.y-spot.y-.3f)<.001f,"boosted distance "+player.Position);
                player.transform.rotation=Rot(0,37);rideSteer=0;rideMotion=1;
            }catch(System.Exception ex){Debug.LogException(ex);passed=false;break;}
            yield return null;yield return null;
            if(film){
                yield return RidePreview(k);
                player.Place(spot,Vector2.up);player.transform.rotation=Rot(0,37);rideSteer=0;rideMotion=1;
                yield return null;yield return null;
            }
            try{
                var p=player.Position;
                Frame(1);
                Snapshot("holiday-ride-"+k,p,13.5f);
                Snapshot("holiday-ride-front-"+k,p,13.5f,175);
                if(k==2)Snapshot("holiday-ride-camera");
                var shoes=player.GetComponentInChildren<SlideContact>();
                float Clearance(SlideContact.Sole sole){
                    float y=float.PositiveInfinity;
                    foreach(var v in sole.edge)y=Mathf.Min(y,rideModel.InverseTransformPoint(sole.ankle.TransformPoint(v)).y);
                    return y;
                }
                Debug.Log($"RIDE {rideType} sole Y {Clearance(shoes.left):F3} / {Clearance(shoes.right):F3}, palms {rideModel.InverseTransformPoint(leftPalm.position)} / {rideModel.InverseTransformPoint(rightPalm.position)}");
                float soleY=new[]{.37f,.362f,.305f,.415f}[k];
                Check(Mathf.Abs(Clearance(shoes.left)-soleY)<.008f&&Mathf.Abs(Clearance(shoes.right)-soleY)<.008f,"foot contact");
                var wheel=spinning[0].localRotation;
                RollRide(new Vector2(.21f,0),.05f);PoseRide();
                if(k==2){
                    float thrust=spinning[0].localScale.z;
                    RollRide(Vector2.zero,.22f);PoseRide();
                    Check(thrust>.84f&&spinning[0].localScale.z<.5f&&spinning[1].localScale.z==spinning[0].localScale.z,"jet thrust");
                }
                else Check(Quaternion.Angle(spinning[0].localRotation,wheel)>20,"axle roll");
                job=0;PoseRide();Check(!rideModel.gameObject.activeSelf,"cleaning override");
                job=-1;playerAtDesk=true;PoseRide();Check(!rideModel.gameObject.activeSelf,"desk override");
                playerAtDesk=false;PoseRide();Check(rideModel.gameObject.activeSelf,"remount");
                if(k==1||k==3){
                    s.rolls=1;rolls[0].SetActive(true);LateUpdate();
                    Check(rolls[0].transform.position.y>1&&Mounted,"carry while riding");
                    s.rolls=0;rolls[0].SetActive(false);
                }
                TickRide(rideLeft-.1f);Check(Riding,"last tenth");
                TickRide(.11f);Check(!Riding&&ridePad.gameObject.activeSelf&&rideLeft==0,"timer expired");
                Step(Vector2.up,.05f);
                Check(Mathf.Abs(player.Position.y-p.y-.2f)<.001f,"walk restored");
            }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        }
        if(passed)Debug.Log("RIDE PASS four vehicles, two pads, hold/cancel/re-entry, callbacks, steering, work, 180s and speed");

        if(passed)try{
            ResetBookings();
            testNow=RewardNow+Day;
            var previous=s;
            s=new Save();s.Upgrade();
            ResumeIncome();
            Check(HourlyIncome==0&&s.offlineCash==0,"migration has no windfall");
            s.rank[1]=1;s.rank[2]=3;s.rank[4]=1;
            Check(HourlyIncome==468,"income excludes initial plot");
            testNow+=1799;ResumeIncome();Check(s.offlineCash==0,"offline threshold");
            testNow+=1800;ResumeIncome();Check(s.offlineCash==117&&s.offlineSeconds==1800,"half hour");
            s=Reload();ResumeIncome();IncomeTick();Check(prompt==BeachPrompt.Offline,"pending bonus");
            DismissPrompt();DismissPrompt();Check(s.cash==167,"single payment");
            testNow-=300;ResumeIncome();testNow+=300;ResumeIncome();
            Check(s.offlineCash==0,"clock rewind");
            testNow+=9000;ResumeIncome();Check(s.offlineCash==468&&s.offlineSeconds==7200,"2h cap");
            s.tokens=225;
            for(int n=0;n<11;n++)BuyCampaign();
            Check(s.campaign==10&&s.tokens==0&&HourlyIncome==15768,"campaign ladder");
            testNow+=3600;AccrueIncome();
            s.gems=29;TakeIncome(true);Check(s.passive==5000,"insufficient gems");
            System.Action<bool> complete=null;
            string tag=null;
            ShowRewardedVideo=(id,callback)=>{tag=id;complete=callback;};
            RequestIncome();complete(false);complete(true);
            Check(s.passive==5000&&tag=="ad_rewarded_map_income_collect","unearned income");
            RequestIncome();complete(true);complete(true);
            Check(s.cash==5167&&s.passive==0,"one rewarded withdrawal");
            testNow+=3600;s.gems=30;TakeIncome(true);TakeIncome(true);
            Check(s.cash==10167&&s.gems==0&&s.passive==0,"one gem withdrawal");
            Debug.Log("INCOME PASS thresholds, clock, pending save, campaigns, capacity, callbacks, gems");
            s=previous;s.claimed=1;s.stars=49;s.award=true;
            s.sawSkills=true;s.skill=1;s.rocketAt=0;
            s.cash=0;s.rolls=1;
            Check(PriceOf(CoralGate)==0&&Count==6,"locked at 49");
            s.stars=50;Check(PriceOf(CoralGate)==0,"claim required");
            s.claimed=2;
            Check(PriceOf(CoralGate)==1030&&RollsDue==4&&RollPrice==20&&PriceOf(CoralStart)==0,"gate costs");
            Stand(Pad(CoralGate),.5f);s=Reload();
            Check(s.rolls==0&&RollsDue==3&&s.paid[CoralGate]==0,"roll-only deposit");
            s.cash=1030;
            Stand(Pad(CoralGate),.2f);s=Reload();
            Check(s.paid[CoralGate]>0&&s.cash>0&&s.cash+s.paid[CoralGate]==1030,"partial cash persisted");
            Stand(Pad(CoralGate),1.3f);
            Check(prompt==BeachPrompt.Materials&&!CoralOpen&&s.cash==0&&RollPrice==20,"short rolls prompt");
            var saved=Reload();
            SupplyGate(false);complete(false);complete(true);
            Check(tag=="ad_rewarded_zone_resources_unlock"&&RollsDue==3,"cancelled roll reward");
            SupplyGate(false);complete(true);complete(true);
            Check(RollsDue==0&&s.gatePaper==4,"single video grant");
            s=saved;s.gems=20;ShowPrompt(BeachPrompt.Materials);
            SupplyGate(true);Check(s.gems==0&&RollsDue==0,"gem top-up");
            s.gatePaper=1;ShowRewardedVideo=null;
            Stand(depot,1.2f);Check(s.rolls==4,"pick up four rolls");
            Stand(Pad(CoralGate),1.1f);s=Reload();
            Check(CoralOpen&&Count==9&&s.rolls==1&&s.paid[CoralGate]==0&&s.gatePaper==0&&PriceOf(CoralGate)==0,"gate committed");
            Idle(3);
            Check(prompt==BeachPrompt.Welcome&&coralRoot.position==Vector3.zero,"welcome and landing");
            DismissPrompt();Check(rocket&&offerGate==CoralGate,"gate offer");
            Watch(RewardKind.Rocket);adLeft=0;int wallet=s.cash;FinishPreview();
            Check(s.cash==wallet+4800,"correct boost");
            Check(PriceOf(CoralStart)==960&&PriceOf(15)==0&&PriceOf(16)==0&&PriceOf(CoralStaff)==0,"first unlock");
            Check(shot==Shot.Gate&&focus==routePoints[0],"first transfer tour");
            Idle(2.5f);s.cash=30000;s.rolls=0;
            Stand(Pad(CoralStart),1.5f);
            Check(Tier(6)==1&&PriceOf(15)==950&&PriceOf(CoralStaff)==990&&prompt==BeachPrompt.Loader,"seventh plot");
            HireLoader(false);Check(LoaderActive&&s.loaderNext==testNow+Day,"free boost");
            testNow+=180;SyncLoader();Check(!LoaderActive&&ege,"hired supplier retained");
            Stand(Pad(15),1.5f);Idle(3);
            Check(Bar(7)&&Tier(7)==1&&PriceOf(16)==940&&TreasureAmount==850,"bar and cash");
            Stand(Pad(16),1.5f);Idle(.1f);
            Check(Tier(8)==1&&PriceOf(CoralStart)==1050&&CalendarCash()==1300,"third plot");
            Stand(Pad(CoralStaff),1.5f);Idle(2);
            Check(coralHelper&&PriceOf(CoralWC)==980&&CandyDue(CoralStaff)==3,"staff and unlock");
            Stand(Pad(CoralWC),1.5f);Idle(5);
            Check(doors[8]&&s.rank[CoralWC]==1&&piles[CoralWcPile]!=null,"WC");
            for(int i=6;i<9;i++){
                Check(Plot(Slot(i))==i&&piles[TipPile(i)]!=null&&BeachLimits(PaperDrop(i),PaperDrop(i))==PaperDrop(i),"third geometry");
                for(int j=3*i;j<3*i+3;j++)
                    Check(BeachLimits(Job(j),Job(j))==Job(j),"reachable spot "+j);
            }
            ResetBookings();
            s.dirt[7]=7;
            for(int k=0;k<1200&&s.dirt[7]>0;k++)Staff(.033f,coralHelper,2,ref coralJob,ref coralTime);
            Check(s.dirt[7]==0,"third cleaner");
            s.recycling=new RecyclingState();
            Check(recyclingIcons&&recyclingIcons.bag&&recyclingIcons.machine&&recyclingIcons.reward,"recycling art");
            for(int i=0;i<5;i++)TidyBeach(6);
            Check(FirstBagZone()<0,"no early pointer");
            TidyBeach(6);s=Reload();
            Vector2 firstBag=WasteSpot(2);
            Check(FirstBagZone()==2&&CurrentTask().point==firstBag&&Mathf.Approximately(TipFactor(2),.8f),"first bag pointer after reload");
            s.rolls=1;RecycleStep(firstBag,true,3);s.rolls=0;
            s.holdingTowel=true;RecycleStep(firstBag,true,3);s.holdingTowel=false;
            s.trip.carry=true;RecycleStep(firstBag,true,3);s.trip.carry=false;
            Check(Waste.held==0&&picking==-1,"occupied hands");
            RecycleStep(firstBag,true,1.2f);
            Check(picking==2&&bagTime>1&&Waste.held==0,"pickup progress");
            RecycleStep(firstBag,false,.1f);
            Check(picking==-1&&bagTime==0,"movement resets pickup");
            Stand(firstBag,1.9f);Check(Waste.held==0&&picking==2,"remain still for two seconds");
            Stand(firstBag,.17f);s=Reload();
            Check(Waste.held==1&&Waste.ready[2]==testNow+420&&TipFactor(2)==1,"bag collected");
            Check(FirstBagZone()<0&&CurrentTask().point==RecycleDrop&&picking<0,"machine pointer after reload");
            Check(GuideWaypoint(firstBag,RecycleDrop).y<Seam+Span&&GuideWaypoint(new(0,27),RecycleDrop).y<Seam,"return south through two gates");
            Check(GuideWaypoint(new(0,6),RecycleDrop).y<-.8f&&GuideWaypoint(new(-8,-3),RecycleDrop)==RecycleDrop,"machine entrance");
            Stand(RecycleDrop,.12f);s=Reload();
            Check(Waste.held==0&&Waste.queued==1&&Waste.due==testNow+5&&FirstBagZone()<0,"queued once");
            testNow+=4;ProcessBags();Check(Waste.cash==0,"processing");
            testNow++;s=Reload();ProcessBags();s=Reload();
            Check(Waste.cash==756&&Waste.gems==1&&CurrentTask().point==RecycleCash,"reward after offline processing");
            int money=s.cash,diamonds=s.gems;
            Stand(RecycleCash,.12f);
            Check(prompt==BeachPrompt.Recycling&&Waste.cycles==1,"show first reward lesson");
            DismissPrompt();s=Reload();RecycleStep(RecycleCash,true,.1f);
            Check(s.cash==money+756&&s.gems==diamonds+1&&prompt==BeachPrompt.None,"pay once");
            for(int i=0;i<18;i++)TidyBeach(0);
            Check(Waste.count[0]==3&&FirstBagZone()<0,"no tutorial replay");
            for(int i=0;i<3;i++)RecycleStep(WasteSpot(0),true,2.01f);
            RecycleStep(RecycleDrop,true,.1f);testNow+=299;ProcessBags();
            Check(Waste.cash==0&&Waste.queued==3,"five minute batch");
            testNow++;ProcessBags();
            Check(Waste.cash==1408&&BatchSize==3&&CurrentTask().point==RecycleCash,"repeat processing");
            RecycleStep(RecycleCash,true,.1f);
            Check(prompt==BeachPrompt.None&&s.cash==money+756+1408,"repeat payout without lesson");
            Check(BeachLimits(RecycleDrop,RecycleDrop)==RecycleDrop,"recycle accessible");
            Debug.Log("RECYCLING PASS first marker, occupied hands, interrupted pickup, delivery, save states, offline payout, one tutorial and repeat batch");
            Debug.Log("ZONE PASS gate, deposits, callbacks, rate, loader, nine plots, WC, staff and recycling");
            ResetBookings();
            s.bathing[8]=1;s.stock[8]=0;RestoreCabin(8);
            var visitor=trips[^1];
            for(int frame=0;frame<3000&&s.stock[8]==0;frame++)TickSupplier(1f/30);
            Check(s.stock[8]>0&&AtPaperDrop(ege.Position,8),"Ege delivers to far WC");
            int startCash=s.coralCash;
            ShowPrompt(BeachPrompt.Loader);s.gems=30;HireLoader(true);
            Check(LoaderActive&&s.gems==0,"paid Ege");
            for(int frame=0;frame<600&&visitor.stage!=14;frame++)VisitCabin(visitor,GuestWalkSpeed,1f/30);
            Check(s.coralCash==startCash+2*cast.economy.toiletUseReward&&visitor.stage==14,"boosted WC payment");
            ResetBookings();
            for(int level=2;level<=3;level++)for(int plot=6;plot<9;plot++){
                int slot=Slot(plot);
                Check(PriceOf(slot)>0,"unlock order "+plot+" "+level);
                player.Place(Pad(slot),Vector2.up);
                Invest(-1,.01f);
                for(int frame=0;frame<45&&s.pendingDesign==0;frame++)Invest(slot,1f/30);
                Check(s.pendingDesign==plot+1,"design picker");
                designAge=2;
                PreviewStyle(plot==8?0:1);ConfirmStyle();
                Check(Tier(plot)==level&&Reload().rank[slot]==level,"committed design");
            }
            Check(LoaderActive&&PriceOf(Supplier)==0,"no hire during boost");
            testNow+=180;SyncLoader();
            Check(PriceOf(Supplier)>0&&CandyDue(Supplier)==5&&HasCrown(6)&&HasCrown(7)&&HasCrown(8),"premium and worker ranks");
            crownPlot=8;ApplyCrown(8);
            Check(!HasCrown(8)&&s.styles[8]==2,"coral premium");
            for(int plot=6;plot<9;plot++){
                s.bookings[plot]=Band(Tier(plot),s.styles[plot])+1;
                occupied[plot]=true;
                trips.Add(new Trip{guest=Guest(Line(0)),plot=plot});
            }
            for(int frame=0;frame<780&&!trips.TrueForAll(t=>t.stage==4);frame++)TickGuests(1f/30);
            Check(trips.Count==3&&trips.TrueForAll(t=>t.stage==4)&&serviceAt[7]!=null,"simultaneous arrivals");
            player.Place(new(4.6f,44.6f),Vector2.up);
            Debug.Log("CORAL PASS Ege, double WC, upgrades, premium and three simultaneous arrivals");
        }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        if(passed){
            // Let the real animation graphs settle after the accelerated approach.
            yield return new WaitForSeconds(1.65f);
            foreach(var trip in trips)trip.time=cast.economy.roomBusyTime*.75f;
            serviceAt[7].Advance();
            yield return null;yield return null;
            Snapshot("holiday-zone",new(0,45.4f),48,width:1830,height:780);
            Snapshot("holiday-zone-loungers",new(11.2f,48.5f),48,width:1280,height:810);
            Snapshot("holiday-zone-bar",sites[7],27,width:1024,height:768);
            Snapshot("holiday-zone-recycle",RecycleMachine,28);
            try{
                foreach(var trip in trips)trip.time=cast.economy.roomBusyTime;
                TickGuests(1f/30);
                for(int i=6;i<9;i++)Check(!occupied[i]&&s.dirt[i]==7&&s.tips[i]>0,"checkout "+i);
                Check(serviceAt[7]==null,"Rio finishes service");
                Debug.Log("CHECKOUT PASS Mercan guests, three tips and nine cleanup tasks");
            }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        }
        if(passed)try{
            ResetBookings();
            s=Reload();
            Check(OpenZones==3&&s.trip.delivered==0&&!ReadyForBag&&shuttle&&luggage,"station restored");
            Check(!TravelContact(TravelTarget)&&!s.trip.carry,"level alone cannot claim");
            s.cash=500000;s.candy=100;s.skill=1;s.rolls=0;
            // The first three complete wings earn 33 + 35 + 35. From here use
            // only the awards actually paid by the unfolding building graph.
            s.claimed=3;s.stars=103;s.pendingLevel=0;
            int[] threshold={85,115,145,180,240},costs={1760,2620,3550,4660,5990},paper={4,7,11,15,0};
            void Buy(int slot){
                player.Place(Pad(slot),Vector2.up);
                Invest(-1,.02f);
                for(int n=0;n<70&&PriceOf(slot)>0&&s.pendingDesign==0&&leftPad!=slot;n++)Invest(slot,.034f);
                if(s.pendingDesign!=0){designAge=2;ConfirmStyle();}
                if(s.pendingLevel>0){revealAge=2;starLeft=0;Claim(false);flightLeft=0;}
                tourLeft=0;shot=Shot.Player;
            }
            Check(BeachLimits(new(0,54),new(0,55)).y==54.7f,"no early boarding");
            for(int k=0;k<5;k++){
                int gate=NextGate;
                int actualStars=s.stars,actualLevel=s.claimed;
                Check(actualStars>=threshold[k]&&actualLevel==k+3,"natural gate progression "+k+" stars="+actualStars+" level="+actualLevel);
                s.claimed=k+2;s.stars=threshold[k]-1;
                Check(PriceOf(gate)==0&&s.trip.delivered==k&&!ReadyForBag,"previous level "+k);
                s.stars=actualStars;s.claimed=actualLevel;
                Check(PriceOf(gate)==costs[k]&&RollsDue==paper[k]&&!ReadyForBag,"receipt "+k);
                int money=s.cash;
                if(k==4){
                    player.Place(Pad(gate),Vector2.up);
                    Invest(-1,.01f);Invest(gate,.43f);s=Reload();
                    Check(s.paid[gate]>0&&s.paid[gate]+s.cash==money&&!ReadyForBag,"ticket payment saved");
                }
                for(int n=0;n<6&&PriceOf(gate)>0;n++){
                    s.rolls=Mathf.Min(CarryLimit,RollsDue);
                    Buy(gate);s=Reload();
                    if(prompt==BeachPrompt.Materials)DismissPrompt();
                }
                Check(ReadyForBag&&s.cash==money-costs[k]&&s.rank[gate]==1&&s.paid[gate]==0,"full price "+k);
                var spot=TravelTarget;
                Check(BeachLimits(spot,spot)==spot,"pickup reachable "+spot);
                s.rolls=1;TravelContact(spot);s.rolls=0;s.holdingTowel=true;TravelContact(spot);s.holdingTowel=false;
                Waste.held=1;TravelContact(spot);Waste.held=0;
                Check(!s.trip.carry,"full hands "+k);
                if(k==4){
                    Book.noAds=true;nextBreak=0;TransferBreak();
                    Check(reward==RewardKind.None,"ad-free travel");
                    Book.noAds=Book.premium=false;Book.adFreeUntil=0;
                }
                player.Place(spot,Vector2.up);TravelContact(spot);s=Reload();
                if(k==4){
                    Check(reward==RewardKind.Transfer&&adLeft==5,"final pickup preview");
                    adLeft=0;FinishPreview();TransferBreak();
                    Check(reward==RewardKind.None,"travel cooldown");
                }
                Check(s.trip.carry&&TravelTarget==LoadPoint&&luggage.parent==player.transform,"picked "+k);
                luggage.gameObject.SetActive(false);Destroy(luggage.gameObject);luggage=null;ResetLuggage();
                Check(luggage.parent==player.transform&&s.trip.carry,"restore held");
                Vector2 WalkRoute(Vector2 from,Vector2 dest){
                    for(int n=0;n<650&&Vector2.Distance(from,dest)>.001f;n++)
                        from=BeachLimits(from,Vector2.MoveTowards(from,dest,.1f));
                    Check(Vector2.Distance(from,dest)<.01f,"disconnected route "+from+" to "+dest);
                    return from;
                }
                var at=spot;
                if(k<4){
                    if(k>=2)at=WalkRoute(at,Junction(Aisle(k+1)));
                    at=WalkRoute(at,Junction(0));
                }
                WalkRoute(at,LoadPoint);
                player.Place(LoadPoint,Vector2.up);AnimateStation(.5f);
                Check(doorSlide==1,"station doors");
                TravelContact(LoadPoint);TravelContact(LoadPoint);s=Reload();
                Check(!s.trip.carry&&s.trip.delivered==k+1&&thrown,"delivery once "+k);
                AnimateStation(.25f);Check(thrown.position.y>3,"luggage arc");
                AnimateStation(.32f);Check(!thrown&&loaded[k].parent==rack[k],"baggage rack "+k);
                if(k==4)break;
                int z=k+3;
                Check(OpenZones==z+1&&Count==3*OpenZones,"new coast "+z);
                for(int i=z*3;i<z*3+3;i++){
                    Check(Plot(Slot(i))==i&&PriceOf(Slot(i))>0,"new slot "+i);
                    Buy(Slot(i));Check(Tier(i)==1&&buildings[Slot(i)],"build "+i);
                }
                Buy(WC(z)-1);Buy(WC(z));
                Check(wingHelp[k]&&doors[z*3]&&s.rank[WC(z)]==1,"wing service "+z);
                for(int rank=2;rank<=3;rank++)for(int i=z*3;i<z*3+3;i++){
                    Check(PriceOf(Slot(i))>0,"wing upgrade lock "+i);
                    Buy(Slot(i));Check(Tier(i)==rank,"wing tier "+i);
                }
                Check(s.stars>=threshold[k+1],"earn following gate "+s.stars);
            }
            Check(!TravelContact(BoardPoint)&&!departing,"wait after final item");
            AnimateStation(1);
            Check(s.trip.delivered==5&&TravelTarget==BoardPoint&&BeachLimits(LoadPoint,BoardPoint)==BoardPoint,"boarding lane");
            player.Place(LoadPoint,Vector2.up);Frame(1);
            Snapshot("holiday-transfer",new(0,54.6f),31,width:1312,height:910);
            Check(s.stars==243,"all 21 plots and seven WCs should yield 243 stars, got "+s.stars);
            Debug.Log("ROUTE PASS earned 103 to "+s.stars+" stars from four wings, with no star grants");
            resortBalance=s.cash;
            int originalCash=s.cash,originalTokens=s.tokens,originalGems=s.gems;
            player.Place(BoardPoint,Vector2.up);
            Check(TravelContact(BoardPoint)&&departing&&s.trip.finished,"depart");
            TripFrame(Vector2.zero,.7f);Frame(.7f);
            Check(!player.gameObject.activeSelf&&shuttle.localPosition==vanOrigin,"board and close");
            TripFrame(Vector2.zero,1.6f);Frame(.1f);
            Check(shuttle.localPosition.x>vanOrigin.x+6,"shuttle drives");
            TripFrame(Vector2.zero,5.5f);Frame(.1f);
            Check(s.trip.away&&s.trip.islandCash==200&&player.gameObject.activeSelf&&!departing,"island entry");
            s=Reload();Check(s.trip.away&&s.cash==originalCash&&s.tokens==originalTokens&&s.gems==originalGems,"shared wallet");
            TripFrame(Vector2.zero,4);Frame(.1f);
        }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        yield return null;yield return null;
        if(passed)try{
            Snapshot("holiday-arrival");
            Snapshot("holiday-arrival-wide",new(70,1),42,width:1280,height:846);
            s.trip.welcomed=true;TripFrame(Vector2.right,.25f);Check(player.Position.x>70,"walk on island");
            ReturnToBeach();s=Reload();
            Check(!OnTour&&s.trip.delivered==5&&s.trip.finished&&s.cash==resortBalance&&Count==21,"return to resort");
            Debug.Log("TRANSFER PASS five gates, prices, roll trips, locks, full hands, reload, five throws, boarding, travel, return and 21 plots");
        }catch(System.Exception ex){Debug.LogException(ex);passed=false;}
        SessionState.SetInt("SunnyBeach.exit",passed?0:1);EditorApplication.ExitPlaymode();
    }
}
}
#endif
