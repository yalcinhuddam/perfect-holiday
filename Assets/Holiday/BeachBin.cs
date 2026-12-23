using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Hotel 1, Zone_1/TrashBinRoot, transformed to the beach axes.
    static readonly Vector2 BinPlace=new(4.41f,6.89f),BinDrop=new(4.41f,5.78f);
    const float BinRadius=.75f,DiscardSeconds=.55f,BinFlight=.38f;
    Transform litterBin,binPin,binCorners,discardedRoll;
    Vector3 binOrigin;
    float discardClock,binFlightTime;

    void InstallBin(Transform parent){
        var kit=Resources.Load<GameObject>("BeachBin");
        litterBin=Instantiate(kit.transform.Find("Bin"),parent,false);
        litterBin.position=V(BinPlace);
        Shadow(litterBin,P(.10f,0,-.04f),1.43f,1.24f);
        var shade=new Contacts();
        shade.Add(P(0,.02f,0),1.06f,1.06f);
        shade.Build(this,litterBin);
        binPin=litterBin.Find("Pin");
        binPin.localScale=Vector3.one*1.86f;
        binPin.localPosition=P(0,2.58f,0);
        binPin.rotation=lens.transform.rotation;
        binCorners=Node(litterBin,"Discard area",V(BinDrop-BinPlace,.04f));
        var f=new Forms();
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
            f.B(.45f*x,0,.42f*z,.26f,.035f,.078f,Ice,.035f);
            f.B(.54f*x,.001f,.33f*z,.078f,.035f,.26f,Ice,.035f);
        }
        Finish(f,binCorners);
        discardedRoll=PaperModel(litterBin,"Discarded roll");
        discardedRoll.gameObject.SetActive(false);
        discardClock=binFlightTime=0;
        UpdateBinMarker();
    }

    bool CanDiscard=>litterBin&&s.rolls>0&&!s.holdingTowel&&!playerAtDesk;
    void UpdateBinMarker(){
        bool visible=CanDiscard;
        if(binPin.gameObject.activeSelf==visible&&binCorners.gameObject.activeSelf==visible)return;
        binPin.gameObject.SetActive(visible);
        binCorners.gameObject.SetActive(visible);
    }

    Vector2 BinLimits(Vector2 p){
        if(!litterBin)return p;
        var d=p-BinPlace;
        const float radius=.79f;
        if(d.sqrMagnitude>=radius*radius)return p;
        return BinPlace+(d.sqrMagnitude<.00001f?Vector2.down:d.normalized)*radius;
    }

    void DiscardAtBin(bool inPlace,float dt){
        if(!inPlace||!CanDiscard){discardClock=0;return;}
        discardClock+=dt;
        if(discardClock<DiscardSeconds)return;
        discardClock=0;
        var roll=rolls[--s.rolls].transform;
        binOrigin=roll.position;
        binFlightTime=BinFlight;
        discardedRoll.position=binOrigin;
        discardedRoll.localScale=HandSize;
        discardedRoll.rotation=roll.rotation;
        discardedRoll.gameObject.SetActive(true);
        Store();
    }

    void AnimateDiscard(float dt){
        if(binFlightTime<=0)return;
        binFlightTime=Max(0,binFlightTime-dt);
        float t=1-binFlightTime/BinFlight;
        // Pass above the near lip before dropping vertically into the liner.
        var mouth=V(BinPlace,1.26f);
        var point=Vector3.Lerp(binOrigin,mouth,SmoothStep(0,1,t/.74f));
        point.y=Lerp(binOrigin.y,.68f,t)+4*t*(1-t)*1.08f;
        discardedRoll.position=point;
        discardedRoll.rotation=Rot(180*t,90*t,20*Sin(t*PI));
        discardedRoll.localScale=HandSize*Lerp(1,.55f,InverseLerp(.72f,1,t));
        if(binFlightTime<=0)discardedRoll.gameObject.SetActive(false);
    }
    void BinProgress(){
        if(discardClock<=0||!CanDiscard)return;
        var p=Project(BinPlace,3.13f);
        if(!OnBeach(p,38))return;
        Pill(Box(p.x,p.y,69,14),Milk,7);
        Pill(Box(p.x,p.y,64,10),HudNavy,5);
        float length=62*Clamp01(discardClock/DiscardSeconds);
        Pill(new(p.x-31,p.y-4,length,8),Tint("86ed20"),Min(4,length*.5f));
    }
}
}
