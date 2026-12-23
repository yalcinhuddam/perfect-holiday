using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // The jetty origin is the boarding lane, the launch pivot is its open stern.
    const float CounterX=.02f, CounterZ=1.64f;
    const float PierZ=-10.28f, SternX=-5.645f, Offshore=19f;
    const float ReturnZ=PierZ+1.33f, PierFront=PierZ-2.04f;
    const float SandLimit=-6.5f, LandingLimit=PierZ+1.52f, PierWidth=1.65f;
    const float PierNeck=PierZ+3.13f;
    static Vector2 WelcomeStart=>Hotel(-7.1f,-4.96f);
    const int LineCapacity=3, Seats=2;
    int OpenSeats=>LineCapacity*Lanes-queue.Count-counters[1].waiting.Count-landing.Count;
    int nextLine;
    enum Sailing { Inbound, Landing, Moored, Boarding, Outbound }
    Sailing sailing;
    Transform launch,foam;
    readonly List<HotelActor> aboard=new(Seats), landing=new(Seats), returning=new();
    float sailTime,harbourTime,pierIntro;
    int boarding;
    void Pier(Transform ground){
        var kit=Instantiate(Resources.Load<GameObject>("ArrivalPier"),ground,false);
        kit.transform.localPosition=P(0,0,PierZ);
        var deck=kit.transform.Find("Level1");
        launch=deck.Find("Launch");
        foam=deck.Find("Wake");
        var contacts=new Contacts();
        contacts.Add(P(0,-.29f,-.77f),15,6.4f);
        contacts.Build(this,deck);
        Shadow(launch,P(-2.42f,-.341f,0),7.1f,3.85f);
    }
    // Each active lane starts with two waiting and one arriving by boat.
    void StartFerry(){
        for(int i=0;i<Lanes;i++)for(int k=0;k<2;k++)counters[i].waiting.Add(Guest(Line(k,i)));
        StartCrossing();
        sailTime=.726f;
        if(s.served==0)pierIntro=4.27f;
        PositionLaunch();
    }
    void StartCrossing(){
        sailing=Sailing.Inbound;sailTime=0;
        int count=Min(Seats,OpenSeats);
        for(int i=0;i<count;i++){
            var rider=Guest(new Vector2(SternX-Offshore,PierZ));
            rider.transform.rotation=Rot(0,90);
            aboard.Add(rider);
        }
    }
    static Vector2 Berth(int i)=>new(SternX-.52f-1.135f*i,PierZ);
    void PositionLaunch(){
        bool moving=sailing==Sailing.Inbound||sailing==Sailing.Outbound;
        float u=sailing==Sailing.Inbound?1-sailTime:sailing==Sailing.Outbound?sailTime:0;
        float offset=Offshore*SmoothStep(0,1,u);
        float bob=.023f*Sin(harbourTime*2.51f);
        launch.localPosition=P(SternX-offset,bob,0);
        launch.localRotation=Rot(.68f*Sin(harbourTime*2),0,.51f*Sin(harbourTime*2.51f));
        foam.gameObject.SetActive(moving&&u>.045f);
        if(foam.gameObject.activeSelf){
            foam.localPosition=P(SternX-offset,-.292f,0);
            foam.localScale=P(1,1,.83f+.183f*Min(1,u*8)+.038f*Sin(harbourTime*19));
        }
        for(int i=0;i<aboard.Count;i++){
            int seat=sailing==Sailing.Inbound?i:Seats-1-i;
            var rider=aboard[i];
            rider.Place(Berth(seat)-Vector2.right*offset,sailing==Sailing.Inbound?Vector2.right:Vector2.down);
            rider.transform.position=launch.TransformPoint(P(Berth(seat).x-SternX,.079f,0));
        }
    }
    void TickPier(float dt){
        harbourTime+=dt;
        if(pierIntro>0){
            bool moved=(player.Position-WelcomeStart).sqrMagnitude>.003f;
            pierIntro=Max(0,pierIntro-dt*(moved?5:1));
        }
        for(int lane=0;lane<Lanes;lane++){
            var line=counters[lane].waiting;
            for(int q=0;q<line.Count;q++){
                var guest=line[q];
                var target=Line(q,lane);
                // Use the starboard side until the pier widens onto the beach.
                if(Lanes==2&&guest.Position.y<SandLimit)target=new(.43f,SandLimit);
                if(q>0)target.y=Max(guest.Position.y,Min(target.y,line[q-1].Position.y-2));
                var next=Vector2.MoveTowards(guest.Position,target,QueueWalkSpeed*dt);
                var direction=target-guest.Position;
                guest.Move(next,direction.sqrMagnitude>.01f?direction:Vector2.up);
            }
        }
        // Follow an L-shaped path. Join the line only after clearing the landing.
        for(int i=0;i<landing.Count;){
            var guest=landing[i];
            bool joined=Walk(guest,new Vector2(Lanes==2?.43f:Line(0).x,PierZ),GuestWalkSpeed,dt);
            if(guest.Position.x<SternX)guest.transform.position+=Vector3.up*.079f;
            if(joined){
                // Refill the lane that has vacancies; break ties in alternation.
                int a=queue.Count,b=counters[1].waiting.Count;
                int lane=Lanes==1?0:a==b?nextLine:a<b?0:1;
                counters[lane].waiting.Add(guest);
                nextLine=1-lane;
                landing.RemoveAt(i);
            }
            else i++;
        }
        // Departures wait along the rear edge, leaving the landing lane unobstructed.
        for(int i=0;i<returning.Count;i++){
            if(i==0&&sailing==Sailing.Boarding)continue;
            int place=i;
            Walk(returning[i],new Vector2(-4.46f+Min(place,3)*1.08f,ReturnZ-Min(1,place/4)*.92f),QueueWalkSpeed,dt);
        }
        switch(sailing){
            case Sailing.Inbound:
            case Sailing.Outbound:
                sailTime=Min(1,sailTime+dt/3.12f);
                if(sailTime<1)break;
                if(sailing==Sailing.Outbound){
                    foreach(var rider in aboard)Destroy(rider.gameObject);
                    aboard.Clear();
                    StartCrossing();
                }else{
                    landing.AddRange(aboard);aboard.Clear();
                    sailing=Sailing.Landing;
                }
                break;
            case Sailing.Landing:
                if(landing.Count==0||landing[^1].Position.x>-3.95f)sailing=Sailing.Moored;
                break;
            case Sailing.Moored:
                if(returning.Count>0){
                    if(returning[0].Position.x<=-4.42f){
                        boarding=returning.Count>1&&returning[1].Position.x< -3.31f?Seats:1;
                        sailing=Sailing.Boarding;
                    }
                }else if(OpenSeats>0){
                    sailing=Sailing.Outbound;sailTime=0;
                }
                break;
            case Sailing.Boarding:
                var next=returning[0];
                var goal=next.Position.x> -4.43f?new Vector2(-4.46f,ReturnZ):
                    next.Position.y>PierZ+.04f?new Vector2(-4.48f,PierZ):Berth(Seats-1-aboard.Count);
                bool arrived=Walk(next,goal,QueueWalkSpeed,dt);
                if(next.Position.x<SternX)next.transform.position+=Vector3.up*.079f;
                if(arrived&&goal.x<SternX){
                    aboard.Add(next);returning.RemoveAt(0);
                    if(--boarding==0){sailing=Sailing.Outbound;sailTime=0;}
                }
                break;
        }
        PositionLaunch();
    }
    // Keep movement continuous at the lobby, the storage wing and the zone seam.
    Vector2 BeachLimits(Vector2 old,Vector2 p){
        if(WingLimits(old,ref p))return p;
        p.y=Min(p.y,CoralOpen?51.7f:Expanded?36.7f:21.7f);
        if(CoralOpen&&old.x< -8.99f&&old.y<ZoneStart){
            p.y=Clamp(p.y,-5.93f,-.8f);p.x=Max(-17.3f,p.x);return p;
        }
        if(CoralOpen&&p.x< -8.99f&&p.y>=-5.93f&&p.y<=-.8f)return p;
        if(CoralOpen){
            if(old.y>=38.6f&&Abs(p.x)>10.6f)p.y=Max(38.6f,p.y);
            if(p.y>=38.6f){p.x=Clamp(p.x,-18,18);return p;}
        }
        if(p.y<SandLimit)return PierLimits(old,p);
        if(p.x>9.09f && DepotOpen && ((old.x>9.09f&&old.y<ZoneStart)||(p.y>=-5.93f&&p.y<=-.8f))){
            p.x=Min(p.x,17.30f);
            p.y=Clamp(p.y,-5.93f,-.8f);
            return p;
        }
        if(p.y<ZoneStart&&old.y>=ZoneStart&&(p.x< -8.99f||p.x>9.09f))p.y=ZoneStart;
        if(p.y<ZoneStart)p.x=Clamp(p.x,-8.99f,9.09f);
        else p.x=Clamp(p.x,-10.6f,10.6f);
        return p;
    }
    static Vector2 PierLimits(Vector2 old,Vector2 p){
        const float portRail=-1.12f, side=5.02f;
        if(p.y>=SandLimit)return p;
        if(p.y>=PierNeck){
            if(old.y>=SandLimit&&Abs(p.x)>PierWidth){p.y=SandLimit;return p;}
            if(old.y<PierNeck&&(p.x<portRail||p.x>PierWidth)){p.y=PierNeck-.001f;return p;}
            p.x=Clamp(p.x,old.y>=PierNeck?-PierWidth:portRail,PierWidth);
            return p;
        }
        if(old.y>=PierNeck&&p.x<portRail){p.y=PierNeck;return p;}
        if(p.x<portRail&&p.y>LandingLimit){
            if(old.y<=LandingLimit)p.y=LandingLimit;
            else p.x=portRail;
        }
        p.x=Clamp(p.x,-side,side);
        p.y=Max(p.y,PierFront);
        return p;
    }
}
}
