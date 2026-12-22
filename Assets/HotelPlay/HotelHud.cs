using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        static readonly Color Ink=new(.12f,.14f,.22f,1), Sky=new(.19f,.63f,.96f), Lime=new(.68f,.89f,.18f);
        static readonly Color Shadow=new(.04f,.055f,.15f,.32f);
        GUIStyle text;
        Vector2 touchOrigin,stick,starsFrom;
        bool dragging,settings,upgrades;
        float bathTour,hireTour,starTime;
        int starCount;
        AudioSource music;
        readonly Texture2D[] sectors=new Texture2D[49];
        float Scale=>Mathf.Max(.1f,Mathf.Min(Screen.width/360f,Screen.height/640f));
        float W=>Screen.width/Scale;
        float H=>Screen.height/Scale;
        Rect Panel=>new(W/2-68,H/2-118,136,214);
        Rect Gear=>new(2,59,38,38);
        Rect LevelBar=>new(0,8,141,48);

        void InitHud()
        {
            sounds.mute=PlayerPrefs.GetInt(Key+"mute")==1;
            music=gameObject.AddComponent<AudioSource>();
            music.clip=cast.music;
            music.loop=true;
            music.volume=.18f;
            music.mute=PlayerPrefs.GetInt(Key+"silentMusic")==1;
            if(music.clip) music.Play();
        }
        void ReleaseHud()
        {
            foreach(var sector in sectors) if(sector) Destroy(sector);
        }

        bool remodelBreak,breakAfterTour;
        bool HandleMenu()
        {
            if(TickPayout())return true;
            bool click=Input.GetMouseButtonDown(0);
            var p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/Scale;
            if(MobileInput(click,p)) {dragging=false;return true;}
            if(designRoom!=null || data.pendingLevel) {
                dragging=false;
                if(designRoom!=null) { DesignInput(click,p); return true; }
                if(!LevelPanelVisible) {
                    starTime-=Time.deltaTime;
                    Follow(false);
                    return true;
                }
                if(!AdvanceLevelPanel())return true;
                if(click) {
                    if(LevelAccept.Contains(p)) ClaimLevel(false);
                    else if(DoubleButton.Contains(p) && LevelReward>0) WatchReward(()=>ClaimLevel(true));
                    else if(Level>=4 && LevelReward>0 && GemDouble.Contains(p)) {
                        if(data.gems>=30){data.gems-=30;ClaimLevel(true,true);}
                        else OpenShop();
                    }
                }
                return true;
            }
            if(settings || upgrades || bonusOpen) {
                dragging=false;
                var local=p-Panel.position;
                if(Input.GetKeyDown(KeyCode.Escape) || click && (bonusOpen?BonusClose.Contains(p):new Rect(101,-37,36,36).Contains(local))) {
                    if(settings) ObservedBreak("settings_close");
                    if(bonusOpen) ObservedBreak("offer_popup_closed");
                    settings=upgrades=bonusOpen=false;
                } else if(click && bonusOpen) {
                    if(BonusButton.Contains(p)) WatchReward(()=>ClaimBonus());
                    else if(Stash && StashGems.Contains(p) && BonusAvailable) {
                        if(data.gems>=30){data.gems-=30;ClaimBonus(true);}
                        else {bonusOpen=false;OpenShop();}
                    }
                } else if(click && upgrades) {
                    if(new Rect(10,115,116,42).Contains(local)) UpgradePlayer();
                } else if(click && settings) {
                    if(new Rect(8,29,120,32).Contains(local)) sounds.mute=!sounds.mute;
                    if(new Rect(8,62,120,32).Contains(local)) music.mute=!music.mute;
                    PlayerPrefs.SetInt(Key+"mute",sounds.mute?1:0);
                    PlayerPrefs.SetInt(Key+"silentMusic",music.mute?1:0);
                    pendingSave=true;
                }
                return true;
            }
            if(CompassReady && click && Compass.Contains(p)) {
                breakAfterTour=!data.compassSeen;
                data.compassSeen=true;
                tracking=true;
                PreviewUpgrade();
                dragging=false;
                Save();
                return true;
            }
            if(CompassIntro) return true;
            if(SelectWish(click,p)) return true;
            if(click && Gear.Contains(p) || Input.GetKeyDown(KeyCode.Escape)) settings=true;

            return settings || upgrades;
        }

        Vector2 InputDirection()
        {
            var p=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0)) {dragging=true;touchOrigin=p;}
            if(!Input.GetMouseButton(0)) dragging=false;
            stick=dragging ? Vector2.ClampMagnitude((p-touchOrigin)/(40*Scale),1) : Vector2.zero;
            var input=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(stick.magnitude>.1f) input=stick;
            if(Input.GetKey(KeyCode.W))input.y=1;
            if(Input.GetKey(KeyCode.S))input.y=-1;
            if(Input.GetKey(KeyCode.A))input.x=-1;
            if(Input.GetKey(KeyCode.D))input.x=1;
            return -Vector2.ClampMagnitude(input,1);
        }
        void Label(Rect rect,string value,Color color,int size)
        {
            text.fontSize=size;
            text.normal.textColor=color;
            GUI.Label(rect,value,text);
        }
        void Box(Rect rect,Color color,float radius=16)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        static Rect Center(Vector2 p,float size)=>new(p.x-size/2,p.y-size/2,size,size);
        void Dot(Vector2 p,float size,Color color)=>Box(Center(p,size),color,size*.5f);
        Vector2 ProjectPoint(Vector2 p,float height=0) {
            var pixel=view.WorldToScreenPoint(World(p)+Vector3.up*height);
            if(pixel.z<=0) return new Vector2(-10000,-10000);
            return new Vector2(pixel.x,Screen.height-pixel.y)/Scale;
        }
        bool Visible(Vector2 p)=>p.x>-50 && p.x<W+50 && p.y>-50 && p.y<H+50;
        void Tint(Rect rect,Texture2D art,Color color) {
            var previous=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(rect,art,ScaleMode.ScaleToFit);
            GUI.color=previous;
        }

        // Reuse the packed key and broom from the GamePlay atlas. Cache each sweep angle once.
        Texture2D Sector(float progress)
        {
            int step=Mathf.Clamp(Mathf.RoundToInt(progress*48),0,48);
            if(sectors[step]) return sectors[step];
            const int n=96;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            Color32[] pixels=new Color32[n*n];
            for(int j=0;j<n;j++) for(int i=0;i<n;i++) {
                float x=i-47.5f,y=j-47.5f;
                float angle=Mathf.Repeat(Mathf.Atan2(x,y)/(2*Mathf.PI),1);
                var color=angle<step/48f?new Color(1,.53f,.13f):Sky;
                color.a=Mathf.Clamp01(48-Mathf.Sqrt(x*x+y*y));
                pixels[j*n+i]=color;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return sectors[step]=tex;
        }

        void ActionIcon(Vector2 pos,float height,float progress,bool key=false,Texture2D symbol=null) {
            var pt=ProjectPoint(pos,height);
            if(!Visible(pt)) return;
            float size=Mathf.Clamp((ProjectPoint(pos+Vector2.left,height)-pt).magnitude*(key?1.21f:.98f),19,51);
            Dot(pt+Vector2.up*1.5f,size+3,Shadow);
            Dot(pt,size,Color.white);
            GUI.DrawTexture(Center(pt,size*.865f),Sector(progress));
            if(symbol) {
                GUI.DrawTexture(Center(pt,size*.57f),symbol,ScaleMode.ScaleToFit);
                return;
            }
            var uv=key?new Rect(416/512f,124/256f,-80/512f,68/256f):new Rect(248/512f,124/256f,-72/512f,76/256f);
            GUI.DrawTextureWithTexCoords(Center(pt,size*.57f),cast.symbols,uv);
        }
        float CleanerTime(Post p)=>Mathf.Max(.1f,1.65f-Config.cleanerUpgradeSpeedData[p.save.rank-1].serveTime);
        void DrawTasks()
        {
            DrawSigns();
            for(int i=0;i<Lanes && (served>0 || atDesk || data.tutorial);i++)
                ActionIcon(new Vector2(DeskX(i),-1.0f),1.32f,i==0 && atDesk?work:checkInProgress[i]/DeskTime,true);
            if(data.parking && !admitted && carCooldown<=0) ActionIcon(Gate+new Vector2(1.4f,-.5f),2.15f,barrierWork,true,cast.parkingIcon);
            foreach(var r in rooms) {
                if(r.state==Status.Sleeping) {
                    var z=ProjectPoint(Flat(r.sleepSpot),r.sleepSpot.y);
                    if(Visible(z)) for(int j=0;j<3;j++) {
                        float f=Mathf.Repeat(Time.time*.63f+j/3f,1f);
                        Label(Center(z+new Vector2(18*f,-30*f),26),"Z",new Color(1,1,1,1-f),12+(int)(8*f));
                    }
                }
                if(r.state!=Status.Dirty) continue;
                var post=posts[r.zone];
                for(int i=0;i<3;i++) if((r.data.dirt & (1<<i))!=0) {
                    float f=working==r && cleaning==i?work:0;
                    if(post.assignment==r && post.job==i) f=Mathf.Max(f,post.service/CleanerTime(post));
                    var anchor=r.indicators[i];
                    ActionIcon(Flat(anchor),anchor.y,f);
                }
            }
            foreach(var b in baths) if(b.info.open) foreach(var c in b.cabins) {
                if(c.left!=0) continue;
                var p=ProjectPoint(Flat(c.indicator),c.indicator.y);
                if(!Visible(p)) continue;
                float size=Mathf.Clamp((ProjectPoint(Flat(c.indicator)+Vector2.left,c.indicator.y)-p).magnitude*1.44f,23,58);
                Dot(p+Vector2.up*2,size+3,Shadow);
                Dot(p,size,Color.white);
                var red=new Color(.95f,.07f,.18f);
                Dot(p,size*.94f,red);
                Dot(p,size*.70f,new Color(.34f,.08f,.17f));
                GUI.DrawTexture(Center(p,size*.61f),cast.rollIcon);
                Stroke(p,45,size*.78f,size*.123f,red);
            }
            DrawRoomOffers();
            DrawSpecialGoal();
            DrawZoneActions();
            if(!data.tutorial && intro<=0) {
                if(served==0 && !atDesk) Pointer(Desk,2.68f);
                else if(rooms[0].state==Status.Dirty) {
                    for(int i=0;i<3;i++) if((rooms[0].data.dirt & (1<<i))!=0) {Pointer(rooms[0].points[i],3.55f);break;}
                }
            } else if(opened==1 && CanBuild) Pointer(rooms[1].pad,2.15f);
            if(NeedsDeskCash) Pointer(CashPoint,2.15f);
            if(StorageOpen && !data.paperIntroDone) {
                if(data.carrying==0) Pointer(PaperRack,3.1f);
                else foreach(var c in baths[0].cabins) if(c.left==0 && (data.firstCabins&(1<<c.index))==0) {Pointer(c.receiver,1.65f);break;}
            }
            if(CanExpand && !data.pendingLevel) Pointer(ZonePoint,2.55f);
            DrawRoute();
            DrawBonus();
            ShowWish();
        }
        void Stroke(Vector2 center,float angle,float width,float height,Color color)
        {
            var prev=GUI.matrix;
            GUI.matrix=prev*Matrix4x4.TRS(center,Quaternion.Euler(0,0,angle),Vector3.one);
            Box(new Rect(-width/2,-height/2,width,height),color,height/2);
            GUI.matrix=prev;
        }
        void Pointer(Vector2 point,float height)
        {
            var p=ProjectPoint(point,height)+Vector2.up*(4*Mathf.Sin(Time.time*5));
            if(!Visible(p)) return;
            for(int i=1;i>=0;i--) {
                var a=p+Vector2.up*(i*3);
                var color=i==1?new Color(.91f,.53f,.08f):Gold;
                Stroke(a,90,25,12,color);
                Stroke(a+new Vector2(-5,9),47,20,10,color);
                Stroke(a+new Vector2(5,9),-47,20,10,color);
            }
        }
        static string ShortMoney(int amount)=>amount<1000?amount.ToString():(amount/1000f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"K";

        void DrawMenu()
        {
            Box(new Rect(0,0,W,H),new Color(.07f,.11f,.2f,.78f),0);
            if(bonusOpen) {BonusPanel();return;}
            var r=Panel;
            Box(r,Color.white,11);
            var close=r.position+new Vector2(124,-21);
            Dot(close,20,Color.white);
            Stroke(close,45,13,4,Ink);Stroke(close,-45,13,4,Ink);
            Label(new Rect(r.x,r.y+6,r.width,21),settings?"SETTINGS":"PLAYER",Ink,13);
            if(settings) {
                for(int i=0;i<2;i++) {
                    var p=r.position+new Vector2(27,45+i*33);
                    var muted=i==0?sounds.mute:music.mute;
                    var tint=new Color(.48f,.59f,.72f);
                    Tint(Center(p,19),i==0?cast.soundIcon:cast.musicIcon,tint);
                    Label(new Rect(p.x+10,p.y-10,40,20),i==0?"SOUND":"MUSIC",tint,11);
                    Box(new Rect(p.x+65,p.y-4,24,8),muted?tint:Lime,4);
                    Dot(p+new Vector2(muted?71:83,0),12,Ink);
                }
                Label(new Rect(r.x,r.yMax-14,r.width,13),Application.version,Ink,7);
            } else {
                var step=UpgradeStage;
                Label(new Rect(r.x,r.y+35,r.width,31),data.tokens+" TOKENS",Ink,14);
                Label(new Rect(r.x,r.y+78,r.width,23),step==null?"MAX":step.stat.ToUpperInvariant()+" +"+step.gain,Ink,13);
                if(step!=null) {
                    var buy=new Rect(r.x+10,r.y+115,116,42);
                    Box(buy,data.tokens>=step.price?Lime:Color.gray);
                    Label(buy,"UPGRADE  "+step.price,Ink,13);
                }
                if(toastTime>0) Label(new Rect(r.x,r.y+163,r.width,32),toast,Ink,10);
            }
        }
        void OnGUI()
        {
            if(!player || loading || Event.current.type!=EventType.Repaint) return;
            text??=new GUIStyle {font=cast.font,alignment=TextAnchor.MiddleCenter};
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            if(journeyPlaying) DrawDeparture();
            else if(designRoom!=null) DrawDesign();
            else {
                DrawTasks();
                DrawTop();
                DrawCompass();
                if(LevelPanelVisible) DrawLevelPanel();
                if(flightLeft>0) DrawPayout();
            }
            if(dragging) {
                var origin=new Vector2(touchOrigin.x,Screen.height-touchOrigin.y)/Scale;
                Dot(origin,78,Shadow);
                Dot(origin+new Vector2(stick.x,-stick.y)*30,37,new Color(1,1,1,.8f));
            }
            if(settings || upgrades || bonusOpen) DrawMenu();
            if(!journeyPlaying)MobileOverlay();
            if(BannerVisible) DrawBanner();
            GUI.matrix=old;
        }
    }
}
