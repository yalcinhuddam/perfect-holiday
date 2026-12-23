using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Hotel 1's second queue head is 1.40 m from the first, its clerk 1.61 m away.
    const float BoothPitch=1.61f, QueuePitch=1.40f, TwinWidth=.59f;
    readonly DeskLane[] counters={new(),new()};
    HotelActor clerk=>counters[0].actor;
    List<HotelActor> queue=>counters[0].waiting;
    int Lanes=>s.rank[5]>=2?2:1;
    float DeskSeconds=>cast.economy.conciergeUpgradeSpeedData[Max(0,s.rank[5]-1)].serveTime;
    bool playerAtDesk;
    static Vector2 CounterPosition=>desk+new Vector2(0,-.42f);
    void OpenDesk(){
        var maya=Resources.Load<GameObject>("Maya");
        for(int i=0;i<s.rank[5];i++){
            var lane=counters[i];
            if(!lane.root){
                var first=counters[0].root;
                Welcome(Node(first.parent,"Welcome II",P(CounterX-BoothPitch,0,CounterZ)),lane);
            }
            lane.root.localScale=P(Lanes==2?TwinWidth:1,1,1);
            if(lane.actor)continue;
            lane.actor=Actor(maya?maya:cast.clerk,desk+new Vector2(-i*BoothPitch,-.495f),HotelActor.Role.Clerk);
            lane.actor.transform.rotation=Rot(0,180);
            lane.Bind(lane.actor);
            lane.beat=i*1.47f;
        }
        playerAtDesk=false;
    }
    Vector2 AvoidCounters(Vector2 p){
        float left=CounterX-(Lanes-1)*BoothPitch;
        float width=Lanes==1?1.41f:.96f;
        p=Avoid(p,new((left+CounterX)*.5f,CounterZ),new(width+(CounterX-left)*.5f,.63f));
        if(p.y<CounterZ+.629f)return p;
        for(int i=0;i<Lanes;i++){
            float x=CounterX-i*BoothPitch;
            var wing=new Vector2(x+Sign(p.x-x)*(Lanes==1?.98f:.77f),CounterZ+.51f);
            var delta=p-wing;
            if(delta.sqrMagnitude<.58f*.58f)p=wing+delta.normalized*.58f;
        }
        return p;
    }
    void ServeCounters(bool here,float dt){
        for(int i=0;i<Lanes;i++){
            var lane=counters[i];
            // The player can take over lane 0 only. Never share progress between operators.
            bool manual=i==0&&here;
            if(manual!=lane.manual){lane.timer=0;lane.manual=manual;}
            float duration=manual?1:DeskSeconds;
            int free=Available();
            bool ready=free>=0&&lane.waiting.Count>0&&Near(lane.waiting[0].Position,Line(0,i),.2f);
            if(!ready||!manual&&!lane.actor)lane.timer=0;
            else if((lane.timer+=dt)>=duration-.000001f){
                lane.timer=0;
                Admit(free,i);
            }
            if(lane.actor)lane.actor.NextGuest(!manual&&lane.timer>duration*.72f);
        }
    }
    void PoseDesk(){
        float dt=pause||Modal||Guided||VipInFocus?0:Time.deltaTime;
        for(int i=0;i<Lanes;i++){
            var lane=counters[i];
            if(!lane.actor&&!playerAtDesk)continue;
            lane.Pose(lane.actor?lane.actor:player,dt,s.served,lane.Progress(DeskSeconds));
        }
    }
    sealed class DeskLane {
        public readonly List<HotelActor> waiting=new();
        public HotelActor actor;
        public Transform root,passes;
        public Vector3 ticketSlot;
        public float timer,beat;
        public bool manual;
        public float Progress(float duration)=>timer/(manual?1:duration);
        public BarVisit.Limb passArm;
        BarVisit.Limb keyArm;

        Transform[] stance;
        Quaternion[] standingRotations;
        Vector3 pelvis;
        void StandingPose(Animator rig){
            // The original desk clip is seated. Keep its spine, neck and head animation.
            HumanBodyBones[] joints={HumanBodyBones.Hips,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,
                HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot};
            stance=System.Array.ConvertAll(joints,rig.GetBoneTransform);
            standingRotations=System.Array.ConvertAll(stance,bone=>bone.localRotation);
            pelvis=stance[0].localPosition;
        }
        // Capture the neutral lower body once, before the first animation evaluation.
        public void Bind(HotelActor actor){
            var rig=actor.GetComponentInChildren<Animator>();
            StandingPose(rig);
            deskSpine=rig.GetBoneTransform(HumanBodyBones.Spine);
            deskHead=rig.GetBoneTransform(HumanBodyBones.Head);
            ResetDesk();
            keyArm=BarVisit.Limb.Arm(rig,false);
            passArm=BarVisit.Limb.Arm(rig,true);
        }
        // Drive the two gestures from the existing one-second check-in timer.
        float deskIdle,deskTurn,deskLean,deskWave;
        bool wasServing;
        Vector3 previousWrist,transitionWrist;
        Quaternion previousPalm,transitionPalm;
        Transform deskHead,deskSpine;
        static float DeskEase(float start,float end,float value)=>SmoothStep(0,1,InverseLerp(start,end,value));
        public void ResetDesk(){
            wasServing=false;
            deskIdle=.35f;
            deskTurn=deskLean=deskWave=0;
            previousWrist=P(-.36f,1.312f,-.247f);
            previousPalm=Quaternion.LookRotation(Vector3.right,Vector3.forward-Vector3.up*.18f);
            if(!passes)return;
            passes.SetLocalPositionAndRotation(ticketSlot,Quaternion.identity);
            passes.localScale=Vector3.one;
        }
        public void Pose(HotelActor owner,float dt,int served,float service){
            var origin=owner.transform.position;
            bool serving=service>0;
            if(serving!=wasServing){
                // Cache the last solved pose. The Animator has already reset the hands
                // before LateUpdate, including on the frame the queue advances.
                transitionWrist=previousWrist;
                transitionPalm=previousPalm;
                wasServing=serving;
            }
            deskIdle=serving?0:deskIdle+dt;
            beat+=dt;
            float settle=DeskEase(0,.34f,deskIdle);
            float pickup=DeskEase(0,.235f,service);
            float lift=DeskEase(.235f,.54f,service);
            float give=DeskEase(.53f,.84f,service);
            float wait=Repeat(deskIdle,5.9f);
            float greeting=DeskEase(.74f,1.16f,wait)*(1-DeskEase(1.93f,2.42f,wait));
            float wave=Sin((wait-1.16f)*PI*4.1f);
            deskWave=MoveTowards(deskWave,!serving&&waiting.Count>0?greeting:0,dt*5);
            float sway=Sin(beat*2.9f);
            float follow=1-Exp(-14*dt);
            deskTurn=Lerp(deskTurn,serving?Lerp(7,-10,lift):-7*deskWave+3*sway,follow);
            deskLean=Lerp(deskLean,serving?3+6*give:1.2f*sway,follow);
            stance[0].localPosition=pelvis;
            for(int i=0;i<stance.Length;i++)stance[i].localRotation=standingRotations[i];
            if(deskSpine)deskSpine.rotation=Rot(-deskLean,deskTurn,1.8f*sway+2*deskWave)*deskSpine.rotation;
            if(deskHead)deskHead.rotation=Rot(deskLean+11*deskWave-4*Sin(give*PI),-deskTurn-5*deskWave,2*deskWave)*deskHead.rotation;

            // Alternate keys on the two rows, lifting the wrist between presses.
            float t=beat*2*PI;
            float work=DeskEase(0,.185f,service)*(1-DeskEase(.64f,.97f,service));
            float keys=Repeat(beat,5.9f);
            float typing=DeskEase(2.34f,2.8f,keys)*(1-DeskEase(4.13f,4.55f,keys));
            float taps=Lerp(Cos(t*2.35f),Cos(service*PI*6),work);
            float height=Lerp(.055f+.031f*sway,.067f*(1+taps),Max(typing,work));
            float across=Lerp(Sin(t*.87f),Sin(service*PI*3),work);
            var key=P(.428f+.074f*across,1.417f+height,-.364f-.051f*across+.037f*Cos(t*.73f));
            var ready=P(.335f,1.548f+.038f*sway,-.223f);
            float rest=(.5f+.5f*Sin(t*.67f))*(1-Max(work,typing));
            key=Vector3.Lerp(key,ready,rest);
            key.x*=root.localScale.x;
            keyArm.Reach(origin+key,P(.68f,-1,.12f),Quaternion.LookRotation(Vector3.down+Vector3.forward*(.4f+.7f*height),Vector3.forward),1);

            // The right hand greets waiting guests, picks up both passes and extends them.
            var slot=passes.parent.TransformPoint(ticketSlot);
            var grip=slot-origin+P(.055f,.001f,.127f);
            var relaxed=P(-.36f-.045f*sway,1.312f+.04f*Sin(t*.64f),-.247f+.04f*sway);
            var hello=P(-.704f+.091f*wave,1.859f+.037f*Cos(2*PI*wait),-.198f);
            var start=Vector3.Lerp(relaxed,hello,deskWave);
            var wrist=Vector3.Lerp(grip,P(-.54f,1.725f+.073f*(served%2),-.391f),lift);
            wrist=Vector3.Lerp(wrist,P(-.231f,1.614f,-.65f),give);
            var grasp=Quaternion.LookRotation(Vector3.right,Vector3.forward-Vector3.up*(.18f+.39f*lift));
            var salute=Rot(0,0,-24*wave)*Quaternion.LookRotation(Vector3.right*.36f+Vector3.back,Vector3.down);
            var palm=serving?grasp:Quaternion.Slerp(grasp,salute,deskWave);
            if(!serving)wrist=start;
            float blend=serving?pickup:settle;
            if(blend<1){
                wrist=Vector3.Lerp(transitionWrist,wrist,blend)+Vector3.up*((serving?.035f:.075f)*Sin(PI*blend));
                palm=Quaternion.Slerp(transitionPalm,palm,blend);
            }
            passArm.Reach(origin+wrist,P(-.78f,-1,.32f),palm,1);
            previousWrist=passArm.end.position-origin;
            previousPalm=passArm.end.rotation;
            var held=passArm.end.position+P(-.055f*(1-give),.049f,-.107f);
            float tilt=Sin(PI*lift)*9+give*7;
            passes.SetPositionAndRotation(Vector3.Lerp(slot,held,DeskEase(0,.44f,lift)),
                passes.parent.rotation*Rot(-give*9,12*give,tilt));
            passes.localScale=Vector3.one*(serving?1:Max(.001f,DeskEase(.05f,.29f,deskIdle)));
        }
    }
}
}
