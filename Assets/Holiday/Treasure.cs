using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // The instant reward rotates on collection only. Timers and position are per session.
    static readonly Vector2[] treasureSpots={Hotel(-7.35f,-5.7f),Hotel(-1.9f,-3.3f),Hotel(-7.35f,-18.1f)};
    int treasureIndex,treasureQuote;
    float treasureDelay,treasureLeft,treasureHold,treasureFlight;
    bool treasurePanel,treasureVisited;
    Transform treasureRoot,treasureChest,treasureLid,treasureMoney;
    Texture2D treasureArt;
    Vector2 TreasurePoint=>treasureSpots[treasureIndex];
    bool TreasureLive=>treasureLeft>0&&(Application.isEditor||ShowRewardedVideo!=null);
    int BuiltPlots(){
        int n=0;
        for(int i=0;i<Count;i++)if(Tier(i)>0)n++;
        return n;
    }
    // Hotel 1, the six buildable plots in Sunny Beach and Palm Beach.
    int TreasureAmount=>BuiltPlots()>=8?850:BeachLevel>=3?750:BuiltPlots()>=6?500:s.rank[4]==0?100:
        BuiltPlots()>=4?400:BeachLevel>=2?350:Tier(0)>=3?300:Tier(1)>=2?250:150;

    void ShowTreasure(){
        if(!treasureRoot){
            treasureRoot=Node(transform,"Beach treasure",V(TreasurePoint));
            treasureChest=Instantiate(Resources.Load<GameObject>("HolidayTreasure").transform.Find("Chest"),treasureRoot,false);
            treasureChest.localRotation=Rot(0,-21);
            treasureLid=treasureChest.Find("Lid");
            treasureMoney=treasureChest.Find("Cash");
            Shadow(treasureRoot,P(.09f,0,-.05f),2.65f,1.86f);
            TreasureLight("Ring",P(0,.114f,0),3.58f,-1);
            TreasureLight("Spark",P(-.91f,1.64f,0),.66f,0);
            TreasureLight("Glint",P(-1.23f,1.33f,0),.48f,2);
        }
        treasureRoot.position=V(TreasurePoint);
        treasureChest.localPosition=Vector3.zero;
        treasureChest.localScale=Vector3.one;
        treasureLid.localRotation=Quaternion.identity;
        treasureMoney.gameObject.SetActive(false);
        treasureRoot.gameObject.SetActive(true);
    }
    void EndTreasure(){
        treasurePanel=treasureVisited=false;
        treasureHold=treasureLeft=0;
        treasureDelay=e.bagCooldown;
    }
    void TickTreasure(float dt){
        if(treasureDelay>0)treasureDelay-=dt;
        if(treasureDelay>0)return;
        if(treasureLeft<=0){
            if(BuiltPlots()<3)return;
            treasureLeft=e.bagStay;
        }
        if((treasureLeft-=dt)<=0){
            EndTreasure();
            if(treasureRoot)treasureRoot.gameObject.SetActive(false);
        }else if(TreasureLive){
            if(!treasureRoot||!treasureRoot.gameObject.activeSelf)ShowTreasure();
        }else if(treasureRoot)treasureRoot.gameObject.SetActive(false);
    }
    void CheckTreasure(Vector2 p,bool stopped,float dt){
        if(!TreasureLive||!Near(p,TreasurePoint,.88f)){
            treasureHold=0;treasureVisited=false;return;
        }
        if(!stopped||Modal||Guided||pause||invest>=0){treasureHold=0;return;}
        if(treasureVisited||(treasureHold+=dt)<=.32f)return;
        treasureQuote=TreasureAmount;
        treasurePanel=treasureVisited=true;
        held=false;designError=0;
    }
    void CloseTreasure(){
        if(reward!=RewardKind.None)return;
        treasurePanel=false;held=false;designError=0;
    }
    void RequestTreasure(){
        if(!treasurePanel||!TreasureLive||reward!=RewardKind.None)return;
        designError=0;
        RequestMovie(RewardKind.Treasure,"ad_rewarded_instant_reward",ClaimTreasure);
    }
    void ClaimTreasure(){
        if(!treasurePanel||reward!=RewardKind.None||treasureLeft<=0)return;
        EndTreasure();
        treasureIndex=(treasureIndex+1)%treasureSpots.Length;
        s.cash+=treasureQuote;
        Flush();Ping(cast.coin);
        treasureFlight=1.5f;
    }
    void AnimateTreasure(float dt){
        if(treasureFlight<=0)return;
        treasureFlight=Max(0,treasureFlight-dt);
        float t=1.5f-treasureFlight;
        if(t>=.92f){treasureRoot.gameObject.SetActive(false);return;}
        // The pickup trigger stays on the sand. Lift only the model above the
        // player so the hinge and the bills remain visible at the pickup point.
        float lift=SmoothStep(0,1,t/.35f);
        treasureChest.localPosition=P(0,2.76f*lift-SmoothStep(0,.15f,(t-.35f)/.22f),1.12f*lift);
        treasureLid.localRotation=Rot(SmoothStep(0,51,t/.29f)-SmoothStep(0,3.45f,(t-.29f)/.12f));
        treasureMoney.gameObject.SetActive(t>.11f);
        treasureMoney.localScale=Vector3.one*SmoothStep(0,1,(t-.11f)/.24f);
        treasureChest.localScale=Vector3.one*(1-.24f*lift)*SmoothStep(1,0,(t-.65f)/.27f);
    }
    void TreasureLight(string id,Vector3 pos,float size,float phase){
        var mark=Node(treasureRoot,id,pos);
        mark.localRotation=phase<0?Rot(90):lens.transform.rotation;
        mark.localScale=Vector3.one*size;
        mark.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var mat=new Material(Resources.Load<Shader>("TreasureGlow"));
        mat.SetFloat("_Star",phase);
        palette["Treasure"+id]=mat;
        var renderer=mark.gameObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterial=mat;
    }
    void TreasureBurst(){
        if(treasureFlight<=0||Event.current.type!=EventType.Repaint)return;
        var source=treasureRoot.position;
        var start=Project(new(source.x,source.z+1.12f),3.42f);
        for(int i=0;i<14;i++){
            float u=(1.5f-treasureFlight-.26f-.021f*i)/.96f;
            if(u<=0||u>=1)continue;
            float a=i*2.4f;
            var offset=new Vector2(100*Cos(a),66*Sin(a)-44)*(1+.14f*(i%3));
            var p=Vector2.Lerp(start+offset*SmoothStep(0,1,u/.36f),CashPoint,Pow(u,2.3f));
            float side=36*SmoothStep(0,1,u/.13f);
            SpriteRegion(Box(p.x,p.y,side,side),897,742,36,35);
        }
    }
    static Rect TreasureBox(Vector2 center)=>Box(center.x,center.y+25,476,684);
    void TreasureOffer(){
        if(!treasureArt)treasureArt=Resources.Load<Texture2D>("TreasurePanel");
        float x=coast.center.x,y=coast.center.y+25;
        Pill(new(0,0,w,h),new Color(.025f,.035f,.11f,.65f),0);
        Header();
        GUI.DrawTexture(TreasureBox(coast.center),treasureArt);
        if(treasureQuote!=500){
            var value=Box(x+56,y+127,190,90);
            Pill(value,Tint("30105c"),20);
            Caption(value,"+"+treasureQuote,73,Color.white,3,Tint("170935"));
        }
        if(designError>0)Caption(Box(x,y+319,352,30),notice,19,Color.white,2,HudNavy);
        if(Tap(Box(x+204,y-307,67,67))){CloseTreasure();return;}
        if(Tap(Box(x-3,y+249,390,106)))RequestTreasure();
    }
}
}
