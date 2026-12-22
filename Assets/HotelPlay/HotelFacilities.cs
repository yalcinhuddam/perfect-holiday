using UnityEngine;
using System.Collections.Generic;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        [System.Serializable]
        sealed class BathData
        {
            public bool open;
            public int uses, paid, cash;
            public int[] remaining;
        }
        sealed class Bath
        {
            public string id;
            public BathData info;
            public Transform root;
            public Vector2 pad, gate, center;
            public int price;
            public bool available;
            public CashPile till;
            public readonly Cabin[] cabins=new Cabin[3];
        }
        sealed class Cabin
        {
            public Bath bath;
            public int index;
            public Animator doorMotion;
            public Vector2 receiver, threshold, seat;
            public Vector3 indicator;
            public GameObject roll, marker, stripe;
            public bool reserved, waiting, entering, inside;
            public int left => bath.info.remaining[index];
            public void SetStock(int n) {
                var info=bath.info;
                info.uses+=n-left;
                info.remaining[index]=n;
                marker.SetActive(n==0);
                stripe.SetActive(n==0);
                roll.SetActive(n>0);
            }
        }
        readonly Bath[] baths=new Bath[7];
        readonly Vector2[] zonePads=new Vector2[7];
        readonly List<Vector2> diversion=new();
        int UsesPerRoll => Config.customersPerToiletPaperPack;
        int CarryLimit=>3+(data.bronze?1:0)+(int)Perk("ItemsInHands");
        readonly GameObject[] cargo=new GameObject[6];
        Material rollMaterial;
        float pickupTime,discardTime;
        readonly List<Vector2> binPoints=new();
        bool NearBin() {
            foreach(var point in binPoints) if(Near(player.Position,point,.75f)) return true;
            return false;
        }

        // Scene shelf meshes are statically batched in world space, so moving copies would stay on the rack.
        GameObject Paper(Transform parent,Vector3 offset,float scale)
        {
            var go=new GameObject("Toilet paper");
            go.transform.SetParent(parent,false);
            go.transform.localPosition=offset;
            go.transform.localScale=Vector3.one*scale;
            go.AddComponent<MeshFilter>().sharedMesh=cast.paper;
            go.AddComponent<MeshRenderer>().sharedMaterial=rollMaterial;
            return go;
        }

        // Animate the mesh only. Inventory and cabin reservations change immediately.
        System.Collections.IEnumerator FlyRoll(Transform item,Vector3 from) {
            if(Time.deltaTime<=0)yield break;
            Vector3 anchor=item.localPosition;
            var parent=item.parent;
            for(float age=0;age<.19f;age+=Time.deltaTime) {
                if(!item || !parent)yield break;
                float t=age/.19f;
                item.position=Vector3.Lerp(from,parent.TransformPoint(anchor),t)+Vector3.up*(2.6f*t*(1-t));
                yield return null;
            }
            if(item)item.localPosition=anchor;
        }
        void ShowCargo()
        {
            player.Carry(!FreeHand);
            for(int i=0;i<cargo.Length;i++) cargo[i].SetActive(i<data.carrying);
        }

        void SetupFacilities()
        {
            var shelf=levelRoot.Find("Lobby/Storage/Opened/Interior/StorageShelfPaper");
            shelf.parent.Find("_PREFVAR_Hotel11StorageShelfTowel")?.gameObject.SetActive(false);
            PaperRack=Flat(shelf.Find("CollisionDetector").position);
            rollMaterial=shelf.Find("RackToiletPaper/ToiletPaper").GetComponent<Renderer>().sharedMaterial;
            // ItemsCarryingRoot/ItemsRoot in the APK player prefab is the base of the stack.
            var hands=new Vector3(-.007f,.674f,.556f);
            float height=cast.paper.bounds.size.y*1.55f;
            for(int i=0;i<cargo.Length;i++)
                cargo[i]=Paper(player.transform,hands+Vector3.up*(i*height-cast.paper.bounds.min.y*1.55f),1.55f);
            ShowCargo();
            for(int i=0;i<baths.Length;i++) {
                var zone=levelRoot.Find("Zones/Zone_"+(i+1));
                if(i>0) zonePads[i]=Flat(zone.Find("PriceBorder").position);
                foreach(Transform node in zone.Find("Opened/Rooms")) {
                    if(!node.name.StartsWith("Toilet")) continue;
                    var open=node.Find("Opened");
                    var b=baths[i]=new Bath {
                        id=$"Zone_{i+1}.Toilet",root=node,info=data.baths[i],price=CostOf($"Zone_{i+1}.Toilet"),
                        pad=Flat(node.Find("PriceBorder").position),
                        gate=Flat(open.Find("Walls/Gates02").GetComponent<Renderer>().bounds.center),
                        till=new CashPile(this,Flat(open.Find("StackOfMoney").position),Config.toiletUseReward)
                    };
                    b.till.Set(b.info.cash);
                    // Upgrade old aggregate saves without losing any of the remaining uses.
                    if(b.info.remaining==null || b.info.remaining.Length!=3) {
                        b.info.remaining=new int[3];
                        for(int j=0;j<3;j++) b.info.remaining[j]=Mathf.Clamp(b.info.uses-j*UsesPerRoll,0,UsesPerRoll);
                    }
                    for(int j=0;j<3;j++) {
                        var cabin=open.Find("Interior/Cabin"+(j+1));
                        var door=cabin.Find("WCDoor");
                        var receiver=cabin.Find("PaperReceiver");
                        var at=Flat(receiver.Find("CollisionReceiver").position);
                        var c=b.cabins[j]=new Cabin {
                            bath=b,index=j,doorMotion=door.GetComponent<Animator>(),receiver=at,
                            threshold=Flat(cabin.Find("Target").position),
                            indicator=cabin.Find("OutOfPaperRoot").position,
                            seat=Flat(cabin.Find("Toilet").position),stripe=cabin.Find("Stripe").gameObject,marker=Mark(null,at,1.15f,Color.white),
                            roll=Paper(receiver.Find("ItemsRoot"),Vector3.zero,1.55f)
                        };
                        c.marker.transform.SetParent(open,true);
                        cabin.Find("OutOfPaperRoot").gameObject.SetActive(false);
                        receiver.Find("ReceiverPointer").gameObject.SetActive(false);
                        c.SetStock(c.left);
                        c.doorMotion.enabled=true;
                    }
                    b.center=b.cabins[1].receiver+Vector2.up*.65f;
                }
            }
        }
        void RefreshFacilities()
        {

            for(int i=0;i<baths.Length;i++) {
                var b=baths[i];
                b.available=i<data.zones && (b.info.open || b.info.paid>0 || Permitted(b.id,0));
                b.root.Find("Opened").gameObject.SetActive(b.info.open);
                b.root.Find("LockedRoot").gameObject.SetActive(!b.info.open);

                if(i>0) {
                    var zone=levelRoot.Find("Zones/Zone_"+(i+1));
                    // Wings 4 and 5 branch from zone 3. Wings 6 and 7 continue them.
                    int parentZone=i<=3?i:i-1;
                    zone.gameObject.SetActive(data.zones>=parentZone);
                    zone.Find("Opened").gameObject.SetActive(i<data.zones);
                    zone.Find("LockedRoot").gameObject.SetActive(i>=data.zones);
                    zone.Find("LockedZone").gameObject.SetActive(false);
                }
            }
            levelRoot.Find("Lobby/Walls/WallLinkL").gameObject.SetActive(data.zones<6);
            levelRoot.Find("Lobby/Walls/WallLinkR").gameObject.SetActive(data.zones<7);
            foreach(Transform section in levelRoot.Find("Environment")) {
                if(section.name=="Envr_2link") section.gameObject.SetActive(data.zones<6);
                if(section.name=="Envr_1link" && section.position.x<0) section.gameObject.SetActive(data.zones<7);
            }
            foreach(Transform seat in levelRoot.Find("Lobby/Decor")) {
                if(seat.name=="SofaMain") seat.gameObject.SetActive(data.zones<6);
                if(seat.name=="Sofa01_1") seat.gameObject.SetActive(data.zones<7);
            }
            bool store=StorageOpen;
            Access("Lobby/Storage",store);
            levelRoot.Find("Lobby/Walls/Wall_5").gameObject.SetActive(!store);
            var bin=levelRoot.Find("Zones/Zone_1/Opened/TrashBinRoot");
            bin.gameObject.SetActive(store);
            binPoints.Clear();
            if(store) {
                bin.Find("TrashBin").gameObject.SetActive(true);
                for(int i=1;i<=data.zones;i++) {
                    var detector=i==1?bin.Find("TrashBin/CollisionDetector"):
                        levelRoot.Find($"Zones/Zone_{i}/Opened/TrashBin/CollisionDetector");
                    if(!detector) continue;
                    var point=Flat(detector.position);
                    binPoints.Add(point);
                    pads.Add(Mark(null,point,1.15f,Color.white));
                }
                pads.Add(Mark(null,PaperRack,1.15f,Color.white));
            }
        }

        static bool InAisle(Vector2 p,Vector2 start,Vector2 end)
        {
            var d=end-start;
            var nearest=start+d*Mathf.Clamp01(Vector2.Dot(p-start,d)/d.sqrMagnitude);
            return Near(p,nearest,.86f);
        }
        bool ServiceFloor(Vector2 p)
        {
            if(Recycling && (Inside(p,1,4,2.5f,4.15f) || Inside(p,3.7f,10.7f,1.9f,6f))) return true;
            if(data.parking && (Inside(p,-.81f,1.85f,5.5f,13.76f) || Inside(p,-.81f,3.21f,11.16f,13.76f))) return true;
            if(opened<3) return false;
            if(StorageOpen && (Inside(p,-18.6f,-15.8f,3.07f,4.78f) || Inside(p,-24.65f,-18,1.95f,6.1f))) return true;
            foreach(var b in baths) {
                if(!b.info.open) continue;
                if(Inside(p,b.center.x-3.02f,b.center.x+3.02f,b.center.y-1.1f,b.center.y+1.16f)) return true;
                if(InAisle(p,b.pad,b.gate) || InAisle(p,b.gate,b.center)) return true;
            }
            return false;
        }
        int FilledInTutorial => (data.firstCabins&1)+((data.firstCabins>>1)&1)+((data.firstCabins>>2)&1);
        void FullStack() {
            if(!data.adChoiceSeen && CanBreak && page==Page.Game) {
                choiceSource="items_max";
                data.adChoiceSeen=true;
                page=Page.Choice;
            } else InterstitialPoint("items_max");
        }
        void Refill(float dt)
        {
            if(!StorageOpen) return;
            if(!HandFull && !data.wishHeld && data.waste.held==0 && data.carrying<CarryLimit && Near(player.Position,PaperRack,1.55f)) {
                pickupTime-=dt;
                if(pickupTime<=0) {
                    pickupTime=.2f;
                    data.carriedBefore=true;
                    data.carrying++;
                    StartCoroutine(FlyRoll(cargo[data.carrying-1].transform,World(PaperRack)+Vector3.up*1.25f));
                    if(data.carrying>=3) data.stackTutorialDone=true;
                    if(data.carrying==CarryLimit) FullStack();
                    ShowCargo();
                    sounds.PlayOneShot(cast.finish,.28f);
                    Save();
                }
            } else pickupTime=0;
            if(data.carrying>0 && NearBin()) {
                if((discardTime+=dt)>.55f) {
                    data.carrying--;
                    if(data.carrying==0) InterstitialPoint("gave_all_items");
                    ShowCargo();
                    Save();
                    discardTime=0;
                }
                return;
            }
            discardTime=0;
            if(data.carrying==0) return;
            foreach(var b in baths) {
                if(!b.info.open) continue;
                foreach(var c in b.cabins) {
                    if(c.left>0 || !Near(player.Position,c.receiver,1.12f)) continue;
                    c.SetStock(UsesPerRoll);
                    StartCoroutine(FlyRoll(c.roll.transform,cargo[data.carrying-1].transform.position));
                    if(b==baths[0] && !data.paperIntroDone) {
                        data.firstCabins|=1<<c.index;
                        data.paperIntroDone=data.firstCabins==7;
                        if(data.paperIntroDone) data.stackTutorialDone=true;
                    }
                    data.carrying--;
                    toast="Kabin "+(c.index+1)+" hazır";
                    toastTime=1.1f;
                    ShowCargo();
                    sounds.PlayOneShot(cast.finish,.5f);
                    Save();
                    return;
                }
            }
        }

        void PlanBath(Visitor guest)
        {
            var b=baths[guest.room.zone];
            if(!b.info.open || Random.value>=Config.customerWantToiletPossibility) return;
            Cabin chosen=null;
            foreach(var c in b.cabins) {
                if(c.reserved) continue;
                if(chosen==null || c.left>chosen.left) chosen=c;
            }
            if(chosen==null || !FindPath(guest.room.door,chosen.receiver,diversion)) return;
            // The return trip starts at the bed. Branch off after the room door.
            guest.route.InsertRange(3,diversion);
            guest.stopIndex=3+diversion.Count;
            diversion.Reverse();
            guest.route.InsertRange(guest.stopIndex,diversion);
            guest.route.Insert(guest.stopIndex+diversion.Count,guest.room.door);
            guest.stop=chosen; chosen.reserved=true;
        }
        bool VisitBath(Visitor g,float dt)
        {
            if(g.step!=g.stopIndex) return false;
            var c=g.stop;
            var a=g.actor;
            c.waiting=c.left==0;
            a.Toilet(true,c.inside);
            if(!c.entering) {
                a.Move(Vector2.MoveTowards(a.Position,c.threshold,g.speed*dt),c.seat-a.Position);
                if(c.waiting || !Near(a.Position,c.threshold,.04f))return true;
                c.entering=true;
                c.doorMotion.SetTrigger("OpenDoor");
            }
            if(!Near(a.Position,c.seat,.04f)) {
                a.Move(Vector2.MoveTowards(a.Position,c.seat,g.speed*dt),c.seat-a.Position);
                return true;
            }
            c.inside=true;
            a.Toilet(true,true);
            a.Move(a.Position,c.threshold-c.seat);
            g.wait+=dt;
            if(g.wait+0.000001<Config.customerInToiletDuration) return true;
            c.SetStock(c.left-1);
            c.doorMotion.SetTrigger("OpenDoor");
            c.inside=c.entering=c.reserved=false;
            a.Toilet(false,false);
            g.stop=null;
            c.bath.till.Set(c.bath.till.value+Config.toiletUseReward*(LoaderActive?2:1));
            sounds.PlayOneShot(cast.coin,.25f);
            Save();
            return false;
        }
    }
}


