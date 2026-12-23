using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Keep the lobby post independent of the player's inventory and skill track.
    const int Supplier=12, SupplierRanks=5;
    HotelActor ege;
    int cargo,delivery=-1,stop;
    BarVisit.Limb egeLeft,egeRight;
    static readonly Vector3 EgeSize=new(.76f,.61f,.76f);
    float grasp;
    Transform[] load;
    RollArc[] pickup;
    readonly List<Vector2> run=new(10);

    (float speed,int capacity) SupplyStats(int rank){
        var data=cast.economy.supplierUpgradeData[rank-1];
        return (data.movementSpeed*2.75f,data.capacity);
    }
    string SupplyTitle(){
        int rank=s.rank[Supplier];
        if(rank==0)return "Tedarikçi Ege";
        if(rank>=SupplierRanks)return "Ege • Maksimum";
        var current=SupplyStats(rank);
        var next=SupplyStats(rank+1);
        int delta=Mathf.RoundToInt((next.speed/current.speed-1)*100);
        return delta>0?next.capacity+" rulo • Hız +%"+delta:"Ege • Kademe "+(rank+1);
    }
    void OpenSupplier(){
        if(ege)return;
        ege=Actor(Resources.Load<GameObject>("Ege"),Pad(Supplier),HotelActor.Role.Supplier);
        var shoes=ege.GetComponentInChildren<SlideContact>();
        if(shoes)shoes.surfaceHeight=DeckHeight;
        var rig=ege.GetComponentInChildren<Animator>();
        egeLeft=BarVisit.Limb.Arm(rig,false);
        egeRight=BarVisit.Limb.Arm(rig,true);
        int max=SupplyStats(SupplierRanks).capacity;
        load=new Transform[max];pickup=new RollArc[max];
        for(int i=0;i<max;i++){
            load[i]=PaperModel(ege.transform,"Ege • Rulo "+(i+1));
            load[i].gameObject.SetActive(false);
        }
    }
    int SupplyTarget(){
        int next=-1;
        for(int i=0;i<Count;i++){
            if(s.rank[WC(i/3)]==0||s.stock[i]>0)continue;
            if(next<0||WaitingForRoll(i))next=i;
        }
        return next;
    }
    bool WaitingForRoll(int i){
        // Reservation starts back at the lounger. Give priority to the actual queue.
        if(s.bathing[i]!=1)return false;
        foreach(var trip in trips)
            if(trip.stall==i&&trip.stage==7&&trip.wcWaypoint==FrontStop)return true;
        return false;
    }
    // Use the same clear cross-aisles as guests, then approach the door from outside.
    void SupplyPath(int cabin){
        run.Clear();stop=0;
        var p=ege.Position;
        bool atDepot=p.y<ZoneStart&&Mathf.Abs(p.x)<18;
        float origin=Mathf.Abs(p.x)>18?Mathf.Sign(p.x)*22.45f:0;
        float target=cargo>0?Aisle(cabin/3):0;
        bool sameRow=!atDepot&&origin==target&&cargo>0&&Mathf.Abs(p.y-PaperDrop(cabin).y)<1;
        var corner=new Vector2(Pad(Supplier).x,depot.y);
        var turn=new Vector2(corner.x,2.2f);
        var junction=new Vector2(2.75f,4.38f);
        if(atDepot){
            run.Add(corner);
            if(cargo>0){run.Add(turn);run.Add(junction);run.Add(new(0,6));}
        }else if(!sameRow){
            run.Add(new(p.x,p.y-.4f));run.Add(new(origin,p.y-.4f));
            if(origin!=target){run.Add(Junction(origin));run.Add(Junction(target));}
            if(cargo==0){run.Add(new(0,6));run.Add(junction);run.Add(turn);run.Add(corner);}
        }
        if(cargo==0)run.Add(depot);
        else{
            if(sameRow)run.Add(new(p.x,CabinPath(cabin,2).y));
            else{if(atDepot&&target!=0){run.Add(Junction(0));run.Add(Junction(target));}run.Add(CabinPath(cabin,0));}
            run.Add(CabinPath(cabin,2));
            run.Add(PaperDrop(cabin));
        }
    }
    void TickSupplier(float dt){
        if(!ege)return;
        grasp=Mathf.MoveTowards(grasp,cargo==0?0:1,dt/RollSeconds);
        for(int i=0;i<cargo;i++)pickup[i].left=Mathf.Max(0,pickup[i].left-dt);
        if(delivery<0){
            delivery=SupplyTarget();
            if(delivery<0){ege.Move(ege.Position,Vector2.zero);return;}
            SupplyPath(delivery);
        }
        var stats=SupplyStats(Mathf.Max(1,s.rank[Supplier]));
        if(!Walk(ege,run[stop],stats.speed*(LoaderActive?2:1),dt))return;
        if(++stop<run.Count)return;
        if(cargo==0){
            cargo=stats.capacity;
            for(int i=0;i<cargo;i++){
                LiftRoll(ref pickup[i],shelfRolls.Length-1-i);
                load[i].gameObject.SetActive(true);
            }
            PoseLoad(new(0,.95f,.34f));
        }else if(s.stock[delivery]==0){
            // The player may have reached this door during the trip.
            var paper=load[--cargo];
            StockCabin(delivery,paper);
            paper.gameObject.SetActive(false);
        }
        ege.Carry(cargo>0);
        delivery=-1;
    }
    void PoseSupplier(){
        if(!ege||cargo==0&&grasp<=0)return;
        // Follow shoulder bounce, but keep the stack upright through turns.
        var basis=ege.transform;
        var shoulders=basis.InverseTransformPoint((egeLeft.upper.position+egeRight.upper.position)*.5f);
        Vector3 center=new(shoulders.x*.5f,shoulders.y-.207f,shoulders.z+.315f);
        var blend=Mathf.SmoothStep(0,1,grasp);
        void Grip(BarVisit.Limb arm,float sign){
            var wrist=basis.TransformPoint(center+new Vector3(sign*.168f,-.084f,-.052f));
            var pole=basis.rotation*new Vector3(.64f*sign,-1,-.24f);
            var palm=basis.rotation*Quaternion.LookRotation(new(-sign,.28f,-.25f),new(-sign*.48f,-.12f,-1));
            arm.Reach(wrist,pole,palm,blend);
        }
        Grip(egeLeft,-1);Grip(egeRight,1);
        PoseLoad(center);
    }
    void PoseLoad(Vector3 center){
        for(int i=0;i<cargo;i++)
            pickup[i].Pose(load[i],center+Vector3.up*(i*.437f*EgeSize.y/PlayerScale),EgeSize);
    }
}
}
