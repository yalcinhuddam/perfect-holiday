using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    readonly Transform[] rest=new Transform[6],buildings=new Transform[12],doors=new Transform[6],props=new Transform[18];
    readonly GameObject[] rolls=new GameObject[3],drink=new GameObject[6];
    readonly Animator[] pour=new Animator[6];
    Transform tide;
    void MakeBeach(){
        var ground=Node(transform,"Sunny Beach",Vector3.zero);
        tide=Node(ground,"Floating rings",Vector3.zero);
        MakeLagoon(ground);
        Landscape(ground,false);
        Pier(ground);
        for(int j=0;j<5;j++)Revenue(ground,j,j<3?Tip(j):j==3?bank:WcPay(0));
        Welcome(Node(ground,"Welcome",P(0,0,CounterZ)));
        var bones=player.GetComponentsInChildren<Transform>();
        leftPalm=System.Array.Find(bones,t=>t.name=="LeftHand");
        rightPalm=System.Array.Find(bones,t=>t.name=="RightHand");
        for(int i=0;i<3;i++){
            var roll=Node(player.transform,"Paper roll",new(0,.735f+.175f*i,.43f));
            var f=new Forms();
            f.Disc(0,0,0,.23f,.172f,Ice);
            f.Disc(0,.087f,0,.075f,.006f,Wood);
            Finish(f,roll);
            rolls[i]=roll.gameObject;
        }
        foreach(var go in rolls)go.SetActive(false);
    }
    void OpenPalm(){
        var sand=Node(transform,"Palm Beach",P(Span,0,0));
        ShowEastShore();
        Landscape(sand,true);
        var bridge=Node(transform,"Boardwalk",P(Span/2,0,-1.8f));
        var f=new Forms();
        for(int k=-6;k<=6;k++){
            f.B(k*.36f,.01f,0,.355f,.15f,2.2f,k%2==0?Oak:"e19b59",.032f,Plank);
            if(k%3==0)for(int side=-1;side<=1;side+=2)Bollard(f,k*.36f,side);
        }
        Finish(f,bridge);
        for(int i=3;i<=6;i++)Revenue(sand,i+2,(i==6?WcPay(1):Tip(i))-Offset(1));
    }
    void Refresh(int slot){
        int i=Plot(slot);
        int n=s.rank[slot];
        bool previewing=i>=0&&s.pendingDesign==i+1;
        if(previewing)n++;
        if(slot==3&&helper||slot==5&&clerk||slot==PalmStaff&&palmHelper)return;
        if(buildings[slot]){buildings[slot].gameObject.SetActive(false);Destroy(buildings[slot].gameObject);}
        Vector2 anchor=i>=0?sites[i]:pads[slot];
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
        if(slot==3||slot==PalmStaff){
            var uniform=Resources.Load<GameObject>("Eylul");
            var attendant=Actor(uniform?uniform:cast.cleaner,pads[slot],HotelActor.Role.Cleaner);
            if(uniform){
                var shoes=attendant.GetComponentInChildren<SlideContact>();
                shoes.surfaceHeight=DeckHeight;
            }
            if(slot==3)helper=attendant;
            else palmHelper=attendant;
        }
        if(slot==5)OpenDesk();
        if(slot==4||slot==PalmWC)InstallFacilities(r,slot==4?0:3);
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
        if(s!=null){PoseBars();PoseDesk();PoseCleaning();}
        if(!leftPalm||!rightPalm||!rolls[0]||!rolls[0].activeSelf)return;
        // Follow the original carry pose without overriding either hand's animation.
        Vector3 center=player.transform.InverseTransformPoint((leftPalm.position+rightPalm.position)*.5f);
        // Keep carried rolls clear of the working hands.
        if(job>=0)center=new Vector3(-.43f,.69f,.035f);
        else center.x=Mathf.Clamp(center.x,-.11f,.11f);
        center.y=Mathf.Clamp(center.y-.065f,.68f,.82f);
        if(job<0)center.z=Mathf.Clamp(center.z+.115f,.415f,.78f);
        for(int i=0;i<rolls.Length;i++)rolls[i].transform.localPosition=center+Vector3.up*(.175f*i);
    }
    float Done(int j){
        if(job==j)return Mathf.Clamp01(elapsed);
        if(staffJob==j)return Mathf.Clamp01(staffTime/(s.rank[3]>1?.85f:1.15f));
        if(palmJob==j)return Mathf.Clamp01(palmTime/(s.rank[PalmStaff]>1?.85f:1.15f));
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
