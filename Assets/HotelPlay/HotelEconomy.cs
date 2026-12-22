using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        [System.Serializable]
        sealed class RoomData { public int dirt, tier, tip, paid, style; public bool pending; }

        [System.Serializable]
        sealed class Progress
        {
            public List<string> claimed=new();
            public int cleaned, stage, income, tokens;
            public int openMask;
            public int cash, roomsOpen, served, speed, stars, deskCash, carCash;
            public bool compassSeen, pendingLevel, wishSeen, wishHeld;
            public int wishItem, wishRoom;
            public float wishDelay, vipClock;
            public int vipCash;
            public bool legacyThird, bonusTaken;
            public bool tutorial, parking, finished, carriedBefore, orderedRooms, paperIntroDone;
            public Hiring[] hiring=new Hiring[10];
            public int zones, zonePaid, paperPaid, candy, gems, guestSteps;
            public bool collectedAfterCheckIn, stackTutorialDone;
            public int firstCabins;
            public int taskServed, taskCleaned, taskRooms, campaign;
            public long activeAt, lastDay, adFreeUntil, offerStart;
            public long rocketAt;
            public bool female;
            public Season season=new Season();
            public JournalState journal=new JournalState();
            public SpecialState special=new SpecialState();
            public bool travelHeld, bronze, travelPicked, introResources, loaderSeen;
            public int fundLesson, training, routeStep;
            public long nextLoader, boostUntil;
            public WasteState waste=new WasteState();
            public int offerAtStars, offerLesson;
            public int tickets, days, passMask, extraMask, wardrobe;
            public int[] trackClaims=new int[3];
            public float passive,guestWait;
            public bool entered, firstOfferSeen, noAds, premium, guestVisit;
            public long shopReset;
            public bool shopSale, gatePaid, sleepy, beach, beachSeen, petGuide;
            public int skinStep,journeyVersion;
            public bool adChoiceSeen, bannerSeen;
            public BathData[] baths=new BathData[7];
            public int liftPaid, parkingPaid, carrying;
            public RoomData[] rooms=new RoomData[21];
        }
        Progress data;
        CashPile till;
        const string ProgressKey=Key+"progress2";
        RemoteData Config => cast.economy;
        readonly Dictionary<string,CostData> rates=new();
        readonly RoomIncomeInfo[] incomes=new RoomIncomeInfo[3];
        void LoadRates()
        {
            LoadAndroid();
            rewards=JsonUtility.FromJson<Rewards>(Resources.Load<TextAsset>("HotelRewards").text);
            foreach(var row in Config.pricesByPrestige[0].prices) rates.Add(row.Id,row);
            foreach(var row in Config.roomIncomeData)
                if(!row.premium) incomes[row.level-1]=row;
        }
        static int Dollars(Cost cost) => Mathf.RoundToInt(cost.Price.Find(p=>p.currency==Currency.Dollar).value);
        static int AndroidPrice(CostData row,int rank=0) =>
            CostFor(row.Id,rank)?.cash ?? Dollars(row.costs[rank]);
        int CostOf(string id)=>AndroidPrice(rates[id]);
        int Stars(UpgradeEventType type,int tier=1) =>
            Config.upgradeEventsRewardInfo.Find(e=>e.upgradeType==type && e.level==tier)?.starsReward??0;
        int Goal(int level) => apk.goals[level-1];
        int Level {
            get {
                int n=1;
                while(n<=apk.goals.Length && data.stars>=Goal(n)) n++;
                return n;
            }
        }
        int Allowed => 3*data.zones;
        bool CanExpand => data.zones<7 && Permitted($"Zone_{data.zones+1}",0);
        int RollsDue => data.zones>=7?0:Mathf.Max(0,(CostFor("Zone_"+(data.zones+1),0)?.count??0)-data.paperPaid);
        int ZonePrice=>CostOf("Zone_"+(data.zones+1));
        Vector2 ZonePoint => zonePads[data.zones];
        int CarCost => CostOf("Parking");
        bool IsBuilt(int index)=>index>=0 && index<21 && (data.openMask & 1<<index)!=0;
        bool Buildable(Room room)=>data.tutorial && room.index<Allowed && room.state==Status.Locked &&
            (room.data.paid>0 || data.legacyThird && room.index==6 || Permitted(room.rates.Id,0));
        bool CanBuild=>rooms.Exists(Buildable);
        Room PurchaseAt(Vector2 p) {
            foreach(var room in rooms)if(Near(p,room.pad,1.18f) && Buildable(room))return room;
            return null;
        }
        Room lastBuilt;
        static readonly Vector2 CashPoint=new(-4.04f,.25f);
        static readonly Vector2 CarPoint=new(.44f,5.86f);
        Bath selectedBath;

        void LoadProgress()
        {
            if(PlayerPrefs.HasKey(ProgressKey)) data=JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(ProgressKey));
            if(data==null) {
                int n=Mathf.Clamp(PlayerPrefs.GetInt(Key+"rooms",1),1,21);
                int guests=PlayerPrefs.GetInt(Key+"served",0);
                data=new Progress {
                    roomsOpen=n, served=guests, speed=PlayerPrefs.GetInt(Key+"speed",0),
                    cash=PlayerPrefs.GetInt(Key+"cash",50),
                    zones=(n+2)/3, stars=n<=3?2*(n-1):Goal((n-1)/3),
                    tutorial=n>1 || guests>0
                };
                if(!data.tutorial && data.cash<50) data.cash=50;
            }
            for(int i=0;i<7;i++) data.baths[i]??=new BathData();
            for(int i=0;i<21;i++) data.rooms[i]??=new RoomData();
            // Old builds indexed the first two rooms in zone three in hierarchy order.
            if(!data.orderedRooms) {
                if(data.roomsOpen>=8) (data.rooms[6],data.rooms[7])=(data.rooms[7],data.rooms[6]);
                if(data.roomsOpen==7 || (data.roomsOpen==6 && data.rooms[6].paid>0)) data.legacyThird=true;
                data.orderedRooms=true;
            }
            // Migrate contiguous room saves once. New saves can have gaps between wings.
            if(data.openMask==0)data.openMask=(1<<data.roomsOpen)-1;
            if(data.roomsOpen>1 || data.served>0 || data.tutorial) data.entered=true;
            if(data.roomsOpen>=2 && data.taskRooms==0) data.firstOfferSeen=true;
            if(!data.firstOfferSeen && data.taskRooms==2) promptAfterStars=true;
            if(data.paperIntroDone || data.zones>1) {
                data.firstCabins=7;
                data.stackTutorialDone=data.paperIntroDone=true;
            }
            data.special??=new SpecialState();
            data.waste??=new WasteState();
            data.journal??=new JournalState();
            data.season??=new Season();
            if(data.journeyVersion==0) {
                data.gatePaid=data.finished || data.liftPaid>=CostOf("Elevator");
                data.finished=false;
                // Earlier releases auto-granted crossed rewards.
                for(int i=0;i<WeeklyThreshold.Length;i++)if(WeeklyPoints()>=WeeklyThreshold[i])Book.weeklyLoot|=1<<i;
                data.journeyVersion=1;
            }
            money=data.cash; opened=data.roomsOpen; served=data.served; speedLevel=data.speed;
        }

        void Save()
        {
            if(data.entered && page!=Page.Offline) Accrue();
            // Android awards these tokens through the hotel fund and the level-up screen.
            data.cash=money; data.roomsOpen=opened; data.served=served; data.speed=speedLevel;
            data.deskCash=till.value;
            data.carCash=carTill.value;
            data.vipCash=vipTill.value;
            foreach(var b in baths) b.info.cash=b.till.value;
            foreach(var room in rooms) room.data.tip=room.tips.value;
            PlayerPrefs.SetString(ProgressKey,JsonUtility.ToJson(data));
            pendingSave=true;
        }
        bool pendingSave;
        void Flush()
        {
            if(!pendingSave) return;
            PlayerPrefs.Save();
            pendingSave=false;
        }
        void OnApplicationPause(bool paused) {
            if(paused) Checkpoint();
            else if(data!=null && data.entered && !loading) {
                UpdateIncome();
                if(offlineAmount>0 && page==Page.Game) page=Page.Offline;
            }
        }
        void OnApplicationQuit() => Checkpoint();
        void OnDisable() => Flush();

        sealed class CashPile
        {
            readonly HotelOne hotel;
            readonly List<GameObject> bills=new();
            readonly int unit;
            public readonly Vector2 point;
            public int value { get; private set; }
            public CashPile(HotelOne owner,Vector2 p,int step)
            { hotel=owner; point=p; unit=step; }
            public void Set(int amount)
            {
                value=amount;
                int visible=Mathf.Min(18,(amount+unit-1)/unit);
                while(bills.Count<visible) {
                    int i=bills.Count;
                    Vector3 offset=new(0,.14f+i*.12f,0);
                    if(point==CashPoint) offset=new Vector3((i%2)*.74f-.37f,.22f+i/10*.16f,-(i/2%5)*.46f);
                    else if(unit>=10) offset=new Vector3((i%2)*.74f-.37f,.22f+i/4*.16f,(i/2%2)*.46f);
                    var bill=Instantiate(hotel.cast.banknote,World(point)+offset,Quaternion.Euler(0,i%2*7-3,0));
                    bills.Add(bill);
                }
                for(int i=0;i<bills.Count;i++) bills[i].SetActive(i<visible);
            }
            public bool Take(Vector2 pos,float range)
            {
                if(value==0) return false;
                var nearest=point;
                if(point==CashPoint) nearest.y-=Mathf.Clamp(point.y-pos.y,0,Mathf.Min(4,(value-1)/unit/2)*.46f);
                if(!Near(pos,nearest,range*(1+hotel.Perk("Magnet")))) return false;
                int n=value;
                Set(0);
                hotel.StartCoroutine(hotel.FlyMoney(point,pos));
                hotel.Reward(n,unit==2?"Bahşiş":"Tahsilat",hotel.cast.coin);
                return true;
            }
        }

        System.Collections.IEnumerator FlyMoney(Vector2 from,Vector2 to)
        {
            var note=Instantiate(cast.banknote);
            for(float t=0;t<1;t+=Time.deltaTime*2.8f) {
                note.transform.position=World(Vector2.Lerp(from,to,t))+Vector3.up*(.25f+1.35f*t+Mathf.Sin(t*Mathf.PI));
                note.transform.rotation=Quaternion.Euler(0,t*240,0);
                yield return null;
            }
            Destroy(note);
        }

        void Collect(Vector2 pos)
        {
            if(till.Take(pos,1.92f) && NeedsDeskCash) {
                data.collectedAfterCheckIn=true;
                Save();
            }
            carTill.Take(pos,1.9f);
            vipTill.Take(pos,1.5f);
            foreach(var b in baths) if(b.info.open && b.till.Take(pos,1.5f)) {Book.wc++;Save();}
            foreach(var room in rooms) room.tips.Take(pos,1.82f);
        }

        enum Project { None, Zone, Room, Hire, Lift, Parking, Bath, Remodel }
        Project investing;
        float paymentClock;
        Room remodel;
        int Price(Room r) => AndroidPrice(r.rates,r.data.tier+1);
        void StopInvesting() { investing=Project.None; paymentClock=0; }

        Vector2? lastPurchase;
        void Invest(Vector2 p,float dt)
        {
            if(designRoom!=null || data.pendingLevel) return;
            if(lastPurchase.HasValue && Near(lastPurchase.Value,p,1.25f)) return;
            lastPurchase=null;
            Room purchase=PurchaseAt(p);
            Project action=Project.None;
            if(CanExpand && Near(p,ZonePoint,1.1f)) action=Project.Zone;
            else if(purchase!=null) action=Project.Room;
            else if(CanFinish && Near(p,liftPad,1.08f)) action=Project.Lift;
            else if(ParkingAvailable && !data.parking && Near(p,CarPoint,1.12f)) action=Project.Parking;
            else if(opened>=3) foreach(var b in baths) {
                if(!b.available || b.info.open || !Near(p,b.pad,1.1f)) continue;
                selectedBath=b;action=Project.Bath;break;
            }
            if(action==Project.None) foreach(var pnt in posts) {
                if(!Offered(pnt) || !Near(p,pnt.pad,1.02f)) continue;
                selectedPost=pnt; action=Project.Hire; break;
            }
            if(opened>=3 && action==Project.None) {
                foreach(var r in rooms) {
                    if(Renovate(r) && Near(p,r.upgrade,.95f)) {
                        action=Project.Remodel;
                        if(remodel!=r) StopInvesting();
                        remodel=r;
                        break;
                    }
                }
            }
            if(action!=investing) { StopInvesting();investing=action; }
            if(action==Project.None) return;
            paymentClock+=dt;
            if(paymentClock<.42f) return;
            paymentClock-=.078f;
            Room target=action==Project.Room?purchase:remodel;
            int price=action switch {
                Project.Room=>target.Cost,Project.Hire=>selectedPost.price,Project.Lift=>CostOf("Elevator"),
                Project.Zone=>ZonePrice,Project.Bath=>selectedBath.price,Project.Parking=>CarCost,_=>Price(target)
            };
            int paid=action switch {
                Project.Hire=>selectedPost.save.paid,Project.Lift=>data.liftPaid,
                Project.Parking=>data.parkingPaid,Project.Zone=>data.zonePaid,Project.Bath=>selectedBath.info.paid,_=>target.data.paid
            };
            if(action==Project.Zone && RollsDue>0 && data.carrying>0) {
                data.carrying--;data.paperPaid++;
                ShowCargo();
                sounds.PlayOneShot(cast.finish,.42f);
                Save();
            }
            if(paid<price && money==0) return;
            // Migrate partial payments made at the previous price without charging twice.
            if(paid>price) {money+=paid-price;paid=price;}
            int n=Mathf.Min(money,Mathf.Min(price-paid,Mathf.CeilToInt(price/9f)));
            paid+=n;
            money-=n;
            switch(action) {
                case Project.Hire:selectedPost.save.paid=paid;break;
                case Project.Lift:data.liftPaid=paid;break;
                case Project.Parking:data.parkingPaid=paid;break;
                case Project.Zone:data.zonePaid=paid;break;
                case Project.Bath:selectedBath.info.paid=paid;break;
                default:target.data.paid=paid;break;
            }
            if(paid<price) {if(n>0) Save();return;}
            if(action==Project.Zone && RollsDue>0) return;
            if(action==Project.Hire && selectedPost.sweets>0) {
                if(data.candy<selectedPost.sweets) {
                    if(n>0) Save();
                    return;
                }
                data.candy-=selectedPost.sweets;
            }
            int stars=0;
            string actionName;
            switch(action) {
                case Project.Zone:
                    zoneTour=0; data.zones++; data.zonePaid=data.paperPaid=0;
                    stars=Stars(UpgradeEventType.Zone); actionName="Bölge açıldı";break;
                case Project.Room:
                    lastBuilt=target; data.openMask|=1<<target.index;
                    opened++; target.data.paid=0; SetState(target,Status.Ready);
                    stars=Stars(UpgradeEventType.Room); actionName="Oda açıldı"; break;
                case Project.Hire:
                    if(selectedPost.zone>=0 && selectedPost.save.rank>0)Book.upgrades++;
                    selectedPost.save.rank++;selectedPost.save.paid=0;
                    actionName=selectedPost.title+"  "+selectedPost.save.rank;break;
                case Project.Lift: data.gatePaid=true; actionName="Travel item unlocked";break;
                case Project.Parking: data.parking=true;stars=Stars(UpgradeEventType.Parking);actionName="Otopark";break;
                case Project.Bath: selectedBath.info.open=true;stars=Stars(UpgradeEventType.Toilet);actionName="WC açıldı";break;
                default:
                    target.data.paid=0;
                    target.data.pending=true;
                    lastPurchase=p;
                    StopInvesting();
                    Save();
                    BeginDesign(target);
                    return;
            }
            CompleteProject(p,stars,actionName,action);
        }

        void CompleteProject(Vector2 p,int stars,string actionName,Project action)
        {
            lastPurchase=p;
            int before=Level;
            data.stars+=stars;
            if(WinterOpen && stars>0 && (action==Project.Bath || action==Project.Remodel || action==Project.Room))
                Winter.energy++;
            if(action==Project.Room && opened==2 && !data.firstOfferSeen) {
                data.taskServed=served;data.taskCleaned=data.cleaned;data.taskRooms=2;
                promptAfterStars=true;
            }
            if(action==Project.Zone) {
                StartRocket(p);
                if(data.zones==4) page=Page.WeeklyIntro;
            }
            if(action==Project.Room && lastBuilt.index==9 && !VIP.seen)BeginService();
            if(action==Project.Zone && data.zones==3 && !data.introResources) {
                page=Page.ResourcesTour; data.introResources=true;
            }
            if(action==Project.Room && opened==7 && !data.loaderSeen) {
                page=Page.Loader; data.loaderSeen=true;
            }
            if(action==Project.Room && opened==3) arrivalTime=2.55f;
            if(EventActive && (data.passMask&4)!=0) Milestones();
            if(action==Project.Remodel && before==Level) remodelBreak=true;
            if(before<Level && Level<=apk.goals.Length+1) data.pendingLevel=true;
            if(stars>0) {starsFrom=p;starTime=1.1f;starCount=stars;}
            if(action==Project.Bath && selectedBath==baths[0]) bathTour=4.3f;
            if(action==Project.Zone && opened<Allowed) {
                hireTarget=rooms[Allowed-3].pad;
                hireTour=1.55f;
            }
            if(action==Project.Room && lastBuilt.zone>=3) {
                var target=lastBuilt;
                if(target.index%3==1) {
                    hireTarget=rooms[target.index+1].pad;
                    hireTour=1.35f;
                } else if(!posts[target.zone].hired) {
                    hireTarget=posts[target.zone].pad;
                    hireTour=1.35f;
                }
            }
            if(action==Project.Hire && selectedPost.zone>=3 && selectedPost.save.rank==1 && !baths[selectedPost.zone].info.open) {
                hireTarget=baths[selectedPost.zone].pad;
                hireTour=1.45f;
            }
            if(action==Project.Hire && selectedPost==parker) {
                hireTarget=Gate;
                hireTour=2.2f;
            }
            if(action==Project.Hire && selectedPost==first && first.save.rank<=2) {
                hireTarget=first.save.rank==1?first.pad:reception.pad;
                hireTour=1.4f;
            }
            if(action==Project.Hire && selectedPost==posts[1] && selectedPost.save.rank==2 && reception.save.rank==1) {
                hireTarget=reception.pad;
                hireTour=1.4f;
            }
            toast=before!=Level?"Seviye "+Level:actionName+(stars>0?"   +"+stars+" yıldız":"");
            toastTime=1.65f;
            sounds.PlayOneShot(cast.unlock,.55f);
            StopInvesting();
            RefreshProgress();
            Save();
        }
    }
}
