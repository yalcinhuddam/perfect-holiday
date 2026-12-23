using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    [System.Serializable] sealed class Journey {
        public int delivered;
        public bool carry,finished,away,welcomed,inTransit;
        public int islandCash=200;
    }
    static readonly Vector2 LoadPoint=Hotel(-7.28f,-53.35f),BoardPoint=Hotel(-7.3f,-55.75f);
    static readonly string[] travelNames={"Plaj çantası","Soğutucu","Flamingo simidi","Valiz","Şemsiye"};
    Transform thrown;
    Vector3 throwStart;
    Quaternion throwRot;
    float flight,doorSlide,lastDrop=10,departTime,islandAge;
    bool departing;
    float nextBreak;
    public event System.Action<string> TransferAdOpportunity;
    void TransferBreak(){
        const string key="ad_interstitial_up";
        if(Book.noAds||Book.premium||RewardNow<Book.adFreeUntil||Time.realtimeSinceStartup<nextBreak||
           e.ads==null||!System.Array.Exists(e.ads,a=>a.place==key&&a.status!="off"))return;
        if(TransferAdOpportunity!=null)TransferAdOpportunity(key);
        else if(Application.isEditor){reward=RewardKind.Transfer;adLeft=5;held=false;}
        nextBreak=Time.realtimeSinceStartup+e.smart.skip_after_interstitial;
    }
    Vector2 boardFrom;
    Vector3 camFrom;
    Quaternion camRot;
    float startLens;
    bool OnTour=>departing||s.trip.away;
    Vector2 TravelTarget=>s.trip.delivered==5?BoardPoint:s.trip.carry?LoadPoint:routePoints[s.trip.delivered];
    bool ReadyForBag=>s.trip.delivered<5&&OpenZones>=Min(7,4+s.trip.delivered)&&(s.trip.delivered!=4||s.rank[Ticket]>0);
    bool HandsFree=>s.rolls==0&&!s.holdingTowel&&Waste.held==0&&!s.trip.carry;
    readonly Transform[] loaded=new Transform[5];
    void ResetLuggage(){
        var t=s.trip;
        t.delivered=Clamp(t.delivered,0,5);
        if(t.delivered==5)t.carry=false;
        for(int i=0;i<t.delivered;i++)if(!loaded[i])loaded[i]=BagModel(rack[i],i);
        if(t.delivered==5){VanDoors(1);return;}
        if(!luggage)luggage=BagModel(transform,t.delivered);
        if(t.carry){luggage.SetParent(player.transform,false);PoseLuggage();}
        else luggage.position=V(TravelTarget,.64f);
    }
    void PoseLuggage(){
        if(!luggage||!s.trip.carry)return;
        luggage.gameObject.SetActive(!playerAtDesk&&!OnTour);
        var local=player.transform.InverseTransformPoint((leftPalm.position+rightPalm.position)*.5f);
        luggage.localPosition=P(0,Clamp(local.y+.12f,.83f,1.08f),Max(.56f,local.z+.08f));
        luggage.localRotation=Quaternion.identity;
    }
    void VanDoors(float t){
        vanDoors[0].localRotation=Rot(0,120*t);
        vanDoors[1].localRotation=Rot(0,-120*t);
    }
    void ShowTravelPoint(){
        if(!CoralOpen||departing||s.trip.away)return;
        Tour(Shot.Gate,TravelTarget,2.3f);
        route=TravelTarget;guideUntil=Time.time+12;held=false;
    }
    bool TravelContact(Vector2 p){
        var t=s.trip;
        if(t.delivered==5){
            if(!Near(p,BoardPoint,1.02f)||lastDrop<=1.25f||s.rank[Ticket]==0||BeachLevel!=8||departing)return false;
            t.finished=t.inTransit=true;departing=true;held=false;
            boardFrom=p;camFrom=lens.transform.position;camRot=lens.transform.rotation;startLens=lens.fieldOfView;
            departTime=0;Flush();return true;
        }
        if(!luggage||!Near(p,TravelTarget,1.25f))return false;
        if(!t.carry){
            if(!ReadyForBag||!HandsFree)return false;
            t.carry=true;player.Carry(true);
            luggage.SetParent(player.transform,false);PoseLuggage();
        }else{
            int slot=t.delivered++;
            t.carry=false;player.Carry(false);
            thrown=loaded[slot]=luggage;luggage=null;flight=0;
            throwStart=thrown.position;throwRot=thrown.rotation;
            thrown.SetParent(null,true);
            if(t.delivered==5)lastDrop=0;
            else ResetLuggage();
        }
        guideUntil=0;Ping(cast.finish);Flush();
        if(t.carry&&t.delivered==4)TransferBreak();
        return false;
    }
    void AnimateStation(float dt){
        if(luggage&&!s.trip.carry)luggage.Rotate(0,65*dt,0);
        bool near=Near(player.Position,Hotel(-7.3f,-52.42f),3.9f);
        doorSlide=MoveTowards(doorSlide,near?1:0,2.4f*dt);
        float width=SmoothStep(2.175f,3.85f,doorSlide);
        for(int k=0;k<2;k++)stationDoors[k].localPosition=P((k*2-1)*width,0,52.42f);
        if(thrown){
            flight=Min(1,flight+dt*1.9f);
            var dest=rack[s.trip.delivered-1];
            thrown.position=Vector3.Lerp(throwStart,dest.position,flight)+Vector3.up*(2.1f*Sin(PI*flight));
            thrown.rotation=Quaternion.Slerp(throwRot,dest.rotation,flight);
            thrown.localScale=Vector3.one*Lerp(PlayerScale,1,flight);
            if(flight>=1){thrown.SetParent(dest,false);thrown.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);thrown=null;}
        }
        if(s.trip.delivered==5){
            lastDrop+=dt;float u=Clamp01((lastDrop-.35f)/.15f);
            VanDoors(1-(1-u)*(1-u));
        }
    }
    bool TripFrame(Vector2 movement,float dt){
        if(!CoralOpen)return false;
        if(s.trip.away){
            islandAge+=dt;
            if(s.trip.welcomed&&!islandMap){
                var p=player.Position+movement*(PlayerWalkSpeed*dt);
                p.x=Clamp(p.x,63,77);p.y=Clamp(p.y,-3,4);
                p=Avoid(p,new(70,2.5f),new(2.35f,1.12f));
                p=Avoid(p,new(70,3.56f),new(.86f,.63f));
                foreach(int side in IslandSides)p=Avoid(p,new(70+4.7f*side,-2.6f),new(.78f,.72f));
                player.Move(p,movement);
            }
            return true;
        }
        if(!departing){
            if(!Modal)AnimateStation(dt);
            return false;
        }
        departTime+=dt;
        float t=departTime;
        if(t<.6f)player.Move(Vector2.Lerp(boardFrom,new(0,vanOrigin.z),t/.6f),Vector2.up);
        else player.gameObject.SetActive(false);
        VanDoors(Pow(1-Clamp01((t-.55f)/.15f),2));
        barrier.localRotation=Rot(-90*(1-Pow(1-Clamp01((t-.5f)/.6f),3)));
        float pulse=Sin(PI*Clamp01((t-.58f)/.35f));
        shuttle.localScale=Vector3.one+P(.05f,-.08f,.05f)*pulse;
        float travel=32*Pow(Clamp01((t-1.1f)/2.5f),2);
        shuttle.localPosition=vanOrigin+Vector3.right*travel;
        foreach(var rim in rims)rim.localRotation=Rot(0,0,-travel/.49f*Rad2Deg);
        if(t>=7.7f){EnterIsland();Flush();}
        return true;
    }
    void TravelCamera(){
        if(departing){
            float u=SmoothStep(0,1,departTime/1.32f);
            var rotation=Rot(28.6f,-12);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(camFrom,vanOrigin+P(0,1.46f,0)-rotation*Vector3.forward*15.4f,u),
                Quaternion.Slerp(camRot,rotation,u));
            lens.fieldOfView=Lerp(startLens,48,u);return;
        }
        float tour=s.trip.welcomed?0:SmoothStep(0,1,(islandAge-.45f)/1.05f)-SmoothStep(0,1,(islandAge-2.32f)/1.28f);
        camCenter=Vector2.Lerp(player.Position,new Vector2(73,2),tour);
        lens.transform.rotation=Rot(46,22*tour);
        lens.fieldOfView=49;
        lens.transform.position=V(camCenter,1)-lens.transform.forward*(19-4*tour);
    }
    static readonly int[] IslandSides={-1,1};
    Transform island;
    bool islandMap;
    Quaternion beachAngle;
    void EnterIsland(){
        departing=false;s.trip.inTransit=false;s.trip.away=true;held=false;islandAge=0;islandMap=false;guideUntil=0;
        beachAngle=lens.transform.rotation;
        if(departTime>0)beachAngle=camRot;
        player.gameObject.SetActive(true);
        player.Place(new(70,-2),Vector2.up);
        if(!island)BuildIsland();
        TravelCamera();
    }
    void ReturnToBeach(){
        s.trip.away=false;s.trip.welcomed=true;islandMap=false;held=false;departTime=0;
        lens.transform.rotation=beachAngle;
        shuttle.localPosition=vanOrigin;shuttle.localScale=Vector3.one;
        barrier.localRotation=Quaternion.identity;VanDoors(1);
        player.Place(new(0,50.96f),Vector2.down);
        camCenter=player.Position;shot=prior=Shot.Player;tourLeft=0;
        Flush();Frame(1);
    }
    void BuildIsland(){
        island=Node(transform,"Turkuaz Ada • karşılama",P(70,0,0));
        var f=new Forms();
        f.B(0,-.29f,0,19,.46f,13,Wood,.96f);
        for(int i=-16;i<=16;i++)
            f.B(i*.544f,-.065f,0,.539f,.13f,12.35f,i%2==0?"ffcb84":"efb970",.048f);
        var host=Actor(Resources.Load<GameObject>("Maya"),new(70,3.56f),HotelActor.Role.Guest);
        host.transform.rotation=Rot(0,180);
        host.transform.position+=Vector3.up*.29f;
        host.transform.SetParent(island,true);
        f.B(0,.14f,3.56f,1.49f,.28f,.9f,Wood,.14f);
        f.B(0,.72f,2.5f,4.18f,1.44f,1.58f,SeaGreen,.38f);
        f.B(.96f,1.61f,2.47f,.72f,.18f,.52f,DarkGlass);
        f.Block(P(1,1.94f,2.61f),P(.72f,.48f,.11f),Navy,.05f,Rot(-10));
        f.Ball(P(-1.27f,1.59f,2.4f),P(.246f,.185f,.246f),Gold);
        f.Disc(-1.27f,1.78f,2.4f,.077f,.085f,Sun);
        for(int k=-3;k<=3;k++)f.B(k*.55f,.8f,1.72f,.037f,.99f,.06f,"00a89b");
        f.B(0,1.44f,2.5f,4.48f,.16f,1.78f,Cream,.48f);
        f.B(0,.31f,2.5f,4.24f,.16f,1.61f,Sun,.33f);
        Flower(f,P(0,.91f,1.7f),.43f);
        for(int i=-1;i<=1;i+=2){
            f.Disc(i*1.86f,1.99f,5.26f,.091f,4.02f,Oak);
            CoconutPalm(island,i*5.84f,4.93f,4.6f);
            f.Disc(4.7f*i,.22f,-2.6f,.39f,.55f,Oak);
            f.Disc(4.7f*i,.53f,-2.6f,.61f,.19f,Honey);
            Flower(f,P(i*4.7f,.76f,-2.6f),.34f);
            for(int n=-4;n<=4;n++){
                f.Disc(n*2,.47f,5.9f*i,.147f,1.25f,Wood);
                f.Disc(n*2,1.12f,5.9f*i,.167f,.1f,Cream);
                if(n!=4)f.Rod(P(n*2,.91f,5.9f*i),P(n*2+2,.91f,5.9f*i),.044f,Cream);
            }
            CoconutPalm(island,i*8f,-4.9f,3.7f);
            f.Ring(P(i*5,.14f,4.3f),.65f,.16f,Coral,Rot(0,15),Cream);
            Star(f,P(i*4.8f,.05f,-2),i);
        }
        for(int i=-4;i<=4;i++){
            f.Block(P(i*.56f,4.13f,5.26f),P(.566f,.16f,2.45f),i%2==0?Coral:Ice,.063f,Rot(-12));
            f.B(i*.56f,3.76f,4.07f,.566f,.36f,.105f,i%2==0?Coral:Ice);
        }
        Finish(f,island);
        Shadow(island,P(.15f,.04f,2.27f),5.57f,2.67f);
    }
}
}
