using UnityEngine;
using UnityEngine.Video;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        enum Page { Game, Intro, Map, Income, Shop, NoAds, Premium, Choice, Confirm, Offline, Break, Rewards, ElevatorOffer, EventGate, Crown, Rocket, Fund, Tiers, LearnFund, Recycle, ResourcesTour, Loader, Abilities, Stats, Skins, Bronze, LearnPlayer, CandyIntro, GuestIntro, GuestPrize, CardIntro, CardShop, CardPack, Guests, Collections, BookHelp, Nurse, Musketeer, Weekly, WeeklyIntro, WeeklyRules, Journal, Squad, Patrol, Boost, WinterIntro, Lottery, WinterShop, PetTrial, Cloud, Magnet, Sleepy, PetGuide }
        Page page, backPage, confirmFrom;
        VideoPlayer movie;
        float movieStart, shopY, dragStart, shopStart, breakEnd;
        int buying;
        bool shopTouch;
        string notice="";
        static readonly Color Purple=new(.28f,.15f,.58f), MobileGreen=new(.36f,.8f,.05f), Red=new(.97f,.24f,.14f);
        Rect ShopOpen=>new(W-80,0,80,60);
        Rect AdIcon=>new(5,114,44,46);
        Rect CardArea(float w,float h)=>new((W-w)/2,(H-h)/2,w,h);
        Rect ExitAt(Rect r)=>Center(new Vector2(r.xMax-8,r.yMin-8),36);
        Rect MapArea {
            get {
                float h=NavY-55, w=Mathf.Min(W,h*360/662);
                return new Rect((W-w)/2,0,w,h);
            }
        }
        void ShowWelcome() {
            page=Page.Map;
            if(!cast.introMovie) return;
            page=Page.Intro;
            movieStart=Time.realtimeSinceStartup;
            movie=gameObject.AddComponent<VideoPlayer>();
            movie.playOnAwake=false;
            movie.renderMode=VideoRenderMode.APIOnly;
            movie.audioOutputMode=VideoAudioOutputMode.None;
            movie.clip=cast.introMovie;
            movie.isLooping=false;
            movie.loopPointReached+=EndMovie;
            movie.errorReceived+=MovieFailed;
            movie.Play();
        }
        void MovieFailed(VideoPlayer vp,string message) => EndMovie(vp);
        void EndMovie(VideoPlayer vp) {
            if(page!=Page.Intro) return;
            page=Page.Map;
            if(movie) {movie.Stop(); Destroy(movie);}
        }
        void EnterHotel() {
            page=Page.Game;
            if(!data.entered) {
                data.entered=true; data.activeAt=Now; Save();
            }
        }
        void OpenShop() {
            page=Page.Shop;shopTouch=false;notice="";
            shopY=Mathf.Max(0,966+ShopHeader-H);
        }
        void Offer(bool premium,Page previous) {
            page=premium?Page.Premium:Page.NoAds;backPage=previous;notice="";
        }
        bool CanBreak=>Application.isEditor && !AdFree &&
            Time.realtimeSinceStartup>=interAt;
        string choiceSource="offer_popup_closed";
        void CloseOffer() {
            var previous=page;
            page=backPage;
            if(previous!=Page.NoAds || page!=Page.Game || !CanBreak) return;
            if(!data.adChoiceSeen) {
                choiceSource="offer_popup_closed";
                data.adChoiceSeen=true;
                Save();
                page=Page.Choice;
            } else TryBreak();
        }
        // The editor has no mediation provider. Keep previews local and do
        // not infer a filled interstitial from every analytics placement.
        Page resumePage;
        System.Action rewardCompletion;
        const float SkipSeconds=5, PreviewRewardSeconds=15;
        Rect SkipButton=>new Rect(W-58,12,46,46);
        void ObservedBreak(string source) {
            if(Application.isEditor && data.adChoiceSeen) TryBreak(source);
            else InterstitialPoint(source);
        }
        void TryBreak(string source="offer_popup_closed") {
            if(page==Page.Choice)page=Page.Game;
            if(!CanBreak || !InterstitialPoint(source))return;
            // A subscriber may already have handled the request synchronously.
            if(!CanBreak || page!=Page.Game)return;
            StartPreview(null);
        }
        void WatchReward(System.Action completion) {
            if(Application.isEditor && page!=Page.Break && completion!=null) StartPreview(completion);
        }
        void StartPreview(System.Action completion) {
            idleFor=0;
            dragging=false;
            resumePage=page;
            rewardCompletion=completion;
            page=Page.Break;
            breakEnd=Time.realtimeSinceStartup+(completion==null?SkipSeconds:PreviewRewardSeconds);
        }
        void AdInput(bool click,Vector2 p,bool escape) {
            if(page!=Page.Break)return;
            bool ready=Time.realtimeSinceStartup>=breakEnd;
            bool cancel=rewardCompletion!=null && !ready && click && new Rect(W/2-90,H-70,180,44).Contains(p);
            if(!cancel && !escape && !(ready && click && SkipButton.Contains(p)))return;
            if(!ready && rewardCompletion==null)return;
            var complete=rewardCompletion;
            rewardCompletion=null;
            page=resumePage;
            idleFor=0;
            if(complete==null)ConfirmInterstitial();
            else if(ready) {
                if(Level>=5 && !AdFree)data.bannerSeen=true;
                complete();
                Save();
            }
        }
        bool BannerVisible=>Application.isEditor && !AdFree && (data.bannerSeen || Level>=7)
            && (page==Page.Game || page==Page.Sleepy || page==Page.Map || page==Page.Income ||
                page==Page.Weekly || page==Page.Guests || page==Page.Collections || page==Page.PetTrial);
        float NavY=>H-(BannerVisible?44:0);
        void DrawBanner() {
            Box(new Rect(0,H-44,W,44),new Color(.96f,.97f,1),0);
            Label(new Rect(0,H-44,W,44),"TEST AD  ·  BANNER",Ink,12);
        }
        void DrawAdPreview() {
            int remain=Mathf.Max(0,Mathf.CeilToInt(breakEnd-Time.realtimeSinceStartup));
            Box(new Rect(0,0,W,H),new Color(.055f,.04f,.13f),0);
            Label(CardArea(300,120),rewardCompletion==null?"TEST AD":"REWARDED TEST AD",Color.white,21);
            if(remain>0) {
                float total=rewardCompletion==null?SkipSeconds:PreviewRewardSeconds;
                Box(new Rect(0,H-5,W*(1-(breakEnd-Time.realtimeSinceStartup)/total),5),Gold,0);
                Label(SkipButton,remain.ToString(),Color.white,20);
                if(rewardCompletion!=null)Label(new Rect(0,H-65,W,32),"CANCEL",Color.white,12);
            } else CloseAt(SkipButton.center);
        }
        void AskForItem(int id) {
            if(!Application.isEditor) {notice="Store unavailable";return;}
            buying=id;confirmFrom=page;page=Page.Confirm;
        }
        void ApplyTestPurchase() {
            if(!Application.isEditor || page!=Page.Confirm) return;
            if(buying<=-4 && buying>=-6) {
                data.passMask|=-buying-3;
                page=confirmFrom;Save();return;
            }
            if(buying==-3) {
                page=confirmFrom;
                if(!EventActive || (data.passMask&4)!=0) return;
                data.passMask|=4;Milestones();return;
            }
            if(buying>=0) data.gems+=apk.gems[buying];
            else if(buying==-2 && !data.premium) {
                data.premium=true; data.noAds=true;data.gems+=2000;data.tokens+=250;
            } else if(buying==-1 && !data.noAds) {
                data.noAds=true;data.gems+=1000;data.tokens+=125;
            }
            page=buying>=0?Page.Shop:backPage;
            notice="Test reward added";Save();
        }
        int GemCost(int i)=>data.shopSale?(i==0?40:i==1?200:400):i==0?50:i==1?200:data.stars>=15?450:500;
        // Late cash bundles scale with the next room price, even when the player skips a room.
        int NextRoomCost() {
            foreach(var r in rooms) if(Buildable(r))return r.Cost;
            foreach(var r in rooms) if(Renovate(r))return Price(r);
            return 0;
        }
        int CashAmount(int slot) {
            if(opened>=19) {
                int price=NextRoomCost();
                if(price==0)price=5990;
                return slot==0?(2*price+99)/100*100:slot==1?10*price:40*price;
            }
            if(opened==15)return slot==0?7000:slot==1?34700:138800;
            if(opened<=2) return slot==0?100:slot==1?500:2000;
            int unit=opened<4?(data.stars>=15?150:80):opened<7?100:opened<10?130:opened<11?180:opened<16?340:opened<18?400:opened<19?480:opened<21?680:1100;
            return slot==0?Mathf.RoundToInt(unit*2/100f)*100:slot==1?unit*10:unit*40;
        }
        void Exchange(int slot) {
            if(data.gems<GemCost(slot)) {notice="Not enough gems";return;}
            data.gems-=GemCost(slot);Reward(CashAmount(slot),"Cash",cast.coin);notice="Cash added";
        }
        bool ShopInput(bool click,Vector2 p,bool escape) {
            if(escape || click && Center(new Vector2(W/2+138,83),38).Contains(p)) {
                page=Page.Game;shopTouch=false;return true;
            }
            float max=Mathf.Max(0,966+ShopHeader-H);
            if(click && p.y>103) {dragStart=p.y;shopStart=shopY;shopTouch=true;notice="";}
            shopY=Mathf.Clamp(shopY-Input.mouseScrollDelta.y*40,0,max);
            if(!shopTouch) return true;
            shopY=Mathf.Clamp(shopStart+dragStart-p.y,0,max);
            if(!Input.GetMouseButtonUp(0)) return true;
            shopTouch=false;
            if(Mathf.Abs(p.y-dragStart)>8) return true;
            float y=p.y+shopY-ShopHeader,x=p.x-W/2;
            if(ShopHeader>0 && y<110) {
                if(x< -52 && Book.dailyOffer<=Now){Book.dailyOffer=Now+86400;data.tokens+=7;Save();}
                else if(Application.isEditor && x>= -52 && (Book.visit<=Now || (Book.visit-Now<86401 && dailySlots!=3))) {
                    if(Book.visit<=Now){Book.visit=Now+86400;dailySlots=0;}
                    int bit=x<52?1:2;
                    if((dailySlots&bit)==0){dailySlots|=bit;if(bit==1)data.gems+=20;else money+=1500;Save();}
                }
                return true;
            }
            if(Mathf.Abs(x)>156) return true;
            if(y>=111 && y<331 && !data.premium) Offer(true,Page.Shop);
            else if(y>=340 && y<520 && !data.noAds) Offer(false,Page.Shop);
            else if(y>=571 && y<711) Exchange(Mathf.Clamp(Mathf.FloorToInt((x+156)/104),0,2));
            else if(y>=760 && y<952) {
                int i=Mathf.Clamp(Mathf.FloorToInt((x+156)/104),0,2);
                AskForItem(i+(y>=856?3:0));
            }
            return true;
        }
        bool MobileInput(bool click,Vector2 p) {
            bool esc=Input.GetKeyDown(KeyCode.Escape);
            var c=new Vector2(W/2,H/2);
            if(click && BannerVisible && p.y>=NavY)return true;
            if(page==Page.Sleepy) {
                if(click || esc) SkinAction(p-c,esc);
                return true;
            }
            if(page==Page.PetGuide) {
                if(click || esc)page=Page.PetTrial;
                return true;
            }
            if(page==Page.Magnet) {
                if((click || esc) && Time.unscaledTime-magnetTime>.55f && magnetFlight==0)
                    magnetFlight=Time.unscaledTime;
                if(magnetFlight>0 && Time.unscaledTime-magnetFlight>1.25f) {
                    magnetFlight=0;
                    page=Page.Abilities;
                }
                return true;
            }
            if(page==Page.Game) {
                if(settings || upgrades || bonusOpen || designRoom!=null || data.pendingLevel || CompassIntro) return false;
                if(!click) return false;
                if(SeasonClick(p) || DiaryInput(p) || SpecialClick(p) || ZoneClick(p)) return true;
                if(Level>=2 && LevelBar.Contains(p)) OpenFund();
                else if(EventActive && OfferBadge.Contains(p)) page=Page.ElevatorOffer;
                else if(HasBasket && BasketButton.Contains(p)) OpenShopFromBasket();
                else if(ShopOpen.Contains(p)) OpenShop();
                else if(opened>=2 && !data.noAds && AdIcon.Contains(p)) Offer(false,Page.Game);
                else if(p.y>NavY-54) {
                    int tab=Mathf.FloorToInt(p.x/W*5);
                    if(TabLocked(tab)) ExplainLock(tab);
                    else if(tab==1) page=Page.Map;
                    else if(tab==0) page=Page.Guests;
                    else if(tab==3) page=Page.Abilities;
                    else if(tab==4) page=Page.Weekly;

                } else return false;
                return true;
            }
            if(ActivityPage){if(click || esc)SeasonInput(p,esc);return true;}
            if(page==Page.Journal){if(click || esc)JournalInput(p,esc);return true;}
            if(Promotion){if(click || esc)PromoInput(p,esc);return true;}
            if(GuestMenu){if(click || esc)GuestInput(p,esc);return true;}
            if(CharacterPanel) { CharacterInput(p,click,esc);return true;}
            if(page==Page.Loader || page==Page.Recycle || page==Page.ResourcesTour) {
                if(click || esc) ExtrasClick(p,esc);return true;
            }
            if(page==Page.Crown || page==Page.Rocket) {
                RoomOfferClick(p-c,click,esc);return true;
            }
            if(page==Page.LearnFund || page==Page.Fund || page==Page.Tiers) {
                FundClick(p,click,esc);return true;
            }
            if(page==Page.EventGate) {
                Vector2 q=p-c;
                if(esc || click && (Center(new Vector2(139,-247),44).Contains(q) ||
                    new Rect(-86,75,172,55).Contains(q))) page=Page.Game;
                return true;
            }
            if(page==Page.ElevatorOffer) {
                OfferInput(click,p,esc);return true;
            }
            if(page==Page.Intro) {
                if(click || esc || Time.realtimeSinceStartup-movieStart>33) EndMovie(movie);
                return true;
            }
            if(page==Page.Rewards) {
                if(esc) page=Page.Game;
                else if(click) RewardInput(p);
                return true;
            }
            if(page==Page.Shop) return ShopInput(click,p,esc);
            if(page==Page.Break) {
                AdInput(click,p,esc);
                return true;
            }
            if(!click && !esc) return true;
            var pos=p-c;
            switch(page) {
                case Page.Map:
                    if(data.finished && click && p.y<NavY-55) {
                        if(p.x>W*.53f && p.y>H*.19f && p.y<H*.56f) {
                            data.beach=true;Save();Flush();journeyPlaying=true;
                            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(BeachPath);
                        } else if(p.x<W*.55f && p.y>H*.51f) {Accrue();page=Page.Income;}
                        break;
                    }
                    if(click && p.y>NavY-55 && TabLocked(Mathf.FloorToInt(p.x/W*5))) {
                        ExplainLock(Mathf.FloorToInt(p.x/W*5));break;
                    }
                    if(data.entered && click && p.y>NavY-55) {
                        int slot=Mathf.FloorToInt(p.x/W*5);
                        if(slot==0) {page=Page.Guests;break;}
                        if(slot==3) {page=Page.Abilities;break;}
                        if(slot==4) {page=Page.Weekly;break;}
                    }
                    if(data.entered && (esc || p.y>NavY-55 && Mathf.Abs(pos.x)<W*.10f)) EnterHotel();
                    else if(click && MapArea.Contains(p) && Mathf.Abs(pos.x)<MapArea.width*.38f &&
                        p.y>MapArea.height*.42f && p.y<MapArea.height*.79f) {
                        if(!data.entered) EnterHotel(); else {Accrue();page=Page.Income;}
                    }
                    break;
                case Page.Income:
                    if(esc || Center(c+new Vector2(132,-198),40).Contains(p)) page=Page.Map;
                    else if(CardArea(124,40).Contains(p-Vector2.up*166)) EnterHotel();
                    else if(new Rect(-127,-72,254,38).Contains(pos)) {
                        if(pos.x<0)ReceivePassive(true);
                        else if(data.passive>=5000)WatchReward(()=>ReceivePassive(false));
                    }
                    else if(Mathf.Abs(pos.x)<136 && pos.y>=44 && pos.y<=138) {
                        if(pos.y<91) BuyCampaign();
                    }
                    break;
                case Page.Confirm:
                    if(!esc && Mathf.Abs(pos.x)<118 && pos.y>=22 && pos.y<64) ApplyTestPurchase();
                    else page=confirmFrom;
                    break;
                case Page.Choice:
                    if(esc || pos.y>=70 && pos.y<121 && Mathf.Abs(pos.x)>=12 && Mathf.Abs(pos.x)<=145) {
                        if(!esc && pos.x>0) Offer(false,Page.Game);
                        else TryBreak(choiceSource);
                    }
                    break;
                case Page.NoAds: case Page.Premium:
                    bool vip=page==Page.Premium;
                    if(esc || Center(c+new Vector2(110,vip?-193:-169),42).Contains(p)) CloseOffer();
                    else if(Mathf.Abs(pos.x)<67 && Mathf.Abs(pos.y-(vip?134:109))<25) AskForItem(vip?-2:-1);
                    break;
                case Page.Offline:
                    if(esc || new Rect(-65,137,130,54).Contains(pos)) {
                        int grant=offlineAmount;offlineAmount=0;page=Page.Game;
                        Reward(grant,"Offline",cast.coin);
                    }
                    break;
            }
            return true;
        }

        void Button(Rect r,string title,Color color,int size=14) {
            Box(new Rect(r.x,r.y+3,r.width,r.height),new Color(.05f,.06f,.2f,.65f),12);
            Box(r,color,12);
            Label(new Rect(r.x,r.y+1,r.width,r.height),title,Shadow,size);
            Label(r,title,Color.white,size);
        }
        void CloseAt(Vector2 p) {
            Dot(p,32,Color.white); Dot(p,29,Red);
            Stroke(p,45,15,5,Color.white);Stroke(p,-45,15,5,Color.white);
        }
        // UV slices select artwork from the Android capture. Amounts, buttons,
        // progress, timers, totals and lock states are drawn from the live save.
        void Art(Rect to,Texture2D from,float x,float y,float w,float h) {
            if(from) GUI.DrawTextureWithTexCoords(to,from,new Rect(x/360,1-(y+h)/720,w/360,h/720));
        }
        // The left and right tabs refer to a physical wing. The fourth
        // button refers to the star level, which can precede the next wing.
        int lockSlot;
        float lockUntil;
        bool TabLocked(int tab) => tab switch {
            0 => VIP.visits==0, 3 => Level<3, 4 => data.zones<4, _ => false
        };
        void ExplainLock(int tab) {
            lockSlot=tab;
            lockUntil=Time.unscaledTime+2f;
        }
        void DrawLock(bool map) {
            if(lockUntil<=Time.unscaledTime || !TabLocked(lockSlot)) return;
            float tail=(lockSlot+.5f)*W/5;
            float cx=Mathf.Clamp(tail+(lockSlot==0?45:-45),78,W-78);
            var rect=new Rect(cx-66,NavY-115,132,39);
            var message=lockSlot==3?"Unlocks at hotel level\n3":"Unlocks in the hotel\nzone "+(lockSlot==0?3:4);
            Box(new Rect(rect.x-1,rect.y+1,134,41),Shadow,9);
            for(int i=0;i<11;i++) Box(new Rect(tail-8+i*.7f,NavY-78+i,16-i*1.4f,2),Color.white,0);
            Box(rect,Color.white,9);
            Label(rect,message,Ink,12);
        }
        void Bottom(bool map) {
            float y=NavY-57;
            var late=ScreenArt(map?"FullMap":"Next8");
            int selected=page==Page.Guests || page==Page.Collections?0:page==Page.Weekly?4:map?1:2;
            for(int i=0;i<5;i++) {
                bool early=TabLocked(i) || i==1 && !map || i==2 && !map;
                var tab=new Rect(i*W/5,y,W/5+.2f,57);
                Art(tab,early?ScreenArt("EarlyHud"):late,i*72,early?663:619,72,57);
                if(i==selected && i!=1 && i!=2)Box(tab,new Color(1,1,1,.16f),6);
                if(i==3 && !TabLocked(i) && (!data.bronze || UpgradeStage!=null && data.tokens>=UpgradeStage.price))
                    Alarm(new Vector2(tab.center.x+17,y+9));
            }
            DrawLock(map);
        }
        void TopBar() {
            Box(new Rect(0,0,W,58),new Color(.07f,.04f,.18f,.55f),0);
            Label(new Rect(43,15,94,18),"DRIVE MOTEL",Color.white,10);
            Box(new Rect(41,34,92,17),Color.white,9);
            Box(new Rect(43,36,88,13),new Color(.15f,.075f,.25f),7);
            bool done=Level>apk.goals.Length;
            int count=data.stars-(starTime>.35f?starCount:0);
            float fill=done?1:Mathf.Clamp01((float)count/Goal(Level));
            if(fill>0) Box(new Rect(44,37,86*fill,11),Lime,6);
            Label(new Rect(43,34,88,16),done?(data.finished?"MAX":count+"/240"):count+"/"+Goal(Level),Color.white,11);
            var star=new Vector2(26,35);
            GUI.DrawTexture(Center(star,38),cast.starBorder,ScaleMode.ScaleToFit);
            GUI.DrawTexture(Center(star,34),cast.star,ScaleMode.ScaleToFit);
            Label(Center(star,25),Level.ToString(),Ink,15);
            if(starTime>0) for(int i=0;i<starCount;i++) {
                float u=Mathf.Clamp01((1.1f-starTime-i*.055f)/.79f);
                if(u<=0 || u>=1)continue;
                var origin=ProjectPoint(starsFrom,1.3f);
                if(!Visible(origin))origin=new Vector2(W*.5f,H*.54f);
                float fan=(i-(starCount-1)*.5f)*24;
                float arc=Mathf.Sin(u*Mathf.PI);
                var at=Vector2.Lerp(origin,star,u*u)+new Vector2(fan,-70)*arc;
                GUI.DrawTexture(Center(at,16+16*arc),cast.star);
                for(int k=0;k<3;k++) {
                    float angle=i*2.4f+2.09f*k+u*3;
                    Dot(at+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*arc*24,4*arc,Gold);
                }
            }
            void Count(float x,Texture2D art,int value,bool add) {
                GUI.DrawTexture(Center(new Vector2(x,30),24),art,ScaleMode.ScaleToFit);
                Label(new Rect(x-23,39,46,16),ShortMoney(value),Color.white,11);
                if(add) {Dot(new Vector2(x+10,21),11,MobileGreen);Label(new Rect(x+4,14,12,13),"+",Color.white,11);}
            }
            if(WinterOpen && Level>=7 && W>=348) {
                var strip=ScreenArt("Gate8");
                int[] values={Winter.energy,Winter.tickets,data.candy,DisplayTotal(data.tokens,flightTokens),DisplayTotal(money,flightCash),data.gems};
                for(int i=0;i<6;i++) {
                    float dx=W-176+32*i;
                    Art(new Rect(dx-12,16,24,24),strip,172+32*i,16,24,24);
                    Label(new Rect(dx-17,39,34,15),values[i]<10000?values[i].ToString():ShortMoney(values[i]),Color.white,10);
                }
                return;
            }
            Count(W-54,cast.bank,DisplayTotal(money,flightCash),page==Page.Game);Count(W-18,cast.gem,data.gems,page==Page.Game);
            if(Level>=3) {
                if(!levelArt)levelArt=Resources.Load<Texture2D>("Ding2");
                Art(new Rect(W-100,20,23,21),levelArt,119,419,45,38);
                Label(new Rect(W-110,40,44,15),ShortMoney(DisplayTotal(data.tokens,flightTokens)),Color.white,10);
            }
            if(data.candy>0 || VIP.seen) Count(W-125,cast.candy,data.candy,false);
        }
        bool NeedsDeskCash => !first.hired && opened<=3 && data.taskRooms==2 &&
            served>data.taskServed && !data.collectedAfterCheckIn;
        string TaskTitle(out int n,out int total,out Texture2D icon) {
            n=0;total=1;icon=cast.staffIcon;
            if(opened==1 && served==0 || (!first.hired && opened<=3 && data.taskRooms==2) && served<=data.taskServed) return "Receive a guest at the reception";
            if(Level>=2 && data.zones==1) {icon=cast.expand;return "Unlock a new zone";}
            if(NeedsDeskCash) {icon=cast.bank;return "Collect cash at the reception";}
            if(!data.tutorial || !first.hired && opened<=3 && data.taskRooms==2 && data.cleaned<=data.taskCleaned) {
                total=3;icon=cast.roomIcon;
                foreach(var r in rooms) if(r.state==Status.Dirty) {
                    int bits=r.data.dirt;
                    n=Mathf.Max(n,3-(bits&1)-((bits>>1)&1)-((bits>>2)&1));
                }
                return "Clean up the places in the room";
            }
            if(opened<2 || opened<Allowed && CanBuild && (opened<3 || first.hired)) {
                icon=cast.roomIcon;return "Unlock a room";
            }
            if(!first.hired) return "Hire a cleaner";
            if(!baths[0].info.open) {icon=cast.wcIcon;return "Unlock a WC";}
            if(!data.paperIntroDone) {
                icon=cast.rollIcon;total=3;
                if(!data.stackTutorialDone) {n=Mathf.Min(3,data.carrying);return "Take toilet paper";}
                n=FilledInTutorial;return "Bring the toilet paper";
            }
            if(rooms[0].data.tier==0) {icon=cast.upgradeIcon;return "Upgrade room 1 to level 2";}
            if(rooms[1].data.tier==0) {icon=cast.upgradeIcon;return "Upgrade room 2 to level 2";}
            if(first.save.rank<2) {icon=cast.speedIcon;return "Upgrade the Cleaner";}
            if(!reception.hired) return "Hire a receptionist";
            if(rooms[2].data.tier==0) {icon=cast.upgradeIcon;return "Upgrade room 3 to level 2";}
            if(Level==1) {icon=cast.star;return "Get 2nd hotel level";}
            if(waitingGuest!=null) return "Complete a guest request";
            if(CanExpand) {icon=cast.expand;return RollsDue>0?"Bring "+RollsDue+" rolls to the gate":"Open a new area";}
            if(data.finished)return "Hotel complete";
            if(data.routeStep==5)return "Start your journey";
            if(CanFinish)return "Find your next travel item";
            icon=cast.star;total=Level<=apk.goals.Length?Goal(Level):240;n=data.stars;
            return "Upgrade your hotel";
        }
        void DrawTop() {
            if(page!=Page.Game) return;
            TopBar();Bottom(false);
            Box(Gear,Purple,9);
            for(int i=-1;i<2;i++) Box(new Rect(11,76+6*i,20,3),Color.white,2);
            if(opened>=2 && !data.noAds) GUI.DrawTexture(AdIcon,cast.noAdsIcon,ScaleMode.ScaleToFit);
            DrawBadges();
            DrawDiaryButtons();
            DrawSeason();
            if(data.zones>1) return;
            float x=W/2-92;
            var title=TaskTitle(out var n,out var total,out var icon);
            if(served==0 && opened==1) {
                Art(new Rect(x-2,60,188,55),ScreenArt("EarlyHud"),86,60,188,55);
                return;
            }
            Box(new Rect(x-2,60,188,55),Purple,9);
            Box(new Rect(x,62,184,51),new Color(.62f,.39f,.91f),8);
            Box(new Rect(x+4,66,40,42),Gold,7);
            GUI.DrawTexture(new Rect(x+7,68,34,38),icon,ScaleMode.ScaleToFit);
            text.wordWrap=true;Label(new Rect(x+46,62,134,29),title,Color.white,11); text.wordWrap=false;
            Box(new Rect(x+68,92,91,15),Purple,7);
            if(n>0) Box(new Rect(x+69,93,89*Mathf.Clamp01((float)n/total),13),Gold,6);
            Label(new Rect(x+68,90,91,18),n+"/"+total,Color.white,11);
        }
        int ShopHeader=>Level>=5?183:0;
        int dailySlots {get=>Book.slots;set=>Book.slots=value;}
        void DrawShop() {
            Box(new Rect(0,0,W,H),Purple,0);
            float mx=W/2;
            GUI.BeginGroup(new Rect(mx-160,102,320,H-102));
            float y=-102-shopY+ShopHeader;
            if(ShopHeader>0) {
                Art(new Rect(0,y-76,320,179),ScreenArt("Daily5"),20,104,320,179);
                for(int i=0;i<3;i++) {
                    bool taken=i==0?Book.dailyOffer>Now:Book.visit>Now && (dailySlots&1<<(i-1))!=0;
                    Button(new Rect(8+104*i,y+46,90,41),taken?"CLAIMED":i==0?"FREE":Application.isEditor?"VIDEO · TEST":"OFFLINE",taken?Ink:Gold,12);
                }
            }
            Box(new Rect(0,y+110,320,411),new Color(.18f,.1f,.42f));
            Art(new Rect(6,y+114,308,211),cast.packPage,26,118,308,211);
            Art(new Rect(6,y+349,308,167),cast.packPage,26,351,308,167);
            Button(new Rect(31,y+272,139,35),data.premium?"OWNED":"GET",data.premium?Ink:MobileGreen);
            Button(new Rect(31,y+464,139,36),data.noAds?"OWNED":"GET",data.noAds?Ink:MobileGreen);
            long remain=System.Math.Max(0,data.shopReset-Now);
            Label(new Rect(0,y+523,320,27),"CASH OFFERS",Color.cyan,18);
            Label(new Rect(0,y+548,320,20),$"Refresh in  {remain/3600:00}h {remain/60%60:00}m",Color.white,12);
            for(int i=0;i<3;i++) {
                float x=8+i*104;
                Box(new Rect(x,y+571,96,137),Sky,11);
                Label(new Rect(x,y+574,96,29),ShortMoney(CashAmount(i)),Ink,22);
                Art(new Rect(x+2,y+604,92,66),cast.gemPage,30+104*i,183,92,66);
                GUI.DrawTexture(new Rect(x+14,y+678,20,20),cast.gem);
                Label(new Rect(x+34,y+675,55,25),GemCost(i).ToString(),Color.white,17);
                if(GemCost(i)==450 || data.shopSale && i!=1) {
                    var point=new Vector2(x+88,y+578);
                    Dot(point,30,Red);Label(Center(point,30),data.shopSale?"20%":"10%",Color.white,10);
                }
            }
            Label(new Rect(0,y+722,320,34),"GEMS",Lime,21);
            for(int i=0;i<6;i++) {
                int col=i%3,row=i/3;float x=8+104*col,top=y+760+row*96;
                Box(new Rect(x,top,96,91),MobileGreen,10);
                Label(new Rect(x,top,96,24),apk.gems[i].ToString(),Ink,18);
                Art(new Rect(x+12,top+23,72,45),cast.gemPage,31+104*col,378+row*146,90,65);
                Button(new Rect(x+4,top+66,88,22),Application.isEditor?"TEST":"UNAVAILABLE",Purple,10);
                if(col==2) Button(new Rect(x-3,top+50,102,14),row==0?"POPULAR":"BEST OFFER",Red,9);
            }
            GUI.EndGroup();
            TopBar();Label(new Rect(mx-116,63,232,38),notice==""?"SHOP":notice,Color.white,notice==""?24:15);
            CloseAt(new Vector2(mx+138,83));
        }

        void MobileOverlay() {
            if(page==Page.Game) return;
            float x=W/2,y=H/2;
            var dim=new Color(.04f,.03f,.17f,.79f);
            if(page==Page.Intro) {
                Box(new Rect(0,0,W,H),Color.black,0);
                if(movie && movie.texture) GUI.DrawTexture(new Rect(0,0,W,H),movie.texture,ScaleMode.ScaleToFit);
                Button(new Rect(W-74,20,60,27),"SKIP",Purple,12);
                return;
            }
            if(page==Page.Sleepy) {DrawSleepy(dim);return;}
            if(page==Page.PetGuide){Box(new Rect(0,0,W,H),dim,0);Backdrop("PetGuide",29,153,302,403);return;}
            if(page==Page.Magnet) {DrawMagnet();return;}
            if(page==Page.Shop) {DrawShop();return;}
            if(ActivityPage){SeasonDraw(dim);return;}
            if(page==Page.Journal){DrawJournal(dim);return;}
            if(Promotion){DrawPromotion(dim);return;}
            if(GuestMenu){GuestDraw(dim);return;}
            if(CharacterPanel) { DrawCharacter(dim);return;}
            if(page==Page.Loader || page==Page.Recycle || page==Page.ResourcesTour) {DrawExtras(dim);return;}
            if(page==Page.Crown || page==Page.Rocket) { DrawRoomPopup(dim);return; }
            if(page==Page.LearnFund || page==Page.Fund || page==Page.Tiers) { DrawFund();return; }
            if(page==Page.EventGate) {
                Box(new Rect(0,0,W,H),dim,0);
                if(!eventPanel) eventPanel=Resources.Load<Texture2D>("EventPanel");
                Art(CardArea(310,526),eventPanel,25,97,310,526);
                return;
            }
            if(page==Page.ElevatorOffer) {DrawOffer();return;}
            if(page==Page.Rewards) {DrawRewards();return;}
            if(page==Page.Map || page==Page.Income) {
                Box(new Rect(0,0,W,H),new Color(.03f,.7f,.94f),0);
                if(data.finished)Art(new Rect(0,0,W,NavY-55),ScreenArt("FullMap"),0,0,360,620);
                else Art(MapArea,cast.driveMap,0,0,360,662);
                Bottom(true);
                if(page==Page.Map) {
                    if(!data.entered) {
                        Box(new Rect(x-148,H-211,296,94),Color.white);
                        text.wordWrap=true;
                        Label(new Rect(x-130,H-202,260,74),"Welcome! I've been waiting for you! Here it is — your first hotel. Tap it to enter and start your first tasks!",Ink,15);
                        text.wordWrap=false;
                    }
                    return;
                }
            }
            Box(new Rect(0,0,W,H),dim,0);TopBar();
            if(page==Page.Income) {
                Box(CardArea(300,374),Color.white);CloseAt(new Vector2(x+132,y-198));
                Label(new Rect(x-120,y-158,240,31),"DRIVE MOTEL",Ink,19);
                Label(new Rect(x-100,y-133,200,31),ShortMoney((int)data.passive)+" / 5K",Ink,17);
                if(data.passive<5000 || data.gems>=30 && Application.isEditor)
                    Art(new Rect(x-127,y-72,254,38),ScreenArt(data.passive<5000?"Passive":"DriveMAX"),53,288,254,38);
                else {
                    Button(new Rect(x-127,y-72,122,38),"CLAIM   30",data.gems>=30?Sky:Color.gray,12);
                    GUI.DrawTexture(Center(new Vector2(x-24,y-53),17),cast.gem);
                    Button(new Rect(x+6,y-72,121,38),Application.isEditor?"CLAIM · TEST":"UNAVAILABLE",Application.isEditor?MobileGreen:Color.gray,12);
                }
                Label(new Rect(x-130,y-37,260,30),"HOTEL INCOME   +"+Hourly+"/h",Ink,16);
                Label(new Rect(x-130,y-4,260,34),"PASSIVE INCOME UPGRADES",Purple,13);
                for(int i=0;i<2 && data.campaign+i<10;i++) {
                    int j=data.campaign+i;
                    string label=j==0?"RUN PRINT AD CAMPAIGN":j==1?"POST ON SOCIAL MEDIA":"CAMPAIGN "+(j+1);
                    Button(new Rect(x-138,y+42+48*i,276,42),label+"  +"+(720+j*180)+"/h    "+(9+3*j)+" T",i==0 && data.tokens>=9+3*j?MobileGreen:Sky,11);
                }
                Button(new Rect(x-60,y+147,120,37),"GO",MobileGreen);
            } else if(page==Page.NoAds || page==Page.Premium) {
                bool vip=page==Page.Premium;
                int size=vip?374:332;
                Box(CardArea(247,size),vip?Purple:new Color(.94f,.32f,.16f));
                if(vip) Art(new Rect(x-122,y-184,244,292),cast.vipPage,58,175,244,292);
                else Art(new Rect(x-122,y-161,244,242),cast.noAdsPage,58,198,244,242);
                CloseAt(new Vector2(x+110,y-(vip?193:169)));
                Button(new Rect(x-61,y+(vip?114:89),122,40),Application.isEditor?"GET · TEST":"UNAVAILABLE",MobileGreen,13);
            } else if(page==Page.Choice) {
                Backdrop("AdDecision",22,133,316,364);
            } else if(page==Page.Confirm) {
                Box(CardArea(290,167),Purple);
                Label(new Rect(x-128,y-64,256,78),(buying<0?(buying<=-4?(buying==-4?"PRO":buying==-5?"ELITE":"PRO + ELITE"):buying==-1?"NO ADS":buying==-3?"ELEVATOR OFFER":"PREMIUM"):apk.gems[buying]+" GEMS")+"\nEDITOR PREVIEW · NO CHARGE",Color.white,14);
                Button(new Rect(x-110,y+22,220,40),"APPLY TEST REWARD",MobileGreen,14);
                CloseAt(new Vector2(x+134,y-75));
            } else if(page==Page.Break) {
                DrawAdPreview();
            } else if(page==Page.Offline) {
                DrawOffline();
            }
        }
    }
}
