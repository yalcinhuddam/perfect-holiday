using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        const string BeachPath="Assets/Hotel/Hotel2/Scene/Hotel_2.unity";
        static readonly Vector2 BoardPoint=new(-7.3f,-55.75f);
        float lastDelivery=-10,departureTime,previewStart;
        bool journeyPlaying;
        Transform bus=>mounts.parent;
        GameObject Uniform=>data.sleepy?Resources.Load<GameObject>("Sleeper"):data.female?cast.female:cast.manager;
        HotelActor model;
        Camera portrait;
        RenderTexture photo;

        void Wear(bool selected) {
            data.sleepy=selected;
            player.ChangeUniform(cast,Uniform);
            Save();
        }
        void ShowSkin() {
            page=Page.Sleepy;
            if(model)return;
            previewStart=Time.unscaledTime;
            model=Spawn(Resources.Load<GameObject>("Sleeper"),new Vector2(240,240),true);
            portrait=new GameObject("Skin portrait").AddComponent<Camera>();
            portrait.transform.position=model.transform.position+new Vector3(0,1.28f,6);
            portrait.transform.LookAt(model.transform.position+Vector3.up*1.08f);
            portrait.orthographic=true;portrait.orthographicSize=1.5f;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=Color.clear;
            portrait.farClipPlane=11;
            photo=new RenderTexture(384,384,24);
            portrait.targetTexture=photo;
        }
        void EndPreview() {
            if(model)Destroy(model.gameObject);
            if(portrait){portrait.targetTexture=null;Destroy(portrait.gameObject);}
            if(photo){photo.Release();Destroy(photo);}
        }
        void SkinAction(Vector2 p,bool esc) {
            if(data.skinStep==1 && !esc) {
                data.skinStep=2;Save();return;
            }
            if(!esc && Mathf.Abs(p.x)<90 && Mathf.Abs(p.y-167)<29) Wear(true);
            else if(!esc && !Center(new Vector2(153,-272),42).Contains(p))return;
            EndPreview();
            page=Page.Game;
            data.skinStep=0;
            hireTarget=TravelPoint;hireTour=2.2f;
            travelHint=Time.unscaledTime+10;
            Save();
        }
        void DrawSleepy(Color dim) {
            Box(new Rect(0,0,W,H),new Color(.07f,.025f,.16f,.91f),0);
            bool first=data.skinStep==1;
            var c=new Vector2(W/2,H/2);
            if(first) Backdrop("Level8",9,93,342,28);
            else {
                Backdrop("NewSkin",9,150,342,29);
                CloseAt(new Vector2(c.x+153,c.y-266));
            }
            var at=c+Vector2.down*54+Vector2.up*(4*Mathf.Sin((Time.unscaledTime-previewStart)*3));
            float age=Time.unscaledTime-previewStart;
            if(first)Confetti(c-Vector2.up*190,age);
            model.transform.localRotation=Quaternion.Euler(0,Mathf.Sin(age*1.6f)*31,0);
            for(int i=0;i<14;i++) {
                float a=i*2.4f+age*.17f;
                Stroke(at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*70,a*Mathf.Rad2Deg,131,19,new Color(1,.64f,.05f,.11f));
                if(i%2==0)GUI.DrawTexture(Center(at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*110,12+5*Mathf.Sin(age*5+i)),cast.star);
            }
            GUI.DrawTexture(Center(at,224*Mathf.Clamp01(age*3)),photo);
            if(first) {
                Backdrop("Level8",131,409,100,32);
                Backdrop("Level8",108,568,144,32);
            } else Backdrop("NewSkin",93,453,174,104);
        }

        IEnumerator ThrowBag(Transform bag,Transform target) {
            bag.SetParent(null,true);
            Vector3 start=bag.position;
            var orientation=bag.rotation;
            for(float t=0;t<1;t+=Time.deltaTime*1.9f) {
                bag.position=Vector3.Lerp(start,target.position,t)+Vector3.up*(2.1f*Mathf.Sin(t*Mathf.PI));
                bag.rotation=Quaternion.Slerp(orientation,target.rotation,t);
                yield return null;
            }
            bag.SetParent(target,false);
            bag.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }
        void BusDoors(float fraction) {
            var left=bus.Find("BusDoor1");
            var right=bus.Find("BusDoor2");
            if(left && right) {
                left.localRotation=Quaternion.Euler(0,-120*fraction,0);
                right.localRotation=Quaternion.Euler(0,120*fraction,0);
            }
        }
        void DrawBoarding() {
            float elapsed=Time.time-lastDelivery;
            if(elapsed<2.2f) Art(new Rect(W/2-87,68,201,50),ScreenArt("Delivered5"),93,68,201,50);
            else Art(new Rect(W/2-111,62,224,62),ScreenArt("Next8"),69,62,224,62);
            var p=ProjectPoint(BoardPoint,0);
            if(Visible(p)){
                var center=p+Vector2.up*(4*Mathf.Sin(Time.time*5));
                Label(new Rect(center.x-52,center.y-6,104,40),"NEXT\nHOTEL!",Color.white,13);

            } else Pointer(BoardPoint,2.9f);
        }
        void StartJourney() {
            if(journeyPlaying || !data.gatePaid || data.routeStep!=5 || Level!=8)return;
            data.finished=true;
            journeyPlaying=true;
            dragging=false;
            Save();Flush();
            StartCoroutine(Depart());
        }
        IEnumerator Depart() {
            var start=player.Position;
            var origin=bus.position;
            Follow(true);
            var cam=view.transform.position;
            var angle=view.transform.rotation;
            var startPivot=cam+view.transform.forward*currentRadius;
            var departureLens=view.fieldOfView;
            var driveAngle=hallway.Angle;
            var anchor=transfer.Find("TransferAnimation/CutsceneCameraAnchor");
            var target=anchor?anchor.position:origin+Vector3.up*1.56f;
            var bodyScale=bus.localScale;
            var lights=new Light[2];
            for(int i=0;i<lights.Length;i++) {
                var glow=new GameObject("Bus lamp").AddComponent<Light>();
                glow.type=LightType.Spot;
                glow.transform.SetParent(bus,true);
                glow.transform.position=origin+new Vector3(-2.88f,.84f,i==0?-.76f:.76f);
                glow.transform.rotation=Quaternion.LookRotation(Vector3.left+Vector3.down*.22f);
                glow.color=new Color(1,.85f,.53f);
                glow.range=6;glow.spotAngle=48;glow.intensity=0;
                lights[i]=glow;
            }
            foreach(var node in transfer.GetComponentsInChildren<Transform>(true)) {
                if(node.name=="NextHotelText" || node.name=="NextHotelArrow")node.gameObject.SetActive(false);
            }
            var arm=transfer.Find("Barrier/Barrier");
            var lamp=bus.parent.Find("_PREF_FX_Hotel1TransferBus_IndoorLight");
            if(lamp)lamp.gameObject.SetActive(false);
            var smoke=new GameObject[8];
            for(int i=0;i<smoke.Length;i++) {
                smoke[i]=Mark(null,Vector2.zero,.6f,new Color(1,1,1,.8f),true);

                smoke[i].SetActive(false);
            }
            // Cache the short map transition before the first pan.
            var frames=new Texture2D[5];
            for(int i=0;i<frames.Length;i++)frames[i]=ScreenArt("DrivePan"+i);
            mapFrames=frames;
            for(departureTime=0;departureTime<7.7f;departureTime+=Time.deltaTime) {
                float t=departureTime;
                if(t<.6f)player.Move(Vector2.Lerp(start,Flat(origin),t/.6f),Vector2.down);
                else player.gameObject.SetActive(false);
                // TransferAnimation in Hotel_1 stores the gate in local X and
                // the final tween as a relative 32-unit trip over 2.5 seconds.
                float close=Mathf.Clamp01((t-.55f)/.15f);
                BusDoors((1-close)*(1-close));
                float lift=Mathf.Clamp01((t-.5f)/.6f);
                if(arm)arm.localRotation=Quaternion.Euler(-90*(1-Mathf.Pow(1-lift,3)),0,0);
                float drive=Mathf.Max(0,t-1.1f);
                float pulse=Mathf.Clamp01((t-.58f)/.35f);
                bus.localScale=bodyScale+new Vector3(.05f,-.08f,.05f)*Mathf.Sin(pulse*Mathf.PI);
                foreach(var glow in lights)glow.intensity=Mathf.SmoothStep(0,6,(t-.74f)*4);
                float travel=Mathf.Clamp01(drive/2.5f);
                bus.position=origin+Vector3.left*(32*travel*travel);
                Orbit(startPivot,angle,currentRadius,target,driveAngle,28.6f,t/1.32f);
                view.fieldOfView=Mathf.SmoothStep(departureLens,Lens(48),t/1.32f);
                for(int i=0;i<smoke.Length;i++) {
                    float f=Mathf.Repeat(drive*1.3f+i*.125f,1);
                    smoke[i].SetActive(drive>.1f);
                    smoke[i].transform.position=bus.position+new Vector3(3.2f+f*4,.35f+f,Mathf.Sin(i*6.8f)*.3f);
                    smoke[i].transform.localScale=Vector3.one*(1.5f-f);
                }
                yield return null;
            }
            data.beach=true;
            Save();Flush();
            SceneManager.LoadSceneAsync(BeachPath);
        }
        Texture2D[] mapFrames;
        void DrawDeparture() {
            if(departureTime<3.3f){Bottom(false);return;}
            float t=departureTime-3.3f;
            if(t>=2.94f) {
                Art(new Rect(0,0,W,NavY),ScreenArt("BeachLoad"),0,0,360,676);
                Box(new Rect(W/2-47,NavY-30,94,5),Ink,2);
                Box(new Rect(W/2-47,NavY-30,94*Mathf.Clamp01((t-2.94f)/1.46f),5),Gold,2);
                return;
            }
            var area=new Rect(0,0,W,NavY-56);
            float pan=Mathf.SmoothStep(0,1,(t-.86f)/.82f)*4;
            int i=Mathf.FloorToInt(pan);
            GUI.DrawTexture(area,mapFrames[i]);
            if(i<4) {
                var color=GUI.color;
                GUI.color=new Color(1,1,1,pan-i);
                GUI.DrawTexture(area,mapFrames[i+1]);
                GUI.color=color;
            }
            if(t>1.9f) {
                float u=Mathf.Clamp01((t-1.9f)/.8f);
                var point=new Vector2(area.width*.54f,area.height*.64f);
                if(u>.26f)Art(area,ScreenArt("Island"),0,0,360,620);
                float flash=Mathf.Sin(Mathf.PI*u);
                Dot(point,132*flash,new Color(1,1,.74f,flash*.57f));
                for(int k=0;k<22;k++) {
                    float a=k*2.4f;
                    var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    GUI.DrawTexture(Center(point+ray*(26+(k%4*22+64)*u),18*flash),cast.star);
                }
            }
            Bottom(true);
        }
        internal static (GameObject skin,int tokens,int gems,bool first,int energy,int tickets,int candy) Arrive(HotelCast cast) {
            var saved=JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(ProgressKey,"{}"));
            saved.season??=new Season();
            var skin=saved.sleepy?Resources.Load<GameObject>("Sleeper"):saved.female?cast.female:cast.manager;
            return (skin,saved.tokens,saved.gems,!saved.beachSeen,saved.season.energy,saved.season.tickets,saved.candy);
        }
        internal static void BeachChoice(bool leave) {
            if(PlayerPrefs.HasKey(ProgressKey)) {
                var saved=JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(ProgressKey));
                saved.beachSeen=true;
                saved.beach=!leave;
                PlayerPrefs.SetString(ProgressKey,JsonUtility.ToJson(saved));
                PlayerPrefs.Save();
            }
            if(leave) SceneManager.LoadSceneAsync("Hotel_1");
        }
    }
}
