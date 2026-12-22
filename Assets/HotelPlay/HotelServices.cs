using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        static readonly Vector2 Gate=new(2.34f,12.52f), BoothCash=new(-.65f,12.56f);
        Vector2 PaperRack;
        readonly List<GameObject> pads=new();
        float carCooldown, barrierTime, barrierWork;
        readonly HotelActor[] clerks=new HotelActor[3];
        readonly float[] checkInProgress=new float[3];
        int activeLanes;
        float DeskTime=>Config.conciergeUpgradeSpeedData[Mathf.Clamp(reception.save.rank-1,0,
            Config.conciergeUpgradeSpeedData.Count-1)].serveTime;
        Visitor WaitingAt(int lane) {
            foreach(var g in line)
                if(g.lane==lane) return Near(g.actor.Position,QueuePoint(0,lane),.2f)?g:null;
            return null;
        }
        void RefreshReception()
        {
            if(!reception.hired || activeLanes==Lanes) return;
            clerks[0]=reception.actor;
            for(int i=0;i<Lanes;i++) {
                var point=Flat(clerkRoots[i].position);
                if(!clerks[i]) clerks[i]=Spawn(cast.clerk,point,job:HotelActor.Role.Clerk);
                clerks[i].Move(point,Vector2.up);
                clerks[i].transform.rotation=Quaternion.identity;
                clerkRoots[i].parent.gameObject.SetActive(true);
                clerks[i].transform.position=clerkRoots[i].position;
                clerks[i].contact.enabled=false;
                if(!loading && i>=Mathf.Max(1,activeLanes))
                    for(int j=0;j<3;j++) Enqueue(Entrance+Vector2.up*(queueSpacing*j),i);
            }
            activeLanes=Lanes;
        }
        Transform barrier, car, queuedCar;
        CashPile carTill;
        Quaternion closed;
        bool admitted, secondCar;

        void InitializeServices()
        {
            SetupFacilities();
            SetupPosts();
            InitWishes();
            till=new CashPile(this,CashPoint,Config.moneyCountInStack);
            till.Set(data.deskCash);
            carTill=new CashPile(this,BoothCash,10);
            carTill.Set(data.carCash);
            vipTill=new CashPile(this,VipPoint,10);
            vipTill.Set(data.vipCash);
            barrier=levelRoot.Find("Lobby/Parking/Opened/Interior/ParkingBarrier/Barrier");
            closed=barrier.localRotation;
            foreach (var node in levelRoot.Find("Lobby/Storage/Opened/Interior/StorageShelfPaper/RackToiletPaper").GetComponentsInChildren<Renderer>(true))
                node.gameObject.SetActive(true);

        }

        void Access(string path,bool open)
        {
            var root=levelRoot.Find(path);
            root.Find("Opened").gameObject.SetActive(open);
            root.Find("LockedRoot").gameObject.SetActive(!open);
        }

        void Pad(Vector2 at,Color color) => pads.Add(Mark(null,at,2.16f,color));
        void RefreshProgress()
        {
            UpdateRanks();
            routeGoal=Vector2.positiveInfinity;
            foreach (var pad in pads) Destroy(pad);
            pads.Clear();

            RefreshWaste();
            RefreshArrival();
            RefreshPosts();
            RefreshFacilities();
            RefreshWishes();
            RefreshSigns();
            Access("Lobby/Parking",data.parking);
            levelRoot.Find("Lobby/Parking/LockedZoneWithText").gameObject.SetActive(false);
            if(data.parking) {
                var square=Mark(null,Gate,2.28f,Color.white);
                Shape(square,1);
                pads.Add(square);
                if(!car) {
                    car=Instantiate(cast.car,new Vector3(6.72f,.05f,23),Quaternion.Euler(0,180,0)).transform;
                    queuedCar=Instantiate(cast.car,new Vector3(6.72f,.05f,31),Quaternion.Euler(0,180,0)).transform;
                }
            }
        }

        void TickServices(float dt)
        {
            for(int i=0;i<data.zones;i++) if(posts[i].hired) TickCleaner(posts[i],dt);
            if(supplier.hired) TickSupplier(dt);
            if(reception.hired) for(int i=0;i<Lanes;i++) {
                var waiting=WaitingAt(i);
                clerks[i].NextGuest(checkInProgress[i]>DeskTime*.72f);
                var free=FreeRoom();
                if(free==null || waiting==null || i==0 && InsideDesk(player.Position)) checkInProgress[i]=0;
                else if((checkInProgress[i]+=dt)>=DeskTime-.000001f) {
                    checkInProgress[i]=0;
                    CheckIn(free,waiting);
                }
            }
            if(data.parking) TickParking(dt);
            Refill(dt);
        }

        void TickParking(float dt)
        {
            if(carCooldown>0) {
                carCooldown-=dt;
                if(carCooldown<=0) {
                    car.gameObject.SetActive(true);
                    queuedCar.gameObject.SetActive(true);
                }
                return;
            }
            if(!secondCar) queuedCar.position=Vector3.MoveTowards(queuedCar.position,new Vector3(6.72f,.05f,23.8f),dt*4);
            if(!admitted) {
                car.position=Vector3.MoveTowards(car.position,new Vector3(6.72f,.05f,17.65f),dt*4);
                if(car.position.z>17.66f || (!parker.hired && !Near(player.Position,Gate,1.24f))) barrierWork=0;
                else if((barrierWork+=dt)>=1) {
                    admitted=true;barrierTime=0;barrierWork=0;
                    sounds.PlayOneShot(cast.coin,.45f);
                }
                return;
            }
            barrierTime+=dt;
            float lift=Mathf.Clamp01(barrierTime*2)*Mathf.Clamp01((3.5f-barrierTime)*2);
            barrier.localRotation=closed*Quaternion.AngleAxis(lift*82,Vector3.forward);
            if(barrierTime>.53f) car.position=Vector3.MoveTowards(car.position,new Vector3(6.72f,.05f,8.8f),dt*4.5f);
            if(barrierTime>2.6f) car.gameObject.SetActive(false);
            if(barrierTime<3.5f) return;
            admitted=false;
            InterstitialPoint("cars_served");
            carTill.Set(carTill.value+apk.parking);
            // Two cars arrive together. Start the next arrival timer when the line clears.
            secondCar=!secondCar;
            if(secondCar) (car,queuedCar)=(queuedCar,car);
            else {
                car.position=new Vector3(6.72f,.05f,26);
                queuedCar.position=new Vector3(6.72f,.05f,34);
                carCooldown=Config.parkingCarArrivalCooldown;
                car.gameObject.SetActive(carCooldown<=0);
                queuedCar.gameObject.SetActive(carCooldown<=0);
            }
            if(line.Count<5) Enqueue(Entrance+Vector2.up*(queueSpacing*line.Count));
            Save();
        }


    }
}
