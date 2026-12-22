using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        [System.Serializable]
        sealed class Hiring { public int rank, paid; }

        sealed class Post
        {
            public Hiring save;
            public CostData costs;
            public Vector2 pad, waitPoint;
            public bool returning;
            public string title;
            public int zone;
            public HotelActor actor;
            public readonly List<Vector2> path=new();
            public Room assignment;
            public int job, waypoint;
            public float service;
            public bool hired => save.rank>0 || trial;
            public bool trial;
            public bool max => save.rank>=costs.costs.Count;
            public int price => AndroidPrice(costs,save.rank);
            public int due => Mathf.Max(0,price-save.paid);
            public int sweets => CostFor(costs.Id,save.rank)?.count??0;
        }
        readonly List<Post> posts=new();
        Post selectedPost, reception, supplier, parker;
        Post first => posts[0];
        Transform elevator;
        Vector2 liftPad;
        bool CanFinish => !data.gatePaid && data.zones==7 && Permitted("Elevator",0);
        int LiftDue => CostOf("Elevator")-data.liftPaid;

        void SetupPosts()
        {
            Post Add(string id,Vector2 point,string label,int zone=-1) {
                var post=new Post {costs=rates[id],pad=point,title=label,zone=zone,
                    save=data.hiring[posts.Count]??=new Hiring()};
                posts.Add(post);
                return post;
            }
            for(int i=0;i<7;i++) {
                var floor=levelRoot.Find($"Zones/Zone_{i+1}/Opened");
                var post=Add($"Zone_{i+1}.Cleaner",Flat(floor.Find("CleanerBase/PriceBorder").position),"Temizlikçi",i);
                post.waitPoint=Flat(floor.Find("CleanerBase/WaitPoint").position);
            }
            reception=Add("Lobby.Reception",new Vector2(-11.6f,-1.38f),"Resepsiyon");
            supplier=Add("Supplier",new Vector2(-15.45f,1.73f),"Tedarikçi");
            parker=Add("Parker",new Vector2(.32f,.35f),"Vale");
            elevator=levelRoot.Find("Zones/Zone_3/Opened/Rooms/_PREF_HotelCommonElevatorNew");
            liftPad=new Vector2(-7.3f,-49.55f);
        }
        bool Offered(Post p) {
            return !p.trial && !p.max && p.zone<data.zones && (p.save.paid>0 || Permitted(p.costs.Id,p.save.rank));
        }
        void RefreshPosts()
        {
            foreach(var p in posts) {
                if(p.zone>=0) {
                    var station=levelRoot.Find($"Zones/Zone_{p.zone+1}/Opened/CleanerBase");
                    station.gameObject.SetActive(p.hired);
                    var cart=station.Find("ClearingTrolley01");
                    if(cart) {
                        cart.gameObject.SetActive(p.hired);
                        foreach(var mesh in cart.GetComponentsInChildren<Renderer>(true)) mesh.enabled=p.hired;
                    }
                }
                if(!p.hired || p.actor) continue;
                Vector2 pos=p==reception ? Flat(clerkRoots[0].position):p==parker?Gate:p.zone>=0?p.waitPoint:p.pad;
                var job=p==supplier?HotelActor.Role.Supplier:p==reception?HotelActor.Role.Clerk:
                    p==parker?HotelActor.Role.Guest:HotelActor.Role.Cleaner;
                p.actor=Spawn(p==reception || p==parker?cast.clerk:cast.cleaner,pos,job:job);
            }
            RefreshReception();
            SyncBus();
            elevator.Find("LockedRoot").gameObject.SetActive(!data.gatePaid);
            elevator.Find("Open").gameObject.SetActive(data.gatePaid);

        }
        bool Walk(Post p,float speed,float dt)
        {
            if(p.waypoint>=p.path.Count) return false;
            var goal=p.path[p.waypoint];
            var actor=p.actor;
            actor.Move(Vector2.MoveTowards(actor.Position,goal,dt*speed),goal-actor.Position);
            if(Near(actor.Position,goal,.025f)) p.waypoint++;
            return true;
        }
        bool FindCleaningPath(Post p,Room room,int job)
        {
            var from=p.actor.Position;
            var target=room.points[job];
            if(CanStand(target) && FindPath(from,target,p.path)) return true;

            // Some styles put a curtain's trigger center inside the wall. Use the
            // closest reachable grid point still inside the original cleaning radius.
            BuildField(from);
            int center=Cell(target), best=-1;
            float radius=room.radius[job], bestSq=radius*radius;
            int extent=Mathf.CeilToInt(radius*2); // half-unit navigation cells
            for(int y=-extent;y<=extent;y++)
            for(int x=-extent;x<=extent;x++) {
                int cell=center+y*Width+x;
                if(cell<0 || cell>=distance.Length || distance[cell]<=0) continue;
                float sq=(Location(cell)-target).sqrMagnitude;
                if(sq>bestSq) continue;
                bestSq=sq;
                best=cell;
            }
            return best>=0 && FindPath(from,Location(best),p.path);
        }

        void TickCleaner(Post p,float dt)
        {
            var stats=Config.cleanerUpgradeSpeedData[p.save.rank-1];
            var r=p.assignment;
            if(r!=null && (r.state!=Status.Dirty || (r.data.dirt & (1<<p.job))==0)) p.assignment=null;
            if(p.assignment==null) {
                p.service=0;
                for(int j=p.zone*3;j<p.zone*3+3 && p.assignment==null;j++) {
                    r=rooms[j];
                    if(r.state!=Status.Dirty) continue;
                    for(int i=0;i<3;i++) {
                        if((r.data.dirt&(1<<i))==0 || !FindCleaningPath(p,r,i)) continue;
                        p.returning=false;p.assignment=r;p.job=i;p.waypoint=0;break;
                    }
                }
                if(p.assignment==null) {
                    if(!p.returning && !Near(p.actor.Position,p.waitPoint,.08f)) {
                        p.returning=FindPath(p.actor.Position,p.waitPoint,p.path);
                        p.waypoint=0;
                    }
                    if(p.returning && Walk(p,stats.speedMovement*2.75f*(VIP.boost>Now?1.032f:1),dt)) return;
                    p.returning=false;
                    p.actor.Move(p.actor.Position,Vector2.zero);
                    return;
                }
            }
            if(Walk(p,stats.speedMovement*2.75f*(VIP.boost>Now?1.032f:1),dt)) return;
            p.actor.Move(p.actor.Position,p.assignment.facing[p.job]-p.actor.Position,true);
            if((p.service+=dt)<CleanerTime(p)) return;
            Clean(p.assignment,p.job);
            p.assignment=null;
        }

        Cabin delivery;
        int supply;
        GameObject supplyBag;
        void TickSupplier(float dt)
        {
            var p=supplier;
            p.actor.Carry(supply>0);
            var stats=Config.supplierUpgradeData[Mathf.Max(0,p.save.rank-1)];
            if(delivery==null) {
                foreach(var b in baths) {
                    if(!b.info.open) continue;
                    foreach(var c in b.cabins) {
                        if(c.left>0 || delivery!=null && !c.waiting) continue;
                        delivery=c;
                    }
                }
                if(delivery==null) {p.actor.Move(p.actor.Position,Vector2.zero);return;}
                var target=supply==0?PaperRack:delivery.receiver;
                if(!FindPath(p.actor.Position,target,p.path)) {delivery=null;return;}
                p.waypoint=0;
            }
            if(Walk(p,stats.movementSpeed*2.75f*(LoaderActive?2:1),dt))return;
            if(supply==0) {
                supply=stats.capacity;
                if(!supplyBag) supplyBag=Paper(p.actor.transform,new Vector3(0,1.1f,.68f),1.6f);
                supplyBag.SetActive(true);
            } else if(delivery.left==0) {
                delivery.SetStock(UsesPerRoll);
                supply--;
                supplyBag.SetActive(supply>0);
                Save();
            }
            delivery=null;
        }
    }
}
