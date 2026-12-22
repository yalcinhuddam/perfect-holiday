using UnityEngine;

namespace HotelPlay
{
    // The first playable lobby of the next hotel keeps a separate cash balance.
    public sealed class BeachArrival : MonoBehaviour
    {
        HotelActor actor;
        Camera view;
        HotelCast cast;
        bool welcome, map;
        Vector2 start;
        string[] values;
        Texture2D news,atlas,bar;
        GUIStyle font;
        void Awake() {
            foreach(var root in gameObject.scene.GetRootGameObjects()) {
                if(root==gameObject)continue;
                foreach(var c in root.GetComponentsInChildren<Camera>(true))c.enabled=false;
                foreach(var c in root.GetComponentsInChildren<AudioListener>(true))c.enabled=false;
                foreach(var c in root.GetComponentsInChildren<MonoBehaviour>(true))if(c)c.enabled=false;
                foreach(var t in root.GetComponentsInChildren<Transform>(true)) {
                    if(t.name=="LockedRoot" && t.parent.Find("Opened")) {
                        bool open=t.parent.name=="Zone_1" || t.parent.name=="Room_01";
                        t.gameObject.SetActive(!open);
                        t.parent.Find("Opened").gameObject.SetActive(open);
                    }
                    if(t.name.StartsWith("PriceBorder") || t.name=="LightOff" || t.name=="Upgrader")t.gameObject.SetActive(false);
                }
            }
            cast=Resources.Load<HotelCast>("HotelCast");
            var entry=HotelOne.Arrive(cast);
            welcome=entry.first;
            values=new[]{entry.energy.ToString(),entry.tickets.ToString(),entry.candy.ToString(),entry.tokens.ToString(),"200",entry.gems.ToString()};
            actor=new GameObject("Beach manager").AddComponent<HotelActor>();
            actor.Setup(cast,entry.skin,true,new Vector2(-9.5f,-5.8f));
            view=gameObject.AddComponent<Camera>();
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(1,.8f,.34f);
            view.fieldOfView=43;
            view.transform.rotation=Quaternion.Euler(53,180,0);
            gameObject.AddComponent<AudioListener>();
            news=Resources.Load<Texture2D>("BeachHotel");
            atlas=Resources.Load<Texture2D>("FullMap");
            bar=Resources.Load<Texture2D>("BeachStart");
            Follow();
        }
        float arrivalAge;
        const float TourLength=3.8f;
        void Follow() {
            var aim=actor.transform.position;
            float yaw=0,zoom=22;
            if(welcome) {
                float tour=Mathf.SmoothStep(0,1,(arrivalAge-.45f)/1.05f)
                    -Mathf.SmoothStep(0,1,(arrivalAge-2.32f)/1.28f);
                aim=Vector3.Lerp(new Vector3(-8.87f,0,-2.8f),new Vector3(6,0,-1.35f),tour);
                yaw=22*tour;
                zoom-=4*tour;
            }
            view.transform.rotation=Quaternion.Euler(53,180+yaw,0);
            view.transform.position=aim+Vector3.up*.82f-view.transform.forward*zoom;
        }
        void Update() {
            if(welcome && arrivalAge<TourLength) {
                arrivalAge+=Time.deltaTime;
                Follow();
                if(Input.GetMouseButtonDown(0))arrivalAge=TourLength;
                return;
            }
            var p=(Vector2)Input.mousePosition;
            if(Input.GetMouseButtonDown(0)){
                start=p;
                if(welcome) {
                    welcome=false;Follow();
                    HotelOne.BeachChoice(false);
                    return;
                }
                if(map){
                    if(p.x<Screen.width*.51f && p.y<Screen.height*.49f && p.y>Screen.height*.1f)HotelOne.BeachChoice(true);
                    else map=false;
                    return;
                }
                if(p.y<Screen.height*.12f && p.x<Screen.width*.44f){map=true;return;}
            }
            if(Input.GetKeyDown(KeyCode.Escape)){map=!map;return;}
            if(welcome || map)return;
            Vector2 dir=new(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            if(Input.GetMouseButton(0))dir=(p-start)/60;
            dir=-Vector2.ClampMagnitude(dir,1);
            var pos=actor.Position+dir*(6.5f*Time.deltaTime);
            pos.x=Mathf.Clamp(pos.x,-14.5f,-4.5f);
            pos.y=Mathf.Clamp(pos.y,-9.8f,-3.7f);
            actor.Move(pos,dir);Follow();
        }
        void OnGUI() {
            if(Event.current.type!=EventType.Repaint)return;
            float w=Screen.width,h=Screen.height;
            float s=Mathf.Min(w/360,h/625);
            font??=new GUIStyle{font=cast.font,alignment=TextAnchor.MiddleCenter};
            font.fontSize=Mathf.RoundToInt(12*s);font.normal.textColor=Color.white;
            if(map) {
                GUI.DrawTextureWithTexCoords(new Rect(0,0,w,h-54*s),atlas,new Rect(0,100/720f,1,620/720f));
            } else {
                GUI.DrawTextureWithTexCoords(new Rect(0,0,w,60*s),bar,new Rect(0,660/720f,1,60/720f));
                GUI.color=new Color(.29f,.16f,.32f);
                GUI.DrawTexture(new Rect(140*w/360,0,220*w/360,60*s),Texture2D.whiteTexture);
                GUI.color=Color.white;
                for(int i=0;i<6;i++) {
                    float dx=w-176*s+32*s*i;
                    GUI.DrawTextureWithTexCoords(new Rect(dx-12*s,16*s,24*s,24*s),bar,new Rect((172+32*i)/360f,680/720f,24/360f,24/720f));
                    GUI.Label(new Rect(dx-17*s,39*s,34*s,15*s),values[i],font);
                }
            }
            GUI.DrawTextureWithTexCoords(new Rect(0,h-54*s,w,54*s),map?atlas:bar,new Rect(0,44/720f,1,54/720f));
            if(welcome && arrivalAge>=TourLength) {
                GUI.color=new Color(.04f,.03f,.17f,.7f);
                GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.DrawTextureWithTexCoords(new Rect(w/2-168*s,h/2-294*s,336*s,588*s),news,new Rect(12/360f,89/720f,336/360f,588/720f));
            }
        }
    }
}
