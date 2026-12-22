using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    BarVisit.Limb keyArm,passArm;
    Transform passes;
    Vector3 ticketSlot;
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
    bool playerAtDesk;
    static Vector2 CounterPosition=>desk+new Vector2(0,-.42f);
    void OpenDesk(){
        var maya=Resources.Load<GameObject>("Maya");
        clerk=Actor(maya?maya:cast.clerk,maya?desk+new Vector2(0,-.495f):desk,HotelActor.Role.Clerk);
        clerk.transform.rotation=Rot(0,180);
        playerAtDesk=false;
        if(maya)BindDesk(clerk);
        else {ResetDesk();stance=null;}
    }
    // Capture the neutral lower body once, before the first animation evaluation.
    void BindDesk(HotelActor actor){
        var rig=actor.GetComponentInChildren<Animator>();
        StandingPose(rig);
        deskSpine=rig.GetBoneTransform(HumanBodyBones.Spine);
        deskHead=rig.GetBoneTransform(HumanBodyBones.Head);
        ResetDesk();
        keyArm=BarVisit.Limb.Arm(rig,false);
        passArm=BarVisit.Limb.Arm(rig,true);
    }
    // Drive the two gestures from the existing one-second check-in timer.
    float deskIdle,deskBeat,deskTurn,deskLean,deskWave;
    bool wasServing;
    Vector3 previousWrist,transitionWrist;
    Quaternion previousPalm,transitionPalm;
    Transform deskHead,deskSpine;
    static float DeskEase(float start,float end,float value)=>SmoothStep(0,1,InverseLerp(start,end,value));
    void ResetDesk(){
        wasServing=false;
        deskIdle=.35f;
        deskTurn=deskLean=deskWave=0;
        previousWrist=P(-.36f,1.312f,-.247f);
        previousPalm=Quaternion.LookRotation(Vector3.right,Vector3.forward-Vector3.up*.18f);
        if(!passes)return;
        passes.SetLocalPositionAndRotation(ticketSlot,Quaternion.identity);
        passes.localScale=Vector3.one;
    }
    void PoseDesk(){
        if((!clerk&&!playerAtDesk)||!passes||stance==null)return;
        float dt=pause||Modal||Guided||VipInFocus?0:Time.deltaTime;
        var origin=(clerk?clerk:player).transform.position;
        bool serving=service>0;
        if(serving!=wasServing){
            // Cache the last solved pose. The Animator has already reset the hands
            // before LateUpdate, including on the frame the queue advances.
            transitionWrist=previousWrist;
            transitionPalm=previousPalm;
            wasServing=serving;
        }
        deskIdle=serving?0:deskIdle+dt;
        deskBeat+=dt;
        float settle=DeskEase(0,.34f,deskIdle);
        float pickup=DeskEase(0,.235f,service);
        float lift=DeskEase(.235f,.54f,service);
        float give=DeskEase(.53f,.84f,service);
        float wait=Repeat(deskIdle,5.9f);
        float greeting=DeskEase(.74f,1.16f,wait)*(1-DeskEase(1.93f,2.42f,wait));
        float wave=Sin((wait-1.16f)*PI*4.1f);
        deskWave=MoveTowards(deskWave,!serving&&queue.Count>0?greeting:0,dt*5);
        float sway=Sin(deskBeat*2.9f);
        float follow=1-Exp(-14*dt);
        deskTurn=Lerp(deskTurn,serving?Lerp(7,-10,lift):-7*deskWave+3*sway,follow);
        deskLean=Lerp(deskLean,serving?3+6*give:1.2f*sway,follow);
        stance[0].localPosition=pelvis;
        for(int i=0;i<stance.Length;i++)stance[i].localRotation=standingRotations[i];
        if(deskSpine)deskSpine.rotation=Rot(-deskLean,deskTurn,1.8f*sway+2*deskWave)*deskSpine.rotation;
        if(deskHead)deskHead.rotation=Rot(deskLean+11*deskWave-4*Sin(give*PI),-deskTurn-5*deskWave,2*deskWave)*deskHead.rotation;

        // Alternate keys on the two rows, lifting the wrist between presses.
        float t=deskBeat*2*PI;
        float work=DeskEase(0,.185f,service)*(1-DeskEase(.64f,.97f,service));
        float keys=Repeat(deskBeat,5.9f);
        float typing=DeskEase(2.34f,2.8f,keys)*(1-DeskEase(4.13f,4.55f,keys));
        float taps=Lerp(Cos(t*2.35f),Cos(service*PI*6),work);
        float height=Lerp(.055f+.031f*sway,.067f*(1+taps),Max(typing,work));
        float across=Lerp(Sin(t*.87f),Sin(service*PI*3),work);
        var key=P(.428f+.074f*across,1.417f+height,-.364f-.051f*across+.037f*Cos(t*.73f));
        var ready=P(.335f,1.548f+.038f*sway,-.223f);
        float rest=(.5f+.5f*Sin(t*.67f))*(1-Max(work,typing));
        key=Vector3.Lerp(key,ready,rest);
        keyArm.Reach(origin+key,P(.68f,-1,.12f),Quaternion.LookRotation(Vector3.down+Vector3.forward*(.4f+.7f*height),Vector3.forward),1);

        // The right hand greets waiting guests, picks up both passes and extends them.
        var slot=passes.parent.TransformPoint(ticketSlot);
        var grip=slot-origin+P(.055f,.001f,.127f);
        var relaxed=P(-.36f-.045f*sway,1.312f+.04f*Sin(t*.64f),-.247f+.04f*sway);
        var hello=P(-.704f+.091f*wave,1.859f+.037f*Cos(2*PI*wait),-.198f);
        var start=Vector3.Lerp(relaxed,hello,deskWave);
        var wrist=Vector3.Lerp(grip,P(-.54f,1.725f+.073f*(s.served%2),-.391f),lift);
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
