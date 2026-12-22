using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HotelPlay
{
    // All changes to the recovered hierarchy are confined to Play Mode.
    public sealed partial class HotelOne : MonoBehaviour
    {
        const float Axis = -7.35f, Cross = -41.35f;
        Vector2 Desk, Entrance, tutorialEntrance;
        readonly Vector2[] queueHeads=new Vector2[3];
        readonly Transform[] clerkRoots=new Transform[3];
        float queueSpacing, receptionTime, actorRadius;
        BoxCollider receptionArea;
        const string Key = "HotelPlay.One.v1.";
        enum Status { Locked, Ready, Arriving, Sleeping, Dirty }
        sealed class Room
        {
            public Status state;
            public Vector2 door, inward, center, pad, upgrade;
            public Transform root;
            public GameObject shade, mark, sign, locked;
            public Vector2 tipPoint;
            public Vector3 sleepSpot;
            public Transform approach;
            public readonly Vector2[] points = new Vector2[3];
            public readonly Vector2[] facing=new Vector2[3];
            public readonly Vector3[] indicators=new Vector3[3];
            public readonly float[] radius=new float[3], duration=new float[3], delay=new float[3];
            public readonly Animator[] fixtures=new Animator[3];
            public RoomData data;
            public CashPile tips;
            public int index;
            public double remaining;
            public CostData rates;
            public int Cost => AndroidPrice(rates);
            public int tierAtCheckIn;
            public int zone => index/3;
        }
        sealed class Visitor
        {
            public HotelActor actor;
            public Room room;
            public readonly List<Vector2> route = new();
            public int step, lane;
            public bool leaving;
            public Cabin stop;
            public double wait;
            public int stopIndex;
            public float speed;
        }
        readonly List<Room> rooms = new();
        readonly List<Visitor> line = new(), walking = new();
        readonly Dictionary<Color,Material> materials = new();
        HotelCast cast;
        Transform levelRoot;
        HotelActor player;
        Camera view;
        AudioSource sounds;
        int money, opened, served, serial, speedLevel;
        float work, toastTime;
        string toast;
        Vector2 focus,hireTarget;
        Room working;
        bool atDesk;
        int cleaning = -1;
        float intro, arrivalTime;
        bool visitingEvent;
        Texture2D eventPanel;
        Transform taxi;
        HotelActor eventVisitor;
        static readonly Vector2 EventPad=new(-13.2f,2.14f);
        void RefreshArrival() {
            if(opened<3 || eventVisitor) return;
            foreach(var node in levelRoot.root.GetComponentsInChildren<Transform>(true))
                if(node.name=="Taxi") {taxi=node;break;}
            eventVisitor=Spawn(cast.visitors[cast.visitors.Length-1],EventPad+Vector2.down*.9f);
            eventVisitor.Move(eventVisitor.Position,Vector2.up);
            Mark(null,EventPad,1.42f,Color.white);
        }
        Room tour;
        GameObject deskMark;
        bool loading;
        static readonly Color Green = new(.20f,1f,.59f,1), Gold = new(1,.79f,.16f,1), Blue = new(.17f,.87f,1,1);
        public static Vector3 World(Vector2 p) => new(p.x,0,p.y);
        static Vector2 Flat(Vector3 p) => new(p.x,p.z);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Begin;
            SceneManager.sceneLoaded += Begin;
        }
        static void Begin(Scene scene, LoadSceneMode mode)
        {
            if(scene.path=="Assets/Scenes/Boot.unity" || scene.path=="Assets/Scenes/GlobalMap.unity" || scene.path=="Assets/Scenes/TransitionScene.unity") {
                if(Application.CanStreamedLevelBeLoaded("Hotel_1")) SceneManager.LoadSceneAsync("Hotel_1");
                return;
            }
            if(scene.path==BeachPath) {
                var arrival=new GameObject("Beach Hotel • Arrival");
                SceneManager.MoveGameObjectToScene(arrival,scene);
                arrival.AddComponent<BeachArrival>();
                return;
            }
            if (scene.path != "Assets/Hotel/Hotel1/Scene/Hotel_1.unity") return;
            var root = new GameObject("Hotel 1 • Play");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<HotelOne>();
        }

        void Awake()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            Screen.orientation=ScreenOrientation.Portrait;
            #endif
            cast = Resources.Load<HotelCast>("HotelCast");
            var scene = gameObject.scene;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root == gameObject) continue;
                foreach (var c in root.GetComponentsInChildren<Camera>(true)) c.enabled = false;
                foreach (var a in root.GetComponentsInChildren<AudioListener>(true)) a.enabled = false;
                foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (script) script.enabled = false;
                foreach (var a in root.GetComponentsInChildren<Animator>(true)) a.enabled = false;
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var r in root.GetComponentsInChildren<Rigidbody>(true)) r.isKinematic = true;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("PriceBorder") || t.name=="LightOff" || t.name=="Upgrader"
                        || t.name=="IronStand" || t.name=="TrashBinRoot" || t.name=="CleanerBase")
                        t.gameObject.SetActive(false);
            }
            view = gameObject.AddComponent<Camera>();
            view.orthographic = false;
            ReadCameraRig();
            view.allowMSAA = true;
            view.tag = "MainCamera";
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.40f,.66f,.32f);
            view.transform.rotation = Quaternion.Euler(56,180,0);
            view.nearClipPlane = .1f;
            view.farClipPlane = 90;
            gameObject.AddComponent<AudioListener>();
            sounds = gameObject.AddComponent<AudioSource>();
            sounds.playOnAwake = false;
            loading=true;
            LoadRates();
            LoadLimits();
            InitHud();
            LoadProgress();
            BeginAndroidSession();
            levelRoot=GameObject.Find("Hotel/Level").transform;
            ReadReception();
            var zones=levelRoot.Find("Zones");
            for (int z=1; z<=7; z++) {
                var roomRoot=zones.Find($"Zone_{z}/Opened/Rooms");
                // Zone 3 has a different construction order than its transform order.
                if(z==3 && !data.legacyThird) {
                    foreach(string id in new[]{"Room_03","Room_02","Room_04"}) AddRoom(roomRoot.Find(id+"/Opened"),z);
                } else foreach(Transform node in roomRoot)
                    if(node.name.StartsWith("Room_")) AddRoom(node.Find("Opened"),z);
            }
            player = Spawn(Uniform,Flat(levelRoot.parent.Find("StartSpawn").position),true);
            focus = player.Position;

            deskMark=Mark(null,Desk,4.7f,Color.white);
            deskMark.transform.localScale=new Vector3(receptionArea.size.z,receptionArea.size.x,1);
            Shape(deskMark,2);
            InitializeServices();
            RefreshProgress();
            loading=false;
            for(int i=0;i<(data.tutorial?3:1);i++)
                for(int lane=0;lane<Lanes;lane++) Enqueue(data.tutorial?QueuePoint(i,lane):tutorialEntrance,lane);
            Follow(true);
            if(Level>=2) ApplyHotelDesign();
            var pending=rooms.Find(r=>r.data.pending);
            if(pending!=null) BeginDesign(pending);
            if(data.beach && data.finished && Application.CanStreamedLevelBeLoaded(BeachPath)) {
                journeyPlaying=true;
                SceneManager.LoadSceneAsync(BeachPath);
            } else if(data.skinStep!=0) ShowSkin();
        }
        void AddRoom(Transform root,int zone)
        {
            var walls = root.Find("WallsFloor");
            Transform gate = null;
            foreach(Transform t in walls) if (t.name.StartsWith("Gates")) { gate=t; break; }
            var door = Flat(gate.GetComponent<Renderer>().bounds.center);
            var inward = zone == 3 ? Vector2.down :
                (root.Find("CustomerToBedPoint").position.x>door.x ? Vector2.right : Vector2.left);
            var r = new Room {
                rates=rates[$"Zone_{zone}.{root.parent.name}"], index=rooms.Count, door=door, inward=inward, center=door+inward*3.5f,
                pad=door-inward*1.65f, shade=root.Find("LightOff").gameObject,
                root=root,
                locked=root.parent.Find("LockedRoot").gameObject,
                data=data.rooms[rooms.Count]
            };
            r.upgrade=Flat(root.parent.Find("UpgradePriceRoot").position);
            r.approach=root.Find("CustomerToBedPoint");
            // LightOffClip animates the recovered Plane texture as the guest settles.
            var shadePlane=r.shade.GetComponentInChildren<Renderer>(true);
            if(shadePlane) {
                var props=new MaterialPropertyBlock();
                shadePlane.GetPropertyBlock(props);
                props.SetFloat("_HotelRoomShade",1);
                shadePlane.SetPropertyBlock(props);
            }
            if(r.shade.TryGetComponent<Animator>(out var shadeMotion))shadeMotion.enabled=true;
            rooms.Add(r);
            ConfigureInterior(r);
            r.sign=Instantiate(cast.sign,World(r.door-r.inward*.95f)+Vector3.up*.04f,Quaternion.identity);
            r.sign.transform.position-=new Vector3(.70f,0,.23f);
            r.tips=new CashPile(this,r.tipPoint,2);
            r.tips.Set(r.data.tip);
            SetState(r,!IsBuilt(r.index)? Status.Locked : r.data.dirt!=0?Status.Dirty:Status.Ready);
        }

        GameObject Mark(Transform parent,Vector2 point,float diameter,Color color,bool shadow=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name=shadow?"Smoke":"Action ring";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false);
            go.transform.localRotation=Quaternion.Euler(90,0,0);
            go.transform.localPosition=World(point)+Vector3.up*(shadow?.035f:.075f);
            go.transform.localScale=new Vector3(diameter,diameter*(shadow?.73f:1f),1);
            if(!materials.TryGetValue(color,out var mat)) {
                materials[color]=mat=new Material(cast.ground);
                mat.color=color;
                mat.SetFloat("_Ring",shadow ? 0 : .86f);
            }
            go.GetComponent<Renderer>().sharedMaterial=mat;
            return go;
        }
        Material contactMaterial;
        HotelActor Spawn(GameObject model,Vector2 position,bool manager=false,HotelActor.Role job=HotelActor.Role.Guest)
        {
            var go=new GameObject(model.name);
            var actor=go.AddComponent<HotelActor>();
            actor.Setup(cast,model,manager,position,job);
            // The shared APK plane carries its own scale, height, texture and tint.
            // The exported particle shader lost its blend state. Use the transparent pass.
            var shadow=Instantiate(cast.shadowSource,go.transform,false).GetComponent<MeshRenderer>();
            if(!contactMaterial) {
                var original=shadow.sharedMaterial;
                contactMaterial=new Material(cast.ground) {
                    mainTexture=original.mainTexture,renderQueue=original.renderQueue,
                    // The source tint is bright blue in this pipeline. Keep its opacity
                    // and darken the floor with the scene's baked shadow colour.
                    color=new Color(0,0,0,original.color.a*(1-RenderSettings.subtractiveShadowColor.grayscale))
                };
                contactMaterial.SetFloat("_Shape",4);
            }
            shadow.sharedMaterial=contactMaterial;
            shadow.gameObject.SetActive(true);
            shadow.enabled=true;
            actor.contact=shadow;
            return actor;
        }
        void OnDestroy()
        {
            EndPreview();
            ReleaseHud();
            if(contactMaterial) Destroy(contactMaterial);
            foreach (var m in materials.Values) Destroy(m);
            if (!loading && data!=null) Flush();
        }
        int Lanes=>Mathf.Clamp(reception.save.rank,1,3);
        void ReadReception() {
            var hotel=levelRoot.parent;
            Entrance=Flat(hotel.Find("MainEntrance").position);
            tutorialEntrance=Flat(hotel.Find("TutorialEntrance").position);
            var counter=levelRoot.Find("Lobby/LobbyDesk01");
            Desk=Flat(counter.Find("TutorialStartPoint").position);
            var source=counter.GetComponent<Reception>();
            var zone=(ReceptionZone)RoomField(source,"zone");
            receptionTime=(float)RoomField(zone,"timeToActivate");
            receptionArea=(BoxCollider)RoomField(zone,"triggerZone");
            queueSpacing=System.Convert.ToSingle(RoomField(source,"distanceBetweenCustomer"));
            actorRadius=cast.shadowSource.GetComponentInParent<CharacterController>(true).radius;
            for(int i=0;i<queueHeads.Length;i++) {
                queueHeads[i]=Flat(counter.Find("Position_"+(i+1)).position);
                clerkRoots[i]=counter.Find("Concierge_"+(i+1)+"/ConciergeRoot");
            }
        }
        bool InsideDesk(Vector2 pos) {
            var p=receptionArea.transform.InverseTransformPoint(World(pos))-receptionArea.center;
            var half=receptionArea.size*.5f;
            return Mathf.Abs(p.x)<=half.x+actorRadius && Mathf.Abs(p.z)<=half.z+actorRadius;
        }
        float DeskX(int lane)=>queueHeads[lane].x;
        Vector2 QueuePoint(int slot,int lane=0)=>queueHeads[lane]+Vector2.up*(slot*queueSpacing);
        void Enqueue(Vector2 p,int lane=0)
        {
            var actor=Spawn(cast.visitors[serial++ % cast.visitors.Length],p);
            actor.transform.rotation=Quaternion.Euler(0,180,0);
            line.Add(new Visitor{actor=actor,lane=lane});
        }
        static bool Near(Vector2 a,Vector2 b,float radius) => (a-b).sqrMagnitude<=radius*radius;
        static bool Inside(Vector2 p,float left,float right,float bottom,float top) =>
            p.x>=left && p.x<=right && p.y>=bottom && p.y<=top;

        // Three longitudinal halls joined by the far cross-passage.
        bool CanStand(Vector2 p)
        {
            if(Recycling && Inside(p,-10.52f,-4.24f,-54.7f,-44.2f))return true;
            if(data.routeStep==5 && Inside(p,-8.5f,-6.1f,-56.5f,-54.5f))return true;
            if (ServiceFloor(p)) return true;
            if(data.zones>=6 && Inside(p,1.5f,12.2f,-6.85f,-.78f)) return true;
            if(data.zones>=7 && Inside(p,-26.85f,-16.3f,-6.85f,-.78f)) return true;
            if (data.zones<2 && p.y< -21.7f || data.zones<3 && p.y< -36.7f) return false;
            if(data.zones<4 && p.x>11f || data.zones<5 && p.x< -25.5f) return false;
            if(p.y> -23.4f && (p.x>11f && data.zones<6 || p.x< -25.5f && data.zones<7)) return false;
            if(Inside(p,-16.44f,1.64f,-6.94f,6.5f))
                return !Inside(p,-10.44f,-4.30f,-2.04f,.29f)
                    && !Inside(p,-16.4f,-11.75f,4.3f,6.5f)
                    && !Inside(p,-4.2f,-1.25f,3.25f,6.5f);
            if (Inside(p,-10.55f,-4.15f,-44.38f,-6.9f) || Inside(p,-32.9f,18.18f,-44.36f,-38.34f)
                || Inside(p,12.1f,18.18f,-41.5f,6.5f) || Inside(p,-32.9f,-26.78f,-41.5f,6.5f)) return true;
            foreach(var r in rooms)
            {
                if (r.state==Status.Locked) continue;
                var local=p-r.door;
                var depth=Vector2.Dot(local,r.inward);
                float side=Mathf.Abs(local.x*r.inward.y-local.y*r.inward.x);
                if (depth>=-1.2f && depth<.8f && side<.91f) return true;
                if (depth>=.8f && depth<6.42f && side<2.95f) {
                    var delta=p-r.center;
                    if (r.inward==Vector2.down) return Mathf.Abs(delta.y)>1.24f || delta.x>.2f;
                    return Mathf.Abs(delta.x)>1.28f || delta.y>-.01f;
                }
            }
            return false;
        }

        void Update()
        {
            if(journeyPlaying)return;
            player.Carry(!FreeHand);
            if(HandleMenu()) {
                player.Move(player.Position,Vector2.zero);
                return;
            }
            float dt=Time.deltaTime;
            if(dt<=0)return;
            MobileTick(dt);
            if(page!=Page.Game)return;
            TickPromos(dt);
            SeasonStart();
            if(page!=Page.Game) return;
            starTime-=dt;
            if(remodelBreak && starTime<=0) {
                remodelBreak=false;
                ObservedBreak("room_upgrade");
                if(page!=Page.Game)return;
            }
            if(arrivalTime>0) {arrivalTime-=dt; Follow(false);return;}
            if(zoneTour>0) {zoneTour-=dt;Follow(false);return;}
            if(wishTour>0) {wishTour-=dt;Follow(false);return;}
            if(data.wishDelay>0) data.wishDelay-=dt;
            TickOffers(dt);
            if(bathTour>0 || hireTour>0) {
                bathTour-=dt; hireTour-=dt;
                if(breakAfterTour && hireTour<=0) {
                    breakAfterTour=false;
                    ObservedBreak("up");
                }
                Follow(false);
                return;
            }
            toastTime-=dt;
            TickGuests(dt);
            TickServices(dt);
            if(intro>0) {
                // Keep the arrival shot alive until the guest reaches the bed.
                intro-=dt;
                if(tour!=null && tour.state==Status.Arriving)intro=shotDuration;
                player.Move(player.Position,Vector2.zero);
                Follow(false);return;
            }
            var dir=InputDirection();
            var delta=dir*(6.5f*(1f+speedLevel*.01f))*dt*(rideTime>0 || data.premium?1.5f:1);
            var pos=player.Position;
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.12f));
            delta/=steps;
            for(int i=0;i<steps;i++) {
                Vector2 x=pos+new Vector2(delta.x,0);
                if(CanStand(x)) pos=x;
                Vector2 y=pos+new Vector2(0,delta.y);
                if(CanStand(y)) pos=y;
            }
            if(eventVisitor && Near(pos,EventPad,.86f)) {
                if(!visitingEvent && data.stars<145) {
                    visitingEvent=true; dragging=false;page=Page.EventGate;return;
                }
            } else visitingEvent=false;
            if(TickZoneActions(pos,dt,dir.sqrMagnitude<.01f)) {
                player.Move(pos,Vector2.zero); Follow(false);return;
            }
            SeasonTick(dt,pos);
            if(page!=Page.Game)return;
            SpecialTick(pos,dt,dir.sqrMagnitude<.01f);
            if(page!=Page.Game)return;
            Collect(pos);
            ServeWish(pos);
            if(EnterRoomOffer(pos,dir.sqrMagnitude<.01f)) return;
            CheckBonus(pos,dir.sqrMagnitude<.01f);
            if(!bonusOpen) Interact(pos,dt,dir.sqrMagnitude<.01f);
            Vector2 look=dir;
            if (atDesk) look=Vector2.up;
            else if (working!=null) look=working.facing[cleaning]-pos;
            bool cleaningNow=working!=null && work*working.duration[cleaning]>=working.delay[cleaning];
            player.Move(pos,look,cleaningNow,atDesk);
            Follow(false);
        }
        // Use the recovered, disabled Cinemachine components as serialized data.
        // Only this rig drives the camera, so the original brain cannot move it twice.
        struct Shot {
            public Vector3 offset,look;
            public float fov;
            public Vector3 Arm=>offset-look;
            public Quaternion Angle=>Quaternion.LookRotation(-Arm);
            public Shot(CinemachineVirtualCamera source,Vector3 fallback,float lens) {
                var body=source?source.GetComponentInChildren<CinemachineTransposer>(true):null;
                var composer=source?source.GetComponentInChildren<CinemachineComposer>(true):null;
                offset=body?body.m_FollowOffset:fallback;
                look=composer?composer.m_TrackedObjectOffset:Vector3.up;
                fov=source?source.m_Lens.FieldOfView:lens;
            }
        }
        readonly List<(BoxCollider area,Shot shot)> cameraZones=new();
        Shot hallway,straight,activeShot;
        float shotDuration=.6f,blendAge,priorFov,currentRadius;
        Vector3 priorArm,priorLook,currentLook;
        Vector2 priorFocus;
        AnimationCurve cameraCurve;
        enum Focus { Player, Tutorial, Taxi, Event, Bath, Paper, Staff, Order, Guest, Wing }
        Focus focusId;
        float CameraEase(float progress) {
            float t=Mathf.Clamp01(progress);
            return cameraCurve!=null?cameraCurve.Evaluate(t):Mathf.SmoothStep(0,1,t);
        }
        bool panFocus;
        int currentZone=-1;
        Visitor firstArrival;
        void ReadCameraRig() {
            var root=gameObject.scene.GetRootGameObjects();
            var world=System.Array.Find(root,g=>g.name=="WorldCamera");
            var guide=System.Array.Find(root,g=>g.name=="Tutorial");
            var source=world?world.transform.Find("vcam_main")?.GetComponent<CinemachineVirtualCamera>():null;
            var brain=world?world.GetComponentInChildren<CinemachineBrain>(true):null;
            if(brain && brain.m_DefaultBlend.m_Time>0) {
                shotDuration=brain.m_DefaultBlend.m_Time;
                cameraCurve=brain.m_DefaultBlend.BlendCurve;
            }
            hallway=new Shot(source,new Vector3(0,17,11),60);
            var tutorial=guide?guide.transform.Find("StraightTutorialCamera")?.GetComponent<CinemachineVirtualCamera>():null;
            straight=new Shot(tutorial,tutorial?tutorial.transform.localPosition:hallway.offset,hallway.fov);
            activeShot=hallway;
            foreach(var g in root)foreach(var cam in g.GetComponentsInChildren<CinemachineVirtualCamera>(true)) {
                var parent=cam.transform.parent;
                if(!parent || parent.name!="VirtualCameraZone" || !parent.TryGetComponent<BoxCollider>(out var box))continue;
                cameraZones.Add((box,new Shot(cam,hallway.offset,hallway.fov)));
            }
        }
        int CameraZone() {
            for(int i=0;i<cameraZones.Count;i++) {
                var area=cameraZones[i].area;
                if(!area.transform.parent.gameObject.activeInHierarchy)continue;
                var local=area.transform.InverseTransformPoint(player.transform.position)-area.center;
                var half=area.size*.5f;
                if(Mathf.Abs(local.x)<=half.x && Mathf.Abs(local.z)<=half.z)return i;
            }
            return -1;
        }
        // Preserve the horizontal framing of the recorded 1:2 viewport on wider phones.
        float Lens(float degrees) {
            float fit=Mathf.Clamp(.5f/view.aspect,.83f,1.09f);
            return 2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(.5f*degrees*Mathf.Deg2Rad)*fit);
        }
        void Follow(bool snap)
        {
            if(designRoom!=null && !snap)return;
            bool tutorial=intro>0 && tour!=null;
            var id=Focus.Player;
            if(tutorial) id=Focus.Tutorial;
            if(arrivalTime>0) id=arrivalTime>1.44f?Focus.Taxi:Focus.Event;
            if(bathTour>0) id=bathTour>2.35f?Focus.Bath:Focus.Paper;
            else if(hireTour>0) id=Focus.Staff;
            if(wishTour>0 && waitingGuest!=null) id=tourPickup?Focus.Order:Focus.Guest;
            if(zoneTour>0 && CanExpand) id=Focus.Wing;
            bool guided=id!=Focus.Player;
            int zone=id==Focus.Tutorial?-2:guided?-1:CameraZone();
            var target=player.Position;
            if(tutorial) {
                target=tour.center;
                if(firstArrival!=null && tour.state==Status.Arriving) {
                    // Hold reception while the guest goes around the counter, then
                    // keep the guest in frame until they enter the room.
                    var at=firstArrival.actor.Position;
                    var progress=Mathf.InverseLerp(Desk.y,tour.door.y,at.y);
                    var towardDoor=Vector2.Lerp(Desk,at,Mathf.SmoothStep(0,1,progress*2));
                    target=Vector2.Lerp(towardDoor,target,Mathf.SmoothStep(0,1,(progress-.45f)/.55f));
                }
            }
            target=id switch {
                Focus.Taxi=>taxi?Flat(taxi.position):Entrance,
                Focus.Event=>EventPad,
                Focus.Bath=>baths[0].center,
                Focus.Paper=>PaperRack,
                Focus.Staff=>hireTarget,
                Focus.Order=>collection[WishKind],
                Focus.Guest=>GuestPoint,
                Focus.Wing=>ZonePoint,
                _=>target
            };
            if(!guided && Recycling && player.Position.y< -50.7f)
                target.y-=Mathf.Clamp((-50.7f-player.Position.y)*.9f,0,2.6f);

            // A guided pan can change target while keeping the same virtual camera.
            if(snap || currentZone!=zone || id!=focusId) {
                panFocus=id!=focusId;
                focusId=id;
                priorFocus=focus;
                priorLook=currentLook;
                currentZone=zone;
                priorArm=-view.transform.forward*currentRadius;
                priorFov=view.fieldOfView;
                activeShot=zone==-2?straight:zone<0?hallway:cameraZones[zone].shot;
                blendAge=snap?shotDuration:0;
            }
            blendAge=Mathf.Min(shotDuration,blendAge+Time.deltaTime);
            float blend=CameraEase(blendAge/shotDuration);
            var arm=blend>=1?activeShot.Arm:Vector3.Slerp(priorArm,activeShot.Arm,blend);
            var orientation=Quaternion.LookRotation(-arm);
            currentRadius=arm.magnitude;
            focus=panFocus && blend<1?Vector2.Lerp(priorFocus,target,blend):
                Vector2.Lerp(focus,target,snap?1:1-Mathf.Exp(-(guided?7:22)*Time.deltaTime));
            currentLook=Vector3.Lerp(priorLook,activeShot.look,blend);
            var aim=World(focus)+currentLook;
            float lens=Mathf.Lerp(priorFov,Lens(activeShot.fov),blend);
            if(snap)returnAge=0;
            if(returnAge>0) {
                returnAge=Mathf.Max(0,returnAge-Time.deltaTime);
                float t=1-returnAge/PullBack;
                Orbit(returnAim,returnAngle,returnRadius,aim,orientation,currentRadius,t);
                view.fieldOfView=Mathf.Lerp(exitLens,lens,CameraEase(t));
            } else {
                view.transform.SetPositionAndRotation(aim+arm,orientation);
                view.fieldOfView=lens;
            }
        }
        Room FreeRoom()
        {
            for (int i=0; i<Allowed; ++i) {
                var r = rooms[(served+i)%Allowed];
                if (r.state==Status.Ready && (r.index!=0 || !OnDuty)) return r;
            }
            return null;
        }
        void Interact(Vector2 pos,float dt,bool stopped=true)
        {
            var free=FreeRoom();
            bool desk=(data.tutorial || served==0) && free!=null && InsideDesk(pos) && WaitingAt(0)!=null;
            Room task=null;
            int point=-1;
            float best=float.PositiveInfinity;
            float reach=1+Perk("CleaningRadius");
            foreach(var r in rooms) if(r.state==Status.Dirty) {
                for(int i=0;i<3;i++) {
                    if((r.data.dirt & (1<<i))==0) continue;
                    var d=Vector2.Distance(pos,r.points[i]);
                    if(d<=r.radius[i]*reach && d<best) {task=r;point=i;best=d;}
                }
            }
            if(task!=working || point!=cleaning || desk!=atDesk) work=0;
            working=task; cleaning=point; atDesk=desk;
            if(!desk && task==null) {
                if(stopped) Invest(pos,dt);
                else StopInvesting();
                return;
            }
            StopInvesting();
            work+=dt*(desk?1:1+Perk("CleaningSpeed")+(VIP.cleaning>Now?.005f*VIP.nurse:0))/(desk?receptionTime:task.duration[point]);
            if(work<1f-.000001f) return;
            work=0; atDesk=false; working=null;
            if(desk) CheckIn(free);
            else {if(task.data.dirt==(1<<point)){Book.clean++;Book.totalClean++;} Clean(task,point);}
        }

        void CheckIn(Room free,Visitor g=null)
        {
            g??=line[0];
            line.Remove(g);
            int count=0;
            foreach(var next in line) if(next.lane==g.lane) count++;
            if(count<3) Enqueue(Entrance,g.lane);
            g.room=free;
            g.speed=served==0 ? Config.firstCustomerMovementSpeed : 5.3f;
            free.tierAtCheckIn=Band(free.data.tier,free.data.style);
            Route(g);
            walking.Add(g);
            SetState(free,Status.Arriving);
            served++;

            InterstitialPoint("clients_served");
            till.Set(till.value+Mathf.RoundToInt(apk.rent[free.tierAtCheckIn]*(1+data.income*.01f)));
            sounds.PlayOneShot(cast.coin,.35f);
            if(served==1 && !data.tutorial) {firstArrival=g;tour=free;intro=shotDuration;}
            Save();
        }

        void Reward(int amount,string action,AudioClip sound)
        {
            money+=amount;
            toast=action+"   "+(amount>=0?"+":"")+amount+" $";
            toastTime=1.5f;
            sounds.PlayOneShot(sound,.55f);
            Save();
        }

        void Route(Visitor g)
        {
            var r=g.room;
            float lane=r.door.x>Axis?-3.65f:-11.05f;
            var path=g.route;
            path.Add(new Vector2(lane,1));
            path.Add(new Vector2(lane,-3.3f));
            bool wing=r.inward!=Vector2.down && Mathf.Abs(r.center.x-Axis)>15;
            float hall=r.inward==Vector2.down?r.door.x:(r.center.x>Axis?15.15f:-29.85f);
            float direct=Mathf.Abs(lane-hall)+Mathf.Abs(r.door.y+3.85f);
            float viaLift=Mathf.Abs(lane-Axis)+Mathf.Abs(Axis-hall)+Mathf.Abs(Cross+3.3f)+Mathf.Abs(r.door.y-Cross);
            if(wing && data.zones>=(hall>Axis?6:7) && direct<viaLift) {
                path.Add(new Vector2(hall,-3.85f));
                path.Add(new Vector2(hall,r.door.y));
            } else {
                path.Add(new Vector2(Axis,-5.4f));
                if(r.inward==Vector2.down || wing) {
                    path.Add(new Vector2(Axis,Cross));
                    path.Add(new Vector2(hall,Cross));
                    if(wing) path.Add(new Vector2(hall,r.door.y));
                } else path.Add(new Vector2(Axis,r.door.y));
            }
            path.Add(r.door);
            path.Add(r.door+r.inward*1.6f);
            path.Add(Flat(r.approach.position));
        }

        void TickGuests(float dt)
        {
            for(int i=0;i<line.Count;i++) {
                var a=line[i].actor;
                int lane=line[i].lane;
                int position=0;
                Visitor previous=null;
                for(int j=0;j<i;j++) if(line[j].lane==lane) {position++;previous=line[j];}
                var target=QueuePoint(position,lane);
                if(previous!=null) target.y=Mathf.Max(target.y,previous.actor.Position.y+queueSpacing);
                float speed=!data.tutorial && served==0?Config.firstCustomerMovementSpeed:3.9f;
                a.Move(Vector2.MoveTowards(a.Position,target,speed*dt),Vector2.down);
            }
            for(int i=walking.Count-1;i>=0;i--) {
                var g=walking[i];
                if(g==waitingGuest) continue;
                var r=g.room;
                if(!g.leaving && r.state==Status.Sleeping) {
                    r.remaining-=dt;
                    if(r.remaining>0.000001) continue;
                    Checkout(r);
                    g.actor.Wake(Flat(r.approach.position));
                    g.route.Reverse();g.route.Add(new Vector2(g.route[^1].x,4.7f));g.route.Add(tutorialEntrance);g.route.Add(Entrance);
                    g.step=0;g.leaving=true;
                    PlanBath(g);
                }
                var a=g.actor;
                if(g.stop!=null) {
                    if(g.step!=g.stopIndex)a.Toilet(true,false);
                    if(VisitBath(g,dt))continue;
                }
                var goal=g.route[g.step];
                a.Move(Vector2.MoveTowards(a.Position,goal,g.speed*dt),goal-a.Position);
                if(!Near(a.Position,goal,.03f)) continue;
                g.step++;
                if (g.step<g.route.Count) continue;
                if(g.leaving) {
                    Destroy(a.gameObject);walking.RemoveAt(i);
                } else {
                    if(!RequestItem(g)) PutToBed(g);
                }
            }
        }
    }
}
