using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    RenderTexture vipPortrait;

    // Render the actual guest once, without changing the live camera or actor pose.
    void CaptureVip(){
        if(vipPortrait&&vipPortrait.IsCreated())return;
        var rig=new GameObject("VIP portrait"){hideFlags=HideFlags.HideAndDontSave};
        var camera=rig.AddComponent<Camera>();
        camera.enabled=false;
        camera.orthographic=true;
        camera.orthographicSize=1.57f;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.nearClipPlane=.1f;
        camera.farClipPlane=10;
        camera.allowHDR=false;
        camera.cullingMask=1<<31;
        var actor=valentina.transform;
        camera.transform.rotation=Quaternion.LookRotation(-actor.forward+Vector3.down*.07f);
        camera.transform.position=actor.position+Vector3.up*1.47f-camera.transform.forward*5;
        var parts=actor.GetChild(0).GetComponentsInChildren<Transform>(true);
        var layers=System.Array.ConvertAll(parts,t=>t.gameObject.layer);
        var active=RenderTexture.active;
        try{
            foreach(var part in parts)part.gameObject.layer=31;
            if(!vipPortrait)vipPortrait=new RenderTexture(384,384,24,RenderTextureFormat.ARGB32){
                name="VIP • Valentina",antiAliasing=4};
            camera.targetTexture=vipPortrait;
            camera.Render();
        }finally{
            for(int i=0;i<parts.Length;i++)parts[i].gameObject.layer=layers[i];
            RenderTexture.active=active;
            camera.targetTexture=null;
            Destroy(rig);
        }
    }
    Rect VipHudBox=>Box(coast.xMax-48,coast.y+coast.height*.55f,77,90);
    void VipCrown(Rect r){
        GUI.DrawTextureWithTexCoords(r,cast.hudAtlas,new Rect(785/1024f,497/1024f,74/1024f,72/1024f));
    }
    void VipHud(){
        if(vipIntro>0){
            var card=Box(coast.center.x,coast.yMin+239,434,124);
            Pill(Drop(card,6),HudShadow,26);
            Pill(Grow(card,4),Yellow,27);
            HudGloss(card,Tint("7821ae"),24);
            VipCrown(Box(card.x+48,card.center.y,72,72));
            Caption(new(card.x+85,card.y+7,330,35),"Valentina",27,Yellow,2,HudNavy);
            Caption(new(card.x+85,card.y+39,330,28),"Sahili görmeye geliyorum!",22,Milk);
            Caption(new(card.x+85,card.y+66,330,28),"Bol bol bahşiş getirdim.",22,Milk);
            Caption(new(card.x+85,card.y+94,330,24),"ATLA",16,Yellow);
            if(Tap(card))vipIntro=0;
            return;
        }
        if(valentina&&vipTour<=0&&(VipWaiting||s.vip.phase==VisitPhase.Tipping)){
            var p=Project(valentina.Position,3.34f);
            VipCrown(Box(p.x,p.y-9+2*Sin(Time.time*4),43,42));
        }
        if(!VipWaiting)return;
        var r=VipHudBox;
        GUI.DrawTextureWithTexCoords(r,cast.hudAtlas,new Rect(160/1024f,503/1024f,144/1024f,168/1024f));
        VipCrown(Box(r.center.x,r.y+36,51,50));
        int seconds=CeilToInt(VipStay-s.vip.elapsed);
        Caption(Box(r.center.x,r.yMax-13,65,23),$"{seconds/60:00}:{seconds%60:00}",18,HudNavy);
        if(Tap(r))Navigate(VipCircle);
    }

    void VipOffer(float x,float y){
        var violet=Tint("501681");
        var gold=Tint("ffb81d");
        Pill(new Rect(0,0,w,h),new Color(.04f,.02f,.11f,.67f),0);
        var card=Box(x,y,286,412);
        Pill(Grow(Drop(card,5),9),Tint("8b4719"),36);
        HudGloss(Grow(card,8),gold,35);
        Pill(Grow(card,3),Tint("fff197"),30);
        HudGloss(card,Tint("8923c5"),28);
        var title=Box(x,y-194,137,56);
        Pill(Grow(Drop(title,4),3),violet,23);
        HudGloss(Grow(title,3),gold,22);
        HudGloss(title,Tint("a836d6"),20);
        Caption(title,"VIP",41,Yellow,2,violet);
        var close=Box(x+138,y-202,40,40);
        Pill(Grow(close,3),Color.white,22);
        HudGloss(close,Pink,20);
        Caption(close,"X",24,Color.white,1,Tint("912b32"));
        if(Tap(close)){CloseVipPanel();return;}
        for(int i=0;i<10;i++){
            float phase=Repeat(Time.unscaledTime*.27f+.39f*i,1);
            float dx=(i%2==0?1:-1)*(72+37*Sin(i*13.2f+phase*PI));
            float size=21+10*Sin(PI*phase);
            var old=GUI.color;
            GUI.color=new Color(1,1,1,Clamp01(6*Sin(PI*phase)));
            SpriteRegion(Box(x+dx,y-163+218*phase,size,size),897,742,36,35);
            GUI.color=old;
        }
        if(Event.current.type==EventType.Repaint)CaptureVip();
        if(vipPortrait)GUI.DrawTexture(Box(x,y-63,220,220),vipPortrait);
        var stripe=Box(x,y+75,273,52);
        Pill(stripe,violet,15);
        SpriteRegion(Box(x-108,y+76,36,35),897,742,36,35);
        Caption(Box(x+19,y+75,211,47),"BÜYÜK BAHŞİŞLER",23,Yellow,1,HudNavy);
        var gems=Box(x-68,y+157,122,64);
        var video=Box(x+68,y+157,122,64);
        void Face(Rect r,Color fill,Color baseColor){
            Pill(Grow(Drop(r,4),2),baseColor,18);
            Pill(Grow(r,2),Milk,18);
            HudGloss(r,fill,16);
        }
        Face(gems,Tint("178ce0"),DeepSea);
        if(cast.gem)GUI.DrawTexture(Box(x-94,gems.center.y,42,42),cast.gem,ScaleMode.ScaleToFit);
        Caption(Box(x-42,gems.center.y,53,52),VipPrice.ToString(),31,Milk,2,HudNavy);
        Face(video,Yellow,Tint("a05a00"));
        bool test=Application.isEditor&&ShowRewardedVideo==null;
        Pill(Box(x+28,video.center.y,29,23),HudNavy,6);
        Caption(Box(x+29,video.center.y,25,24),"▶",15,Color.white);
        Caption(Box(x+82,video.center.y,77,39),test?"Video • Test":ShowRewardedVideo==null?"Video yok":"ÜCRETSİZ",17,HudNavy);
        if(designError>0)Caption(Box(x,y+113,265,21),notice,14,Milk);
        if(Tap(gems))AcceptVip(true);
        else if(Tap(video))RequestVipVideo();
    }
}
}
