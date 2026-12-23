using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // One booking per bar. Alternate the two stools independently at each site.
    readonly BarVisit[] serviceAt=new BarVisit[PlotCount];
    readonly Transform[] juiceStreams=new Transform[PlotCount];
    float ApproachOffset(int i)=>Bar(i)?(s.lastRight[i]?-.356f:.356f):0;

    Transform JuiceStream(int i){
        if(juiceStreams[i])return juiceStreams[i];
        var stream=juiceStreams[i]=Node(transform,"Fresh juice",Vector3.zero);
        var juice=new Forms();
        juice.Rod(Vector3.zero,Vector3.up,.024f,"ff9b0a",.017f,8,Gloss);
        Finish(juice,stream);
        stream.gameObject.SetActive(false);
        return stream;
    }

    void SitAtBar(Trip trip){
        int i=trip.plot;
        ShowGear(trip.guest,false);
        serviceAt[i]=new BarVisit(this,i,trip,s.lastRight[i]?-1:1);
    }
    void PoseBars(){
        for(int i=0;i<Count;i++)serviceAt[i]?.Pose();
    }
    sealed class BarVisit {
        public const float CupSize=.72f;
        const float ChoreographySeconds=4.5f;
        readonly SunnyBeach beach;
        readonly Trip trip;
        readonly int side;
        readonly Vector3 center,seat,entry;
        readonly Animator bartender;
        readonly Transform shaker,stream,hips,spine,head;
        readonly Limb leftLeg,rightLeg,leftArm,rightArm,serveArm,shakerArm;
        readonly Transform rioSpine,rioHead;
        readonly float duration;
        Transform cup;

        float time;
        bool pouring;
        readonly AnimatorCullingMode originalCulling;

        // Guest and Rio use the same humanoid skeleton. Solve from the animated
        // joint lengths, with a pole to keep the elbow on the outside of the grip.
        public sealed class Limb {
            public readonly Transform upper,lower,end;
            public Limb(Animator a,HumanBodyBones u,HumanBodyBones l,HumanBodyBones e){
                upper=a.GetBoneTransform(u);lower=a.GetBoneTransform(l);end=a.GetBoneTransform(e);
            }
            public static Limb Arm(Animator a,bool right)=>right
                ?new Limb(a,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand)
                :new Limb(a,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand);
            public void Reach(Vector3 wrist,Vector3 pole,Quaternion palm,float weight){
                if(weight<=0)return;
                var origin=upper.position;
                var axis=wrist-origin;
                float a=Vector3.Distance(origin,lower.position),b=Vector3.Distance(lower.position,end.position);
                float length=Clamp(axis.magnitude,Abs(a-b)+.001f,a+b-.002f);
                axis.Normalize();
                float along=(a*a+length*length-b*b)/(2*length);
                var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
                Vector3 elbow=origin+axis*along+bend*Sqrt(Max(0,a*a-along*along));
                var high=upper.localRotation;
                var low=lower.localRotation;
                var hand=end.localRotation;
                upper.rotation=Quaternion.FromToRotation(lower.position-origin,elbow-origin)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(end.position-lower.position,origin+axis*length-elbow)*lower.rotation;
                end.rotation=palm;
                upper.localRotation=Quaternion.Slerp(high,upper.localRotation,weight);
                lower.localRotation=Quaternion.Slerp(low,lower.localRotation,weight);
                end.localRotation=Quaternion.Slerp(hand,end.localRotation,weight);
            }
        }

        public BarVisit(SunnyBeach owner,int i,Trip visit,int sign){
            beach=owner;trip=visit;side=sign;
            center=V(sites[i]);
            duration=owner.cast.economy.roomBusyTime;
            var a=visit.guest;
            var rig=a.GetComponentInChildren<Animator>();
            var stool=owner.props[3*i+(sign>0?1:0)];
            // The plinth changes height, the stool tops in the seven models are level.
            seat=stool.position+Vector3.up*(.858f-stool.localPosition.y);
            entry=a.transform.position;
            a.Place(a.Position,Vector2.up);
            hips=rig.GetBoneTransform(HumanBodyBones.Hips);
            spine=rig.GetBoneTransform(HumanBodyBones.Spine);
            head=rig.GetBoneTransform(HumanBodyBones.Head);
            leftLeg=new Limb(rig,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
            rightLeg=new Limb(rig,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
            leftArm=Limb.Arm(rig,false);rightArm=Limb.Arm(rig,true);
            bartender=owner.pour[i];
            originalCulling=bartender.cullingMode;
            bartender.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            rioSpine=bartender.GetBoneTransform(HumanBodyBones.Spine);
            rioHead=bartender.GetBoneTransform(HumanBodyBones.Head);
            serveArm=Limb.Arm(bartender,false);shakerArm=Limb.Arm(bartender,true);
            shaker=shakerArm.end.Find("Shaker");
            stream=owner.JuiceStream(i);
            BindGlass(owner.props[i*3+2]);
        }
        public void BindGlass(Transform fresh){
            cup=fresh;
            cup.gameObject.SetActive(true);
        }
        public void Advance(){
            time=ChoreographySeconds*trip.time/duration;
            if(time>=.23f&&!pouring){
                bartender.SetTrigger("CarServed");
                pouring=true;
            }
            var guest=trip.guest;
            float step=Ease(.01f,.39f)-Ease(4.04f,4.49f);
            var p=Vector3.Lerp(entry,seat,step);
            p.x-=side*.28f*Ease(4.14f,4.5f);
            guest.Place(new Vector2(p.x,p.z),Vector2.zero);
            guest.contact.enabled=step<.2f;
        }
        public void End(){
            // Commit only at checkout. Reloading an in-flight booking replays the same seat.
            beach.s.lastRight[trip.plot]=side>0;
            bartender.cullingMode=originalCulling;
            bartender.speed=1;
            stream.gameObject.SetActive(false);
        }
        float Ease(float from,float to)=>SmoothStep(0,1,InverseLerp(from,to,time));
        float Window(float a,float b,float c,float d)=>Ease(a,b)-Ease(c,d);
        public void Pose(){
            // Match the presentation clock even while a design or reward panel is open.
            bartender.speed=beach.pause||beach.Modal||beach.tourLeft>0&&beach.shot!=Shot.Guest?0:ChoreographySeconds/duration;
            float sit=Window(.04f,.55f,3.99f,4.48f);
            float grab=Window(1.79f,2.19f,3.94f,4.16f);
            float lift=Window(2.16f,2.58f,3.53f,3.98f);
            float sip=Window(2.47f,2.69f,2.86f,3.02f)+Window(3.03f,3.19f,3.44f,3.59f);
            float reach=Window(1.74f,2.12f,2.18f,2.59f)+Window(3.52f,3.92f,4.01f,4.25f);
            float yaw=-side*(78*Window(.005f,.405f,4.01f,4.47f));
            var facing=Rot(0,yaw);
            var guest=trip.guest.transform;
            guest.rotation=Quaternion.Slerp(facing,Rot(0,-side*154),Ease(4.21f,4.49f));
            var forward=facing*Vector3.forward;
            var right=facing*Vector3.right;
            float hop=.105f*(Window(.04f,.24f,.24f,.5f)+Window(4.02f,4.21f,4.21f,4.41f));
            hips.position=Vector3.Lerp(hips.position,guest.position+Vector3.up*(seat.y+.201f)+forward*.019f,sit)+Vector3.up*hop;
            hips.rotation=Quaternion.Slerp(hips.rotation,facing*Rot(0,0,180),sit);
            float sway=Sin(time*4.1f)*2;
            float turn=-side*(53+lift*26-reach*9);
            spine.rotation=Quaternion.Slerp(spine.rotation,Rot(4+reach*21+lift*5+sway,turn,180),sit);
            head.rotation=Quaternion.Slerp(head.rotation,Rot(8+reach*16+lift*5-sip*7,-side*(36+lift*45+reach*9),180+sway),sit);
            Leg(leftLeg,-1);Leg(rightLeg,1);
            void Leg(Limb leg,int sign){
                var axis=facing*Rot(0,sign*6);
                var foot=leg.upper.position+axis*P(0,-.525f+.026f*Sin(time*5+sign),.311f);
                leg.Reach(foot,axis*Vector3.forward,axis*Rot(-76,0,0),sit);
            }
            float slide=Ease(1.56f,2.1f);
            var pourPoint=center+P(.279f,1.295f,-.017f);
            var pickup=center+P(side*.24f,1.295f,-.446f);
            var counter=Vector3.Lerp(pourPoint,pickup,slide);
            // The straw tip and mouth positions come from the authored meshes.
            var mouth=head.TransformPoint(P(0,-.071f,.265f));
            var aim=Rot(0,turn);
            var towards=aim*Vector3.forward;
            var across=aim*Vector3.right;
            var glassRot=aim*Rot(-11*lift,0,0)*Rot(0,90,0);
            var tip=P(.122f,.608f,0)*CupSize;
            var raised=mouth-glassRot*tip+towards*(.076f*(1-sip))-Vector3.up*(.067f*(1-sip));
            var at=Vector3.Lerp(counter,raised,lift)+Vector3.up*(.066f*Sin(lift*PI));
            glassRot=Quaternion.Slerp(glassRot,Rot(0,90-side*47),Ease(3.8f,4.12f));
            cup.SetPositionAndRotation(at,glassRot);
            cup.localScale=Vector3.one*CupSize;
            Hold(leftArm,-1);Hold(rightArm,1);
            void Hold(Limb arm,int sign){
                var lap=hips.position+right*sign*.223f+forward*.256f+Vector3.up*.092f;
                var hand=at+Vector3.up*.144f+across*(sign*.134f)-towards*(.122f+.055f*reach);
                var wrist=Vector3.Lerp(lap,hand,grab);
                var palm=Quaternion.LookRotation(-sign*across,-towards+Vector3.down*.19f);
                arm.Reach(wrist,Vector3.down+sign*across*.689f-towards*.37f,palm,sit);
            }
            Serve(pourPoint,counter);
        }
        void Serve(Vector3 fill,Vector3 counter){
            float pour=Window(.42f,.68f,1.30f,1.61f);
            float push=Window(1.16f,1.55f,1.82f,2.25f);
            float park=Window(1.34f,1.61f,1.96f,2.36f);
            // Lean over the worktop, keeping the non-serving hand and shaker clear.
            var lean=Window(1.33f,1.60f,1.86f,2.17f);
            var freeRotation=shakerArm.end.rotation;
            var originalTip=shaker.TransformPoint(Vector3.up*.526f);
            var tilt=Quaternion.FromToRotation(shaker.up,P(.744f,-.255f,-.619f).normalized);
            var aim=fill+P(0,.575f,0)-tilt*(originalTip-shakerArm.end.position);
            var upright=Quaternion.FromToRotation(shaker.up,P(.33f,.935f,-.1f).normalized)*freeRotation;
            rioSpine.rotation=Rot(-lean*32)*rioSpine.rotation;
            rioHead.rotation=Quaternion.Slerp(rioHead.rotation,Rot(17,180-side*24,180),push);
            var hold=Vector3.Lerp(aim,center+P(-.59f,1.744f,.417f),park);
            var turn=Quaternion.Slerp(tilt*freeRotation,upright,park);
            shakerArm.Reach(hold,P(-.4f,-.29f,.48f),turn,Max(pour,park));
            float flow=Window(.68f,.75f,1.225f,1.31f);
            stream.gameObject.SetActive(flow>0);
            if(flow>0){
                var tip=shaker.TransformPoint(Vector3.up*.526f);
                var delta=fill+Vector3.up*.265f-tip;
                stream.SetPositionAndRotation(tip,Quaternion.FromToRotation(Vector3.up,delta));
                stream.localScale=P(flow,delta.magnitude,flow);
            }
            var hand=counter+P(.038f,.164f,.208f);
            hand.z=Max(hand.z,center.z+.047f);
            hand.x=Max(hand.x,center.x+.104f);
            serveArm.Reach(hand,P(.75f,-1,.25f),Quaternion.LookRotation(Vector3.left,Vector3.forward),push);
        }
    }
}
}

