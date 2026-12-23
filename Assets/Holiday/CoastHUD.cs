using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // These are views of the existing save. No separate level, unlock or reward state.
    enum HudPage { None, Menu, Map, Services, Team, Goals, Chest, Learn, Skills, Bronze, Rewards, Income }
    HudPage hudPage;
    int HudStage => Expanded ? 2 : s.rank[2]>0 ? 1 : 0;
    int viewedGoal=-1;
    float guideUntil;
    Vector2? route;
    Texture2D coastIcons,shadeRamp;
    GUIStyle coastType,coastBody;
    static readonly Color HudNavy=Tint("092347"),Ocean=Tint("00baba"),DeepSea=Tint("056478"),
        HudShell=Tint("ffefd8"),Milk=Tint("fff6e9"),HudShadow=new(.03f,.11f,.2f,.32f);
    static readonly System.Globalization.NumberFormatInfo CoastDigits=new(){NumberGroupSeparator="."};
    static string Digits(int n)=>n.ToString("N0",CoastDigits);
    static readonly int[] IconX={26,276,507,745,982,1234},IconY={25,257,507,755,987,1240};
    static Rect Box(float x,float y,float bw,float bh)=>new(x-bw/2,y-bh/2,bw,bh);
    static Rect Grow(Rect r,float by)=>new(r.x-by,r.y-by,r.width+by*2,r.height+by*2);
    static Rect Drop(Rect r,float dy)=>new(r.x,r.y+dy,r.width,r.height);
    // The supplied artboard remains unchanged. The shader builds one masked
    // sprite atlas on the GPU. UV regions below do not include any playable scenery.
    RenderTexture coastArt;
    void PrepareArtwork(){
        var source=Resources.Load<Texture2D>("HolidayReference");
        var mask=new Material(Resources.Load<Shader>("HolidayStencil"));
        coastArt=new RenderTexture(source.width,source.height,0,RenderTextureFormat.ARGB32){
            name="Holiday HUD",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
            hideFlags=HideFlags.HideAndDontSave
        };
        var active=RenderTexture.active;
        Graphics.Blit(source,coastArt,mask);
        RenderTexture.active=active;
        Destroy(mask);
    }
    void SpriteRegion(Rect rect,int x,int y,int dx,int dy){
        if(!coastArt||!coastArt.IsCreated()){
            if(coastArt)Destroy(coastArt);
            PrepareArtwork();
        }
        GUI.DrawTextureWithTexCoords(rect,coastArt,new Rect(x/1536f,1-(y+dy)/1024f,dx/1536f,dy/1024f));
    }
    void LoadCoast(){
        if(coastType!=null)return;
        coastIcons=Resources.Load<Texture2D>("CoastIcons");
        coastType=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("CoastTitle"),alignment=TextAnchor.MiddleCenter,
            padding=new RectOffset(),clipping=TextClipping.Overflow,wordWrap=false,fontStyle=FontStyle.Normal};
        coastBody=new GUIStyle(coastType){font=Resources.Load<Font>("CoastBody")};
        shadeRamp=new Texture2D(1,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        for(int i=0;i<32;i++)shadeRamp.SetPixel(0,i,Color.Lerp(new Color(.70f,.75f,.82f),Color.white,i/31f));
        shadeRamp.Apply(false,true);
    }
    void Icon(int id,Rect box){
        int col=id%5,row=id/5,x=IconX[col],y=IconY[row],dx=IconX[col+1]-x,dy=IconY[row+1]-y;
        GUI.DrawTextureWithTexCoords(box,coastIcons,new Rect(x/1254f,1-(y+dy)/1254f,dx/1254f,dy/1254f));
    }
    void HudGloss(Rect r,Color c,float radius){
        GUI.DrawTexture(r,shadeRamp,ScaleMode.StretchToFill,true,0,c,0,radius);
    }
    // Render glyphs on the physical pixel grid, even when the UI is scaled for a notch.
    static readonly char[] TurkishLetters="ŞşİıĞğÇçÜüÖö".ToCharArray();
    void Caption(Rect r,string title,int size,Color color,float stroke=0,Color outline=default){
        if(Event.current.type!=EventType.Repaint)return;
        var face=title.IndexOfAny(TurkishLetters)>=0?coastBody:coastType;
        var old=GUI.matrix;
        Vector2 origin=old.MultiplyPoint3x4(r.position);
        float scale=old.m00;
        GUI.matrix=Matrix4x4.identity;
        r=new Rect(Round(origin.x),Round(origin.y),Round(r.width*scale),Round(r.height*scale));
        face.fontSize=Max(1,RoundToInt(size*scale));
        float length=face.CalcSize(new GUIContent(title)).x;
        if(length>r.width)face.fontSize=Max(1,FloorToInt(face.fontSize*r.width/length));
        if(stroke>0){
            face.normal.textColor=outline;
            float d=Max(1,Round(stroke*scale));
            for(int i=0;i<8;i++){
                float angle=i*PI/4;
                GUI.Label(new Rect(r.x+Round(Cos(angle)*d),r.y+Round(Sin(angle)*d),r.width,r.height),title,face);
            }
        }
        face.normal.textColor=color;
        GUI.Label(r,title,face);
        GUI.matrix=old;
    }
    void FrameBox(Rect r,Color rim,float radius){
        Pill(Drop(r,5),HudShadow,radius);
        Pill(r,Milk,radius);
        Pill(Grow(r,-3),rim,radius-3);
        Pill(Grow(r,-6),HudShell,radius-6);
        Pill(Grow(r,-8),Milk,radius-8);
    }
    // Per-glyph bearings at the 510-unit design width. Each atlas row is sampled
    // at its native baseline; no extra sharpening of the artist's edge pixels.
    enum Face { Balance, Stars, Price, Level }
    readonly struct Letter {
        public readonly int x,width,gap;
        public Letter(int sourceX,int ink,int after=1){x=sourceX;width=ink;gap=after;}
    }
    static readonly Letter[] BalanceDigits={
        new(358,13),new(1357,8,2),new(853,11),new(1484,11),new(865,13),new(346,11),
        new(879,12),new(-1,10),new(-1,12),new(-1,12),new(1367,5),new(-1,9)
    };
    static readonly Letter[] StarDigits={
        new(158,12),new(668,7,2),new(-1,10),new(1179,9,2),new(-1,11),new(1210,10),
        new(-1,10),new(677,9),new(1190,10),new(-1,10),new(-1,4),new(171,8)
    };
    static readonly Letter[] PriceDigits={
        new(963,16,2),new(937,8,3),new(-1,13,2),new(-1,13,2),new(-1,15,2),new(948,13,2),
        new(-1,14,2),new(-1,12,2),new(-1,14,2),new(-1,14,2),new(-1,6,2),new(-1,10,2)
    };
    static int Glyph(char ch)=>ch=='.'?10:ch=='/'?11:ch-'0';
    static Letter Metric(int n,Face face,bool denominator,bool gem,bool filled,bool grouped){
        if(face==Face.Stars){
            if(denominator&&n==0)return new(filled?707:191,11);
            if(n==11&&filled)return new(687,8);
            if(denominator&&n==3)return new(filled?696:180,10);
            return StarDigits[n];
        }
        if(face==Face.Price)return PriceDigits[n];
        if(gem&&n==0)return new(462,13);
        if(grouped&&n==0)return new(1399,12);
        if(gem&&n==5)return new(1496,11);
        return BalanceDigits[n];
    }
    void NumberLine(Rect r,string value,Face face,bool gem=false){
        if(Event.current.type!=EventType.Repaint||value.Length==0)return;
        int width=0,last=0;
        bool denominator=false,filled=s.stars>0,grouped=value.Contains(".");
        foreach(char ch in value){
            var m=Metric(Glyph(ch),face,denominator,gem,filled,grouped);
            width+=m.width+m.gap;
            last=m.gap;
            denominator|=ch=='/';
        }
        width-=last;
        float height=face==Face.Price?18:face==Face.Stars?13:15;
        float scale=Min(face==Face.Level?1.4f:1,r.width/width);
        int atlasY=face==Face.Stars?428:face==Face.Price?452:400;
        int strip=face==Face.Price?28:24;
        float start=r.center.x-width*scale*.5f;
        start=face==Face.Balance&&width<50?Round(start):Floor(start);
        float top=Round(r.center.y-strip*.5f*scale);
        Color previous=GUI.color;
        for(int pass=0;pass<2;pass++){
            if(pass==0&&face==Face.Level)continue;
            GUI.color=pass==0?HudNavy:face==Face.Level?Tint("623100"):Color.white;
            float x=start;
            denominator=false;
            foreach(char ch in value){
                int n=Glyph(ch);
                var m=Metric(n,face,denominator,gem,filled,grouped);
                float cx=x+m.width*scale*.5f;
                if(pass==1&&m.x>=0&&face!=Face.Level){
                    // Include the antialiased side bearings, without borrowing a neighbour's ink.
                    SpriteRegion(new(x-scale,top,(m.width+2)*scale,strip*scale),m.x-1,atlasY,m.width+2,strip);
                }else{
                    float side=24*scale*height/15;
                    SpriteRegion(Box(cx,r.center.y,side,side),120+n*72,pass==0?222:150,72,72);
                }
                x+=(m.width+m.gap)*scale;
                denominator|=ch=='/';
            }
        }
        GUI.color=previous;
    }

    void StarMeter(Rect r){
        Pill(Drop(r,3),HudShadow,15);
        SpriteRegion(r,92,98,174,30);
        float fill=168*Clamp01(s.stars/(float)Max(Goal,1));
        if(fill>0){
            float cap=Min(13,fill*.5f);
            float x=r.x+3,y=r.y+3;
            SpriteRegion(new(x,y,cap,24),607,101,13,24);
            if(fill>2*cap)SpriteRegion(new(x+cap,y,fill-2*cap,24),639,101,2,24);
            SpriteRegion(new(x+fill-cap,y,cap,24),1236,101,13,24);
        }
        NumberLine(Box(r.center.x+1,r.center.y,r.width,r.height),s.stars+"/"+Goal,Face.Stars);
    }
    // The mockup uses a 510-unit portrait artboard. Wide screens keep the dock centered.
    Rect coast;
    Vector2 StarPoint=>new(coast.x+53,coast.y+48);
    void LayoutCoast(){
        Rect safe=Screen.safeArea;
        if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Screen.width,Screen.height);
        ui=Min(safe.width/510f,safe.height/890f);
        w=Screen.width/ui;h=Screen.height/ui;
        coast=new Rect(safe.x/ui,(Screen.height-safe.yMax)/ui,safe.width/ui,safe.height/ui);
    }
    Rect MenuBox=>new(coast.x+14,coast.y+98,53,53);
    Rect MapBox=>new(coast.x+23,coast.yMax-102,87,88);
    Rect CompassBox=>HudStage==2?new(coast.xMax-84,coast.yMax-277,74,74):new(coast.xMax-107,coast.yMax-99,84,87);
    Rect CoveBox=>Box(coast.center.x,coast.yMax-44,98,75);
    Rect PrizeBox=>new(coast.x+4,coast.yMax-(VipWaiting?306:435),89,90);
    Rect DockBox=>new(coast.center.x-240,coast.yMax-99,480,90);
    bool HudHit(Vector2 input){
        LayoutCoast();
        Vector2 p=new(input.x/ui,h-input.y/ui);
        if(s.trip.away)return islandMap||!s.trip.welcomed||p.y>=coast.yMax-110;
        if(CoralOpen&&TripBadge.Contains(p))return true;
        if(VipWaiting&&VipHudBox.Contains(p))return true;
        if(MenuBox.Contains(p)||p.y<coast.y+85)return true;
        if(HudStage<2&&CoveBox.Contains(p)||HudStage>0&&CompassBox.Contains(p))return true;
        return HudStage==1?MapBox.Contains(p):HudStage==2&&(PrizeBox.Contains(p)||Grow(DockBox,15).Contains(p));
    }
    static bool Tap(Rect r)=>GUI.Button(r,GUIContent.none,GUIStyle.none);
    void OpenHud(HudPage page){
        if(hudPage==HudPage.Learn){s.sawSkills=true;Store();}
        hudPage=page;pause=page!=HudPage.None;held=false;
        if(page==HudPage.Chest||page==HudPage.Goals)viewedGoal=s.claimed;
    }
    void Navigate(Vector2? to=null){
        route=to;guideUntil=Time.time+(to.HasValue?Max(7,Vector2.Distance(player.Position,to.Value)/3+4):7);
        OpenHud(HudPage.None);
    }
    void Header(){
        float x=coast.x,y=coast.y;
        if(s.claimed<2){
            Pill(Box(x+52,y+55,48,48),HudShadow,24);
            SpriteRegion(new(x+10,y+10,82,76),s.claimed==0?10:1036,61,82,76);
        }else{
            Icon(0,new(x+7,y+5,91,84));
            NumberLine(Box(x+53,y+53,42,39),(s.claimed+1).ToString(),Face.Level);
        }
        if(Region>=3)Caption(new(x+92,y+13,173,36),names[WingGate(Region)].ToUpperInvariant(),21,Color.white,3,HudNavy);
        else if(East)Caption(new(x+92,y+13,173,36),Region==2?"MERCAN KOYU":"PALM BEACH",Region==2?21:24,Color.white,3,HudNavy);
        else SpriteRegion(new(x+100,y+17,163,29),100,68,163,29);
        StarMeter(new(x+92,y+47,174,30));
        DrawWallet();
    }
    void MenuShortcut(){
        var menu=MenuBox;
        Pill(Drop(menu,4),HudShadow,16);
        SpriteRegion(menu,14,149,53,53);
        if(!pause&&Tap(menu))OpenHud(HudPage.Menu);
    }
    static readonly HudPage[] DockPages={HudPage.Services,HudPage.Map,HudPage.None,HudPage.Team,HudPage.Goals};
    void Navigation(){
        if(HudStage<2){
            SpriteRegion(CoveBox,205,943,98,75);
            if(!pause&&Tap(CoveBox))Navigate(desk);
        }
        if(HudStage==0)return;
        Pill(Drop(Grow(CompassBox,-5),5),HudShadow,45);
        if(HudStage==1)SpriteRegion(CompassBox,916,925,84,87);
        else SpriteRegion(CompassBox,1452,746,74,74);
        if(!pause&&Tap(CompassBox))Navigate();
        if(HudStage==1){
            var map=MapBox;
            Pill(Drop(Grow(map,-6),6),HudShadow,21);
            SpriteRegion(map,536,921,87,88);
            if(!pause&&Tap(map))OpenHud(HudPage.Map);
            return;
        }
        Pill(Drop(Grow(PrizeBox,-15),8),HudShadow,20);
        if(viewedGoal!=s.claimed&&s.claimed<e.goals.Length)SpriteRegion(PrizeBox,1030,589,89,90);
        else Icon(8,PrizeBox);
        if(!pause&&Tap(PrizeBox))OpenHud(HudPage.Chest);
        Pill(Drop(DockBox,6),HudShadow,45);
        SpriteRegion(new(coast.center.x-243,coast.yMax-119,486,114),1040,905,486,114);
        for(int k=0;k<5;k++){
            float x=DockBox.center.x+(k-2)*91,y=DockBox.center.y;

            if(k==3&&CanImprove){
                PrizeAlarm(x+26,y-26);
            }
            if(!pause&&Tap(Box(x,y,90,88))){
                if(k==2)guideUntil=0;
                OpenHud(k==3&&SkillsOpen?HudPage.Skills:DockPages[k]);
            }
        }
    }

    bool HudButton(float y,string title,bool light=false){
        var r=Box(coast.center.x,y,338,49);
        Pill(Drop(r,3),HudShadow,19);HudGloss(r,light?Ocean:DeepSea,19);
        Caption(Grow(r,-9),title,21,Color.white,1,DeepSea);
        return Tap(r);
    }
    void DetailPage(){
        float x=coast.center.x,y=coast.center.y;
        Pill(new(0,0,w,h),new Color(.02f,.11f,.2f,.52f),0);
        FrameBox(Box(x,y,414,470),Ocean,38);
        void LineAt(float dy,string line,int size=21)=>Caption(Box(x,y+dy,359,40),line,size,HudNavy);
        void Title(int icon,string name){
            Icon(icon,Box(x,y-202,95,95));
            LineAt(-130,name,30);
        }
        switch(hudPage){
            case HudPage.Learn:
            case HudPage.Skills:
            case HudPage.Bronze:
                SkillCard(x,y);
                if(hudPage==HudPage.Bronze||!pause)return;
                break;
            case HudPage.Menu:
                Title(10,"My Perfect Holiday");
                LineAt(-85,s.served+" misafir     "+s.completed+" hazırlık");
                if(HudButton(y-30,"Ödüller  •  "+s.tokens+" jeton"))OpenRewards(PrizeTab.Fund);
                if(HudButton(y+35,"Ekibim"))OpenHud(HudPage.Team);
                if(HudButton(y+101,s.muted?"Sesi aç":"Sesi kapat")){
                    s.muted=!s.muted;audioFx.mute=s.muted;Store();
                }
                break;
            case HudPage.Map:
                Title(6,"Koy haritası");
                if(CoralOpen){
                    for(int z=0;z<8;z++){
                        bool station=z==7;
                        int gate=z<3||station?-1:WingGate(z);
                        bool open=station||z<OpenZones;
                        string title=station?"Servis • "+s.trip.delivered+"/5":z==0?"Sunny Beach":z==1?"Palm Beach":z==2?"Mercan Koyu":names[gate];
                        if(!open)title+=" • "+e.goals[z-1]+" yıldız";
                        var row=Box(x+(z%2==0?-91:91),y-78+z/2*49,175,42);
                        HudGloss(row,open?Ocean:DeepSea,15);
                        Caption(row,title,open?18:14,Milk);
                        if(Tap(row)&&(open||z==OpenZones))
                            Navigate(station?LoadPoint:open?(z==0?desk:Pad(Slot(3*z))):Pad(gate));
                    }
                    if(HudButton(y+118,"Pasif gelir   "+Digits((int)s.passive)+" / 5.000 $",true))OpenHud(HudPage.Income);
                    break;
                }
                if(HudButton(y-72,"Sunny Beach • Gişe"))Navigate(desk);
                if(Expanded){
                    if(HudButton(y-11,"Palm Beach • Loca"))Navigate(Pad(PalmStart));
                }else if(PriceOf(Gate)>0){
                    if(HudButton(y-11,"Palm Beach’i aç   "+Digits(PriceOf(Gate)-s.paid[Gate])+" $"))Navigate(Pad(Gate));
                }else LineAt(-11,"Palm Beach için "+e.goals[0]+" yıldız topla");
                if(PriceOf(CoralGate)>0){
                    if(HudButton(y+50,"Mercan • "+Digits(PriceOf(CoralGate)-s.paid[CoralGate])+" $ + "+RollsDue+" rulo"))Navigate(Pad(CoralGate));
                }else LineAt(50,"Mercan Koyu için "+e.goals[1]+" yıldız topla",19);
                if(HudButton(y+111,"Pasif gelir   "+Digits((int)s.passive)+" / 5.000 $",true))OpenHud(HudPage.Income);
                break;
            case HudPage.Income:
                Title(1,"Pasif gelir");
                IncomePage(x,y);
                break;
            case HudPage.Services:
                Title(9,"Geliştirmeler");
                int count=0;
                for(int i=0;i<ids.Length;i++){
                    if(i==Gate||PaperGate(i)||RegionOf(i)!=Region)continue;
                    int price=PriceOf(i);
                    if(price<=0)continue;
                    var r=Box(x+(count%2==0?-89:89),y-57+count/2*75,170,65);
                    HudGloss(r,DeepSea,16);
                    string due=Digits(price-s.paid[i])+" $";
                    if(i==Supplier&&CandyDue(i)>0)due+=" + "+CandyDue(i)+" şeker";
                    if(IsCleaner(i)&&s.rank[i]==0&&CandyDue(i)>0)due+=" + "+CandyDue(i)+" şeker";
                    if(IsCleaner(i)&&s.rank[i]>0){
                        int sweets=CandyDue(i);
                        if(sweets>0)due+=" + "+sweets+" şeker";
                        var benefit=CleanerBenefit(s.rank[i]);
                        Caption(Box(r.center.x,r.y+13,158,21),"Eylül "+(s.rank[i]+1)+" • "+due,16,Yellow);
                        Caption(Box(r.center.x,r.y+33,158,20),benefit.walk,15,Milk);
                        Caption(Box(r.center.x,r.y+51,158,20),benefit.cleaning,15,Milk);
                    }else{
                        Caption(Box(r.center.x,r.y+18,158,25),UpgradeTitle(i),i==Supplier?15:19,Milk);
                        Caption(Box(r.center.x,r.y+44,150,25),due,18,Yellow);
                    }
                    if(Tap(r))Navigate(Pad(i));
                    count++;
                }
                if(count==0)LineAt(0,"Açık geliştirme yok");
                else LineAt(139,"Konumunu görmek için seç",17);
                break;
            case HudPage.Team:
                Title(11,"Ekibim");
                if(SkillsOpen){
                    if(HudButton(y-83,"Karakter • Seviye "+(s.skill+1)))OpenHud(HudPage.Skills);
                }else LineAt(-82,"Karakter geliştirme "+e.goals[1]+" yıldızda açılır",18);
                LineAt(-52,Lanes==2?"2 gişeci • 2 sıra":clerk?"Gişe • Maya":"Gişe • Sen",19);
                if(Expanded){
                    int rank=s.rank[Supplier];
                    string supply=LoaderActive?"Ege • Çift hız ve WC geliri":rank==0?"Ege • Tedarikçi":($"Ege {rank} • {SupplyStats(rank).capacity} rulo • {SupplyStats(rank).speed:0.##} m/sn").Replace('.',',');
                    LineAt(-27,supply,17);
                }
                if(CoralOpen){
                    if(HudButton(y+13,LoaderActive?"Ege ×2 • "+(s.loaderEnd-RewardNow)+" sn":"Ege’yi hızlandır")){
                        OpenHud(HudPage.None);ShowPrompt(BeachPrompt.Loader);
                    }
                    if(Region>=3)CleanerRow(WC(Region)-1,names[WingGate(Region)],75);
                    else CleanerRow(Region==2?CoralStaff:Region==1?PalmStaff:3,Region==2?"Mercan Koyu":Region==1?"Palm Beach":"Sunny Beach",75);
                }else{
                CleanerRow(3,"Sunny Beach",0);
                if(Expanded)CleanerRow(PalmStaff,"Palm Beach",88);
                else LineAt(94,"Palm Beach kilitli",18);
                }
                void CleanerRow(int slot,string beach,float dy){
                    int rank=s.rank[slot];
                    LineAt(dy,beach+"  •  "+(rank==0?"Sen":"Eylül "+rank+"/"+CleanerRanks),20);
                    if(rank==0)return;
                    var stats=CleanerStats(rank);
                    LineAt(dy+25,($"Yürüme {stats.speed:F2} m/sn   •   Temizlik {stats.seconds:F2} sn").Replace('.',','),16);
                    if(rank>=CleanerRanks){LineAt(dy+48,"En yüksek kademe",16);return;}
                    if(PriceOf(slot)>0){
                        var benefit=CleanerBenefit(rank);
                        LineAt(dy+48,benefit.walk+"   •   "+benefit.cleaning,16);
                    }else{
                        string need=slot>=Outer?"önceki personeli geliştir":slot==CoralStaff?(rank==1?"Ege’yi 2. kademeye yükselt":rank==2?"Otoparkı aç":"Vale al"):slot==3
                            ?rank==1?"İlk şezlongu 2. kademeye yükselt":rank==2?"Maya’yı işe al":"Sahil barını 3. kademeye yükselt"
                            :rank==1?"Palm Beach WC’sini aç":rank==2?"İkinci gişe görevlisini işe al":"Bölge 3’te ilk alanı 3. kademeye yükselt";
                        LineAt(dy+48,(rank+1)+". kademe için "+need,15);
                    }
                }
                break;
            case HudPage.Goals:
                Title(12,"Yıldız hedefleri");
                for(int i=0;i<e.goals.Length;i++){
                    float dy=-73+i*32;
                    Caption(Box(x-85,y+dy,143,30),e.goals[i]+" yıldız",19,HudNavy);
                    Caption(Box(x+77,y+dy,166,30),i<s.claimed?"Alındı":i==s.claimed?"Sıradaki":"Kilitli",19,i<=s.claimed?Aqua:HudNavy);
                }
                break;
            case HudPage.Chest:
                Title(8,"Seviye ödülü");
                if(s.claimed<e.goals.Length){
                    LineAt(-72,"Sonraki hedef   "+Goal+" yıldız");
                    StarMeter(Box(x,y-15,174,30));
                    LineAt(47,Digits(e.money[s.claimed])+" $    +    "+e.tokens[s.claimed]+" jeton",24);
                    LineAt(99,"Hedefe ulaşınca ödül ekranı açılır",17);
                }else LineAt(0,"Tüm seviye ödülleri alındı");
                break;
        }
        if(HudButton(y+181,hudPage==HudPage.Menu?"Devam et":"Kapat",true))OpenHud(HudPage.None);
    }
    void OnGUI(){
        if(s==null||!lens)return;
        if(text==null)text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,padding=new RectOffset(),clipping=TextClipping.Overflow};
        LoadCoast();
        var old=GUI.matrix;
        LayoutCoast();
        GUI.matrix=Matrix4x4.Scale(new(ui,ui,1));
        if(OnTour){JourneyOverlay();GUI.matrix=old;return;}
        if(!Modal){
            ShuttleHud();
            if(!pause&&Event.current.type==EventType.Repaint)SceneMarks(CurrentTask());
            MenuShortcut();
            Navigation();
            if(!pause){VipHud();RideCounter();}
        }
        if(!Modal||flightLeft>0||starLeft>0||prompt==BeachPrompt.Recycling){
            Header();
            RewardShortcut();
            DrawFlights();
            TreasureBurst();
        }
        if(treasurePanel&&reward==RewardKind.None)TreasureOffer();
        else if(Modal){
            ui=Min(Screen.width/390f,Screen.height/710f);
            w=Screen.width/ui;h=Screen.height/ui;
            GUI.matrix=Matrix4x4.Scale(new(ui,ui,1));
            Panel();
        }else if(pause&&hudPage==HudPage.Rewards)RewardPanel();
        else if(pause)DetailPage();
        GUI.matrix=old;
    }
}
}
