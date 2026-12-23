using UnityEngine;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    
    GUIStyle text;
    static readonly Color Ink=Tint("103d55"),Aqua=Tint("008878"),Pink=Tint("d74b39"),Yellow=Tint("ffca39");
    float ui,w,h;
    Vector2 Project(Vector2 p,float height=0){
        Vector3 v=lens.WorldToScreenPoint(V(p,height));
        return new Vector2(v.x/ui,h-v.y/ui);
    }
    void Pill(Rect r,Color c,float corner=12){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,corner);
    }
    void Label(Vector2 p,string msg,int size,Color bg,Color fg,float fraction=0){
        text.fontSize=Mathf.RoundToInt(size*ui);text.normal.textColor=fg;
        float width=text.CalcSize(new GUIContent(msg)).x/ui+size*1.15f;
        float height=size*1.85f;
        Rect r=new(p.x-width/2,p.y-height/2,width,height);
        r.y+=2;Pill(r,new Color(.04f,.15f,.21f,.26f));r.y-=2;Pill(r,bg);
        var scaled=new Rect(r.x*ui,r.y*ui,r.width*ui,r.height*ui);
        GUI.matrix=Matrix4x4.identity;GUI.Label(scaled,msg,text);GUI.matrix=Matrix4x4.Scale(new(ui,ui,1));
        if(fraction>0)Pill(new(r.x+4,r.yMax-4,(width-8)*Mathf.Clamp01(fraction),4),Yellow);
    }
    (string walk,string cleaning) CleanerBenefit(int rank){
        var current=CleanerStats(rank);
        var next=CleanerStats(rank+1);
        int walk=Mathf.RoundToInt(100*(next.speed/current.speed-1));
        int time=Mathf.RoundToInt(100*(1-next.seconds/current.seconds));
        return ("Yürüme hızı +%"+walk,"Temizlik süresi -%"+time);
    }
    string UpgradeTitle(int slot){
        if(slot==Supplier)return SupplyTitle();
        if(slot==5&&s.rank[5]==1)return "2. gişeci • Çift sıra";
        if(IsCleaner(slot)){
            int rank=s.rank[slot];
            if(rank==0)return "Temizlikçi Eylül";
            if(rank>=CleanerRanks)return "Eylül • Maksimum";
            var benefit=CleanerBenefit(rank);
            return "Eylül "+(rank+1)+" • "+benefit.walk+" • "+benefit.cleaning;
        }
        int plot=Plot(slot);
        if(plot>=0&&Bar(plot)&&s.rank[slot]>0)return s.rank[slot]==1?"Bar II":"Bar III";
        if(plot>=0&&!Bar(plot))return s.rank[slot]==0?"Şezlong":s.rank[slot]==1?"Şezlong II":"Loca III";
        return names[slot];
    }
    Texture2D levelArt,rocketArt;
    void DrawFlights(){
        if(starLeft>0&&cast.star){
            for(int i=0;i<starsFlying;i++){
                float t=Mathf.Clamp01((StarTime-starLeft-.07f*i)/(StarTime-.07f*(starsFlying-1)));
                Vector2 p=Vector2.Lerp(Project(starOrigin),StarPoint,t);
                p.y-=68*Mathf.Sin(Mathf.PI*t);
                GUI.DrawTexture(new(p.x-14,p.y-14,28,28),cast.star,ScaleMode.ScaleToFit);
            }
        }
        DrawPayout();
    }
    bool ButtonAt(float x,float y,string title,Color bg,float width=146){
        var rect=new Rect(x-width/2,y-21,width,42);
        Pill(rect,bg);Label(new(x,y),title,14,bg,Color.white);
        return GUI.Button(rect,"",GUIStyle.none);
    }
    static void Art(Rect dest,Texture2D source,float x,float y,float width,float height){
        if(source)GUI.DrawTextureWithTexCoords(dest,source,new Rect(x/360,1-(y+height)/720,width/360,height/720));
    }
    // Isolated previews of the actual imported meshes. No extra per-frame cameras.
    readonly RenderTexture[] styleCards=new RenderTexture[12];
    static int CardIndex(bool bar,int tier,int style)=>(bar?6:0)+(tier-2)*3+style;
    void ReleaseCards(){
        foreach(var card in styleCards)if(card){card.Release();Destroy(card);}
    }
    void PrepareCards(int tier,bool bar){
        var rig=new GameObject("Catalogue camera"){hideFlags=HideFlags.HideAndDontSave};
        var camera=rig.AddComponent<Camera>();
        camera.enabled=false;
        camera.orthographic=true;
        camera.orthographicSize=bar?2.94f:tier==2?2.936f:2.68f;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;
        camera.nearClipPlane=.1f;
        camera.farClipPlane=16;
        camera.allowHDR=false;
        camera.cullingMask=1<<31;
        var origin=new Vector3(0,-100,0);
        camera.transform.rotation=bar?Quaternion.Euler(24,0,0):Quaternion.Euler(39,-9,0);
        camera.transform.position=origin+Vector3.up*(bar?2.2f:tier==2?1.8f:1.65f)-camera.transform.forward*10;
        var active=RenderTexture.active;
        try{
            for(int style=0;style<3;style++){
                int index=CardIndex(bar,tier,style);
                if(styleCards[index]&&styleCards[index].IsCreated())continue;
                var model=Instantiate(bar?BarModel(tier,style):LoungerModel(tier,style),origin,Quaternion.identity).gameObject;
                model.hideFlags=HideFlags.HideAndDontSave;
                try{
                    foreach(var tr in model.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                    model.SetActive(true);
                    if(!styleCards[index])styleCards[index]=new RenderTexture(256,256,0){name=(bar?"Bar ":"Lounger ")+DesignId(tier,style)+" card"};
                    var temp=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                    try{
                        camera.targetTexture=temp;
                        camera.Render();
                        Graphics.Blit(temp,styleCards[index]);
                    }finally{
                        camera.targetTexture=null;
                        RenderTexture.ReleaseTemporary(temp);
                    }
                }finally{model.SetActive(false);Destroy(model);}
            }
        }finally{RenderTexture.active=active;Destroy(rig);}
    }
    void CardText(Rect rect,string title,int size,Color color){
        text.fontSize=Mathf.RoundToInt(size*ui);
        text.normal.textColor=color;
        var m=GUI.matrix;
        GUI.matrix=Matrix4x4.identity;
        GUI.Label(new Rect(rect.x*ui,rect.y*ui,rect.width*ui,rect.height*ui),title,text);
        GUI.matrix=m;
    }
    bool DesignButton(Rect rect,string title,Color color){
        Pill(new(rect.x,rect.y+2,rect.width,rect.height),color*.72f,11);
        Pill(rect,color,11);
        CardText(rect,title,14,Color.white);
        return GUI.Button(rect,"",GUIStyle.none)&&designAge>=Blend+.32f;
    }
    void DrawDesignChoices(int plot){
        int tier=Tier(plot)+1;
        float x=w*.5f;
        float bottom=h-Mathf.Max(38,Screen.safeArea.yMin/ui+12);
        float top=Mathf.Max(58,(Screen.height-Screen.safeArea.yMax)/ui+46);
        Pill(new(x-130,top,260,57),Ink,17);
        CardText(new(x-130,top+4,260,19),Bar(plot)?"BARI GELİŞTİR":"ŞEZLONGU GELİŞTİR",13,Color.white);
        CardText(new(x-130,top+22,260,31),"SEVİYE "+tier,23,Yellow);
        bool gems=GemOption;
        if(gems)Label(new(x,bottom+18),"Elmas   "+s.gems,13,Ink,Color.white);
        if(designError>0)Label(new(x,top+78),notice,14,Ink,Color.white);
        for(int i=0;i<3;i++){
            int band=Band(tier,i);
            bool premium=i==2;
            var fg=premium?Color.white:Ink;
            var bg=premium?Tint("753bb0"):Color.white;
            float t=Mathf.Clamp01((designAge-Blend-.04f*i)/.24f);
            float px=x+(i-1)*119;
            float py=bottom-211+(1-t)*(1-t)*212-(premium&&gems?38:0);
            float height=premium&&gems?249:211;
            Pill(new(px-57,py+4,114,height),new Color(.09f,.08f,.19f,.32f),17);
            Pill(new(px-57,py,114,height),i==preview?Yellow:premium?Tint("c68230"):Ink,17);
            Pill(new(px-53,py+4,106,height-8),bg,14);
            Pill(new(px-48,py+9,96,96),Tint("ffda9f"),11);
            var icon=styleCards[CardIndex(Bar(plot),tier,i)];
            if(icon)GUI.DrawTexture(new(px-48,py+9,96,96),icon);
            CardText(new(px-51,py+105,102,25),premium?"Premium":i==1?"Lagün":"Klasik",16,fg);
            if(cast.star)GUI.DrawTexture(new(px-42,py+137,19,19),cast.star,ScaleMode.ScaleToFit);
            CardText(new(px-22,py+133,24,26),"+"+e.stars[band],14,fg);
            CardText(new(px+5,py+133,43,26),"×"+e.rent[band]/e.rent[0],15,premium?Yellow:Aqua);
            if(GUI.Button(new(px-54,py,108,162),"",GUIStyle.none)&&designAge>=Blend+.32f)PreviewStyle(i);
            if(premium&&gems&&DesignButton(new(px-46,py+164,92,33),StyleGemPrice+" elmas",Tint("157bc7"))){
                PreviewStyle(2);
                ConfirmStyle(true);
                return;
            }
            if(DesignButton(new(px-46,py+height-47,92,35),premium?(Application.isEditor&&ShowRewardedVideo==null?"Video test":"Video"):"Seç",premium?Tint("e47712"):Tint("0a9576"))){
                PreviewStyle(i);
                if(premium)RequestStyleVideo();else ConfirmStyle();
                return;
            }
        }
    }

    // Mirror the editor-only gem packs used by Hotel 1. Closing the shop
    // always returns to the pending design without confirming the upgrade.
    bool gemShop;
    int gemPreview=-1;
    void ClosePacks(){gemShop=false;gemPreview=-1;}
    void ConfirmPack(){
        if(!Application.isEditor||!gemShop||(!GemOption&&!vipPanel)||gemPreview<0||gemPreview>=e.gems.Length)return;
        s.gems+=e.gems[gemPreview];
        ClosePacks();Flush();
    }
    void DrawPacks(float x,float y){
        Pill(new(0,0,w,h),new Color(.03f,.08f,.14f,.74f),0);
        Pill(new(x-177,y-196,354,392),Ink,22);
        CardText(new(x-160,y-185,320,37),"Elmas paketleri",23,Color.white);
        CardText(new(x-160,y-150,320,27),"Bakiye   "+s.gems+"    /    Gereken   "+(vipPanel?VipPrice:StyleGemPrice),15,Yellow);
        if(gemPreview<0){
            for(int i=0;i<e.gems.Length;i++){
                int row=i/3,col=i%3;
                float left=x-161+109*col,top=y-112+row*113;
                Pill(new(left,top,103,107),Color.white,13);
                CardText(new(left,top+4,103,21),e.gems[i].ToString(),17,Ink);
                Art(new(left+19,top+25,65,40),cast.gemPage,31+104*col,378+row*146,90,col==2?56:65);
                if(DesignButton(new(left+6,top+70,91,31),"Test",Aqua)){gemPreview=i;return;}
            }
        }else{
            if(cast.gem)GUI.DrawTexture(new(x-31,y-96,62,62),cast.gem);
            CardText(new(x-150,y-33,300,42),e.gems[gemPreview]+" elmas",22,Color.white);
            if(DesignButton(new(x-99,y+28,198,44),"Testi onayla",Aqua)){ConfirmPack();return;}
        }
        CardText(new(x-164,y+112,328,25),"Unity testi • Gerçek ödeme alınmaz",14,Color.white);
        if(ButtonAt(x,y+161,vipPanel?"VIP’ye dön":"Tasarıma dön",Pink))ClosePacks();
    }

    void Panel(){
        float x=w*.5f,y=h*.5f;
        if(gemShop){DrawPacks(x,y);return;}
        if(externalVideo)return;
        if(reward!=RewardKind.None){
            Pill(new(0,0,w,h),Ink,0);
            if(reward==RewardKind.Transfer){
                Label(new(x,y-76),"Seyahat arası • Unity testi",20,Ink,Color.white);
                if(adLeft>0)Label(new(x,y),Mathf.CeilToInt(adLeft)+" sn",24,Ink,Yellow);
                else if(ButtonAt(x,y+55,"Devam et",Aqua))CloseReward();
                return;
            }
            Label(new(x,y-76),"Ödüllü video  •  Unity testi",19,Ink,Color.white);
            Label(new(x,y-25),adLeft>0?Mathf.CeilToInt(adLeft)+" sn":"Tamamlandı",24,Ink,Yellow);
            if(adLeft>0){if(ButtonAt(x,y+55,"Vazgeç",Pink))CloseReward();}
            else if(ButtonAt(x,y+55,"Ödülü al",Aqua))FinishPreview();
            return;
        }
        if(prompt!=BeachPrompt.None){DrawBeachPrompt(x,y);return;}
        if(ridePanel){RideOffer(x,y);return;}
        if(vipPanel){VipOffer(x,y);return;}
        if(crownPlot>=0){CrownOffer(x,y);return;}
        if(rocket){
            Pill(new(0,0,w,h),new Color(.03f,.06f,.13f,.73f),0);
            if(!rocketArt)rocketArt=Resources.Load<Texture2D>("Rocket2");
            if(offerGate==Gate)Art(new(x-124,y-206,248,398),rocketArt,56,154,248,398);
            else{
                FrameBox(Box(x,y,310,382),Ocean,34);
                Icon(1,Box(x,y-102,115,115));
                Caption(Box(x,y-18,275,40),"Mercan Koyu",27,HudNavy);
                Caption(Box(x,y+47,275,72),"+"+Digits(offers[CoralStart,0].cash*5)+" $",39,DeepSea);
            }
            if(offerDelay<=0&&ButtonAt(x+108,y-224,"X",Pink,42))rocket=false;
            if(ButtonAt(x,y+155,"Video • Test",Aqua,108))Watch(RewardKind.Rocket);
            return;
        }
        if(s.pendingDesign>0){
            if(designAge<Blend)return;
            int plot=s.pendingDesign-1;
            DrawDesignChoices(plot);
            return;
        }
        if(s.pendingLevel==0||starLeft>0)return;
        Pill(new(0,0,w,h),new Color(.035f,.08f,.16f,.75f),0);
        if(!levelArt)levelArt=Resources.Load<Texture2D>("Ding"+(s.pendingLevel+1));
        float f=Mathf.Clamp01(revealAge/.34f);
        float scale=Mathf.SmoothStep(.52f,1,f)+.12f*Mathf.Sin(Mathf.PI*f);
        Art(new(x-151*scale,y-139-134*scale,302*scale,268*scale),levelArt,29,87,302,268);
        if(revealAge<.36f)return;
        Label(new(x,y+39),"SEVİYE ÖDÜLÜ",18,Ink,Yellow);
        Label(new(x-56,y+86),"+"+e.tokens[s.claimed]+" jeton",16,Ink,Color.white);
        Label(new(x+53,y+86),"+"+e.money[s.claimed]+" $",16,Ink,Color.white);
        if(revealAge<Reveal)return;
        if(e.money[s.claimed]>0){
            bool gems=BeachLevel>=4;
            if(gems&&ButtonAt(x-85,y+166,"2 kat • 30 elmas",s.gems>=30?Aqua:Ink,155))Claim(true,true);
            if((Application.isEditor||ShowRewardedVideo!=null)&&ButtonAt(x+(gems?85:0),y+166,
                ShowRewardedVideo==null?"2 kat • Video testi":"2 kat • Video",Aqua,160)){
                int expected=s.pendingLevel;
                RequestMovie(RewardKind.Double,"ad_rewarded_stars_popup",()=>{
                    if(s.pendingLevel==expected)Claim(true,earned:true);
                });
            }
        }
        if(ButtonAt(x,y+232,"Ödülü al",Ink))Claim(false);
    }
}
}
