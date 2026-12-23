using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Hotel 1 commits the inventory change at takeoff. Only the visual is transient.
    const float RollSeconds=.19f,RollCenter=.2185f;
    static readonly Vector3 HandSize=new(1.10f,.68f,1.10f);
    static readonly Vector3 PostSize=new(.94f,.92f,.94f);
    readonly Transform[] cabinRolls=new Transform[PlotCount];
    RollArc[] toHands;
    readonly RollArc[] toCabins=new RollArc[PlotCount];
    Transform rollSource;
    Vector3 stackCenter=new(0,.756f,.48f);

    struct RollArc {
        public float left;
        Vector3 start,scale;
        Quaternion rotation;
        public void Launch(Vector3 from,Quaternion orientation,Vector3 size){
            start=from;rotation=orientation;scale=size;left=RollSeconds;
        }
        public void Pose(Transform roll,Vector3 home,Vector3 size){
            var parent=roll.parent;
            float t=1-left/RollSeconds;
            var end=parent.TransformPoint(home);
            roll.SetPositionAndRotation(Vector3.Lerp(start,end,t)+Vector3.up*(2.6f*t*(1-t)),
                Quaternion.Slerp(rotation,parent.rotation,t));
            roll.localScale=Vector3.Lerp(scale,size,t)/parent.lossyScale.x;
        }
    }

    // The imported supply model pivots at the bottom. Center the same mesh once
    // under each reusable carrier so rotations and the bin use its true midpoint.
    Transform PaperModel(Transform parent,string label){
        var carrier=Node(parent,label,Vector3.zero);
        var mesh=Instantiate(rollSource,carrier,false);
        mesh.localPosition=Vector3.down*RollCenter;
        return carrier;
    }
    Vector3 StackHome(int n)=>stackCenter+Vector3.up*(n*.437f*HandSize.y/PlayerScale);
    void MakeStack(){
        rolls=new GameObject[track[track.Length-1].capacity];
        toHands=new RollArc[rolls.Length];
        rollSource=Resources.Load<GameObject>("BeachFacilities").transform.Find("Supply/Roll0");
        for(int n=0;n<rolls.Length;n++){
            var roll=PaperModel(player.transform,"Paper roll");
            rolls[n]=roll.gameObject;
            roll.localPosition=StackHome(n);
            roll.localScale=HandSize/PlayerScale;
            rolls[n].SetActive(n<s.rolls);
        }
        player.Carry(s.rolls>0);
    }
    void MountPaper(Transform parent,int i){
        // Static right jamb, below the occupancy light. Clear of the swinging door.
        var stand=Node(parent,"Paper holder "+i,Vector3.zero);
        stand.position=V(Cabin(i)+new Vector2(.968f,-.962f),1.19f);
        var f=new Forms();
        f.B(0,-.238f,.035f,.485f,.074f,.49f,Oak,.055f,Grain);
        f.B(0,-.303f,.126f,.16f,.108f,.213f,Mint,.03f);
        f.Disc(0,-.198f,0,.16f,.016f,Gold);
        Finish(f,stand);
        var roll=cabinRolls[i]=PaperModel(stand,"Cabin roll");
        roll.localScale=PostSize;
        roll.gameObject.SetActive(s.stock[i]>0);
        toCabins[i]=default;
    }
    void LiftRoll(ref RollArc arc,int slot){
        var shelf=shelfRolls[slot];
        arc.Launch(shelf.position+shelf.up*RollCenter,shelf.rotation,Vector3.one);
        shelfTimers[slot]=.49f;
        shelf.localScale=Vector3.one*.001f;
    }
    void TakePaper(){
        int n=s.rolls++;
        // Three visible rolls replenish in .49s, before the fourth pickup at .60s.
        int slot=n%shelfRolls.Length;
        LiftRoll(ref toHands[n],slot);
        var roll=rolls[n].transform;
        toHands[n].Pose(roll,StackHome(n),HandSize);
        Ping(cast.finish);
        Store();
    }
    void DeliverPaper(int i){
        int n=--s.rolls;
        var from=rolls[n].transform;
        toHands[n]=default;
        StockCabin(i,from);
    }
    void StockCabin(int i,Transform from){
        var roll=cabinRolls[i];
        toCabins[i].Launch(from.position,from.rotation,from.lossyScale);
        toCabins[i].Pose(roll,Vector3.zero,PostSize);
        roll.gameObject.SetActive(true);
        s.stock[i]=cast.economy.customersPerToiletPaperPack;
        Ping(cast.finish);
        Store();
    }
    void AdvancePaper(float dt){
        for(int n=0;n<toHands.Length;n++){
            if(toHands[n].left<=0)continue;
            toHands[n].left=Mathf.Max(0,toHands[n].left-dt);
            toHands[n].Pose(rolls[n].transform,StackHome(n),HandSize);
        }
        for(int i=0;i<toCabins.Length;i++){
            if(toCabins[i].left<=0)continue;
            toCabins[i].left=Mathf.Max(0,toCabins[i].left-dt);
            toCabins[i].Pose(cabinRolls[i],Vector3.zero,PostSize);
        }
        RestockDisplay(dt);
    }
    void PoseStack(Vector3 center){
        stackCenter=center;
        for(int n=0;n<s.rolls;n++){
            var roll=rolls[n].transform;
            // Re-evaluate after the walking animation moved the hands this frame.
            if(toHands[n].left>0)toHands[n].Pose(roll,StackHome(n),HandSize);
            else roll.localPosition=StackHome(n);
        }
    }
}
}
