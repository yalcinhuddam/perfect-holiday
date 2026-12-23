using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    readonly Transform[] rest=new Transform[PlotCount],buildings=new Transform[ids.Length],doors=new Transform[PlotCount],props=new Transform[PlotCount*3];
    GameObject[] rolls;
    readonly GameObject[] drink=new GameObject[PlotCount];
    readonly Animator[] pour=new Animator[PlotCount];
    Transform tide;
    void MakeBeach(){
        var ground=Node(transform,"Sunny Beach",Vector3.zero);
        tide=Node(ground,"Floating rings",Vector3.zero);
        MakeLagoon(ground);
        Landscape(ground,false);
        Pier(ground);
        for(int j=0;j<5;j++)Revenue(ground,j,j<3?Tip(j):j==3?bank:WcPay(0));
        Welcome(Node(ground,"Welcome",P(CounterX,0,CounterZ)),counters[0]);
        var bones=player.GetComponentsInChildren<Transform>();
        leftPalm=System.Array.Find(bones,t=>t.name=="LeftHand");
        rightPalm=System.Array.Find(bones,t=>t.name=="RightHand");
        MakeStack();
    }
    void OpenPalm(){
        var sand=Node(transform,"Palm Beach",V(Offset(1)));
        ShowEastShore();
        Landscape(sand,true);
        for(int i=3;i<=6;i++)Revenue(sand,i+2,(i==6?WcPay(1):Tip(i))-Offset(1));
    }
    void Refresh(int slot){
        int i=Plot(slot);
        int n=s.rank[slot];
        bool previewing=i>=0&&s.pendingDesign==i+1;
        if(previewing)n++;
        if(slot==Supplier){if(n>0)OpenSupplier();return;}
        if(slot==5&&n>0){OpenDesk();return;}
        if(slot>=Outer&&IsCleaner(slot)&&wingHelp[Wing(slot)-3])return;
        if(slot==3&&helper||slot==PalmStaff&&palmHelper||slot==CoralStaff&&coralHelper)return;
        if(buildings[slot]){buildings[slot].gameObject.SetActive(false);Destroy(buildings[slot].gameObject);}
        Vector2 anchor=i>=0?sites[i]:Pad(slot);
        var r=buildings[slot]=Node(transform,n==0?"Plot":names[slot],V(anchor));
        if(n==0){
            if(i>=0)PlotStakes(r);
            return;
        }
        if(i>=0){
            int style=previewing?preview:s.styles[i];
            if(Bar(i))SetBar(r,i,n,style);
            else SetLounger(r,i,n,style);
        }
        if(IsCleaner(slot)){
            var uniform=Resources.Load<GameObject>("Eylul");
            var attendant=Actor(uniform?uniform:cast.cleaner,staffWait[RegionOf(slot)],HotelActor.Role.Cleaner);
            if(uniform){
                var shoes=attendant.GetComponentInChildren<SlideContact>();
                shoes.surfaceHeight=DeckHeight;
            }
            if(slot==3)helper=attendant;
            else if(slot==PalmStaff)palmHelper=attendant;
            else if(slot==CoralStaff)coralHelper=attendant;
            else wingHelp[Wing(slot)-3]=attendant;
        }
        if(IsWC(slot))InstallFacilities(r,RegionOf(slot)*3);
    }

    // Match the circular and rectangular plinths used by both catalogues.
    float DeckHeight(Vector3 foot){
        for(int i=0;i<Count;i++){
            if(Tier(i)<2)continue;
            Vector2 d=new Vector2(foot.x,foot.z)-sites[i];
            bool round=Tier(i)==2||s.styles[i]==1;
            float clearance=round?1.84f-d.magnitude:Min(1.86f-Abs(d.x),1.58f-Abs(d.y+.058f));
            if(clearance>-.10f)return (round ? .169f : .165f)*SmoothStep(0,1,InverseLerp(-.10f,.055f,clearance));
        }
        return 0;
    }

    Transform leftPalm,rightPalm;
    void LateUpdate(){
        if(s!=null){PoseLuggage();PoseRecycling();PoseBars();PoseDesk();PoseCleaning();PoseSupplier();PoseRide();}
        if(!leftPalm||!rightPalm||!rolls[0]||(!rolls[0].activeSelf&&!(carriedTowel&&carriedTowel.gameObject.activeSelf)))return;
        // Follow the original carry pose without overriding either hand's animation.
        Vector3 center=player.transform.InverseTransformPoint((leftPalm.position+rightPalm.position)*.5f);
        // Keep carried rolls clear of the working hands.
        if(job>=0)center=new Vector3(-.43f,.69f,.035f);
        else center.x=Mathf.Clamp(center.x,-.11f,.11f);
        center.y=Mathf.Clamp(center.y-.065f,.68f,.82f);
        if(job<0)center.z=Mathf.Clamp(center.z+.115f,.415f,.78f);
        if(Mounted)center=player.transform.InverseTransformPoint((leftPalm.position+rightPalm.position)*.5f)+P(0,.015f,.108f);
        if(s.holdingTowel&&carriedTowel){
            carriedTowel.localPosition=center+Vector3.up*.028f;
            return;
        }
        PoseStack(center);
    }
    float Done(int j){
        if(job==j)return Mathf.Clamp01(elapsed);
        if(staffJob==j)return Mathf.Clamp01(staffTime/CleanerStats(s.rank[3]).seconds);
        if(j>=27&&wingJob[j/9-3]==j)return Clamp01(wingTime[j/9-3]/CleanerStats(s.rank[WC(j/9)-1]).seconds);
        if(coralJob==j)return Mathf.Clamp01(coralTime/CleanerStats(s.rank[CoralStaff]).seconds);
        if(palmJob==j)return Mathf.Clamp01(palmTime/CleanerStats(s.rank[PalmStaff]).seconds);
        return 0;
    }
    void DirtVisual(int i){
        int j=i*3;
        if(!props[j])return;
        float a=Mess(j),b=Mess(j+1),c=Mess(j+2);
        if(s.pendingDesign==i+1)a=b=c=0;
        if(Bar(i)){
            // The first task always straightens the actual guest's stool.
            bool right=s.lastRight[i];
            props[j].localRotation=right?Quaternion.identity:Quaternion.Euler(-25*a,0,49*a);
            props[j+1].localRotation=right?Quaternion.Euler(-25*a,0,-49*a):Quaternion.identity;
            blenders[i].localPosition=blenderHomes[i];
            blenders[i].localRotation=Quaternion.Euler(-8*b,0,32*b);
            if(occupied[i])return;
            // Leave the used cup where the guest put it down.
            int side=s.lastRight[i]?1:-1;
            var glass=props[j+2];
            glass.localPosition=GlassRest(i);
            glass.localRotation=Rot(0,90-side*47,14*c);
            glass.localScale=Vector3.one*(BarVisit.CupSize*c);
            glass.gameObject.SetActive(c>0);
            return;
        }else{
            props[j].localRotation=Quaternion.Euler(0,38*a,0);
            props[j].localScale=new(1-.19f*a,1+a,1-.53f*a);
            var shade=props[j+1];
            if(curtains[i]!=null)curtains[i].SetLoose(b);
            else{
                shade.localRotation=Quaternion.Euler(0,-15*b,26*b);
                shade.localScale=new(1-.32f*b,1-.22f*b,1);
            }
        }
        if(freshDrink[i])freshDrink[i].SetActive(c<=0);
        props[j+2].gameObject.SetActive(c>0);
        props[j+2].localScale=Vector3.one*(c>0?c:1);
        props[j+2].localRotation=Quaternion.Euler(0,0,32*c);
    }
}
}
