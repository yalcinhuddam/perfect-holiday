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
    void Snapshot(string file){
        var tex=new RenderTexture(630,1120,24);
        var image=new Texture2D(630,1120,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        lens.targetTexture=tex;Frame(1);lens.Render();RenderTexture.active=tex;
        image.ReadPixels(new Rect(0,0,630,1120),0,0);image.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,file+".png"),image.EncodeToPNG());
        Debug.Log("HOLIDAY snapshot "+Application.temporaryCachePath+"/"+file+".png");
        lens.targetTexture=null;RenderTexture.active=old;tex.Release();Destroy(tex);Destroy(image);
    }
    void Stand(Vector2 p,float seconds){
        player.Move(p,Vector2.zero);
        for(int n=0;n<Mathf.CeilToInt(seconds*30);n++)Step(Vector2.zero,1f/30);
    }
    IEnumerator PlayCheck(){
        yield return null;yield return null;
        bool passed=false;
        void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);}
        Save Reload(){
            var copy=JsonUtility.FromJson<Save>(JsonUtility.ToJson(s));copy.Upgrade();return copy;
        }
        void Idle(float time){Stand(new(0,-1.5f),time);Frame(1);}
        try{
            var old=new Save{award=true,cash=804,stars=33,tokens=5,rank=new[]{3,3,3,2,1,1},paid=new int[6]};
            old.Upgrade();old.Upgrade();
            Check(old.claimed==1&&old.pendingLevel==0&&old.cash==804&&old.tokens==5&&old.rank[5]==1&&old.rank.Length==12&&old.muted,"migration");
            Check(launch&&sailing==Sailing.Inbound&&aboard.Count==2&&queue.Count==2,"arrival launch");
            var firstRider=aboard[0];
            Check(lagoon.GetVector("_WestReserve")==WestReserve,"reserved shore");
            Check(Vector2.Distance(player.Position,WelcomeStart)<.01f,"spawn near moved counter");
            Check(Landed(ParadeTime+VipArc+.01f)==30&&VipWalk[^1]==VipExit[0],"fixed VIP payout and return");
            foreach(var point in VipExit)Check(Mathf.Abs(point.x)<=-SternX+.53f,"VIP stays on shore or berth");
            Check(Mathf.Approximately(lagoon.GetFloat("_ShoreExtension"),ShoreExtension),"front sand width");
            Check(Mathf.Approximately(passes.parent.position.z,CounterZ)&&Mathf.Approximately(launch.position.z,PierZ),"counter and ferry layout");
            Check(PierLimits(new(0,PierZ+1),new(0,PierZ)).y==PierZ&&
                PierLimits(new(0,PierFront+.01f),new(0,PierFront-.4f)).y==PierFront,"pier access and edge");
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
            Check(Mathf.Approximately(Cabin(1).y,-7.82f)&&Mathf.Approximately(Cabin(4).y,-5.32f),"separate WC rows");
            for(int zone=0;zone<2;zone++){
                var middle=Cabin(zone*3+1);
                Check(Mathf.Approximately(pads[WC(zone)].y-middle.y,1.77f)&&
                      Mathf.Approximately(middle.y-WcPay(zone).y,.48f),"WC pad and collection alignment");
            }
            var supplyLane=new Vector2(-3.32f,depot.y);
            var aisle=CabinPath(0,1);
            OpenRoute(supplyLane,aisle);
            OpenRoute(aisle,PaperDrop(2));
            OpenRoute(PaperDrop(2),aisle);
            OpenRoute(aisle,supplyLane);
            for(int cabin=0;cabin<3;cabin++){
                OpenRoute(new Vector2(0,PierZ),PaperDrop(cabin));
                OpenRoute(PaperDrop(cabin),new Vector2(0,PierZ));
            }
            Check(PierLimits(new(5,PierZ),new(5.2f,PierZ)).x<5.2f,"outer pier rail");
            Check(PierLimits(new(-3,SandLimit+.01f),new(-3,SandLimit-.11f)).y==SandLimit,"port shore barrier");
            Check(PierLimits(new(-3,LandingLimit-.02f),new(-3,LandingLimit+.09f)).y==LandingLimit,"port deck barrier");
            Snapshot("holiday-start");
            Check(s.cash==50&&PriceOf(1)==0&&audioFx.mute,"quiet start");
            Check(HudStage==0&&CurrentTask().point==desk,"HUD quiet start");
            Step(Vector2.right,1f/240);
            float right=player.transform.forward.x;
            Check(right>0,"turn right at 240 fps");
            Step(Vector2.left*.2f,1f/60);
            Check(player.transform.forward.x<right,"reverse with partial stick");
            Stand(desk,1.05f);
            Check(s.served==1&&Guided,"first arrival");
            Check(playerAtDesk&&passArm.upper.IsChildOf(player.transform),"player runs the desk");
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
            Check(!playerAtDesk&&passes.localPosition==ticketSlot,"release desk on exit");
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
            Stand(pads[1]+Vector2.left*(Reach(1,false)+.04f),.5f);
            Check(s.paid[1]==0&&invest<0,"outside upgrade pad");
            Stand(pads[1],.4f);Check(s.paid[1]==0,"payment threshold");
            Stand(pads[1],.03f);Idle(.2f);s=Reload();
            Check(s.paid[1]==4&&s.cash==58,"partial save");
            Check(InvestTask(1).done==4&&InvestTask(1).total==30,"HUD partial save");
            Stand(pads[1],1.1f);
            Check(s.rank[1]==1&&s.cash==32&&s.stars==2,"first plot");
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
            Stand(Tip(0),.2f);Stand(Tip(1),.2f);Stand(pads[2],1.2f);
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
            Stand(pads[3],1.2f);Idle(2);Stand(pads[4],1.2f);Idle(2);
            Check(prior==Shot.Paper,"supply camera");Idle(40);
            Check(s.completed>=5&&s.tips[2]==4,"staff");
            // One empty cabin and one waiting guest. Arrival must survive a save.
            int k=System.Array.IndexOf(inUse,true);
            if(k<0){
                k=FindCabin(0);inUse[k]=true;s.bathing[k]=1;
                trips.Add(new Trip{guest=Guest(new(0,-1.8f)),plot=0,stage=7,stall=k});
            }
            Idle(6);s=Reload();
            Check(s.bathing[k]==1&&s.wc==0&&s.stock[k]==0,"wait on empty");
            Check(CurrentTask().point==depot,"HUD wait on empty");
            Stand(depot,.7f);Check(s.rolls==3,"depot");
            var waiting=trips.Find(t=>t.stall==k&&t.stage==7);
            Check(waiting!=null&&Near(waiting.guest.Position,CabinFront(k),.04f),"guest waiting at front");
            Check(CurrentTask().point==PaperDrop(k),"guide to front");
            Stand(Cabin(k)+Vector2.up*1.32f,.2f);
            Check(s.rolls==3&&s.stock[k]==0&&s.bathing[k]==1,"no delivery behind WC");
            Stand(PaperDrop(k),.1f);
            Check(s.rolls==2&&s.stock[k]==3,"single front delivery");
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
                Stand(pads[i],2.15f);s=Reload();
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
            Stand(pads[Gate],.6f);Idle(.2f);s=Reload();
            Check(s.paid[Gate]>0&&!Expanded,"gate partial");
            Check(HudStage==1,"HUD gate partial");
            Stand(pads[Gate],1.2f);
            Check(rocket&&Expanded&&s.cash==balance+250,"bridge");
            Check(HudStage==2,"HUD bridge");
            rocket=false;Idle(2);
            Check(PriceOf(PalmStart)==380&&PriceOf(8)==0,"east locks");
            Stand(pads[PalmStart],1.2f);Idle(1);
            Check(Tier(3)==1&&PriceOf(8)==420&&s.stars==35,"east opening");
            Check(HudStage==2&&Tier(3)>0,"HUD east opening");
            Stand(desk,5.5f);
            for(int n=0;n<660&&s.dirt[3]==0;n++)Stand(new(0,-1.5f),1f/30);
            Frame(1);
            Check(s.dirt[3]==7&&s.tips[3]==2,"east service");
            Stand(pads[PalmStaff],1.2f);Idle(20);
            Check(s.dirt[3]==0&&palmHelper,"east staff");
            Stand(pads[3],1.2f);Idle(2);Stand(pads[5],1.2f);Idle(5);
            Check(clerk&&s.desk>=100,"clerk");
            Check(!playerAtDesk&&passArm.upper.IsChildOf(clerk.transform),"Maya owns the desk");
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
                Stand(pads[slot],2.1f);
                if(s.pendingDesign>0)ConfirmStyle();
                Idle(3);
                if(s.pendingLevel==2)break;
            }
            Check(s.stars>=50&&s.pendingLevel==2&&s.claimed==1,"VIP unlock level");
            Claim(false);Idle(2);
            Check(s.claimed==2&&!Modal&&s.vip.elapsed<2,"VIP unlock claim");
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

            Debug.Log("HOLIDAY PASS silent, payment, WC, visuals, camera, designs, reward, bridge, east service, staff");
            passed=true;
        }catch(System.Exception ex){Debug.LogException(ex);}
        for(int n=0;n<8;n++)yield return null;
        Snapshot("holiday-built");
        SessionState.SetInt("SunnyBeach.exit",passed?0:1);EditorApplication.ExitPlaymode();
    }
}
}
#endif
