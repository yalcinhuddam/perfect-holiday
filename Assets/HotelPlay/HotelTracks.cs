using System;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        [Serializable] sealed class Loot { public string id,ItemId; public float amount; public int Count; }
        [Serializable] sealed class Track { public int stage,day; public bool doubleable; public Loot[] items; }
        [Serializable] sealed class Milestone { public int StarThreshold; public bool IsFree; public Loot[] Rewards; }
        int trackTab,trackOffset;
        bool AdFree=>data.noAds || data.premium || Now<data.adFreeUntil;
        int OfferStars=>Mathf.Max(0,data.stars-data.offerAtStars);
        bool EventActive=>data.offerStart>0 && Now-data.offerStart>=0 && Now-data.offerStart<172800;
        float Perk(string name) {
            int count=0;
            for(int i=0;i<data.stage && i<apk.steps.Length;i++) if(apk.steps[i].stat==name) count++;
            return name switch {
                "CleaningSpeed"=>count==0?0:count==1?.10f:count==2?.25f:.50f,
                "TipsIncome"=>count==0?0:count==1?.23f:count==2?.50f:1,
                "Magnet"=>count==1?.78f:count==3?2.5f:count*.75f,
                "CleaningRadius"=>count*1.5f,
                _=>count
            };
        }
        void Grant(string id,int amount) {
            switch(id) {
                case "Soft": money+=amount;break;
                case "Gem": data.gems+=amount;break;
                case "Token": data.tokens+=amount;break;
                case "Ticket":data.tickets+=amount;break;
                case "NoAds": data.adFreeUntil=Math.Max(data.adFreeUntil,Now)+amount;break;
                case "PlayerSkinRabbit":data.wardrobe|=1;break;
                case "PlayerSkinRedManager":data.wardrobe|=2;break;
                case "PlayerSkinBlueManager":data.wardrobe|=4;break;
            }
        }
        bool HasTrack(int tier)=>tier==0 || (data.passMask & 1<<(tier-1))!=0;
        bool TrackReady(int i,int t) {
            var row=apk.pass[i];
            return HasTrack(t) && row.stage<=Level && Level>=2 &&
                row.items[t].id!="-1" && (data.trackClaims[t] & 1<<i)==0;
        }
        void ClaimTrack(int i,int tier) {
            if(!TrackReady(i,tier))return;
            var item=apk.pass[i].items[tier];
            data.trackClaims[tier]|=1<<i;
            Grant(item.id,(int)item.amount);
            Save();
        }
        int Today=>data.days%28;
        bool DailyReady=>Now/86400>data.lastDay;
        int DailyAmount(Loot r)=>r.id=="Soft"?Mathf.RoundToInt(CashAmount(1)*r.amount):(int)r.amount;
        void Daily(bool twice) {
            var row=apk.calendar[Today];
            if(!DailyReady || twice && (!row.doubleable || !Application.isEditor)) return;
            if(twice) RecordReward("daily_marathon");
            data.lastDay=Now/86400;
            data.days++;
            foreach(var item in row.items) Grant(item.id,DailyAmount(item)*(twice?2:1));
            for(int i=28;i<apk.calendar.Length;i++) if(apk.calendar[i].day==data.days)
                foreach(var item in apk.calendar[i].items)Grant(item.id,DailyAmount(item));
            Save();
        }
        void Milestones() {
            if(!EventActive || (data.passMask&4)==0) return;
            for(int i=0;i<apk.offers.Length;i++) {
                var step=apk.offers[i];
                if(step.StarThreshold>OfferStars || (data.extraMask & 1<<i)!=0)continue;
                data.extraMask|=1<<i;
                foreach(var item in step.Rewards)Grant(item.ItemId,item.Count);
            }
            Save();
        }
        void RewardInput(Vector2 point) {
            var p=point-new Vector2(W/2,H/2);
            if(p.y< -181 && p.x>121) {page=Page.Game;return;}
            if(Mathf.Abs(p.x)>154) return;
            if(p.y> -163 && p.y< -122) {
                trackTab=Mathf.Clamp((int)((p.x+150)/100),0,2);return;
            }
            if(trackTab==0) {
                int col=Mathf.Clamp((int)((p.x+100)/83),0,2);
                if(p.y>=-117 && p.y<-77 && col>0 && Application.isEditor) {
                    data.passMask|=1<<(col-1);Save();
                }
                if(p.y>=-75 && p.y<147) ClaimTrack(trackOffset+(int)((p.y+75)/37),col);
                if(p.y>=151 && p.y<192) trackOffset=Mathf.Clamp(trackOffset+(p.x<0?-6:6),0,apk.pass.Length-6);
            } else if(trackTab==1) {
                if(p.y>87 && p.y<127)Daily(false);
                else if(p.y>=133 && p.y<173 && DailyReady && apk.calendar[Today].doubleable)WatchReward(()=>Daily(true));
            } else if(EventActive && p.y>123 && p.y<177 && Application.isEditor) {
                data.passMask|=4;Milestones();
            }
        }
        void DrawRewards() {
            Box(new Rect(0,0,W,H),new Color(.055f,.035f,.19f,.81f),0);
            float x=W/2,y=H/2;
            Box(CardArea(320,417),Purple);
            CloseAt(new Vector2(x+141,y-195));
            Label(new Rect(x-137,y-199,266,27),"DRIVE MOTEL    "+data.tokens+" T   "+data.gems+" G",Color.white,15);
            for(int i=0;i<3;i++) Button(new Rect(x-149+i*100,y-161,97,33),i==0?"PASS":i==1?"DAILY":"STARS",i==trackTab?Sky:Ink,13);
            if(trackTab==0) {
                for(int t=0;t<3;t++) {
                    string name=t==0?"FREE":t==1?"PRO":"ELITE";
                    if(!HasTrack(t))name+=Application.isEditor?" · TEST":" · LOCK";
                    Button(new Rect(x-101+t*84,y-115,80,32),name,t==0?Sky:t==1?Red:Gold,11);
                }
                for(int k=0;k<6;k++) {
                    int i=k+trackOffset;
                    var row=apk.pass[i];
                    float top=y-75+37*k;
                    Label(new Rect(x-151,top,49,31),row.stage<1?"GO":""+row.stage,Color.white,14);
                    for(int t=0;t<3;t++) {
                        var r=row.items[t];
                        string name=r.id=="-1"?"-":r.id.StartsWith("PlayerSkin")?"SKIN":r.id+" "+r.amount;
                        if((data.trackClaims[t]&1<<i)!=0)name="OK";
                        Button(new Rect(x-101+t*84,top,80,31),name,TrackReady(i,t)?MobileGreen:Ink,11);
                    }
                }
                Button(new Rect(x-132,y+153,122,34),"PREV",Sky);
                Button(new Rect(x+10,y+153,122,34),"NEXT",Sky);
            } else if(trackTab==1) {
                Label(new Rect(x-140,y-117,280,32),"DAY "+(Today+1)+"  /  28",Gold,19);
                int j=0;
                foreach(var loot in apk.calendar[Today].items)
                    Label(new Rect(x-132,y-66+32*j++,264,30),loot.id+"  +"+DailyAmount(loot),Color.white,16);
                Button(new Rect(x-95,y+90,190,35),DailyReady?"COLLECT":"COME BACK TOMORROW",DailyReady?MobileGreen:Ink,12);
                if(DailyReady && apk.calendar[Today].doubleable && Application.isEditor)
                    Button(new Rect(x-95,y+134,190,35),"DOUBLE · TEST",Gold);
            } else {
                Label(new Rect(x-145,y-118,290,34),EventActive?"STARS   "+OfferStars+"  /  180":"OFFER INACTIVE",Color.white,17);
                for(int i=0;i<apk.offers.Length;i++) {
                    var goal=apk.offers[i];
                    string value=(data.extraMask & 1<<i)!=0?"OK":goal.Rewards[0].Count+" G";
                    Button(new Rect(x-142+96*(i%3),y-69+44*(i/3),90,36),goal.StarThreshold+"  |  "+value,goal.StarThreshold<=OfferStars?Sky:Ink,12);
                }
                if(EventActive && Application.isEditor) Button(new Rect(x-111,y+128,222,40),(data.passMask&4)!=0?"CLAIM":"ACTIVATE · TEST",MobileGreen);
            }
        }
    }
}


namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        Texture2D panelArt, badgeArt, lessonArt, caseArt;
        int lessonIndex;
        float offerScroll, pressAt, initialScroll;
        bool swipingOffer;
        Rect OfferBadge=>new(4,163,46,46);
        Rect BasketButton=>new(4,H*.74f-30,60,60);
        bool HasBasket=>data.stars>=15;
        void OpenShopFromBasket() {OpenShop();shopY=0;}
        void DrawBadges() {
            if(Level>=2 && HasFundReward) Alarm(new Vector2(48,23));
            if(!HasBasket && !EventActive) return;
            if(!badgeArt) badgeArt=Resources.Load<Texture2D>("StarBadge");
            if(HasBasket) {
                Box(BasketButton,Shadow,9);
                Art(new Rect(BasketButton.x+8,BasketButton.y+6,46,50),badgeArt,12,508,46,50);
            }
            if(!EventActive) return;
            Art(new Rect(8,166,38,33),badgeArt,8,166,38,33);
            Box(new Rect(8,196,38,11),Color.white,6);
            if(OfferStars>=apk.offers[0].StarThreshold && (data.passMask&4)==0) Alarm(new Vector2(43,169));
            long hrs=(data.offerStart+172800-Now)/3600;
            Label(new Rect(6,195,42,13),$"{hrs/24:00}d{hrs%24:00}h",Ink,9);
        }
        float OfferScale=>Mathf.Min(1,H/598f);
        void OfferInput(bool click,Vector2 p,bool esc) {
            if(!EventActive) {page=Page.Game;return;}
            p=(p-new Vector2(W/2,H/2))/OfferScale+new Vector2(180,360);
            if(data.offerLesson>0) {
                if(!click && !esc) return;
                if(esc || p.x>276 && Mathf.Abs(p.y-(data.offerLesson==2?232:493))<28 || data.offerLesson>=3)
                    data.offerLesson=0;
                else data.offerLesson++;
                Save();return;
            }
            if(esc || click && Center(new Vector2(323,170),40).Contains(p)) {
                page=Page.Game;offerScroll=0;swipingOffer=false;return;
            }
            if(click && new Rect(213,342,110,48).Contains(p) && (data.passMask&4)==0 && Application.isEditor) {
                buying=-3;confirmFrom=Page.ElevatorOffer;page=Page.Confirm;return;
            }
            if(click && new Rect(36,400,288,225).Contains(p)) {
                swipingOffer=true;pressAt=p.y;initialScroll=offerScroll;
            }
            if(swipingOffer) offerScroll=initialScroll+pressAt-p.y;
            if(Input.GetMouseButtonUp(0)) swipingOffer=false;
            offerScroll=Mathf.Clamp(offerScroll-Input.mouseScrollDelta.y*35,0,50*apk.offers.Length-211);
        }

        void DrawOffer() {
            if(!panelArt) panelArt=Resources.Load<Texture2D>("ElevatorOffer");
            Box(new Rect(0,0,W,H),new Color(.07f,.045f,.13f,.73f),0);
            var old=GUI.matrix;
            float scale=OfferScale;
            GUI.matrix=old*Matrix4x4.TRS(new Vector2(W/2-180*scale,H/2-360*scale),Quaternion.identity,new Vector3(scale,scale,1));
            // Retain the title illustration. All time, prices, rows and entitlement
            // state come from the local session and the exported milestone table.
            Art(new Rect(15,119,330,213),panelArt,15,119,330,213);
            Art(new Rect(14,332,332,72),panelArt,14,332,332,72);
            var timer=new Rect(132,317,95,26);
            Box(timer,Purple,12);
            long remaining=Mathf.Max(0,(int)(172800-(Now-data.offerStart)));
            Label(timer,$"{remaining/86400:00}d {remaining/3600%24:00}h {remaining/60%60:00}m",Color.white,11);
            bool unlocked=(data.passMask&4)!=0;
            Button(new Rect(218,348,97,34),unlocked?"OWNED":Application.isEditor?"GET · TEST":"UNAVAILABLE",
                unlocked || !Application.isEditor?Ink:MobileGreen,11);
            Box(new Rect(14,394,332,256),Purple,17);
            Box(new Rect(34,399,292,234),Ink,9);
            GUI.BeginGroup(new Rect(35,404,290,221));
            for(int i=0;i<apk.offers.Length;i++) {
                float y=3+i*50-offerScroll;
                if(y< -46 || y>=221) continue;
                var row=apk.offers[i];
                var limit=row.StarThreshold;
                int n=Mathf.Min(OfferStars,limit);
                bool paid=(data.extraMask & 1<<i)!=0;
                Box(new Rect(7,y,274,45),Color.white,7);
                Box(new Rect(9,y+2,270,41),new Color(.97f,.90f,.79f),6);
                GUI.DrawTexture(new Rect(19,y+4,35,35),cast.star,ScaleMode.ScaleToFit);
                Label(new Rect(16,y+5,42,33),limit.ToString(),Ink,11);
                Label(new Rect(58,y+4,125,17),"COLLECT STARS: "+limit,Ink,11);
                Box(new Rect(64,y+21,119,13),Ink,6);
                if(n>0) Box(new Rect(64,y+21,119f*n/limit,13),Gold,6);
                Label(new Rect(64,y+20,119,15),n+"/"+limit,Color.white,10);
                Box(new Rect(196,y+2,83,41),paid?MobileGreen:new Color(.83f,.75f,.71f),6);
                GUI.DrawTexture(new Rect(213,y+4,31,29),cast.gem,ScaleMode.ScaleToFit);
                Label(new Rect(231,y+21,39,20),paid?"OK":row.Rewards[0].Count.ToString(),Ink,13);
                if(!unlocked) Art(new Rect(259,y+3,18,21),panelArt,294,409,18,21);
            }
            GUI.EndGroup();
            if(data.offerLesson>0) {
                int i=data.offerLesson;
                if(lessonIndex!=i || !lessonArt) {
                    lessonIndex=i;lessonArt=Resources.Load<Texture2D>(i==1?"Star15":i==2?"StarTalk":"StarTalk2");
                }
                Box(new Rect(0,0,360,720),new Color(.085f,.035f,.2f,.75f),0);
                // The three tutorial illustrations use the same safe area as the close and skip controls.
                if(i==2) {
                    Art(new Rect(22,88,316,258),lessonArt,22,88,316,258);
                    Art(new Rect(42,503,276,100),lessonArt,42,503,276,100);
                } else Art(new Rect(23,348,315,258),lessonArt,23,348,315,258);
            }
            GUI.matrix=old;
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        Texture2D crownArt, rocketArt, levelArt;
        Room premiumTarget;
        float stillAtOffer, closeDelay;
        bool insidePad;
        Vector2 rocketPoint;
        bool rocketOn;
        int rocketAmount;
        static bool HasCrown(Room room)=>room.data.tier==2 && room.data.style!=2;
        void StartRocket(Vector2 gate) {
            // Local preview only. 25/15/20 minutes are the eligibility windows
            // in RocketOfferConfig. Later wings may also receive a lobby offer.
            if(!Application.isEditor || data.zones<2 || data.rocketAt>Now-900) return;
            rocketOn=true;
            rocketAmount=5*rooms[Allowed-3].Cost;
            rocketPoint=gate;
            data.rocketAt=Now;
            closeDelay=Time.unscaledTime+1.5f;
            insidePad=true;
            page=Page.Rocket;
        }
        bool EnterRoomOffer(Vector2 pos,bool stopped) {
            if(!Application.isEditor) return false;
            bool rocket=rocketOn && Near(pos,rocketPoint,.89f);
            premiumTarget=null;
            if(!rocket) foreach(var room in rooms) if(HasCrown(room) && Near(pos,room.upgrade,.88f)) {
                premiumTarget=room;break;
            }
            if(rocketOn && data.rocketAt<Now-1200) {rocketOn=rocket=false;}
            if(!rocket && premiumTarget==null) {
                stillAtOffer=0;insidePad=false;return false;
            }
            if(!stopped) stillAtOffer=0;
            if(insidePad || !stopped || (stillAtOffer+=Time.deltaTime)<.54f) return false;
            insidePad=true;dragging=false;
            closeDelay=Time.unscaledTime;
            page=rocket?Page.Rocket:Page.Crown;
            return true;
        }
        void RoomOfferClick(Vector2 p,bool click,bool esc) {
            bool rocket=page==Page.Rocket;
            var close=rocket?new Vector2(108,-224):new Vector2(132,-162);
            if(esc || click && Time.unscaledTime>=closeDelay && Center(close,45).Contains(p)) {
                page=Page.Game;return;
            }
            if(!click || !Application.isEditor || !new Rect(-67,rocket?128:148,134,49).Contains(p)) return;
            WatchReward(()=>ApplyRoomOffer(rocket));
        }
        void ApplyRoomOffer(bool rocket) {
            if(rocket && rocketOn) {
                RecordReward("rocket_offer");rocketOn=false;
                Reward(rocketAmount,"Space offer",cast.coin);
            } else if(!rocket && premiumTarget!=null && HasCrown(premiumTarget)) {
                RecordReward("room_upgrade");
                var room=premiumTarget;
                room.data.style=2;
                ConfigureInterior(room);
                ShowDirt(room);
                room.shade.SetActive(room.state==Status.Sleeping);
                RefreshProgress();Save();
            }
            page=Page.Game;
        }
        void DrawRoomOffers() {
            if(!Application.isEditor) return;
            foreach(var room in rooms) {
                if(!HasCrown(room)) continue;
                var p=ProjectPoint(room.upgrade,.04f);
                if(!Visible(p)) continue;
                Box(Center(p,50),Shadow,9);
                for(int i=-1;i<=1;i++) {
                    var q=p+new Vector2(i*10,-11+Mathf.Abs(i)*3);
                    Dot(q,5,Color.white);Stroke(q+Vector2.up*6,90-i*22,12,6,Color.white);
                }
                Box(new Rect(p.x-11,p.y,22,3),Color.white,0);
                Label(new Rect(p.x-29,p.y+3,58,15),"UPGRADE",Color.white,10);
            }
            if(rocketOn) {
                if(!rocketArt) rocketArt=Resources.Load<Texture2D>("Rocket2");
                var p=ProjectPoint(rocketPoint,1.3f);
                if(Visible(p)) Art(Center(p,60),rocketArt,79,179,155,181);
            }
        }
        void DrawRoomPopup(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            if(page==Page.Crown) {
                if(!crownArt) crownArt=Resources.Load<Texture2D>("PremiumRoom");
                Art(new Rect(W/2-150,H/2-179,300,395),crownArt,30,181,300,395);
                if(premiumTarget!=null && premiumTarget.data.style==1)
                    GUI.DrawTexture(new Rect(W/2-116,H/2-46,72,77),cast.roomPreviews[4],ScaleMode.ScaleToFit);
                Button(new Rect(W/2-60,H/2+151,120,41),"VIDEO · TEST",Gold,13);
            } else {
                if(!rocketArt) rocketArt=Resources.Load<Texture2D>("Rocket2");
                Art(new Rect(W/2-124,H/2-206,248,398),rocketArt,56,154,248,398);
                if(Time.unscaledTime>=closeDelay)CloseAt(new Vector2(W/2+108,H/2-224));
                Button(new Rect(W/2-52,H/2+135,104,39),"VIDEO · TEST",Gold,12);
            }
        }


        Texture2D fundArt,tiersArt,guideArt;
        float fundOffset,fundStart,fundTouch;
        bool dragFund;
        void Alarm(Vector2 p) {
            Dot(p,23,Color.white);Dot(p,20,Red); Label(Center(p,20),"!",Color.white,15);
        }
        bool HasFundReward {
            get {
                for(int i=0;i<apk.pass.Length;i++) for(int j=0;j<3;j++) if(TrackReady(i,j))return true;
                return false;
            }
        }
        void OpenFund() {
            data.fundLesson=data.fundLesson==1?2:data.fundLesson;
            page=Page.Fund;
            fundOffset=data.fundLesson==2?0:Mathf.Max(0,(Level-2)*90);
            dragFund=false;
        }
        void FundClick(Vector2 p,bool click,bool esc) {
            if(page==Page.LearnFund) {
                if(click || esc) OpenFund();return;
            }
            if(page==Page.Tiers) {
                var q=p-new Vector2(W/2,H/2);
                if(esc || click && Center(new Vector2(135,-253),42).Contains(q)) page=Page.Fund;
                else if(click && Application.isEditor && q.x>0 && q.x<146) {
                    for(int i=0;i<3;i++) if(Mathf.Abs(q.y+120-i*178)<31) AskForItem(-4-i);
                }
                return;
            }
            if(data.fundLesson==3) {
                if(click || esc) {page=Page.Tiers;data.fundLesson=4;Save();}
                return;
            }
            p.x-=W/2-180;
            if(esc || click && Center(new Vector2(325,107),43).Contains(p)) {
                data.fundLesson=4;Save();page=Page.Game;return;
            }
            if(click && p.y>=132 && p.y<222 && p.x>=119 && p.x<340) {page=Page.Tiers;return;}
            if(click && p.y>=231 && p.y<=H-25) {dragFund=true;fundStart=fundOffset;fundTouch=p.y;}
            if(dragFund)fundOffset=fundStart+fundTouch-p.y;
            fundOffset=Mathf.Clamp(fundOffset-Input.mouseScrollDelta.y*39,0,Mathf.Max(0,apk.pass.Length*90+279-H));
            if(!dragFund || !Input.GetMouseButtonUp(0))return;
            dragFund=false;
            if(Mathf.Abs(fundTouch-p.y)>10 || p.y<231 || p.y>H-24)return;
            int iRow=Mathf.FloorToInt((fundOffset+p.y-244)/90);
            int t=p.x<98?0:p.x<218?1:2;
            if(iRow<0 || iRow>=apk.pass.Length || p.x<18 || p.x>344)return;
            if(!HasTrack(t)) {page=Page.Tiers;return;}
            if(!TrackReady(iRow,t))return;
            if(data.fundLesson==2 && iRow==2 && t==0)data.fundLesson=3;
            ClaimTrack(iRow,t);
        }

        void DrawFund() {
            if(!fundArt)fundArt=Resources.Load<Texture2D>("Fund");
            var dim=new Color(.04f,.015f,.16f,.78f);
            if(page==Page.LearnFund) {
                Box(new Rect(0,0,W,H),dim,0);TopBar();Alarm(new Vector2(48,22));
                if(!guideArt)guideArt=Resources.Load<Texture2D>("Lv2");
                Art(new Rect(W/2-155,H-369,310,254),guideArt,25,351,310,254);
                Art(new Rect(80,38,60,82),guideArt,80,38,60,82);
                return;
            }
            Box(new Rect(0,0,W,H),new Color(.2f,.21f,.67f),0);
            Box(new Rect(0,0,W,228),new Color(.4f,.32f,1),0);
            TopBar();
            float x=W/2-180;
            Art(new Rect(x,56,360,175),fundArt,0,56,360,175);
            for(int t=1;t<=2;t++) if(HasTrack(t))
                Button(new Rect(x+22+105*t,163,84,38),"OWNED",Ink,12);
            GUI.BeginGroup(new Rect(x,231,360,H-255));
            int key=8;
            for(int i=0;i<apk.pass.Length;i++) {
                var row=apk.pass[i];
                float y=13+90*i-fundOffset;
                if(y<0 && row.stage>=7)key=15;
                if(y<0 && row.stage>=14)key=22;
                if(y<=-90 || y>H-255)continue;
                bool locked=row.stage>Level;
                Color line=locked?Ink:new Color(.1f,.66f,.19f);
                Box(new Rect(104,y-12,8,99),line,0);
                Dot(new Vector2(108,y+39),26,line);
                Label(new Rect(94,y+24,28,30),row.stage<=0?"★":row.stage.ToString(),Gold,14);
                for(int t=0;t<3;t++) {
                    var item=row.items[t];
                    if(item.id=="-1")continue;
                    var b=new Rect(t==0?27:21+105*t,y+(t==0?7:0),t==0?62:93,t==0?62:75);
                    bool received=(data.trackClaims[t] & (1<<i))!=0;
                    var center=b.center;
                    if(i<2) {
                        Art(b,fundArt,b.x,i==0?246:350,b.width,i==0?91:73);
                    } else {
                        Box(new Rect(b.x-2,b.y-2,b.width+4,b.height+7),Ink,13);
                        Box(b,t==0?Sky:t==1?new Color(.86f,.23f,.89f):Gold,12);
                        var icon=item.id=="Soft"?cast.bank:item.id=="Gem"?cast.gem:item.id=="Token"?null:cast.staffIcon;
                        if(icon)GUI.DrawTexture(Center(center-Vector2.up*7,39),icon,ScaleMode.ScaleToFit);
                        else Art(Center(center-Vector2.up*8,37),levelArt??=Resources.Load<Texture2D>("Ding2"),119,419,45,42);
                        Label(new Rect(b.x,center.y+4,b.width,24),ShortMoney((int)item.amount),Ink,16);
                        Label(new Rect(b.x,center.y+2,b.width,24),ShortMoney((int)item.amount),Color.white,16);
                        if(!HasTrack(t)) Art(new Rect(b.xMax-12,b.y-2,26,29),fundArt,194,439,26,29);
                    }
                    if(received || locked)Box(b,new Color(.09f,.03f,.25f,.55f),11);
                    if(received) {
                        Stroke(center-Vector2.right*8,42,19,8,Lime);
                        Stroke(center+new Vector2(6,-5),-45,32,8,Lime);
                    }
                    if(TrackReady(i,t))Alarm(b.position+Vector2.right*b.width);
                }
                if(row.stage==Level) {
                    Box(new Rect(0,y+86,360,3),Ink,0);
                    Art(new Rect(86,y+74,44,42),fundArt,86,612,44,42);
                }
            }
            GUI.EndGroup();
            if(key!=22)Button(new Rect(W/2-87,H-66,174,42),"Level "+key+"    "+(key==8?210:390)+" G",Gold);
            if(page==Page.Tiers) {
                if(!tiersArt)tiersArt=Resources.Load<Texture2D>("Fund3");
                Box(new Rect(0,0,W,H),dim,0);
                Art(CardArea(316,544),tiersArt,24,88,316,544);
                CloseAt(new Vector2(W/2+135,H/2-253));
                for(int i=0;i<3;i++) {
                    int mask=i+1;
                    Button(new Rect(W/2,H/2-137+178*i,140,35),
                        (data.passMask&mask)==mask?"OWNED":Application.isEditor?"GET · TEST":"UNAVAILABLE",MobileGreen,13);
                }
            } else if(data.fundLesson==2 || data.fundLesson==3) {
                bool claim=data.fundLesson==2;
                var guide=Resources.Load<Texture2D>(claim?"FundTutorial":"FundClaim");
                if(claim) Art(new Rect(x+24,347-fundOffset,257,81),guide,24,347,257,81);
                else Art(new Rect(x+83,246,259,93),guide,83,246,259,93);
            }
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        [Serializable] sealed class JournalState {
            public long day, week, visit, dailyOffer, cleaners, patrol, nextCleaners, nextPatrol, boost;
            public int weeklyLoot, slots, daily, weekly, feats, initialStars, initialGuests, initialPremium, errands;
            public int clean, totalClean, rides, upgrades, wc, boostItems;
            public float minutes, drive;
            public bool started, dailyMain, squadSeen, patrolSeen, giftSeen, boostTaken;
        }
        JournalState Book=>data.journal;
        int journalTab=1;
        bool HasDiary=>Book.started || data.stars>=109;
        Rect DiaryButton=>new(W-57,NavY-145,52,52);
        int PremiumCount() {
            int n=0;
            foreach(var room in rooms) if(room.data.style==2)n++;
            return n;
        }
        void ResetJournal() {
            var j=Book;
            if(j.day!=Now/86400){
                j.day=Now/86400;
                j.daily=j.clean=j.rides=j.upgrades=j.wc=0;j.dailyMain=false;
            }
            if(j.week!=(j.day+3)/7) {
                j.week=(j.day+3)/7;
                j.weeklyLoot=j.weekly=j.errands=0;j.minutes=0;
                j.initialGuests=VIP.visits;j.initialStars=data.stars;j.initialPremium=PremiumCount();
            }
        }
        static readonly int[][] Goals={
            new[]{1,10,1,1,15},new[]{45,100,3,3,5},new[]{5,300,100,75,100,3}
        };
        static readonly string[][] Titles={
            new[]{"LOG IN TO THE GAME","CLEAN UP 10 ROOMS","USE VEHICLE","UPGRADE THE CLEANER","COLLECT WC REVENUE 15 TIMES"},
            new[]{"SPEND 45 MINUTES IN THE GAME","GET 100 STARS","BUILD 3 PREMIUM ROOMS","SERVE 3 SPECIAL GUESTS","COMPLETE HOTEL VISITORS’ REQUESTS"},
            new[]{"UPGRADE CHARACTER TO LEVEL 5","USE A VEHICLE FOR 5 MIN","CLEAN UP 100 ROOMS","SERVICE SPECIAL ROOMS 75 TIMES","SERVE GUESTS IN A RESTAURANT","LOG IN FOR 3 DAYS"}
        };
        int ProgressAt(int tab,int row) {
            var j=Book;
            if(tab==1)return row switch {0=>1,1=>j.clean,2=>j.rides,3=>j.upgrades,_=>j.wc};
            if(tab==2)return row switch {0=>(int)j.minutes,1=>data.stars-j.initialStars,2=>PremiumCount()-j.initialPremium,3=>VIP.visits-j.initialGuests,_=>j.errands};
            return row switch {0=>data.stage+(data.bronze?2:1),1=>(int)j.drive,2=>j.totalClean,3=>j.boostItems,4=>0,_=>data.days};
        }
        int Claims(int tab)=>tab==1?Book.daily:tab==2?Book.weekly:Book.feats;
        bool CanClaim(int tab,int row)=> (Claims(tab)&1<<row)==0 && ProgressAt(tab,row)>=Goals[tab-1][row];
        bool HasTask() {
            for(int i=0;i<5;i++)if(ReadyWeekly(i))return true;
            if(DailyReady || Book.daily==31 && !Book.dailyMain)return true;
            for(int t=1;t<=3;t++)for(int i=0;i<Goals[t-1].Length;i++)if(CanClaim(t,i))return true;
            return false;
        }
        int WeeklyPoints() {
            int sum=0;
            for(int i=0;i<5;i++)if((Book.weekly&1<<i)!=0)sum+=10+5*i;
            return sum;
        }
        void ClaimTask(int tab,int row) {
            ResetJournal();
            if(!CanClaim(tab,row))return;
            if(tab==1){ Book.daily|=1<<row;data.tokens+=row+1; }
            if(tab==3){ Book.feats|=1<<row;data.tokens+=10; }
            if(tab==2) Book.weekly|=1<<row;
            Save();
        }
        static readonly int[] WeeklyThreshold={10,25,45,70,100};
        bool ReadyWeekly(int i)=>WeeklyPoints()>=WeeklyThreshold[i] && (Book.weeklyLoot&(1<<i))==0;
        int Prize(int i)=>i switch {
            0=>CashAmount(1)/10,
            1=>5, 2=>CashAmount(1)/5, 3=>7, _=>50
        };
        void TakeWeekly(int i) {
            ResetJournal();
            if(!ReadyWeekly(i))return;
            Book.weeklyLoot|=1<<i;
            Grant(i==0 || i==2?"Soft":i==4?"Gem":"Token",Prize(i));
            Save();
        }
        void JournalInput(Vector2 pos,bool esc) {
            var p=pos-new Vector2(W/2-180,H/2-360);
            if(esc || p.x>316 && p.y<136){page=Page.Game;return;}
            if(p.y>580 && p.y<636) {journalTab=Mathf.Clamp((int)((p.x-13)/84),0,3);return;}
            if(journalTab==2 && p.y>=145 && p.y<207 && p.x>=80 && p.x<333) {
                TakeWeekly(Mathf.Clamp((int)((p.x-80)/51),0,4));
                return;
            }
            if(journalTab==0) {
                if(p.y>=215 && p.y<570 && (int)((p.y-215)/50)==Today%7)Daily(false);
                return;
            }
            if(p.y>=225 && p.y<570 || journalTab==3 && p.y>=139 && p.y<225) {
                int index=journalTab==3?(int)((p.y-139)/71):(int)((p.y-233)/67);
                if(index>=0 && index<Goals[journalTab-1].Length)ClaimTask(journalTab,index);
            }
            if(p.y>145 && p.y<215 && journalTab==1 && Book.daily==31 && !Book.dailyMain) {
                Book.dailyMain=true;data.gems+=30;Save();
            }
        }
        void DrawJournal(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            float x=W/2-180,y=H/2-360;
            Backdrop("Quests",0,90,360,493);
            Box(new Rect(x+10,y+140,340,430),Purple,10);
            for(int i=0;i<4;i++) {
                var tab=new Rect(x+13+i*84,y+581,81,49);
                Button(tab,i==0?"LOGIN\nGIFTS":i==1?"DAILY\nQUESTS":i==2?"WEEKLY\nQUESTS":"FEATS",i==journalTab?Sky:Purple,12);
            }
            if(journalTab==0) {
                Art(new Rect(x+18,y+147,324,58),ScreenArt("Login"),18,147,324,58);
                for(int i=0;i<7;i++){
                    int k=Today/7*7+i;
                    var b=new Rect(x+29,y+216+i*50,302,46);
                    Box(b,k==Today?Sky:Ink,9);
                    Label(new Rect(b.x,b.y,56,44),"DAY\n"+(k+1),Color.white,11);
                    string reward="";
                    foreach(var item in apk.calendar[k].items)reward+=ShortMoney(DailyAmount(item))+" "+(item.id=="Soft"?"Cash":item.id)+"  ";
                    Label(new Rect(b.x+50,b.y,198,44),reward,Color.white,12);
                    Label(new Rect(b.x+232,b.y,68,44),k<Today?"OK":k==Today && DailyReady?"CLAIM":"LOCKED",Gold,11);
                }
                return;
            }
            int t=journalTab;
            if(t==1) {
                Art(new Rect(x+12,y+141,336,73),ScreenArt("Quests"),12,141,336,73);
                int count=0;for(int i=0;i<5;i++)count+=Book.daily>>i&1;
                Box(new Rect(x+43,y+179,177,18),Ink);
                if(count>0)Box(new Rect(x+44,y+180,count*35,16),Gold);
                if(Book.dailyMain || count==5) Button(new Rect(x+260,y+171,66,32),Book.dailyMain?"OK":"CLAIM",MobileGreen,11);
            }
            if(t==2) {
                Art(new Rect(x+16,y+141,328,69),ScreenArt("Weekly213"),16,141,328,69);
                Dot(new Vector2(x+52,y+166),30,Gold);
                Label(new Rect(x+31,y+150,42,32),WeeklyPoints().ToString(),Ink,12);
                for(int i=0;i<5;i++) {
                    float center=x+105+51*i;
                    bool claimed=(Book.weeklyLoot&(1<<i))!=0;
                    var badge=new Rect(center-23,y+174,46,15);
                    Box(badge,Purple,3);
                    Label(badge,claimed?"OK":"x"+ShortMoney(Prize(i)),claimed?Lime:Color.white,10);
                    if(ReadyWeekly(i))Dot(new Vector2(center+14,y+155),12,Color.red);
                }
            }
            for(int i=0;i<Goals[t-1].Length;i++) {
                int need=Goals[t-1][i], n=Mathf.Clamp(ProgressAt(t,i),0,need);
                bool earned=(Claims(t)&1<<i)!=0;
                var box=new Rect(x+28,y+(t==3?140+71*i:234+67*i),304,62);
                Box(box,earned?new Color(.31f,.14f,.55f):CanClaim(t,i)?MobileGreen:t==3?Gold:t==2?Sky:new Color(.64f,.28f,.85f),10);
                Label(new Rect(box.x,box.y+6,245,23),Titles[t-1][i],Color.white,10);
                var bar=new Rect(box.x+39,box.y+33,166,19);
                Box(bar,Ink,8);
                if(n>0)Box(new Rect(bar.x+2,bar.y+2,162f*n/need,15),Lime,7);
                Label(bar,n+" / "+need,Color.white,11);
                if(!earned)Art(new Rect(box.x+260,box.y+9,26,23),levelArt??=ScreenArt("Ding2"),119,419,45,38);
                Label(new Rect(box.x+240,box.y+26,62,28),earned?"OK":"×"+(t==3?10:t==1?i+1:10+i*5),Color.white,14);
            }
        }

        float patrolClock, squadClock;
        int cleanRoom;
        void TickPromos(float dt) {
            var j=Book;
            if(rideTime>0 || data.premium)j.drive+=dt;
            if(HasDiary) {ResetJournal();j.minutes+=dt/60;}
            if(j.cleaners>Now) {
                if(cleanRoom>0 && rooms[cleanRoom-1].state!=Status.Dirty)cleanRoom=0;
                if(cleanRoom==0)for(int i=0;i<Allowed;i++)if(rooms[i].state==Status.Dirty){cleanRoom=i+1;break;}
                if(cleanRoom>0 && (squadClock+=dt)>=2.4f) {
                    squadClock=0;
                    var r=rooms[cleanRoom-1];
                    for(int i=0;i<3;i++) if((r.data.dirt&1<<i)!=0) {Clean(r,i);break;}
                }
            }
            if(j.patrol>Now && (patrolClock+=dt)>6) {
                patrolClock=0;
                for(int i=0;i<data.zones;i++) {
                    var w=data.waste;
                    if(w.count[i]<=0)continue;
                    w.queued++;w.count[i]--;
                    if(w.count[i]==0){w.room[i]=0;w.readyAt[i]=Now+420;}
                    RefreshPile(i);ProcessWaste();Save();break;
                }
            }
            if(starTime>0 || data.pendingLevel || page!=Page.Game || designRoom!=null)return;
            if(opened>=12 && !j.squadSeen){j.squadSeen=true;page=Page.Squad;}
            else if(HasDiary && !j.started){j.started=true;page=Page.Journal;}
            else if(Level>=5 && !j.giftSeen){j.giftSeen=true;OpenShopFromBasket();}
            else if(Level>=5 && !j.patrolSeen){j.patrolSeen=true;page=Page.Patrol;}
            else if(data.stars>=131 && j.boost==0){j.boost=Now+72000;page=Page.Boost;}
            else return;
            Save();
        }
        bool Promotion=>page==Page.Squad || page==Page.Patrol || page==Page.Boost;
        void PromoInput(Vector2 point,bool esc) {
            var q=point-new Vector2(W/2-180,H/2-360);
            if(esc || q.x>292 && q.y<163){page=Page.Game;return;}
            if(page==Page.Boost) {
                if(!Book.boostTaken && Book.boost>Now && q.x<165 && q.y>205 && q.y<345){
                    Book.boostTaken=true;Reward(890,"Hotel Boost",cast.coin);Save();
                }
                return;
            }
            if(q.x<183 || q.y<170 || q.y>243)return;
            if(page==Page.Squad && Book.nextCleaners<=Now){Book.cleaners=Now+300;Book.nextCleaners=Now+86400;}
            if(page==Page.Patrol && Book.nextPatrol<=Now){Book.patrol=Now+300;Book.nextPatrol=Now+86400;}
            page=Page.Game;Save();
        }
        void DrawPromotion(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            if(page==Page.Boost) {
                Backdrop("HotelBoost",28,128,304,496);
                if(!Book.boostTaken)Button(new Rect(W/2-149,H/2-142,132,122),"890\nFREE",MobileGreen,20);
                long left=Math.Max(0,Book.boost-Now);
                Button(new Rect(W/2-57,H/2-191,114,36),left/3600+"h "+left/60%60+"m",Ink,13);
            } else {
                bool squad=page==Page.Squad;
                Backdrop(squad?"Squad":"Now5",22,139,316,459);
                long next=squad?Book.nextCleaners:Book.nextPatrol;
                Button(new Rect(W/2+10,H/2-166,128,40),next>Now?(next-Now)/3600+"h "+(next-Now)/60%60+"m":"FREE",next>Now?Ink:MobileGreen,14);
                Button(new Rect(W/2,H/2+169,143,45),"UNAVAILABLE",Ink,12);
            }
            CloseAt(new Vector2(W/2+143,H/2-239));
        }
        bool DiaryInput(Vector2 p) {
            if(HasDiary && DiaryButton.Contains(p)) {ResetJournal();journalTab=1;page=Page.Journal;return true;}
            if(p.x>58)return false;
            if(Book.squadSeen && Mathf.Abs(p.y-277)<23)page=Page.Squad;
            else if(Book.patrolSeen && Mathf.Abs(p.y-327)<23)page=Page.Patrol;
            else if(Book.boost>Now && Mathf.Abs(p.y-377)<23)page=Page.Boost;
            else return false;
            return true;
        }
        void DrawDiaryButtons() {
            if(HasDiary) {
                Art(DiaryButton,ScreenArt("Zone6"),302,503,53,53);
                if(HasTask())Alarm(DiaryButton.position+Vector2.right*44);
            }
            for(int i=0;i<3;i++) {
                if(i==0 && !Book.squadSeen || i==1 && !Book.patrolSeen || i==2 && Book.boost<=Now)continue;
                var r=new Rect(5,254+i*50,48,47);
                Art(r,ScreenArt("Zone6"),5,r.y,48,47);
                long t=i==0?Book.cleaners:Book.patrol;
                if(t>Now && i!=2)Button(new Rect(4,r.y+31,49,16),Seconds(t-Now),Ink,9);
            }
        }
    }
}
