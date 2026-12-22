using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {

    static void Shell(Forms f,Vector3 p,float size,Quaternion frame){
        for(int j=-2;j<=2;j++){
            var q=frame*Rot(0,0,j*27);
            f.Ball(p+q*P(0,.165f*size,0),P(.096f,.203f-.015f*Abs(j),.083f)*size,j%2==0?"ffe1a0":"ffd498",q,10,6);
        }
        f.Ball(p,P(.14f,.05f,.06f)*size,Honey);
    }
    void Welcome(Transform r){
        Shadow(r,P(.18f,0,-.13f),4.4f,2.1f);
        var model=Instantiate(Resources.Load<GameObject>("WelcomeDesk"),r,false);
        passes=model.transform.Find("Level1/Passes");
        ticketSlot=passes.localPosition;
        var contacts=new Contacts();
        contacts.Add(P(-.967f,1.149f,.182f),.584f,.545f);
        contacts.Add(P(-.534f,1.149f,-.04f),.492f,.38f);
        contacts.Add(P(.673f,1.149f,-.058f),.904f,.747f);
        contacts.Add(P(.16f,.019f,-.096f),3.94f,2.108f);
        contacts.Build(this,r);
    }
    readonly Transform[] stallLamps=new Transform[6],shelfRolls=new Transform[3];
    readonly float[] shelfTimers=new float[3];
    void InstallFacilities(Transform parent,int first){
        var kit=Resources.Load<GameObject>("BeachFacilities").transform;
        var huts=Instantiate(kit.Find("Restrooms"),parent,false);
        huts.position=V(Cabin(first+1));
        Shadow(huts,P(.16f,0,-.08f),6.37f,3.06f);
        for(int j=0;j<3;j++){
            doors[first+j]=huts.Find("Door"+j);
            stallLamps[first+j]=huts.Find("Lamp"+j);
        }
        if(first!=0)return;
        var shelf=Instantiate(kit.Find("Supply"),parent,false);
        shelf.position=V(depot);
        Shadow(shelf,P(.14f,0,-.08f),3.36f,2.04f);
        for(int j=0;j<3;j++){
            shelfRolls[j]=shelf.Find("Roll"+j);
            shelfTimers[j]=0;
        }
    }
    // Door, queue, HUD and delivery all share the same aisle on the -Z side.
    static Vector2 CabinFront(int i)=>Cabin(i)+Vector2.down*1.33f;
    static Vector2 PaperDrop(int i)=>CabinFront(i)+Vector2.down*.57f;
    static bool AtPaperDrop(Vector2 feet,int i){
        var d=feet-PaperDrop(i);
        return Abs(d.x)<=.66f&&Abs(d.y)<=.72f;
    }

    // Walk down the gap between the desk and cabins, then along the fronts.
    // Keep the through lane clear of guests waiting at individual doors.
    const int FrontStop=3;
    static Vector2 CabinPath(int i,int waypoint){
        var front=CabinFront(i);
        float side=Offset(i/3).x+1.8f;
        switch(waypoint){
            case 0:return new Vector2(side,-2.63f);
            case 1:return new Vector2(side,front.y-.89f);
            case 2:return front+Vector2.down*.89f;
            default:return front;
        }
    }
    void RestoreCabin(int i){
        bool seated=s.bathing[i]==2;
        inUse[i]=true;
        var a=Guest(seated?Cabin(i):CabinFront(i));
        ShowGear(a,false);
        a.Toilet(true,seated);
        if(seated)InsideStall(a,true);
        trips.Add(new Trip{guest=a,plot=i/3*3,stall=i,stage=seated?8:7,wcWaypoint=FrontStop,time=s.bathTime[i]});
    }
    static bool CrossThreshold(HotelActor guest,int i,bool entering,float speed,float dt){
        var front=CabinFront(i);
        bool arrived=Walk(guest,entering?Cabin(i):front,speed,dt);
        // Match the step and raised timber deck without changing the path in XZ.
        float depth=guest.Position.y-front.y;
        float height=SmoothStep(0,.39f,InverseLerp(.06f,.46f,depth))
                    -SmoothStep(0,.1f,InverseLerp(.6f,.88f,depth));
        guest.transform.position=V(guest.Position,height);
        return arrived;
    }
    void VisitCabin(Trip t,Vector2 hub,float speed,float dt){
        int i=t.stall;
        var a=t.guest;
        // Let the inward-opening door swing clear before crossing the threshold.
        const float swing=.18f;
        switch(t.stage){
            case 7:
                a.Toilet(true,false);
                if(!Walk(a,CabinPath(i,t.wcWaypoint),speed,dt))return;
                if(t.wcWaypoint<FrontStop){t.wcWaypoint++;return;}
                a.Move(CabinFront(i),Vector2.up);
                if(s.stock[i]>0){t.stage=12;t.doorTime=0;}
                return;
            case 12:
                t.doorTime+=dt;
                if(t.doorTime<swing){a.Move(CabinFront(i),Vector2.up);return;}
                if(!CrossThreshold(a,i,true,speed,dt))return;
                a.Toilet(true,true);
                InsideStall(a,true);
                s.bathing[i]=2;t.stage=8;Store();
                return;
            case 8:
                t.time+=dt;s.bathTime[i]=t.time;
                a.Move(a.Position,Vector2.up);
                if(t.time+.000001f<cast.economy.customerInToiletDuration)return;
                s.stock[i]--;s.bathing[i]=0;s.bathTime[i]=0;
                if(i<3)s.wc+=cast.economy.toiletUseReward;
                else s.palmCash+=cast.economy.toiletUseReward;
                Ping(cast.coin);
                a.Toilet(false,false);
                t.stage=13;t.doorTime=0;Store();
                return;
            case 13:
                t.doorTime+=dt;
                if(t.doorTime<swing){a.Move(a.Position,Vector2.down);return;}
                if(t.wcWaypoint==FrontStop){
                    InsideStall(a,false);
                    t.wcWaypoint=FrontStop-1;
                }
                if(!CrossThreshold(a,i,false,speed,dt))return;
                inUse[i]=false;
                ShowGear(a,true);
                t.stage=14;
                return;
            case 14:
                if(t.wcWaypoint>=0){
                    if(Walk(a,CabinPath(i,t.wcWaypoint),speed,dt))t.wcWaypoint--;
                }else if(Walk(a,hub,speed,dt))t.stage=9;
                return;
        }
    }
    // Display only. A pickup never has to wait for the shelf animation.
    void RestockDisplay(float dt){
        for(int i=0;i<3;i++){
            if(shelfTimers[i]<=0||!shelfRolls[i])continue;
            shelfTimers[i]=Max(0,shelfTimers[i]-dt);
            float t=1-InverseLerp(0,.19f,shelfTimers[i]);
            shelfRolls[i].localScale=Vector3.one*SmoothStep(.001f,1,t);
        }
    }
}
}
