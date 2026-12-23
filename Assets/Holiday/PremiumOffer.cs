using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    const float CrownRadius=.88f, CrownDelay=.54f;
    int crownPad=-1,crownPlot=-1;
    float crownHold;
    bool crownShown;

    bool HasCrown(int i)=>i>=0&&i<Count&&Tier(i)==3&&s.styles[i]!=2;
    bool CanOfferCrown=>Application.isEditor||ShowRewardedVideo!=null;
    void CheckCrown(Vector2 p,bool stopped,float dt){
        int at=-1;
        if(CanOfferCrown){
            for(int i=0;i<Count;i++){
                if(HasCrown(i)&&Near(p,upgrades[i],CrownRadius)){at=i;break;}
            }
        }
        if(at!=crownPad){
            crownPad=at;crownHold=0;crownShown=false;
        }
        if(!stopped)crownHold=0;
        if(at<0||!stopped||crownShown||Modal||Guided||pause)return;
        crownHold+=dt;
        if(crownHold<CrownDelay)return;
        PrepareCards(3,Bar(at));
        crownPlot=at;crownShown=true;held=false;designError=0;
    }
    void CloseCrown(){
        if(reward!=RewardKind.None)return;
        crownPlot=-1;held=false;designError=0;
        // Leave the latch set until the player walks off this specific pad.
    }
    void RequestCrown(){
        if(!HasCrown(crownPlot)||reward!=RewardKind.None)return;
        int plot=crownPlot;
        designError=0;
        RequestMovie(RewardKind.Crown,"ad_rewarded_room_upgrade",()=>ApplyCrown(plot));
    }
    void ApplyCrown(int plot){
        if(plot<0||plot!=crownPlot||reward!=RewardKind.None)return;
        CloseCrown();
        if(!HasCrown(plot))return;
        // A style conversion, never a new tier. Keep the band quoted at check-in.
        s.styles[plot]=2;
        Refresh(Slot(plot));
        Ping(cast.unlock);
        Flush();
    }

    void CrownMarks(){
        if(!CanOfferCrown)return;
        for(int i=0;i<Count;i++){
            if(!HasCrown(i))continue;
            var p=Project(upgrades[i],.04f);
            if(!OnBeach(p,32))continue;
            var badge=Box(p.x,p.y,68,61);
            Pill(badge,new Color(.1f,.045f,.14f,.54f),12);
            VipCrown(Box(p.x,p.y-9,38,36));
            Caption(Box(p.x,p.y+17,64,18),"YÜKSELT",13,Color.white,1,HudNavy);
        }
    }
    void CrownOffer(float x,float y){
        int i=crownPlot;
        bool bar=Bar(i);
        var plum=Tint("50217e");
        var gold=Tint("ffb721");
        Pill(new(0,0,w,h),new Color(.04f,.02f,.11f,.69f),0);
        var panel=Box(x,y+17,300,394);
        Pill(Grow(Drop(panel,5),4),Tint("92431f"),25);
        Pill(Grow(panel,4),gold,24);
        HudGloss(panel,Tint("9845d7"),21);
        var title=Box(x,y-162,308,44);
        Pill(Drop(title,4),Tint("9c4b23"),21);
        HudGloss(title,Yellow,21);
        Caption(Box(x-8,y-162,226,36),bar?"PREMIUM BAR":"PREMIUM ŞEZLONG",23,Color.white,2,Tint("994218"));
        var close=Box(x+133,y-163,36,36);
        Pill(Grow(close,2),Milk,21);
        HudGloss(close,Pink,18);
        Caption(close,"X",22,Color.white,1,Tint("902d30"));
        if(Tap(Grow(close,4))){CloseCrown();return;}

        Caption(Box(x,y-113,264,26),"Premium’a yükselt",21,Color.white,1,plum);
        Caption(Box(x,y-88,264,24),"Her yeni misafirden daha fazla kazan",15,Milk);
        void Tile(float cx,int style,float size){
            var r=Box(cx,y-8,size,size);
            Pill(Grow(Drop(r,4),3),plum,17);
            Pill(Grow(r,3),style==2?Yellow:Milk,16);
            HudGloss(r,style==2?Tint("e192ff"):Tint("8ceeea"),14);
            GUI.DrawTexture(r,styleCards[CardIndex(bar,3,style)],ScaleMode.ScaleToFit);
        }
        Tile(x-82,s.styles[i],92);
        Tile(x+78,2,106);
        VipCrown(Box(x+126,y-57,37,35));
        var matrix=GUI.matrix;
        var tip=new Vector2(x+10,y-8);
        Pill(Box(x-7,y-8,31,7),Yellow,3);
        for(int k=-1;k<=1;k+=2){
            GUIUtility.RotateAroundPivot(45*k,tip);
            Pill(new(tip.x-19,tip.y-3.5f,22,7),Yellow,3);
            GUI.matrix=matrix;
        }
        int current=e.rent[Band(3,s.styles[i])],next=e.rent[Band(3,2)];
        var value=Box(x,y+91,267,64);
        Pill(value,new Color(.17f,.045f,.32f,.42f),14);
        SpriteRegion(Box(x-49,y+90,48,46),897,742,36,35);
        Caption(Box(x+24,y+89,115,43),"+%"+Mathf.RoundToInt(100f*(next-current)/current),33,Color.white,2,plum);
        if(designError>0)Caption(Box(x,y+135,270,20),notice,14,Milk);
        var button=Box(x,y+170,158,42);
        Pill(Drop(button,4),Tint("bf570b"),21);
        HudGloss(button,Yellow,21);
        Caption(button,ShowRewardedVideo==null?"Video • Test":"Video izle",19,Color.white,2,Tint("aa5013"));
        if(Tap(button))RequestCrown();
    }
}
}
