using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    public GameObject vipGuest;
    public AudioClip vipChime;

    // Hotel 1 IngameOfferData, VIP navigation agent and hardPricesBalance.default.
    // The arrival delay already lives in AndroidHotel.json. The third level is
    // the first observed visit in the Android recording (second level prize).
    const int VipPrice=30, VipTip=10, VipPile=9;
    const float VipStay=180, VipRate=.2f, VipSpeed=4, VipCrossing=3.12f, VipArc=.4f;
    const string VipPlacement="ad_rewarded_vip_customer";
    enum VisitPhase { Cooldown, Arriving, Waiting, Tipping, Leaving, Returning }
    [System.Serializable] sealed class VipVisit {
        public VisitPhase phase;
        public float elapsed;
        public bool introduced;
        public int served;
        public int[] tips=new int[VipSpots.Length];
    }

    // Independent starboard berth. No normal ferry seat, room, queue or rent.
    static readonly Vector2 VipBerth=new(-SternX+.52f,PierZ);
    static readonly Vector2 VipStand=new(-4.57f,-1.89f);
    static readonly Vector2 VipCircle=VipStand+new Vector2(1.05f,-.36f);
    const float VipLaneZ=CounterZ-1.50f;
    static readonly Vector2[] VipEntry={VipBerth,new(1.05f,PierZ),new(1.05f,VipLaneZ),
        new(-2.44f,VipLaneZ),new(-2.44f,-1.94f),VipStand};
    // End the paid route beside the depot. Only the walk back to the boat
    // follows the pier, so its distance cannot change the number of tips.
    static readonly Vector2[] VipWalk={VipStand,new(0,-1.68f),new(0,4.54f),
        new(0,-1.68f),new(-2.44f,-1.94f),new(-2.44f,-6.90f),new(-2.26f,-6.90f)};
    static readonly Vector2[] VipExit={VipWalk[^1],new(VipWalk[^1].x,VipLaneZ),new(-.91f,VipLaneZ),new(-.91f,PierZ),VipBerth};
    static readonly Vector2[] VipReturn={VipStand,VipWalk[4],VipWalk[5],VipWalk[^1]};
    static readonly Vector2[] VipSpots={new(-3.71f,-1.43f),new(-.45f,-1.4f),
        new(.65f,1.5f),new(-.44f,4.48f),new(-2.32f,-6.53f)};
    static float Duration(Vector2[] path){
        float length=0;
        for(int i=1;i<path.Length;i++)length+=Vector2.Distance(path[i-1],path[i]);
        return length/VipSpeed;
    }
    static readonly float EntryTime=Duration(VipEntry), ParadeTime=Duration(VipWalk), ExitTime=Duration(VipExit), ReturnTime=Duration(VipReturn);
    static Vector2 WalkPoint(Vector2[] path,float seconds){
        float left=seconds*VipSpeed;
        for(int i=1;i<path.Length;i++){
            float length=Vector2.Distance(path[i-1],path[i]);
            if(left<=length)return Vector2.Lerp(path[i-1],path[i],left/length);
            left-=length;
        }
        return path[^1];
    }
    HotelActor valentina;
    Transform vipBoat,vipRing,vipWake;
    bool vipPanel,vipInside;
    float vipHold,vipIntro,vipTour;
    bool VipWaiting=>s.vip.phase==VisitPhase.Waiting;
    bool VipInFocus=>vipTour>0;
    Vector2 VipFocus()=>Vector2.Lerp(player.Position,valentina.Position,
        SmoothStep(0,1,Min(vipTour,4.4f-vipTour)/.72f));
    void RestoreVip(){
        var v=s.vip;
        for(int i=0;i<v.tips.Length;i++)if(v.tips[i]>0)VipStack(i);
        if(v.phase!=VisitPhase.Cooldown)SpawnVip();
    }
    void SpawnVip(){
        vipBoat=Instantiate(launch,launch.parent,false);
        vipBoat.name="VIP • Valentina";
        vipWake=Instantiate(foam,foam.parent,false);
        vipWake.localRotation=Rot(0,180);
        valentina=Actor(vipGuest,VipBerth,HotelActor.Role.Guest);
        vipRing=Node(transform,"VIP • welcome",V(VipCircle,.065f));
        var ring=new Forms();
        ring.Ring(Vector3.zero,.81f,.046f,Ice);
        ring.Ring(Vector3.zero,.75f,.019f,Gold);
        Finish(ring,vipRing);
        PoseVip(true);
    }
    void PoseVip(bool instant=false){
        var v=s.vip;
        bool inbound=v.phase==VisitPhase.Arriving;
        bool outbound=v.phase==VisitPhase.Leaving;
        float travel=inbound?1-v.elapsed/VipCrossing:outbound?(v.elapsed-ExitTime)/VipCrossing:0;
        float offset=Offshore*SmoothStep(0,1,travel);
        vipBoat.localPosition=P(-SternX+offset,.023f*Sin(harbourTime*2.51f),0);
        vipBoat.localRotation=Rot(0,180,.42f*Sin(harbourTime*2));
        vipWake.gameObject.SetActive(travel>.045f);
        if(travel>.045f)vipWake.localPosition=P(-SternX+offset,-.292f,0);
        vipRing.gameObject.SetActive(VipWaiting);
        if(inbound&&v.elapsed<=VipCrossing||outbound&&v.elapsed>=ExitTime){
            valentina.Place(VipBerth+Vector2.right*offset,inbound?Vector2.left:Vector2.right);
            valentina.transform.position=vipBoat.TransformPoint(P(-.52f,.079f,0));
            return;
        }
        Vector2 point=VipStand;
        if(inbound)point=WalkPoint(VipEntry,v.elapsed-VipCrossing);
        if(v.phase==VisitPhase.Returning)point=WalkPoint(VipReturn,v.elapsed);
        if(outbound)point=WalkPoint(VipExit,v.elapsed);
        if(v.phase==VisitPhase.Tipping)point=WalkPoint(VipWalk,v.elapsed);
        var facing=VipWaiting?VipCircle-VipStand:point-valentina.Position;
        if(instant)valentina.Place(point,facing);
        else valentina.Move(point,facing.normalized);
    }

    void VipPhase(VisitPhase phase){
        var v=s.vip;
        if(VipWaiting&&route==VipCircle){route=null;guideUntil=0;}
        v.phase=phase;v.elapsed=0;
        vipInside=false;vipHold=0;
        if(phase==VisitPhase.Cooldown){
            Destroy(vipWake.gameObject);Destroy(vipBoat.gameObject);Destroy(vipRing.gameObject);Destroy(valentina.gameObject);
            vipWake=vipBoat=vipRing=null;valentina=null;
        }else if(phase==VisitPhase.Arriving){
            SpawnVip();
            vipTour=4.4f;
            if(!v.introduced){v.introduced=true;vipIntro=2.6f;}
            if(vipChime)Ping(vipChime);
            held=false;
        }else PoseVip(true);
        Flush();
    }
    bool TickVip(float dt){
        if(!vipGuest||s.claimed<2||Guided||e.vipDelay<=0)return false;
        if(vipIntro>0){vipIntro=Max(0,vipIntro-dt);return true;}
        var v=s.vip;
        var previous=v.phase;
        float before=v.elapsed;
        v.elapsed+=dt;
        vipTour=Max(0,vipTour-dt);
        switch(v.phase){
            case VisitPhase.Cooldown:
                if(v.elapsed>=e.vipDelay)VipPhase(VisitPhase.Arriving);
                break;
            case VisitPhase.Arriving:
                if(v.elapsed>=VipCrossing+EntryTime)VipPhase(VisitPhase.Waiting);
                break;
            case VisitPhase.Waiting:
                if(v.elapsed>=VipStay){
                    // Expiry skips the reward walk and returns directly via the jetty.
                    VipPhase(VisitPhase.Returning);
                }
                break;
            case VisitPhase.Returning:
                if(v.elapsed>=ReturnTime)VipPhase(VisitPhase.Leaving);
                break;
            case VisitPhase.Tipping:
                AdvanceVipTips(before,v.elapsed);
                if(v.elapsed>=ParadeTime+VipArc)VipPhase(VisitPhase.Leaving);
                break;
            case VisitPhase.Leaving:
                if(v.elapsed>=ExitTime+VipCrossing)VipPhase(VisitPhase.Cooldown);
                break;
        }
        if(valentina&&previous==v.phase)PoseVip();
        return VipInFocus||vipIntro>0;
    }
    void CheckVipZone(Vector2 pos,Vector2 input,float dt){
        if(!VipWaiting)return;
        if(!Near(pos,VipCircle,1.02f)){vipInside=false;vipHold=0;return;}
        if(vipInside||input.sqrMagnitude>.01f){vipHold=0;return;}
        vipHold+=dt;
        if(vipHold<.32f)return;
        vipPanel=vipInside=true;
        held=false;designError=0;guideUntil=0;
        ClosePacks();
    }
    void CloseVipPanel(){
        vipPanel=false;vipHold=0;held=false;designError=0;
        ClosePacks();
    }
    void RequestVipVideo(){
        if(vipPanel&&VipWaiting&&!gemShop&&reward==RewardKind.None)
            RequestMovie(RewardKind.Vip,VipPlacement,()=>AcceptVip());
    }
    void AcceptVip(bool gems=false){
        if(!vipPanel||gemShop||!VipWaiting||reward!=RewardKind.None)return;
        if(gems){
            if(s.gems<VipPrice){
                if(Application.isEditor&&e.gems!=null&&e.gems.Length>0)gemShop=true;
                else Unavailable("Yeterli elmas yok");
                return;
            }
            s.gems-=VipPrice;
        }
        s.vip.served++;
        CloseVipPanel();
        VipPhase(VisitPhase.Tipping);
        Ping(cast.unlock);
    }

    CashDisplay VipStack(int i){
        int id=VipPile+i;
        if(piles[id]==null){
            var root=Node(transform,"VIP • tips",V(VipSpots[i]));
            piles[id]=new CashDisplay(this,root,cashKit,false,id);
        }
        return piles[id];
    }
    // Use elapsed time, rather than frame count, for both emission and landing.
    // Loading mid-flight recreates the arc without crediting a second deposit.
    static int Landed(float seconds)=>FloorToInt(Clamp(seconds-VipArc,0,ParadeTime)/VipRate);
    static int Destination(int n){
        Vector2 pos=WalkPoint(VipWalk,n*VipRate);
        float best=float.MaxValue;
        int slot=0;
        for(int i=0;i<VipSpots.Length;i++){
            float distance=(pos-VipSpots[i]).sqrMagnitude;
            if(distance<best){best=distance;slot=i;}
        }
        return slot;
    }
    void AdvanceVipTips(float before,float now){
        int last=Landed(now);
        if(Landed(before)==last)return;
        for(int n=Landed(before)+1;n<=last;n++){
            int i=Destination(n);
            VipStack(i);
            s.vip.tips[i]+=VipTip;
        }
        Store();
    }
    readonly Transform[] vipBills=new Transform[3];
    void DrawVipCash(float dt){
        for(int i=0;i<VipSpots.Length;i++)piles[VipPile+i]?.Tick(s.vip.tips[i],dt);
        int count=0;
        if(s.vip.phase==VisitPhase.Tipping){
            float seconds=s.vip.elapsed;
            int last=FloorToInt(Min(seconds,ParadeTime)/VipRate);
            for(int n=Landed(seconds)+1;n<=last;n++){
                if(!vipBills[count]){
                    vipBills[count]=Instantiate(cast.banknote,transform).transform;
                    vipBills[count].localScale*=1.28f;
                }
                var bill=vipBills[count++];
                bill.gameObject.SetActive(true);
                float t=Clamp01((seconds-n*VipRate)/VipArc);
                int i=Destination(n);
                var start=V(WalkPoint(VipWalk,n*VipRate),1.64f);
                var end=VipStack(i).LaunchPoint(Min(23,s.vip.tips[i]/VipTip));
                var arc=P((n%2==0?1:-1)*(1.35f+.21f*Sin(n)),2.21f,.41f*Cos(n*2.4f))*Sin(PI*t);
                bill.SetPositionAndRotation(Vector3.Lerp(start,end,t)+arc,Rot(22*Sin(t*PI),90+360*t,n%2==0?32:-32));
            }
        }
        for(int i=count;i<vipBills.Length;i++)if(vipBills[i])vipBills[i].gameObject.SetActive(false);
    }
    void PickUpVipTips(Vector2 p){
        for(int i=0;i<VipSpots.Length;i++)
            if(s.vip.tips[i]>0&&Near(p,VipSpots[i],1.5f))Collect(ref s.vip.tips[i],VipPile+i,p);
    }
    void ReleaseVip(){
        if(vipPortrait){vipPortrait.Release();Destroy(vipPortrait);vipPortrait=null;}
    }
}
}
