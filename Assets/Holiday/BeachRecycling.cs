using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    [System.Serializable] sealed class RecyclingState {
        public int[] cleanups=new int[7],count=new int[7],plot=new int[7];
        public long[] ready=new long[7];
        public int held,queued,cycles,cash,gems,tokens,candy;
        public long due;
    }
    RecyclingState Waste=>s.recycling;
    static readonly Vector2 RecycleMachine=Hotel(7.16f,1.03f),RecycleDrop=Hotel(7.2f,3.15f),RecycleCash=Hotel(5.45f,2.3f);
    readonly Transform[] heaps=new Transform[7],bags=new Transform[6];
    int picking=-1;
    float bagTime;
    int BatchSize=>Waste.cycles==0?1:3;
    float TipFactor(int zone)=>CoralOpen?1-.2f*Waste.count[zone]:1;
    Vector2 WasteSpot(int z){
        int i=Waste.plot[z];
        return doorsXZ[i]+(z==2?Vector2.right:Vector2.up)*1.46f-Inward(i)*.88f;
    }
    Transform MakeBag(Transform parent,Vector3 where){
        var bag=Node(parent,"Atık torbası",where);
        var f=new Forms();
        f.Ball(P(0,.24f,0),P(.31f,.28f,.29f),"165564");
        f.Rod(P(0,.34f,0),P(0,.54f,0),.258f,"165564",.068f);
        f.Rod(P(0,.52f,0),P(.04f,.64f,0),.055f,"137e83",.13f);
        f.Rod(P(0,.49f,0),P(0,.54f,0),.091f,"ffb122");
        f.B(.02f,.26f,-.29f,.15f,.16f,.04f,"9af783",.02f);
        Finish(f,bag);
        return bag;
    }
    void SetupRecycling(){
        recyclingIcons=Resources.Load<RecyclingIcons>("RecyclingIcons");
        var machine=Node(transform,"Geri dönüşüm",V(RecycleMachine));
        var f=new Forms();
        f.B(0,.18f,0,2.96f,.36f,1.95f,Oak,.14f);
        f.B(0,1,0,2.57f,1.65f,1.55f,"049f93",.19f);
        f.B(0,1.25f,-.77f,2.19f,.88f,.24f,Cream,.115f);
        f.B(0,1.26f,-.88f,1.94f,.61f,.13f,"123547",.06f);
        f.B(0,.91f,-1.02f,2.11f,.12f,.42f,"ffae23",.05f);
        f.B(0,1.85f,0,2.82f,.22f,1.81f,Cream,.10f);
        f.B(0,.43f,-.83f,1.16f,.35f,.17f,"054251",.07f);
        for(int side=-1;side<=1;side+=2){
            f.B(1.22f*side,1.07f,-.79f,.12f,1.36f,.11f,"f8af46");
            f.B(1.28f*side,1.23f,0,.11f,1.04f,1.18f,"046b69");
            for(int j=0;j<4;j++)f.B(1.35f*side,1.52f-.18f*j,0,.06f,.08f,.8f,Cream);
            Flower(f,P(side*1.14f,1.99f,-.62f),.24f);
        }
        for(int i=-3;i<=3;i++)f.B(.256f*i,1.46f,-.94f,.18f,.13f,.09f,"4c7785",.03f);
        for(int i=-1;i<=1;i++)
            f.Ball(P(.34f*i,.44f,-.943f),P(.096f,.096f,.06f),i<0?"ff6740":i==0?"ffd128":"97ef46");
        f.B(0,1.99f,0,1.48f,.12f,1.38f,"58bc4a",.05f);
        for(int k=0;k<3;k++){
            float a=k*Tau/3;
            var p=Radial(a)*.39f+Vector3.up*2.08f;
            var q=Radial(a+Tau/3)*.39f+Vector3.up*2.08f;
            f.Rod(p,Vector3.Lerp(p,q,.64f),.052f,Cream);
            f.Rod(Vector3.Lerp(p,q,.61f),Vector3.Lerp(p,q,.9f),.14f,Cream,.01f);
        }
        Finish(f,machine);
        Shadow(machine,P(.13f,0,-.12f),3.52f,2.32f);
        Revenue(transform,RecyclePile,RecycleCash);
        for(int z=0;z<OpenZones;z++)ShowWaste(z);
        for(int k=0;k<bags.Length;k++){
            bags[k]=MakeBag(player.transform,Vector3.zero);
            bags[k].gameObject.SetActive(false);
        }
        ProcessBags();
    }
    void PoseRecycling(){
        if(!bags[0])return;
        for(int k=0;k<bags.Length;k++){
            bool show=k<Waste.held&&!playerAtDesk;
            if(bags[k].gameObject.activeSelf!=show)bags[k].gameObject.SetActive(show);
            if(!show)continue;
            var t=player.transform;
            var center=t.InverseTransformPoint((leftPalm.position+rightPalm.position)*.5f);
            bags[k].localPosition=P(0,Max(.67f,center.y)+.41f*k,Max(.48f,center.z));
            bags[k].localScale=Vector3.one*.78f;
        }
    }
    void ShowWaste(int z){
        if(heaps[z])Destroy(heaps[z].gameObject);
        if(Waste.count[z]==0)return;
        heaps[z]=Node(transform,"Geri dönüştürülebilir",V(WasteSpot(z)));
        for(int i=0;i<Waste.count[z];i++)
            MakeBag(heaps[z],i==0?Vector3.zero:P(i==1?.36f:-.36f,0,.47f));
        Shadow(heaps[z],Vector3.zero,1.16f,.79f);
    }
    void TidyBeach(int i){
        var r=Waste;int z=i/3;
        if(r.ready[z]>RewardNow||r.count[z]>=3||++r.cleanups[z]<6)return;
        r.cleanups[z]=0;
        if(r.count[z]++==0)r.plot[z]=i;
        ShowWaste(z);
    }
    void ProcessBags(){
        var r=Waste;
        if(r.cash>0||r.queued<BatchSize)return;
        if(r.due==0){r.due=RewardNow+(r.cycles==0?5:300);Store();}
        if(RewardNow<r.due)return;
        r.queued-=BatchSize;r.due=0;r.cycles++;
        if(r.cycles==1){r.cash=756;r.gems=1;}
        else{
            r.cash=RoundToInt(.8f*System.Array.Find(e.prices,p=>p.id=="zone_"+Min(7,OpenZones+1)&&p.rank==0).cash);
            bool Extra()=>r.cycles%5==0||Random.value<.2f;
            if(Extra())r.gems++;
            if(Extra())r.tokens++;
            if(Extra())r.candy++;
        }
        Flush();
    }
    void RecycleStep(Vector2 p,bool stopped,float dt){
        var r=Waste;
        if(r.held>0&&Near(p,RecycleDrop,1.25f)){r.queued+=r.held;r.held=0;Store();}
        ProcessBags();
        if(r.cash>0&&Near(p,RecycleCash,1.5f)){
            s.gems+=r.gems;s.tokens+=r.tokens;s.candy+=r.candy;
            r.gems=r.tokens=r.candy=0;
            Collect(ref r.cash,RecyclePile,p);
            if(r.cycles==1)ShowPrompt(BeachPrompt.Recycling);
            Flush();
        }
        if(stopped&&CanTakeBag){
            for(int z=0;z<OpenZones;z++){
                if(r.count[z]==0||!Near(p,WasteSpot(z),1.06f))continue;
                if(picking!=z){picking=z;bagTime=0;}
                if((bagTime+=dt)>=BagPickupSeconds){
                    r.held++;bagTime=0;
                    if(--r.count[z]==0)r.ready[z]=RewardNow+420;
                    if(r.count[z]==0||!CanTakeBag)picking=-1;
                    ShowWaste(z);Ping(cast.finish);Store();
                }
                return;
            }
        }
        picking=-1;bagTime=0;
    }
    // A save already records the entire lesson. A completed cycle with unclaimed
    // cash resumes at the reward, while a paid cycle never reopens the tutorial.
    int FirstBagZone(){
        if(Waste.cycles>0||Waste.held>0||Waste.queued>0||Waste.due!=0)return -1;
        int zones=OpenZones;
        for(int z=0;z<zones;z++)if(Waste.count[z]>0)return z;
        return -1;
    }
    bool CanTakeBag=>!s.trip.carry&&!s.holdingTowel&&s.rolls==0&&Waste.held<CarryLimit;
    const float BagPickupSeconds=2;
    RecyclingIcons recyclingIcons;
    static readonly Color Leaf=Tint("86ed20"),ArrowEdge=Tint("e88716");

    void RecyclingArrow(Vector2 center,float scale,Color color,Color edge){
        var original=GUI.matrix;
        GUIUtility.ScaleAroundPivot(Vector2.one*scale,center);
        var upright=GUI.matrix;
        for(int i=1;i>=0;i--){
            var at=center+Vector2.up*(3*i);
            Color fill=i==1?edge:color;
            Pill(Box(at.x,at.y-3,12,26),fill,4);
            for(int sign=-1;sign<=1;sign+=2){
                var mid=at+new Vector2(6*sign,6);
                GUIUtility.RotateAroundPivot(-45*sign,mid);
                Pill(Box(mid.x,mid.y,27,10),fill,5);
                GUI.matrix=upright;
            }
        }
        GUI.matrix=original;
    }
    void RecyclingPointer(Vector2 ground,float height){
        var point=Project(ground,height);
        point.y+=5.6f*Sin(Time.time*5);
        if(OnBeach(point,25)&&!Grow(TripBadge,16).Contains(point))
            RecyclingArrow(point,1.25f,Yellow,ArrowEdge);
    }

    // Cache the 49 fill positions in one atlas. One draw per sweep, no per-frame textures.
    Texture2D bagSweeps;
    void BagProgress(Vector2 spot){
        var point=Project(spot,2.1f);
        if(!OnBeach(point,28))return;
        if(!bagSweeps){
            const int side=72;
            int width=side*7;
            var pixels=new Color32[width*width];
            Color32 blue=Tint("30a1f5"),orange=Tint("ff8721");
            for(int j=0;j<side;j++)for(int i=0;i<side;i++){
                float x=i-35.5f,y=j-35.5f;
                if(x*x+y*y>35*35)continue;
                int threshold=FloorToInt(Repeat(Atan2(x,y)/Tau,1)*48);
                for(int k=0;k<=48;k++)
                    pixels[(j+side*(k/7))*width+i+side*(k%7)]=k>threshold?orange:blue;
            }
            bagSweeps=new Texture2D(width,width,TextureFormat.RGBA32,false){
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
            };
            bagSweeps.SetPixels32(pixels);bagSweeps.Apply(false,true);
        }
        int step=RoundToInt(48*Clamp01(bagTime/BagPickupSeconds));
        float size=Clamp(Vector2.Distance(point,Project(spot+Vector2.right,2.1f)),28,64);
        var box=Box(point.x,point.y,size,size);
        Pill(Drop(box,3),HudShadow,size/2);
        Pill(box,Color.white,size/2);
        GUI.DrawTextureWithTexCoords(Grow(box,-3),bagSweeps,new Rect(step%7/7f,(step/7)/7f,1f/7,1f/7));
        GUI.DrawTexture(Grow(box,-size*.20f),recyclingIcons.bag,ScaleMode.ScaleToFit);
    }
    void RecycleMarks(){
        if(!CoralOpen)return;
        void Mark(Vector2 pos,float height,string text,int width){
            var p=Project(pos,height);
            if(!OnBeach(p,width/2)||Grow(TripBadge,16).Contains(p))return;
            Pill(Box(p.x,p.y,width,32),DeepSea,15);
            Caption(Box(p.x,p.y,width-6,27),text,16,Milk);
        }
        int first=FirstBagZone(),zones=OpenZones;
        for(int z=0;z<zones;z++){
            if(Waste.count[z]==0)continue;
            var spot=WasteSpot(z);
            if(picking==z){BagProgress(spot);continue;}
            if(first==z)RecyclingPointer(spot,2.6f);
            bool blocked=!CanTakeBag&&Near(player.Position,spot,1.06f);
            Mark(spot,1.12f,blocked?"Ellerini boşalt":Waste.count[z]+" torba",blocked?136:82);
        }
        long sec=System.Math.Max(0,Waste.due-RewardNow);
        Mark(RecycleDrop,.16f,"Dönüştür  ×"+BatchSize,130);
        Mark(RecycleMachine,2.32f,sec>0?$"{sec/60:00}:{sec%60:00}":Waste.queued+" / "+BatchSize,78);
        if(Waste.held>0)RecyclingPointer(RecycleDrop,2.4f);
        if(Waste.cash>0){
            Mark(RecycleCash,1.22f,Digits(Waste.cash)+" $",90);
            RecyclingPointer(RecycleCash,2.5f);
        }
        if(LoaderActive)Caption(Box(coast.xMax-65,coast.y+140,122,34),"Ege ×2  "+(s.loaderEnd-RewardNow),17,Milk,2,DeepSea);
    }

    void RecyclingCard(float x,float y){
        var board=Box(x,y,322,410);
        Pill(Drop(board,7),HudShadow,26);
        Pill(board,Tint("85eee5"),26);
        HudGloss(Grow(board,-6),Ocean,21);
        var banner=Box(x,y-192,266,48);
        Pill(Drop(banner,4),ArrowEdge,16);
        HudGloss(banner,Yellow,16);
        Caption(banner,"GERİ DÖNÜŞÜM",23,Color.white,2,Tint("954406"));
        void Row(float dy,Texture2D icon,string top,string bottom){
            var r=Box(x+6,y+dy,258,59);
            Pill(r,DeepSea,29);
            GUI.DrawTexture(Box(x-104,y+dy,67,67),icon,ScaleMode.ScaleToFit);
            Caption(Box(x+26,y+dy-10,191,23),top,16,Color.white);
            Caption(Box(x+26,y+dy+10,191,23),bottom,16,Color.white);
        }
        Row(-108,recyclingIcons.bag,"Torbanın yanında","2 saniye bekle");
        Row(-22,recyclingIcons.machine,"Torbayı makineye","götür");
        Row(64,recyclingIcons.reward,"Ödülünü makinenin","yanından al");
        for(int i=0;i<2;i++)RecyclingArrow(new(x,y-66+86*i),.61f,Leaf,DeepSea);
        Caption(Box(x,y+108,282,22),"Her 3 torba 5 dakikada işlenir.",15,Milk,1,DeepSea);
        Caption(Box(x,y+128,300,22),"Yerdeki her torba bahşişi %20 azaltır.",14,Milk,1,DeepSea);
        var ok=Box(x,y+166,142,42);
        Pill(Drop(ok,4),Tint("00834a"),21);
        HudGloss(ok,Leaf,21);
        Caption(ok,"Tamam",20,Color.white,2,Tint("347b13"));
        if(Tap(new Rect(0,0,w,h)))DismissPrompt();
    }
}
}