namespace HotelPlay {
    public sealed partial class HotelOne {
        [System.Serializable] sealed class WasteState {
            public int[] room=new int[7], count=new int[7], cleanups=new int[7];
            public long[] readyAt=new long[7];
            public int held, queued, cash, gem, sweets, token, batches, lesson;
            public long due;
        }
        bool Recycling=>data.zones>=3;
        bool LoaderActive=>data.boostUntil>Now;
        static readonly Vector2 RecyclingPad=new(7.2f,3.15f), RecyclingCash=new(5.45f,2.3f);
        readonly GameObject[] wasteRoots=new GameObject[7], carriedBags=new GameObject[6];
        GameObject travelItem, machine;
        Transform wasteRoom;
        CashPile recycled;
        float litterProgress, loaderWait, travelHint;
        int pileIndex=-1;

        Vector2 PileAt(int index) {
            var room=rooms[data.waste.room[index]-1];
            var root=room.root.GetComponentInChildren<Transform>(true);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                if(t.name=="[TrashRunnerFeature]_root_trash") return Flat(t.position);
            return room.door-room.inward*.88f+new Vector2(room.inward.y,room.inward.x)*1.46f;
        }
        readonly Vector2[] pileAt=new Vector2[7];
        GameObject Prop(Mesh mesh,Transform parent,Vector3 offset) {
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(parent,false);obj.transform.localPosition=offset;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=cast.propPalette;
            return obj;
        }
        void RefreshWaste() {
            var w=data.waste??=new WasteState();
            if(!wasteRoom) foreach(var child in levelRoot.root.GetComponentsInChildren<Transform>(true))
                if(child.name=="_PREFVAR_Hotel1TrashRoom") {wasteRoom=child;break;}
            if(wasteRoom) {
                wasteRoom.gameObject.SetActive(true);
                wasteRoom.Find("Opened").gameObject.SetActive(Recycling);
                wasteRoom.Find("LockedRoot").gameObject.SetActive(!Recycling);
            }
            if(!Recycling)return;
            if(!machine) {
                machine=Prop(cast.recycler,null,new Vector3(7.16f,0,1.03f));
                machine.transform.localScale=Vector3.one*120;
                Mark(null,RecyclingPad,1.6f,Color.white);
                recycled=new CashPile(this,RecyclingCash,10);
                recycled.Set(w.cash);
                for(int i=0;i<carriedBags.Length;i++) carriedBags[i]=Prop(cast.trashBag,player.transform,new Vector3(0,.95f+i*.5f,.71f));
            }
            for(int i=0;i<7;i++) RefreshPile(i);
            ShowBags();
        }
        void ShowBags() {
            for(int i=0;i<carriedBags.Length;i++) if(carriedBags[i])carriedBags[i].SetActive(i<data.waste.held);
        }
        void RefreshPile(int z) {
            var w=data.waste;
            if(wasteRoots[z]) Destroy(wasteRoots[z]);
            if(!IsBuilt(w.room[z]-1) || w.count[z]<1)return;
            var root=wasteRoots[z]=new GameObject("Recyclables");
            pileAt[z]=PileAt(z);
            root.transform.position=World(pileAt[z]);
            Prop(cast.trashBag,root.transform,new Vector3(0,0,-.14f));
            if(w.count[z]>=2)Prop(cast.trashTowel,root.transform,new Vector3(.32f,0,.44f));
            if(w.count[z]>=3)Prop(cast.trashBox,root.transform,new Vector3(-.51f,0,.6f));
        }
        // Hotel_1 TrashRunner.ContextsData. Each wing has at most one active pile.
        void OnTidyHall(Room r) {
            if(!Recycling)return;
            int z=r.zone;
            var w=data.waste;
            if(w.readyAt[z]>Now || w.count[z]>=3 || ++w.cleanups[z]<6)return;
            w.cleanups[z]=0;
            if(w.count[z]==0)w.room[z]=r.index+1;
            w.count[z]++;
            RefreshPile(z);
            if(w.lesson==0)w.lesson=1;
        }
        float HallTips(Room r) => Recycling?1f-.2f*data.waste.count[r.zone]:1;
        int BatchSize => data.waste.batches==0?1:3;
        void ProcessWaste() {
            var w=data.waste;
            if(w.due==0 && w.queued>=BatchSize && w.cash==0) {
                w.due=Now+(w.batches==0?5:300);Save();
            }
            if(w.due==0 || Now<w.due)return;
            w.queued-=BatchSize;
            w.due=0;w.batches++;
            w.cash=w.batches==1?756:Mathf.RoundToInt(.8f*CostOf("Zone_"+Mathf.Min(7,data.zones+1)));
            if(w.batches==1){w.gem=1;w.lesson=4;}
            else {
                bool Extra()=>w.batches%5==0 || Random.value<.2f;
                if(Extra())w.gem++;
                if(Extra())w.sweets++;
                if(Extra())w.token++;
            }
            recycled.Set(w.cash);Save();
        }
        bool TickZoneActions(Vector2 pos,float dt,bool stopped) {
            if(!Recycling)return false;
            if(supplier.trial!=LoaderActive) {
                supplier.trial=LoaderActive;
                if(!supplier.hired && supplier.actor) {
                    Destroy(supplier.actor.gameObject);
                    delivery=null;supply=0;
                    if(data.loaderSeen)page=Page.Loader;
                }
                RefreshProgress();
            }
            MoveTransferDoors(dt);
            if(data.routeStep==5) BusDoors(1-Mathf.Pow(1-Mathf.Clamp01((Time.time-lastDelivery-.35f)/.15f),2));
            if(data.routeStep==5 && Near(pos,BoardPoint,1.02f) && Time.time-lastDelivery>1.25f) {
                StartJourney();
                return true;
            }
            if(travelItem && data.routeStep<5) {
                if(!data.travelHeld)travelItem.transform.Rotate(0,dt*65,0);
                if(Near(pos,TravelPoint,1.25f)) CollectTravel();
            }
            var w=data.waste;
            ProcessWaste();
            if(w.held>0 && Near(pos,RecyclingPad,1.25f)) {
                w.queued+=w.held;w.held=0;ShowBags();ProcessWaste();Save();
            }
            if(w.cash>0 && Near(pos,RecyclingCash,1.5f)) {
                data.gems+=w.gem; data.candy+=w.sweets;data.tokens+=w.token;
                int value=w.cash;
                w.cash=w.gem=w.token=w.sweets=0;
                recycled.Set(0);
                Reward(value,"Recycling",cast.coin);
                if(w.lesson==4) {w.lesson=5;page=Page.Recycle;}
                Save();
            }
            if(stopped && !HandFull && w.held<CarryLimit && data.carrying==0 && !data.wishHeld) {
                for(int i=0;i<data.zones;i++) {
                    if(w.count[i]==0 || !Near(pos,pileAt[i],1.06f))continue;
                    if(pileIndex!=i)litterProgress=0;
                    pileIndex=i;litterProgress+=dt;
                    if(litterProgress>=2) {
                        w.held++;litterProgress=0;
                        if(--w.count[i]==0){w.room[i]=0;w.readyAt[i]=Now+420;}
                        if(w.lesson<=2)w.lesson=3;
                        ShowBags();RefreshPile(i);Save();
                    }
                    return true;
                }
            }
            pileIndex=-1;litterProgress=0;
            return false;
        }
        Texture2D loaderArt,depositArt,guideImage,taskArt,resourceArt;
        int RollDelivery=>Mathf.Min(9,RollsDue);
        int MissingGemPrice=>10*Mathf.CeilToInt(RollsDue*.4f);
        bool MissingPaper=>CanExpand && RollsDue>0 && data.carrying==0 &&
            data.zonePaid>=ZonePrice && Near(player.Position,ZonePoint,1.2f);
        Rect MissingPanel=>new(W/2-133,83,266,217);
        static string Seconds(long n)=>$"{n/60:00}:{n%60:00}";
        void DrawZoneActions() {
            if(page!=Page.Game)return;
            if(MissingPaper) {
                if(!depositArt)depositArt=Resources.Load<Texture2D>("Pay3");
                var r=MissingPanel;
                Art(r,depositArt,42,83,266,217);
                Box(new Rect(r.x+100,r.y+76,25,19),Ink,6);Label(new Rect(r.x+100,r.y+76,25,19),RollsDue.ToString(),Color.white,13);
                Button(new Rect(r.x+11,r.y+162,119,41),MissingGemPrice+" G",Sky,16);
                if(RollDelivery<RollsDue) {
                    Box(new Rect(r.x+138,r.y+123,117,45),Purple,9);
                    Label(new Rect(r.x+138,r.y+125,117,39),RollDelivery+"/"+RollsDue,Color.white,16);
                }
                Button(new Rect(r.x+138,r.y+162,117,41),Application.isEditor?"WATCH · TEST":"OFFLINE",Gold,14);
            }
            if(!Recycling)return;
            if(!MissingPaper)DrawTransfer();
            if(LoaderActive) {
                var box=new Rect(W-59,H*.53f,54,32);
                Box(box,Purple); Label(box,Seconds(data.boostUntil-Now),Color.white,13);
            }
            if(pileIndex>=0) ActionIcon(pileAt[pileIndex],2.1f,litterProgress/2);
            var w=data.waste;
            var p=ProjectPoint(RecyclingPad,.2f);
            if(Visible(p)) {
                var rect=new Rect(p.x-38,p.y-15,76,32);
                Box(rect,Shadow,7);
                Label(rect,"RECYCLE\n×"+BatchSize,Color.white,11);
                rect=new Rect(p.x-51,p.y-106,102,20);
                Box(rect,Purple,6);
                Label(rect,w.due>Now?Seconds(w.due-Now):w.queued+" / "+BatchSize,Color.white,13);
            }
            if(w.lesson==3 && w.queued==0 && w.due==0 || w.held>0) Pointer(RecyclingPad,2.4f);
            if(w.cash>0) Pointer(RecyclingCash,2.5f);
            if(w.lesson==1) {
                for(int i=0;i<7;i++) if(w.count[i]>0) {Pointer(pileAt[i],2.6f);break;}
            }
        }
        bool ZoneClick(Vector2 p) {
            if(MissingPaper && MissingPanel.Contains(p)) {
                var q=p-MissingPanel.position;
                if(q.y<135) {bathTour=2.2f;return true;}
                if(q.x<133) {
                    if(data.gems<MissingGemPrice) {OpenShop();return true;}
                    data.gems-=MissingGemPrice;
                } else {
                    if(!Application.isEditor)return true;
                    WatchReward(()=>{
                        RecordReward("zone_resources_unlock");
                        data.paperPaid+=RollDelivery;Save();
                    });
                    return true;
                }
                data.paperPaid+=RollsDue;Save();
                return true;
            }
            if(Recycling && data.routeStep<5) {
                if(new Rect(W/2-111,62,224,62).Contains(p)) {
                    travelHint=Time.unscaledTime+3.5f;hireTarget=TravelPoint;hireTour=2;return true;
                }
                if(Near(player.Position,TravelPoint,4) && Center(ProjectPoint(TravelPoint,1),54).Contains(p)) {
                    CollectTravel();return true;
                }
            }
            if(LoaderActive && new Rect(W-63,H*.53f,62,40).Contains(p)) {page=Page.Loader;return true;}
            return false;
        }
        void ExtrasClick(Vector2 p,bool esc) {
            var q=p-new Vector2(W/2,H/2);
            if(page==Page.Loader) {
                if(esc || Center(new Vector2(108,-265),40).Contains(q)) {page=Page.Game;return;}
                if(!LoaderActive && Mathf.Abs(q.x)<116 && Mathf.Abs(q.y-122)<24) {
                    if(q.x>0 && data.nextLoader<=Now) data.nextLoader=Now+86400;
                    else if(q.x<0 && data.gems>=30)data.gems-=30;
                    else return;
                    data.boostUntil=Now+180;page=Page.Game;Save();
                }
                return;
            }
            if(page==Page.ResourcesTour || page==Page.Recycle) {
                if(page==Page.ResourcesTour) {travelHint=Time.unscaledTime+4;hireTarget=TravelPoint;hireTour=2.5f;}
                page=Page.Game;
            }
        }
        void DrawExtras(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            if(page==Page.Loader) {
                if(!loaderArt) loaderArt=Resources.Load<Texture2D>("PremiumLoader");
                Art(new Rect(W/2-125,H/2-255,250,432),loaderArt,55,105,250,432);
                CloseAt(new Vector2(W/2+108,H/2-265));
                if(data.nextLoader>Now) {
                    long n=data.nextLoader-Now;
                    Button(new Rect(W/2+4,H/2+100,111,42),LoaderActive?Seconds(data.boostUntil-Now):$"{n/3600:00}:"+Seconds(n%3600),Ink,13);
                }
            } else if(page==Page.ResourcesTour) {
                if(!resourceArt)resourceArt=Resources.Load<Texture2D>("Zone3");
                Art(CardArea(306,470),resourceArt,27,138,306,470);
            } else {
                if(!guideImage)guideImage=Resources.Load<Texture2D>("RecycleCash");
                Art(CardArea(304,416),guideImage,28,131,304,416);
            }
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        static readonly Vector2 BusPad=new(-7.28f,-53.35f);
        Transform transfer;
        readonly GameObject[] onBus=new GameObject[5];
        Transform mounts,doorLeft,doorRight;
        float slide;
        void MoveTransferDoors(float dt) {
            if(!doorLeft || !doorRight)return;
            bool near=Near(player.Position,new Vector2(-7.3f,-52.42f),3.9f);
            // Position curves in ANIM_Hotel1TransferEnvironmentDoorsOpen.
            slide=Mathf.MoveTowards(slide,near?1:0,dt*2.4f);
            float x=Mathf.SmoothStep(2.175f,3.85f,slide);
            doorLeft.localPosition=new Vector3(x,0,0);
            doorRight.localPosition=new Vector3(-x,0,0);
        }
        int itemIndex=-1;
        bool HandFull=>data.travelHeld || data.special.carry;
        bool FreeHand=>!HandFull && !data.wishHeld && data.carrying==0 && data.waste.held==0;
        Vector2 TravelPoint=>data.travelHeld?BusPad:data.routeStep<4?zonePads[3+data.routeStep]:liftPad;
        void SyncBus() {
            if(!transfer) transfer=elevator.parent.Find("_PREF_Hotel1Transfer");
            transfer.gameObject.SetActive(Recycling);
            elevator.gameObject.SetActive(false);
            if(!Recycling) return;
            if(!mounts) {
                foreach(var t in transfer.GetComponentsInChildren<Transform>(true)) {
                    if(t.name=="BuggagePoints") mounts=t;
                    if(t.name=="Door1")doorLeft=t;
                    if(t.name=="Door2")doorRight=t;
                }
            }
            for(int i=0;i<data.routeStep;i++) if(!onBus[i]) {
                onBus[i]=Prop(cast.busProps[i],mounts.GetChild(i),Vector3.zero);
            }
            if(data.routeStep>=5) {
                if(Time.time-lastDelivery>1)BusDoors(1);
                return;
            }
            if(itemIndex!=data.routeStep || !travelItem) {
                if(travelItem) Destroy(travelItem);
                itemIndex=data.routeStep;
                travelItem=Prop(cast.busProps[itemIndex],null,World(TravelPoint)+Vector3.up*.64f);
                if(data.travelHeld) EquipTravel();
            }
        }
        void EquipTravel() {
            travelItem.transform.SetParent(player.transform,false);
            travelItem.transform.localPosition=new Vector3(0,1,.74f);
            travelItem.transform.localRotation=Quaternion.identity;
        }
        void CollectTravel() {
            if(!Recycling || data.routeStep>=5 || !travelItem || !Near(player.Position,TravelPoint,1.4f))return;
            if(data.travelHeld) {
                data.routeStep++;data.travelHeld=false;
                var placed=travelItem;
                travelItem=null;
                onBus[data.routeStep-1]=placed;
                StartCoroutine(ThrowBag(placed.transform,mounts.GetChild(data.routeStep-1)));
                if(data.routeStep==5)lastDelivery=Time.time;
                RefreshProgress();
            } else {
                if(!FreeHand || data.zones<Mathf.Min(7,data.routeStep+4) || data.routeStep==4 && !data.gatePaid)return;
                data.travelPicked=data.travelHeld=true;
                EquipTravel();
                if(data.routeStep==4 && page==Page.Game)TryBreak("up");
            }
            travelHint=0;sounds.PlayOneShot(cast.finish,.4f);Save();
        }
        void DrawTransfer() {
            var p=ProjectPoint(BusPad,0);
            if(data.routeStep==5) {
                DrawBoarding();
                return;
            }
            if(Visible(p)) {
                var r=new Rect(p.x-62,p.y-25,124,57);
                if(data.routeStep==4) {
                    Art(r,ScreenArt("Gate8"),81,188,124,60);
                } else {
                Box(r,Shadow,9);Label(new Rect(p.x-62,p.y-25,124,18),"NEXT HOTEL",Color.white,10);
                for(int i=0;i<5;i++) {
                    var b=new Rect(p.x-57+i*23,p.y-4,21,25);
                    Art(b,Resources.Load<Texture2D>("BusHint"),new[]{112,153,194,132,173}[i],i<3?340:375,28,29);
                    if(data.routeStep>i) Dot(b.center+Vector2.right*7,9,Lime);
                }
                }
                var tag=new Rect(p.x-21,p.y-155,42,25);
                Box(tag,Color.white,9);Label(tag,data.routeStep+"/5",Ink,14);
            }
            string img=data.travelHeld?"ToBus":data.routeStep==0?"Missing2":"AfterBus";
            taskArt=Resources.Load<Texture2D>(img);
            Art(new Rect(W/2-111,62,224,62),taskArt,69,62,224,62);
            if(data.routeStep>=2 && !data.travelHeld) {
                string art=data.routeStep==2?"Deposit2":data.routeStep==3?"Deposit3":"Delivered4";
                Art(new Rect(W/2-111,62,224,62),ScreenArt(art),69,62,224,62);
            }
            if(!data.travelHeld && Near(player.Position,TravelPoint,1.15f) && Level<data.routeStep+4) {
                var r=new Rect(W/2-74,H/2-96,148,43);
                Box(r,Color.white,10);Label(r,"REACH LEVEL "+(data.routeStep+4)+" TO UNLOCK",Ink,11);
            }
            if(data.travelHeld || travelHint>Time.unscaledTime || data.routeStep==4 && Level>=8) Pointer(TravelPoint,2.9f);
        }
    }
}
