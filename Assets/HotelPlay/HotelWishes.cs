using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // Hotel_1 WishesController -> IsLevelReachedCondition(Zone_2.Room_02, 1).
        bool WishesUnlocked=>opened>=5;
        static readonly int[] StandZones={1,4,5};
        static readonly string[] StandNames={"IronStand","ChampaignStand","FanStand"};
        static readonly string[] StandItems={"Iron","IceBucket","Hairdryer"};
        readonly Transform[] stands=new Transform[3];
        readonly Vector2[] collection=new Vector2[3];
        Visitor waitingGuest;
        GameObject heldWish;
        float wishTour;
        bool tourPickup;
        int WishKind=>data.wishItem-1;
        Vector2 GuestPoint=>waitingGuest.room.tipPoint;
        Vector2 WishGoal=>data.wishHeld || !data.wishSeen?GuestPoint:collection[WishKind];

        void InitWishes()
        {
            for(int i=0;i<stands.Length;i++) {
                var root=levelRoot.Find($"Zones/Zone_{StandZones[i]}/Opened/{StandNames[i]}");
                stands[i]=root;
                collection[i]=Flat(root.Find("CollisionDetector").position);
                if(i==0) collection[i].x+=.3f; // Keep the pickup inside the walkable lobby grid.
                root.Find("CollisionDetector/Circle").gameObject.SetActive(false);
            }
            if(!IsBuilt(data.wishRoom-1) || WishKind<0 || WishKind>=stands.Length ||
               StandZones[WishKind]>data.zones) {
                data.wishRoom=data.wishItem=0;
                data.wishHeld=false;
                return;
            }
            var room=rooms[data.wishRoom-1];
            var visitor=new Visitor { room=room,actor=Spawn(cast.visitors[0],room.tipPoint),speed=5.3f };
            Route(visitor);
            visitor.step=visitor.route.Count;
            walking.Add(visitor);
            SetState(room,Status.Arriving);
            WaitForItem(visitor);
            if(data.wishHeld) EquipWish();
        }

        void RefreshWishes()
        {
            for(int i=0;i<stands.Length;i++) {
                bool open=WishesUnlocked && data.zones>=StandZones[i];
                stands[i].gameObject.SetActive(open);
                if(open) pads.Add(Mark(null,collection[i],1.16f,Color.white));
            }
            if(waitingGuest!=null) pads.Add(Mark(null,GuestPoint,1.05f,Color.white));
        }
        void WaitForItem(Visitor guest)
        {
            waitingGuest=guest;
            guest.actor.Move(GuestPoint,Vector2.up);
            guest.actor.transform.rotation=Quaternion.identity;
        }
        bool RequestItem(Visitor guest)
        {
            if(data.stars<136 || guest.room.index==0 && OnDuty || !WishesUnlocked || waitingGuest!=null || data.wishDelay>0)
                return false;
            if(data.wishSeen && Random.value>=Config.guestWishProbability) return false;
            int count=data.zones>=5?3:data.zones>=4?2:1;
            data.wishItem=data.wishSeen?Random.Range(1,count+1):1;
            data.wishRoom=guest.room.index+1;
            WaitForItem(guest);
            RefreshProgress();
            Save();
            return true;
        }
        void EquipWish()
        {
            var item=stands[WishKind].Find("DecorRoot/"+StandItems[WishKind]);
            var mesh=item.GetComponent<MeshFilter>().sharedMesh;
            heldWish=new GameObject("Guest order");
            heldWish.transform.SetParent(player.transform,false);
            heldWish.AddComponent<MeshFilter>().sharedMesh=mesh;
            heldWish.AddComponent<MeshRenderer>().sharedMaterials=item.GetComponent<Renderer>().sharedMaterials;
            float scale=.92f/Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
            heldWish.transform.localScale=Vector3.one*scale;
            heldWish.transform.localPosition=new Vector3(0,1.06f,.7f)-mesh.bounds.center*scale;
        }
        void ServeWish(Vector2 pos)
        {
            if(waitingGuest==null) return;
            if(!data.wishHeld) {
                if(HandFull || data.waste.held>0 || !Near(pos,collection[WishKind],1.03f) || data.carrying>0) return;
                data.wishHeld=data.wishSeen=true;
                EquipWish();
                sounds.PlayOneShot(cast.finish,.43f);
                Save();
                return;
            }
            if(!Near(pos,GuestPoint,1.18f)) return;
            var guest=waitingGuest;
            waitingGuest=null;
            Destroy(heldWish);
            data.wishRoom=data.wishItem=0;
            data.wishDelay=apk.wish[3];
            data.wishHeld=false;
            PutToBed(guest);
            Book.errands++;Book.boostItems++;
            money+=apk.wish[0];
            data.tokens+=apk.wish[1];
            CompleteProject(pos,apk.wish[2],"Guest order",Project.None);
        }
        void PutToBed(Visitor g)
        {
            var r=g.room;
            if(firstArrival==g)firstArrival=null;
            r.remaining=Config.roomBusyTime;
            SetState(r,Status.Sleeping);
            g.actor.Sleep(r.approach);
            if(!data.tutorial) {tour=r;intro=Config.roomBusyTime;}
        }
        Vector2 WishButton()
        {
            var origin=ProjectPoint(player.Position,.85f);
            var delta=ProjectPoint(WishGoal,.85f)-origin;
            if(delta.sqrMagnitude<1) delta=Vector2.up;
            return origin+delta.normalized*47;
        }
        bool SelectWish(bool click,Vector2 point)
        {
            if(waitingGuest==null || wishTour>0 || !click || !Center(WishButton(),40).Contains(point)) return false;
            dragging=false;
            tourPickup=!data.wishHeld && (data.wishSeen || Near(player.Position,GuestPoint,1.7f));
            data.wishSeen=true;
            wishTour=1.9f;
            StopInvesting();
            Save();
            return true;
        }
        void ShowWish()
        {
            if(waitingGuest==null) return;
            var icon=cast.wishIcons[WishKind];
            var label=ProjectPoint(GuestPoint,3.28f);
            if(Visible(label)) {
                Box(new Rect(label.x-36,label.y-15,72,30),Color.white,12);
                GUI.DrawTexture(Center(label+Vector2.left*15,29),icon,ScaleMode.ScaleToFit);
                Label(Center(label+Vector2.right*15,32),"x1",Ink,16);
            }
            if(wishTour>0) {
                Pointer(tourPickup?collection[WishKind]:GuestPoint,4.2f);
                return;
            }
            var pt=WishButton();
            var dir=(pt-ProjectPoint(player.Position,.85f)).normalized;
            var red=new Color(.92f,.14f,.22f);
            Dot(pt+dir*20,9,red);
            Dot(pt,32,red);Dot(pt,29,Color.white);
            GUI.DrawTexture(Center(pt,24),icon,ScaleMode.ScaleToFit);
            if(!data.wishSeen) {
                Dot(pt+new Vector2(10,15+3*Mathf.Sin(5*Time.time)),13,Color.white);
                Stroke(pt+new Vector2(6,10+3*Mathf.Sin(5*Time.time)),62,18,6,Color.white);
            }
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        [System.Serializable] sealed class SpecialState {
            public int phase, tokens, nurse, fragments, other, visits;
            public bool carry, small, collectionSeen, seen;
            public long next, until, boost, cleaning;
        }
        static readonly Vector2 Baggage=new(-3.7f,1.67f),GiftCounter=new(-11.6f,-2.65f);
        SpecialState VIP=>data.special;
        bool OnDuty=>VIP.phase>=1 && VIP.phase<=3;
        Vector2 SpecialGoal=>VIP.carry?rooms[0].tipPoint:VIP.phase switch{1=>Baggage,2=>collection[0],_=>GiftCounter};
        HotelActor escort;
        GameObject carriedOrder;
        readonly System.Collections.Generic.List<Vector2> escortPath=new();
        int escortNode;
        float deliveryTime;
        int GiftPrice=>165;
        int CandyReward=>VIP.visits%2==1 && VIP.nurse>=2?35:30;
        bool IsNurse=>VIP.visits%2==1 && VIP.nurse>0;
        void EquipOrder() {
            if(carriedOrder)Destroy(carriedOrder);
            if(!VIP.carry)return;
            var mesh=VIP.phase switch{
                1=>cast.orderCase,2=>stands[0].Find("DecorRoot/Iron").GetComponent<MeshFilter>().sharedMesh,_=>cast.present
            };
            carriedOrder=Prop(mesh,player.transform,new Vector3(0,1,.71f));
            float scale=1.07f/Mathf.Max(.1f,mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
            carriedOrder.transform.localScale=Vector3.one*scale;
            carriedOrder.transform.localPosition-=mesh.bounds.center*scale;
        }
        void BeginService() {
            VIP.phase=1;VIP.until=VIP.visits==0?0:Now+300;VIP.small=false;
            if(!VIP.seen) {VIP.seen=true;page=Page.CandyIntro;}
            Save();
        }
        void SpecialTick(Vector2 pos,float dt,bool still) {
            if(!IsBuilt(9))return;
            if(VIP.phase==0 && VIP.next<=Now && VIP.next>=0){BeginService();if(page!=Page.Game)return;}
            if(VIP.phase==4) {page=Page.GuestPrize;return;}
            if(!OnDuty)return;
            if(!escort) {
                escort=Spawn(cast.visitors[IsNurse?Mathf.Min(1,cast.visitors.Length-1):0],VIP.phase==1?Baggage:rooms[0].tipPoint);
                EquipOrder();
            }
            if(VIP.until>0 && VIP.until<=Now) {EndService();return;}
            if(VIP.phase==1 && VIP.carry) {
                if(escortNode>=escortPath.Count || !Near(pos,escortPath[^1],1.4f)) {
                    FindPath(escort.Position,pos,escortPath);escortNode=0;
                }
                if(escortNode<escortPath.Count && !Near(escort.Position,pos,1)) {
                    var goal=escortPath[escortNode];
                    var point=Vector2.MoveTowards(escort.Position,goal,dt*6);
                    escort.Move(point,goal-escort.Position);
                    if(Near(point,goal,.04f))escortNode++;
                } else escort.Move(escort.Position,Vector2.zero);
            }
            if(!Near(pos,SpecialGoal,1.3f)) {deliveryTime=0;return;}
            if(!VIP.carry) {
                if(!FreeHand)return;
                if(VIP.phase==3) {
                    if(!still || money<GiftPrice) {deliveryTime=0;return;}
                    if((deliveryTime+=dt)<1.2f)return;
                    money-=GiftPrice;deliveryTime=0;
                }
                VIP.carry=true;EquipOrder();
            } else {
                escort.Move(rooms[0].tipPoint,Vector2.up);
                VIP.carry=false;EquipOrder();VIP.phase++;
                if(VIP.phase==4)page=Page.GuestPrize;
                else {hireTarget=SpecialGoal;hireTour=1.55f;}
            }
            sounds.PlayOneShot(cast.finish,.48f);Save();
        }
        void EndService() {
            VIP.phase=0;VIP.next=Now+360;VIP.carry=false;VIP.until=0;
            if(escort) Destroy(escort.gameObject);
            escortPath.Clear();escortNode=0;EquipOrder();Save();
        }
        void ClaimService() {
            if(VIP.phase!=4)return;
            data.candy+=CandyReward;
            if(IsNurse)VIP.cleaning=Now+180;else VIP.boost=Now+180;
            VIP.tokens++;VIP.visits++;EndService();
            page=VIP.visits==1?Page.CardIntro:Page.Game;Save();
        }
        void OpenPack() {
            if(VIP.tokens<1)return;
            VIP.tokens--;VIP.fragments+=15;VIP.other+=2;
            page=Page.CardPack;Save();
        }
        void LevelNurse() {
            if(VIP.nurse>=2) {page=Page.CardShop;return;}
            int needed=VIP.nurse==0?5:10, cost=VIP.nurse==0?0:5;
            if(VIP.fragments<needed || data.candy<cost)return;
            VIP.fragments-=needed;data.candy-=cost;VIP.nurse++;
            if(VIP.nurse==2 && VIP.visits==1)VIP.next=Now+360;
            Save();
        }
        Texture2D ScreenArt(string id) {
            if(!artCache.TryGetValue(id,out var art))artCache[id]=art=Resources.Load<Texture2D>(id);
            return art;
        }
        readonly System.Collections.Generic.Dictionary<string,Texture2D> artCache=new();
        void Backdrop(string id,float x,float y,float w,float h) {
            Art(new Rect(W/2+x-180,H/2+y-360,w,h),ScreenArt(id),x,y,w,h);
        }
        void DrawSpecialGoal() {
            if(!OnDuty)return;
            var point=ProjectPoint(SpecialGoal,.25f);
            if(Visible(point)) {
                Dot(point,38,Shadow);Dot(point,32,Color.white);Dot(point,29,Purple);
                if(VIP.phase==3 && !VIP.carry) {
                    Label(Center(point,40),"GIFT\n165",Color.white,10);
                    if(deliveryTime>0)ActionIcon(GiftCounter,1.65f,deliveryTime/1.2f);
                } else Label(Center(point,32),VIP.carry?"GIVE":VIP.phase==1?"BAG":"IRON",Color.white,10);
            }
            if(!VIP.small && !MissingPaper && player.Position.y> -45) {
                string asset=VIP.phase==1?"Candy3":VIP.phase==2?"Porter3":VIP.carry?"Gift2":"Gift";
                Art(new Rect(W/2-109,128,224,81),ScreenArt(asset),71,128,224,81);
                if(IsNurse)Label(new Rect(W/2-9,184,27,17),"35",Color.white,11);
                Pointer(SpecialGoal,2.25f);
            }
            Art(new Rect(W-46,115,41,42),ScreenArt(IsNurse?"Deposit2":"Candy3"),314,115,41,42);
            if(VIP.until>0) {var b=new Rect(W-51,147,49,15);Box(b,Ink,7);Label(b,Seconds(VIP.until-Now),Color.white,10);}
        }
        bool SpecialClick(Vector2 p) {
            if(!OnDuty || MissingPaper)return false;
            if(new Rect(W-54,110,54,55).Contains(p)) {VIP.small=!VIP.small;return true;}
            if(VIP.small || !new Rect(W/2-109,128,224,81).Contains(p))return false;
            if(p.x>W/2+74 && p.y<160) VIP.small=true;
            else {hireTour=2;hireTarget=SpecialGoal;travelHint=0;}
            return true;
        }
        bool GuestMenu=>page is Page.CandyIntro or Page.GuestIntro or Page.GuestPrize or Page.CardIntro or Page.CardShop or Page.CardPack
            or Page.Guests or Page.Collections or Page.BookHelp or Page.Nurse or Page.Musketeer or Page.Weekly or Page.WeeklyIntro or Page.WeeklyRules;
        void GuestInput(Vector2 point,bool esc) {
            var p=point-new Vector2(W/2-180,H/2-360);
            bool close=esc || p.x>290 && p.y<202;
            switch(page) {
                case Page.CandyIntro:page=Page.GuestIntro;hireTarget=Baggage;break;
                case Page.GuestIntro:page=Page.Game;hireTarget=Baggage;hireTour=2;break;
                case Page.GuestPrize:if(esc || Mathf.Abs(p.y-530)<34) ClaimService();break;
                case Page.CardIntro:page=Page.CardShop;break;
                case Page.CardShop:
                    if(close)page=Page.Game;
                    else if(p.x<129 && p.y>480 && p.y<638)OpenPack();
                    else if(p.y>480 && p.y<638)OpenShop();
                    break;
                case Page.CardPack:page=Page.Guests;break;
                case Page.Guests:case Page.Collections:case Page.Weekly:
                    if(esc) {page=Page.Game;break;}
                    if(point.y>NavY-55){
                        int tab=Mathf.FloorToInt(point.x/W*5);
                        if(!TabLocked(tab))page=tab switch {0=>Page.Guests,1=>Page.Map,2=>Page.Game,3=>Page.Abilities,_=>Page.Weekly};
                    } else if(page==Page.Weekly) {if(point.x<65 && point.y<125)page=Page.WeeklyRules;}
                    else if(point.y>NavY-104) {
                        if(point.x<W/2)page=Page.Guests;
                        else {page=VIP.collectionSeen?Page.Collections:Page.BookHelp;VIP.collectionSeen=true;Save();}
                    } else if(page==Page.Guests && point.y<338) {
                        if(point.x<52 && point.y<105)page=Page.BookHelp;
                        else if(point.y>212 && p.x>95 && p.x<180)page=Page.Nurse;
                        else if(point.y>212 && p.x<95)page=Page.Musketeer;
                        else if(point.y<212 && VIP.tokens>0)page=Page.CardShop;
                    }
                    break;
                case Page.BookHelp:page=Page.Collections;break;
                case Page.Musketeer:page=Page.Guests;break;
                case Page.Nurse:
                    if(close)page=Page.Guests;
                    else if(Mathf.Abs(p.x-180)<69 && Mathf.Abs(p.y-518)<30)LevelNurse();
                    break;
                case Page.WeeklyIntro:page=Page.Weekly;break;
                case Page.WeeklyRules:page=Page.Weekly;break;
            }
        }
        void GuestDraw(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            switch(page) {
                case Page.Weekly: case Page.Guests: case Page.Collections:
                    string name=page==Page.Weekly?"Weekly":page==Page.Guests?"SpecialGuests":"Collections2";
                    float h=H-114;
                    Art(new Rect(0,57,W,h),ScreenArt(name),0,58,360,563);
                    TopBar();Bottom(false);
                    if(page==Page.Guests) {
                        Rect Cell(float x,float y,float w,float n)=>new(W/2+x-180,57+(y-58)*h/563,w,n*h/563);
                        var clock=Cell(120,103,111,68);Box(clock,Purple,6);
                        Label(clock,OnDuty?"IN HOTEL":Seconds(System.Math.Max(0,VIP.next-Now))+"\nNEXT GUEST",Color.white,13);
                        if(VIP.nurse<2) {
                            var nurse=Cell(105,242,72,95);
                            Box(nurse,Ink,8);Label(nurse,"NURSE\n"+VIP.fragments+" / "+(5+5*VIP.nurse),Color.white,12);
                        }
                        if(VIP.tokens>0)Button(Cell(115,175,213,35),"GUEST PACK ×"+VIP.tokens,MobileGreen,14);
                    }
                    return;
                case Page.CandyIntro:Backdrop("After10",24,355,312,250);return;
                case Page.GuestIntro:Backdrop("Candy2",24,355,312,250);return;
                case Page.GuestPrize:
                    Backdrop("GuestPrize2",53,61,255,509);
                    if(IsNurse) {
                        Box(CardArea(235,332),Purple,12);
                        Art(CardArea(95,114),ScreenArt("Nurse3"),42,206,98,99);
                        Label(new Rect(W/2-110,H/2+65,220,90),"NURSE\n+"+CandyReward+" CANDY   +1 TOKEN\nCleaning speed +1% · 3 min",Color.white,14);
                    }
                    return;
                case Page.CardIntro:Backdrop("Musketeer",22,202,315,256);return;
                case Page.CardShop:
                    Backdrop("GuestShop2",17,60,326,588);
                    CloseAt(new Vector2(W/2+136,H/2-273));
                    if(VIP.tokens==0)Button(new Rect(W/2-155,H/2+129,100,143),"NO TOKENS",Ink,12);
                    return;
                case Page.CardPack:Backdrop("Cards2",86,187,192,425);return;
                case Page.Nurse:
                    Backdrop(VIP.nurse==0?"Nurse":VIP.nurse==1?"Nurse2":"Nurse3",29,163,302,397);
                    CloseAt(new Vector2(W/2+132,H/2-180));
                    var stock=new Rect(W/2-96,H/2+91,192,39);
                    Box(stock,Purple,9);
                    Label(stock,VIP.fragments+" / "+(5+VIP.nurse*5)+"      "+data.candy+" / "+(VIP.nurse==0?0:VIP.nurse==1?5:45),Color.white,15);
                    return;
                case Page.Musketeer:Backdrop("GuestPrize2",52,127,255,250);CloseAt(new Vector2(W/2+126,H/2-171));return;
                case Page.BookHelp:Backdrop("Collections",28,112,304,407);return;
                case Page.WeeklyIntro:Backdrop("Zone4",24,201,313,254);return;
                case Page.WeeklyRules:Backdrop("Rules",28,143,304,492);return;
            }
        }
    }
}
