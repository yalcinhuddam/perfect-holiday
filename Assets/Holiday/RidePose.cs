using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Late pose pass over the existing humanoid. The controller is never swapped.
    // All leg and arm targets are expressed in the model's travelling frame.
    sealed class Rider {
        readonly Transform hips,spine,head;
        readonly BarVisit.Limb leftLeg,rightLeg,leftArm,rightArm;
        readonly Transform[] rest;
        readonly Quaternion[] rotations;
        readonly float ankle;
        internal Rider(HotelActor actor){
            var anim=actor.GetComponentInChildren<Animator>();
            Transform Bone(HumanBodyBones bone)=>anim.GetBoneTransform(bone);
            hips=Bone(HumanBodyBones.Hips);spine=Bone(HumanBodyBones.Spine);head=Bone(HumanBodyBones.Head);
            leftLeg=new BarVisit.Limb(anim,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
            rightLeg=new BarVisit.Limb(anim,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
            leftArm=BarVisit.Limb.Arm(anim,false);rightArm=BarVisit.Limb.Arm(anim,true);
            rest=new[]{Bone(HumanBodyBones.Chest),Bone(HumanBodyBones.UpperChest),Bone(HumanBodyBones.Neck),
                Bone(HumanBodyBones.LeftShoulder),Bone(HumanBodyBones.RightShoulder),
                leftLeg.upper,leftLeg.lower,rightLeg.upper,rightLeg.lower,leftArm.upper,leftArm.lower,rightArm.upper,rightArm.lower};
            rotations=System.Array.ConvertAll(rest,t=>t?t.localRotation:Quaternion.identity);
            ankle=.052f;
            var shoes=anim.GetComponent<SlideContact>();
            if(shoes&&shoes.left.edge!=null)foreach(var p in shoes.left.edge)
                ankle=Max(ankle,-(Rot(-81)*p).y*PlayerScale);
        }
        internal void Pose(SunnyBeach beach,bool loaded){
            for(int i=0;i<rest.Length;i++)if(rest[i])rest[i].localRotation=rotations[i];
            var frame=beach.rideModel;
            var kind=beach.rideType;
            bool seat=kind==Vehicle.Cooler, floatie=kind==Vehicle.Flamingo, surf=kind==Vehicle.Surf;
            bool sideways=!seat&&!floatie;
            float deck=seat?.415f:floatie?.362f:surf?.305f:.37f;
            float speed=beach.rideMotion,turn=beach.rideSteer;
            float wave=Sin(beach.rideClock*3.85f+beach.rideTravel*.63f);
            float flex=(.5f+.5f*wave)*speed;
            float yaw=sideways?(surf?-54:-46):0;
            float pitch=seat?12:floatie?3:9+6*speed;
            float sway=turn*(seat?7:11)+wave*(surf?3:1.5f);
            float rise=seat?1.115f:deck+(floatie?.905f:surf?.799f:.833f)-flex*(floatie?.025f:.051f);
            hips.position=frame.TransformPoint(P(turn*.029f,rise,seat?-.09f:floatie?-.035f:-.047f));
            hips.rotation=frame.rotation*Rot(0,yaw,180);
            spine.rotation=frame.rotation*Rot(pitch,sideways&&!loaded?yaw*.56f:0,180-sway);
            head.rotation=frame.rotation*Rot(3+wave*1.6f,turn*14,180-.31f*sway);
            Feet(leftLeg,-1);Feet(rightLeg,1);
            Hands(leftArm,-1);Hands(rightArm,1);

            void Feet(BarVisit.Limb leg,int sign){
                float x=seat?sign*.477f:floatie?sign*.17f:sign*.069f+.055f;
                float z=seat?.16f:floatie?-.067f:sign*(surf?.351f:.304f)-.052f;
                float angle=sideways?(sign>0?-14:-53):sign*7;
                var pole=seat?P(sign*1.1f,.18f,.57f):Rot(0,angle)*P(sign*.25f,0,1);
                leg.Reach(frame.TransformPoint(P(x,deck+ankle,z)),frame.rotation*pole,frame.rotation*Rot(-81,angle),1);
            }
            void Hands(BarVisit.Limb limb,int side){
                Vector3 hand;
                if(loaded){
                    hand=P(side*.222f,rise+.239f,.423f);
                }else if(seat){
                    hand=beach.handlebar.localPosition+beach.handlebar.localRotation*P(side*.305f,.613f,-.065f);
                }else if(floatie){
                    hand=P(side*.42f,1.251f+wave*.011f,.262f);
                }else{
                    float spread=surf?.79f:.734f;
                    hand=P(side*spread+turn*.055f,rise+(surf?.29f:.214f)+side*(.066f*wave+.12f*turn+.077f)+.078f*speed,side*.455f+.152f);
                }
                var palm=Quaternion.LookRotation(frame.rotation*(loaded?Vector3.left*side:Vector3.down),
                    frame.rotation*(sideways&&!loaded?P(-side*.72f,.22f,-side*.54f):P(0,-.17f,-1)));
                limb.Reach(frame.TransformPoint(hand),frame.rotation*P(side*.63f,-1,-.39f),palm,1);
            }
        }
    }
}
}
