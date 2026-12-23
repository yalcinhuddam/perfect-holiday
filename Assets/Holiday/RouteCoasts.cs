using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Save slots 0..18 precede the transfer. Each new wing has one gate, three
    // businesses, one employee and a WC. The final slot is the ticket payment.
    const int Outer=19,Ticket=43;
    static int WingGate(int z)=>Outer+6*(z-3);
    static int Wing(int slot)=>3+(slot-Outer)/6;
    static bool IsWingGate(int i)=>i>=Outer&&i<Ticket&&(i-Outer)%6==0;
    static bool PaperGate(int i)=>i==CoralGate||IsWingGate(i);
    static bool IsWC(int i)=>i==4||i==PalmWC||i==CoralWC||i>=Outer&&i<Ticket&&(i-Outer)%6==5;
    int OpenZones {
        get{
            if(!CoralOpen)return Expanded?2:1;
            int z=3;
            while(z<7&&s.rank[WingGate(z)]>0)z++;
            return z;
        }
    }
    int NextGate=>OpenZones switch {1=>Gate,2=>CoralGate,7=>Ticket,_=>WingGate(OpenZones)};
    static float Side(int z)=>z%2==1?-1:1;
    static float Aisle(int z)=>z<3?0:Side(z)*22.45f;
    static readonly Vector2[] routePoints={Hotel(9.87f,-41.25f),Hotel(-24.83f,-41.25f),
        Hotel(14.75f,-26.25f),Hotel(-29.75f,-26.2f),Hotel(-7.3f,-49.55f)};
    static Vector2 OuterPad(int slot){
        if(slot==Ticket)return routePoints[4];
        int z=Wing(slot);
        if(IsWingGate(slot))return routePoints[z-3];
        if(IsWC(slot))return new(Aisle(z),z<5?43.77f:11.26f);
        return new(Aisle(z),z switch {3=>30.61f,4=>33.18f,5=>13.24f,_=>13.74f});
    }
    int RegionAt(Vector2 p){
        if(!CoralOpen)return Expanded&&p.y>=Seam?1:0;
        if(Abs(p.x)>18){
            int z=p.x<0?3:4;
            if(p.y<23&&OpenZones>z+2)z+=2;
            if(z<OpenZones)return z;
        }
        return p.y>=Seam+Span?2:p.y>=Seam?1:0;
    }
    // Follow the T-junction instead of taking a shortcut through the lagoon.
    static Vector2 Junction(float x)=>new(x,41.25f);
    static Vector2 RouteGuide(Vector2 p,Vector2 target){
        float from=Abs(p.x)>18?22.45f*Sign(p.x):0;
        float to=Abs(target.x)>18?22.45f*Sign(target.x):0;
        if(from==to&&!(from==0&&Abs(target.x)>12&&Abs(p.y-41.25f)>2))return target;
        if(Abs(p.y-41.25f)>1.65f)return Junction(from);
        return Abs(target.x-p.x)>5?Junction(to==0&&Abs(target.x)>12?target.x:to):target;
    }
    readonly HotelActor[] wingHelp=new HotelActor[4];
    readonly WorkRig[] wingMotion=new WorkRig[4];
    readonly int[] wingJob={-1,-1,-1,-1};
    readonly float[] wingTime=new float[4];
    void OpenWing(int z){
        float sign=Side(z);
        var root=Node(transform,names[WingGate(z)],Vector3.zero);
        float low=z<5?22.6f:-7.4f;
        ExtendShore(sign<0?"_OuterLeft":"_OuterRight",Shelf(24.9f*sign,(52.6f+low)/2,8.85f,(52.6f-low)/2));
        var f=new Forms();
        if(z<5)for(int n=1;n<4;n++)
            f.B((16.8f+n*1.68f)*sign,.01f,41.22f,1.31f,.075f,.69f,"ffe9bf",.3f);
        for(int n=z<5?0:15;n<(z<5?15:39);n++)
            f.B(Aisle(z)+.08f*Sin(n),.01f,41.2f-n*1.22f,1.25f,.075f,.68f,"ffe9bf",.31f);
        CoconutPalm(root,sign*32.9f,z<5?49:15,3.8f);
        for(int i=z*3;i<z*3+3;i++){
            Star(f,V(sites[i]+new Vector2(-sign*3.9f,1.37f),.06f),i);
            Revenue(root,TipPile(i),Tip(i));
        }
        Finish(f,Node(root,"Kıyı yolu",Vector3.zero));
        Revenue(root,WingCash(z),WcPay(z));
        for(int i=WingGate(z)+1;i<=WC(z);i++)Refresh(i);
    }
    bool WingLimits(Vector2 old,ref Vector2 p){
        if(!CoralOpen)return false;
        if(old.y>51.7f&&Abs(old.x)<=3.3f||p.y>51.7f&&Abs(p.x)<=3.17f){
            p.x=Clamp(p.x,-3.11f,3.17f);
            if(p.y>54.7f&&s.trip.delivered==5){
                p.x=Clamp(p.x,-1.25f,1.15f);
                p.y=Min(p.y,56.5f);
            }else p.y=Min(p.y,54.7f);
            return true;
        }
        int z=p.x<0?3:4;
        if(OpenZones<=z||Abs(p.x)<=18&&Abs(old.x)<=18)return false;
        if(Abs(old.x)<=18&&(p.y<38.6f||p.y>44.2f))return false;
        if(Abs(p.x)<18&&p.y>=38.6f&&p.y<=44.2f)return false;
        float minX=p.y>=38.6f&&p.y<=44.2f?17.8f:19.6f;
        p.x=Side(z)*Clamp(Abs(p.x),minX,33);
        p.y=Clamp(p.y,OpenZones>z+2?-6.65f:23.4f,51.7f);
        return true;
    }
}
}
