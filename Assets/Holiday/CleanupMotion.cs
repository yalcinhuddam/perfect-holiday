using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    enum Chore { Towel,Cushion,Parasol,Curtain,Table,Stool,Blender,Glass }
    Chore ChoreAt(int j){
        int i=j/3,part=j%3;
        if(Bar(i))return part==0?Chore.Stool:part==1?Chore.Blender:Chore.Glass;
        if(part==0)return Tier(i)==1?Chore.Towel:Chore.Cushion;
        if(part==1)return curtains[i]!=null?Chore.Curtain:Chore.Parasol;
        return Chore.Table;
    }

    // Aim at the prop's pivot, never at the center of the plot or its ground icon.
    // The glass travels to the hand, so aim at its pickup point for the entire job.
    Vector3 WorkPoint(int j,Vector2 from){
        int i=j/3;
        switch(ChoreAt(j)){
            case Chore.Stool:return props[j+(s.lastRight[i]?1:0)].position;
            case Chore.Blender:return blenders[i].parent.TransformPoint(blenderHomes[i]);
            case Chore.Glass:return props[j].parent.TransformPoint(GlassRest(i));
            case Chore.Curtain:return curtains[i].NearestTie(V(from));
            default:return props[j].position;
        }
    }
    Vector3 GlassRest(int i)=>P(s.lastRight[i]?.24f:-.24f,1.295f,-.446f);
    void TurnToWork(HotelActor actor,int j,float dt){
        Vector3 aim=WorkPoint(j,actor.Position)-actor.transform.position;
        aim.y=0;
        if(aim.sqrMagnitude>.001f)
            actor.transform.rotation=Quaternion.RotateTowards(actor.transform.rotation,Quaternion.LookRotation(aim),dt*930);
    }

    static float EaseWork(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    // The same normalized clock drives hands, prop motion and the progress meter.
    float Mess(int j){
        if(!Needs(j))return 0;
        float t=Done(j);
        if(t<=0)return 1;
        switch(ChoreAt(j)){
            case Chore.Towel:return 1-EaseWork(.28f,.79f,t);
            case Chore.Cushion:return 1-.5f*(EaseWork(.27f,.44f,t)+EaseWork(.51f,.72f,t));
            case Chore.Curtain:return 1-EaseWork(.24f,.78f,t);
            case Chore.Parasol:return 1-EaseWork(.32f,.68f,t);
            case Chore.Stool:return 1-EaseWork(.32f,.74f,t);
            case Chore.Blender:return 1-EaseWork(.26f,.58f,t);
            case Chore.Glass:return 1-EaseWork(.72f,.91f,t);
            default:return 1-EaseWork(.26f,.8f,t);
        }
    }

    WorkRig managerWork,westWork,eastWork,coralWork;
    void PoseCleaning(){
        PoseWorker(player,job,ref managerWork);
        PoseWorker(helper,staffJob,ref westWork);
        PoseWorker(palmHelper,palmJob,ref eastWork);
        PoseWorker(coralHelper,coralJob,ref coralWork);
        for(int i=0;i<OpenZones-3;i++)PoseWorker(wingHelp[i],wingJob[i],ref wingMotion[i]);
    }
    void PoseWorker(HotelActor actor,int j,ref WorkRig rig){
        if(!actor)return;
        // Step updates the staff before the player. On a handoff only the
        // worker who owns this clock may touch the prop, even for one frame.
        float t=Needs(j)&&(actor==player||j!=job)?Done(j):0;
        if(t<=0||s.pendingDesign==j/3+1){
            rig?.Release(playerAtDesk&&actor==player?1:Time.deltaTime);
            return;
        }
        if(rig==null||rig.actor!=actor)rig=new WorkRig(this,actor);
        rig.Pose(j,t);
    }

    // The actor's existing animator still owns the feet and locomotion.
    // Solve after animation, using the actual segment lengths of each avatar.
    sealed class WorkRig {
        internal readonly HotelActor actor;
        readonly Transform hips,spine,head;
        readonly BarVisit.Limb left,right,frontLeg,backLeg;
        readonly SunnyBeach beach;
        Transform cloth,cord;
        float blend,pitch,yaw,nod,step;
        Vector3 l,r;
        bool flat;
        internal WorkRig(SunnyBeach owner,HotelActor worker){
            actor=worker;beach=owner;
            var anim=worker.GetComponentInChildren<Animator>();
            hips=anim.GetBoneTransform(HumanBodyBones.Hips);
            frontLeg=new BarVisit.Limb(anim,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
            backLeg=new BarVisit.Limb(anim,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
            spine=anim.GetBoneTransform(HumanBodyBones.Spine);
            head=anim.GetBoneTransform(HumanBodyBones.Head);
            left=BarVisit.Limb.Arm(anim,false);
            right=BarVisit.Limb.Arm(anim,true);
        }
        internal void Release(float dt){
            if(cloth&&cloth.gameObject.activeSelf)cloth.gameObject.SetActive(false);
            if(cord&&cord.gameObject.activeSelf)cord.gameObject.SetActive(false);
            if(blend<=0)return;
            blend=MoveTowards(blend,0,dt*8);
            if(blend>0)Apply();
        }
        internal void Pose(int j,float t){
            Chore action=beach.ChoreAt(j);
            float u=EaseWork(.28f,.74f,t);
            float beat=Sin(PI*2*InverseLerp(.24f,.8f,t));
            float pulse=beat*beat;
            float side=beach.s.lastRight[j/3]?1:-1;
            blend=EaseWork(.07f,.27f,t)*(1-EaseWork(.79f,1,t));
            // Step towards the object without moving the gameplay anchor or camera.
            Vector3 offset=beach.WorkPoint(j,actor.Position)-actor.transform.position;
            offset.y=0;
            step=Clamp((offset.magnitude-1.05f)*.58f,0,.425f);
            yaw=0;
            flat=false;
            switch(action){
                case Chore.Towel: // snap the folded towel up, then spread its corners
                    float flick=Sin(PI*EaseWork(.24f,.57f,t));
                    pitch=34-25*flick;nod=14;
                    r=P(.13f+.3f*u,.96f+.53f*flick,.56f+.19f*u);
                    l=P(-r.x,r.y,r.z);
                    flat=true;
                    break;
                case Chore.Cushion: // two alternating palm presses
                    pitch=25+10*pulse;nod=17;yaw=9*beat;
                    l=P(-.24f,1.2f-.23f*Max(0,beat),.62f+.12f*beat);
                    r=P(.24f,1.2f-.23f*Max(0,-beat),.62f-.12f*beat);
                    flat=true;
                    break;
                case Chore.Parasol: // reach high and pull the canopy cord
                    float lift=EaseWork(.31f,.67f,t);
                    pitch=4-12*lift;nod=-18-8*lift;
                    l=P(-.11f,1.21f+.18f*lift,.59f);
                    r=P(.115f,1.91f-.61f*lift,.42f+.09f*lift);
                    break;
                case Chore.Curtain: // gather, cross the tie and pull the ends apart
                    float gather=EaseWork(.22f,.49f,t),tie=EaseWork(.52f,.76f,t);
                    pitch=16;nod=7;yaw=8*beat;
                    float span=.41f-.38f*gather+.35f*tie;
                    l=P(-span,1.5f-.27f*gather,.54f-.13f*tie);
                    r=P(span,1.04f+.32f*gather,.62f-.17f*tie);
                    break;
                case Chore.Table: // wipe two arcs with the right hand
                    pitch=31+3*pulse;nod=16;yaw=13*beat;
                    l=P(-.4f,1.03f,.35f);
                    r=P(.15f+.28f*beat,.87f+step*.22f,.66f+.13f*pulse);
                    flat=true;
                    break;
                case Chore.Stool: // low two-handed grip, lift, level, release
                    pitch=45-27*u;nod=22;yaw=side*10*(1-u);
                    float rise=.85f+.22f*u+.09f*Sin(u*PI);
                    l=P(-.24f,rise+side*.12f*(1-u),.64f);
                    r=P(.24f,rise-side*.12f*(1-u),.64f);
                    break;
                case Chore.Blender: // square the base, twist the lid and press
                    float turn=EaseWork(.41f,.68f,t);
                    pitch=14-6*u;nod=4;yaw=12-23*turn;
                    l=P(-.19f,1.22f+.09f*u,.55f);
                    r=P(.21f-.22f*turn,1.62f+.1f*u-.14f*Sin(PI*EaseWork(.58f,.73f,t)),.51f);
                    break;
                default: // collect the glass and draw it towards the waiting palm
                    pitch=21-19*u;nod=9+8*u;yaw=-10+18*u;
                    l=P(-.35f+.24f*u,1.01f+.09f*u,.4f);
                    r=P(.23f-.1f*u,1.36f+.2f*Sin(u*PI)-.12f*u,.69f-.32f*u);
                    break;
            }
            Apply();
            ShowCloth(action==Chore.Table?blend:0);
            DrawCord(j,action);
            if(action==Chore.Blender){
                int i=j/3;
                var jug=beach.blenders[i];
                var home=jug.parent.TransformPoint(beach.blenderHomes[i]);
                float take=EaseWork(.18f,.37f,t)*(1-EaseWork(.68f,.87f,t));
                var grip=left.end.position+actor.transform.rotation*P(.19f,-.25f,.075f);
                jug.position=Vector3.Lerp(home,grip,take)+Vector3.up*(.25f*Sin(take*PI));
                var tilt=beach.Mess(j);
                var rest=jug.parent.rotation*Rot(-8*tilt,0,32*tilt);
                jug.rotation=Quaternion.Slerp(rest,actor.transform.rotation*Rot(0,30-55*u,14*tilt),take);
            }
            if(action==Chore.Glass&&t>.24f){
                var cup=beach.props[j];
                float take=EaseWork(.24f,.46f,t);
                var grip=right.end.position+actor.transform.rotation*P(-.11f,-.13f,.07f);
                cup.position=Vector3.Lerp(beach.WorkPoint(j,actor.Position),grip,take)+Vector3.up*(.17f*Sin(take*PI));
                cup.rotation=Quaternion.Slerp(cup.parent.rotation*Rot(0,90-side*47,14*beach.Mess(j)),actor.transform.rotation,take);
            }
        }
        void Apply(){
            var basis=actor.transform.rotation;
            // Roll weight onto the leading foot. Preserve the back foot as a pivot.
            var basePoint=actor.transform.position;
            float sink=.13f*step/.425f;
            hips.position=Vector3.Lerp(hips.position,basePoint+basis*P(0,.898f-sink,step),blend);
            Foot(frontLeg,1,step*1.68f,basePoint,basis);
            Foot(backLeg,-1,0,basePoint,basis);
            spine.rotation=Quaternion.Slerp(spine.rotation,basis*Rot(pitch,yaw,180),blend);
            head.rotation=Quaternion.Slerp(head.rotation,basis*Rot(nod,yaw*.45f,180),blend);
            Arm(left,l,-1,basis);
            Arm(right,r,1,basis);
        }
        void Foot(BarVisit.Limb leg,int sign,float reach,Vector3 origin,Quaternion basis){
            var point=origin+basis*P(sign*.166f,.052f,reach);
            float rise=reach*.17f*Sin(PI*blend);
            point.y+=beach.DeckHeight(point)+rise;
            leg.Reach(point,basis*P(sign*.19f,0,1),basis*Rot(-81,sign*6,0),blend);
        }
        void Arm(BarVisit.Limb arm,Vector3 goal,float sign,Quaternion basis){
            var pole=basis*P(sign*.78f,-1,-.36f);
            var palm=Quaternion.LookRotation(basis*(flat?Vector3.down:Vector3.left*sign),basis*P(0,-.16f,-1));
            goal.z+=step;
            goal.y-=step*.22f;
            arm.Reach(actor.transform.position+basis*goal,pole,palm,blend);
        }
        void DrawCord(int j,Chore action){
            bool shade=action==Chore.Parasol;
            if((!shade&&action!=Chore.Curtain)||blend<.05f){
                if(cord&&cord.gameObject.activeSelf)cord.gameObject.SetActive(false);
                return;
            }
            if(!cord){
                cord=Node(actor.transform,"Drawcord",Vector3.zero);
                var rope=new Forms();
                rope.Rod(Vector3.zero,Vector3.forward,.017f,Cream,sides:8);
                beach.Finish(rope,cord);
            }
            var anchor=beach.WorkPoint(j,actor.Position);
            if(shade)anchor+=beach.props[j].up*1.98f;
            var hand=right.end.position+actor.transform.forward*.07f;
            var d=anchor-hand;
            if(!cord.gameObject.activeSelf)cord.gameObject.SetActive(true);
            cord.SetPositionAndRotation(hand,Quaternion.LookRotation(d));
            cord.localScale=P(blend,blend,d.magnitude)/actor.transform.lossyScale.x;
        }
        void ShowCloth(float amount){
            if(amount<=0){
                if(cloth&&cloth.gameObject.activeSelf)cloth.gameObject.SetActive(false);
                return;
            }
            if(!cloth){
                cloth=Node(actor.transform,"Folded wiping cloth",Vector3.zero);
                var fabric=new Forms();
                fabric.B(0,0,0,.265f,.048f,.214f,Mint,.022f);
                fabric.B(.074f,.001f,0,.026f,.05f,.215f,Ice,.01f);
                beach.Finish(fabric,cloth);
            }
            if(!cloth.gameObject.activeSelf)cloth.gameObject.SetActive(true);
            cloth.localScale=Vector3.one*amount;
            cloth.SetPositionAndRotation(right.end.position+actor.transform.rotation*P(0,-.07f,.095f),actor.transform.rotation*Rot(0,-yaw));
        }
    }
}
}
