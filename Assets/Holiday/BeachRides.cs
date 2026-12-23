using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // The four appearances share one session-only boost. Changing zones moves
    // the offer, not a vehicle the player has already taken.
    enum Vehicle { Skate, Flamingo, Surf, Cooler }
    static readonly string[] RideTitles={"Kum Kaykayı","Flamingo","Uçan Sörf","Turbo Buzluk"};
    const float RideDuration=180f;
    float rideLeft,rideHold,rideClock,rideTravel,rideMotion,rideSteer;
    bool ridePanel,rideVisited;
    Vehicle CurrentVehicle=>(Vehicle)Clamp(BeachLevel-1,0,3);
    Vector2 RidePoint=>Expanded?Hotel(-7.35f+1.3f,-30.6f):Hotel(-4.7f,-5.65f);
    bool Riding=>rideLeft>0||Book.premium;
    bool RideReady=>Tier(1)>=2&&rideLeft<=0&&(Application.isEditor||ShowRewardedVideo!=null);
    Transform ridePad,rideModel,handlebar;
    Transform[] spinning;
    Vehicle rideType;
    Texture2D rideCard;
    Rider rider;

    void PrepareRide(){
        if(!ridePad){
            ridePad=Node(transform,"Speed offer",V(RidePoint));
            var halo=Shadow(ridePad,Vector3.up*.065f,2.21f,2.21f);
            var mat=new Material(Resources.Load<Shader>("TreasureGlow"));
            palette["Ride ring"]=mat;
            halo.GetComponent<MeshRenderer>().sharedMaterial=mat;
            Shadow(ridePad,Vector3.zero,1.61f,1.68f);
        }
        if(rideModel&&rideType==CurrentVehicle)return;
        if(rideModel){
            rideModel.gameObject.SetActive(false);
            Destroy(rideModel.gameObject);
        }
        rideType=CurrentVehicle;
        var template=Resources.Load<GameObject>("BeachRides").transform.Find(rideType.ToString());
        rideModel=Instantiate(template,transform,false);
        rideCard=Resources.Load<Texture2D>("RideCard"+((int)rideType+1));
        handlebar=rideModel.Find("Steering");
        bool jet=rideType==Vehicle.Surf;
        spinning=new Transform[jet?2:4];
        for(int i=0;i<spinning.Length;i++)spinning[i]=rideModel.Find((jet?"Jet":"Wheel")+i);
    }
    void ParkRide(){
        if(rideLeft>0)return;
        if(!RideReady){
            if(ridePad)ridePad.gameObject.SetActive(false);
            if(rideModel)rideModel.gameObject.SetActive(false);
            return;
        }
        PrepareRide();
        ridePad.gameObject.SetActive(true);
        ridePad.position=V(RidePoint);
        rideModel.gameObject.SetActive(true);
        rideModel.SetPositionAndRotation(V(RidePoint,rideType==Vehicle.Surf?.24f+.045f*Sin(rideClock*3):.034f),Rot(0,135));
        if(handlebar)handlebar.localRotation=Quaternion.identity;
        if(rideType==Vehicle.Surf)foreach(var jet in spinning)jet.localScale=P(1,1,.57f);
    }
    void CheckRide(Vector2 at,bool stopped,float dt){
        if(!RideReady||!Near(at,RidePoint,.85f)){
            rideVisited=false;rideHold=0;return;
        }
        if(!stopped||invest>=0||Modal||Guided||pause){rideHold=0;return;}
        if(rideVisited||(rideHold+=dt)<=.32f)return;
        ParkRide();
        ridePanel=rideVisited=true;held=false;designError=0;
    }
    void CloseRide(){
        if(reward!=RewardKind.None)return;
        ridePanel=false;held=false;designError=0;
    }
    void WatchRide(){
        if(!ridePanel||!RideReady||reward!=RewardKind.None)return;
        designError=0;
        RequestMovie(RewardKind.Ride,"ad_rewarded_transport_offer",StartRide);
    }
    void StartRide(){
        if(!ridePanel||reward!=RewardKind.None||rideLeft>0)return;
        CloseRide();
        ridePad.gameObject.SetActive(false);
        RefreshBook();
        rideLeft=RideDuration;
        rideSteer=rideTravel=rideMotion=0;
        StartSpray();
        Book.rides++;Flush();
    }
    void TickRide(float dt){
        rideClock=Repeat(rideClock+dt,1000);
        if(Riding)Book.drive+=Book.premium?dt:Min(dt,rideLeft);
        if(rideLeft>0){
            rideLeft=Max(0,rideLeft-dt);
            if(rideLeft==0){
                spray.Stop(true,ParticleSystemStopBehavior.StopEmitting);
                rideShade.gameObject.SetActive(false);
            }
        }
        ParkRide();
    }
    ParticleSystem spray;
    float sprayDistance;
    int spraySeed;
    Transform rideShade;
    void StartSpray(){
        if(!spray){
            spray=Node(transform,"Sand and foam",Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=spray.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=80;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            main.playOnAwake=false;
            var emission=spray.emission;emission.enabled=false;
            var shape=spray.shape;shape.enabled=false;
            var fade=spray.sizeOverLifetime;fade.enabled=true;
            fade.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var mat=new Material(Resources.Load<Shader>("RideSpray"));
            palette["Ride spray"]=mat;
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            rideShade=Shadow(transform,Vector3.zero,1.44f,2.16f);
        }
        sprayDistance=0;
        var settings=spray.main;
        settings.gravityModifier=rideType==Vehicle.Surf?.19f:.67f;
        spray.Play();
    }
    void Spray(float distance){
        if(!Mounted||distance>=1)return;
        bool jet=rideType==Vehicle.Surf;
        float width=jet?.205f:rideType==Vehicle.Skate?.326f:rideType==Vehicle.Cooler?.436f:.381f;
        float back=jet?1.071f:rideType==Vehicle.Skate?.46f:rideType==Vehicle.Cooler?.526f:.384f;
        var rotation=player.transform.rotation;
        sprayDistance+=distance;
        float step=jet?.048f:.078f;
        while(sprayDistance>=step){
            sprayDistance-=step;
            for(int i=-1;i<=1;i+=2){
                float u=Repeat(++spraySeed*.618034f,1),v=Repeat(spraySeed*.371f,1);
                float y=jet?.35f:.082f;
                var particle=new ParticleSystem.EmitParams{
                    position=player.transform.position+rotation*P(i*width,y,-back-sprayDistance),
                    velocity=rotation*P(i*(u-.25f)*.9f,jet?v*.48f:.55f+.42f*v,jet?-1.94f:-.41f),
                    startLifetime=jet?.26f:.22f,
                    startSize=(jet?.19f:.12f)*(.38f+1.24f*u),
                    startColor=jet?new Color(.32f,.96f,1,.84f):new Color(1,.82f,.42f,.88f)
                };
                spray.Emit(particle,1);
            }
        }
    }

    void RollRide(Vector2 delta,float dt){
        if(rideLeft<=0||dt<=0)return;
        float distance=delta.magnitude;
        var forward=player.transform.forward;
        float steer=distance<.0001f?0:Vector3.SignedAngle(forward,V(delta),Vector3.up);
        rideSteer=Lerp(rideSteer,Clamp(steer/55,-1,1),1-Exp(-10*dt));
        rideMotion=MoveTowards(rideMotion,Clamp01(distance/(dt*PlayerWalkSpeed*1.5f)),6*dt);
        if(distance<1)rideTravel+=distance;
        Spray(distance);
    }
    bool Mounted=>!OnTour&&rideLeft>0&&!playerAtDesk&&job<0;
    void PoseRide(){
        if(rideLeft<=0)return;
        if(rideModel.gameObject.activeSelf!=Mounted)rideModel.gameObject.SetActive(Mounted);
        rideShade.gameObject.SetActive(Mounted);
        if(!Mounted)return;
        bool jet=rideType==Vehicle.Surf;
        float bob=Sin(rideClock*3.9f);
        float lift=jet?.212f+.039f*bob:.029f;
        var basis=player.transform.rotation;
        var center=player.transform.position;
        lift+=DeckHeight(center);
        rideShade.SetPositionAndRotation(center+P(.06f,.107f,-.069f),basis*Rot(90));
        var lean=jet?Rot(-4*rideMotion+1.8f*bob,0,-12*rideSteer):Quaternion.identity;
        rideModel.SetPositionAndRotation(center+Vector3.up*lift,basis*lean);
        if(jet){
            float length=.48f+rideMotion*(.68f+.12f*Sin(rideClock*27));
            foreach(var nozzle in spinning)nozzle.localScale=P(1,1,length);
        }else{
            float radius=rideType==Vehicle.Skate?.166f:rideType==Vehicle.Flamingo?.153f:.213f;
            float angle=Repeat(rideTravel/radius,2*PI)*Rad2Deg;
            for(int i=0;i<4;i++)spinning[i].localRotation=Rot(angle,i<2?rideSteer*14:0);
        }
        if(handlebar)handlebar.localRotation=Rot(0,rideSteer*16);
        rider.Pose(this,s.rolls>0||s.holdingTowel);
    }

    void RideCounter(){
        if(rideLeft<=0)return;
        int t=CeilToInt(rideLeft);
        var badge=Box(coast.x+142,coast.y+124,134,43);
        Pill(Grow(badge,3),Milk,23);
        HudGloss(badge,HudNavy,21);
        Caption(badge,$"+%50  {t/60}:{t%60:00}",21,Yellow);
    }
    void RideOffer(float x,float y){
        Pill(new(0,0,w,h),new Color(.04f,.025f,.11f,.66f),0);
        var panel=Box(x,y+7,314,430);
        var plum=Tint("412176");
        Pill(Grow(Drop(panel,5),5),Tint("b45413"),34);
        Pill(Grow(panel,5),Yellow,34);
        HudGloss(panel,Tint("733bc2"),30);
        var title=Box(x,y-193,245,58);
        Pill(Drop(title,4),Tint("b36112"),29);
        HudGloss(title,Yellow,28);
        Caption(title,"HIZLAN",35,Color.white,3,HudNavy);
        var close=Box(x+143,y-200,45,45);
        Pill(Grow(close,3),Yellow,25);HudGloss(close,Pink,22);
        Caption(close,"X",26,Color.white,2,Tint("992124"));
        if(Tap(Grow(close,3))){CloseRide();return;}
        Caption(Box(x,y-133,275,39),RideTitles[(int)rideType],25,Milk,2,plum);
        var disc=Box(x,y-27,184,184);
        HudGloss(disc,Tint("ab77ed"),92);
        GUI.DrawTexture(Box(x,y-29,200,200),rideCard,ScaleMode.ScaleToFit);
        var duration=Box(x+91,y-76,86,38);
        Pill(Grow(duration,2),Milk,22);HudGloss(duration,Pink,20);
        Caption(duration,"3 DK",20,Color.white,1,plum);
        var info=Box(x,y+101,274,60);
        Pill(info,plum,18);
        Caption(info,"Hareket hızı  +%50",24,Milk,1,HudNavy);
        if(designError>0)Caption(Box(x,y+144,270,22),notice,15,Milk);
        var button=Box(x,y+180,260,51);
        Pill(Drop(button,4),Tint("b36112"),26);
        HudGloss(button,Yellow,25);
        Caption(button,"İZLE VE SÜR",25,HudNavy);
        if(Tap(button))WatchRide();
    }
}
}
